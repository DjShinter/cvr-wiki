---
title: Redirection des événements Unity
description: Redirection à la compilation des appels persistants de Unity, qui permet aux boutons, aux bascules et aux curseurs de l’interface d’appeler des méthodes sur les comportements WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Lorsqu’un bouton est relié à un script dans la fenêtre Inspector, le `UnityEvent` de Unity, utilisé notamment pour `Button.onClick`, `Slider.onValueChanged` et les déclencheurs du CCK, enregistre le lien sous forme d’appel persistant. Les données sérialisées de l’appel désignent un `Object` précis et indiquent le nom de la méthode à appeler.

À la compilation, le CCK remplace chaque `WasmBehaviour` et réécrit tous les appels persistants qui le ciblent. Chaque appel redirigé vise alors le `WasmRuntimeBehaviour` de remplacement et passe par l’une des méthodes relais prévues pour appeler une méthode WASM par son nom.

## Table de redirection [#the-rewrite-map]

Les règles de redirection des appels sont définies dans `WasmBuildProcessor.RewireMap`.

| Type de l’argument d’origine (`m_Mode`) | Méthode d’écriture | Méthode de déclenchement | Champ de l’argument sérialisé |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Le champ `m_Mode` prend ses valeurs dans l’énumération `PersistentListenerMode` de Unity.

| Valeur | Nom | Action |
| --- | --- | --- |
| 0 | EventDefined | Utilise le type générique de l’argument de l’événement. Le CCK utilise la paire de méthodes d’écriture et de déclenchement correspondante ou, en l’absence d’argument, `TriggerScriptEvent` en mode Void. |
| 1 | Void | Aucun argument. Le CCK produit un seul appel à `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Le CCK utilise `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Redirection en deux appels [#the-two-call-pattern]

Lorsqu’un mode transmet un argument, le processeur de compilation scinde l’appel sérialisé en deux appels consécutifs.

1. La méthode d’écriture `set__InternalEventXxxArg(value)` mémorise dans le comportement de remplacement l’argument saisi en dur ou fourni par l’événement.
2. La méthode de déclenchement `TriggerScriptEventXxx("MethodName")` transmet l’appel au module invité, qui récupère l’argument mémorisé et le passe à la méthode cible.

Le mode de l’appel à la méthode d’écriture dépend du type de l’argument d’origine (modes 2 à 6). L’appel à la méthode de déclenchement utilise toujours le mode `5` (String), puisque son argument sérialisé contient le nom de la méthode sous forme de chaîne.

## Arguments saisis en dur ou fournis par l’événement [#hardcoded-vs-event-defined-arguments]

Unity sérialise les arguments saisis en dur avec l’appel persistant, par exemple la valeur `42` saisie dans la fenêtre Inspector pour un événement qui attend un entier. Avec `isHardcoded = true`, la méthode d’écriture reçoit cette même valeur.

Un argument fourni par l’événement prend sa valeur au moment de l’appel, comme lorsque `Slider.onValueChanged(float)` transmet la valeur courante du curseur. Avec `isHardcoded = false`, le CCK met à zéro le champ de l’argument de la méthode d’écriture à la compilation, puis le jeu le renseigne à l’exécution.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Dans chaque appel redirigé, le CCK inscrit dans ce champ `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, le nom complet du type du comportement côté hôte. Unity peut ainsi résoudre la méthode par réflexion à l’exécution, même après la disparition du MonoScript d’origine.

## Attribut obligatoire `[ExternallyVisible]` [#externallyvisible-is-required]

L’attribut `WasmScripting.ExternallyVisibleAttribute` rend une méthode accessible depuis l’extérieur du module WASM. Depuis Preview.11-WASM, l’hôte exige `WasmScripting.ExternallyVisibleAttribute` pour tout appel de méthode par son nom via `TriggerScriptEvent(methodName)`, le seul mécanisme dont il dispose pour ce type d’appel.

Toute méthode associée à un gestionnaire persistant de UnityEvent doit donc être `public` et porter l’attribut `[ExternallyVisible]`. Cette règle vaut notamment pour Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, les événements d’animation et le composant CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Méthodes qui exigent l’attribut [#what-needs-the-attribute]

L’attribut est requis même lorsqu’un gestionnaire persistant de UnityEvent ne prend aucun argument, comme dans le cas de `UnityEngine.UI.Button.onClick`. Il est également nécessaire pour toutes les méthodes que l’hôte appelle par leur nom. C’est le cas des méthodes appelées par `CVRInteractable`, des gestionnaires d’événements de `CVRPointer` sollicités via `TriggerScriptEvent` et des fonctions de rappel d’événements d’animation.

### Méthodes dispensées de l’attribut [#what-doesnt]

Les méthodes du cycle de vie de Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` et les familles `OnTrigger*` et `OnCollision*`) se passent de cet attribut, car `WasmBuildProcessor.ScanForUnityEvents` les reconnaît d’après les noms d’une énumération. Il en va de même des événements de jeu (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`), que `ScanForGameEvents` repère de la même manière.

Le CCK détecte donc `OnInstanceOwnerChange` comme les autres événements. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie toutefois aucun joueur réel. Pour désigner le joueur qui fait autorité, appliquez le modèle décrit dans [Échanges réseau](networking.md#authority-patterns), sans faire intervenir le propriétaire de l’instance.

L’attribut est également superflu pour les abonnements par délégué, comme `Networking.OnReceiveMessage += HandleMessage`, puisque l’hôte utilise le pointeur du délégué sans rechercher la méthode par son nom. Quant aux appels directs entre comportements d’une même VM (`other.RunMethod()`), ils restent de simples appels C# internes au module invité.

### Pourquoi un appel persistant reste-t-il sans effet en jeu ? [#failure-mode]

Lorsqu’il manque l’attribut sur une méthode ciblée par un UnityEvent, ni l’éditeur ni la compilation ne signalent d’erreur. Le CCK remplace bien le gestionnaire par `TriggerScriptEvent("YourMethod")`, mais le mécanisme de transmission que sa chaîne d’outils génère dans le module invité ne comporte aucune entrée pour ce nom. L’appel reste donc sans effet et sans message d’erreur en jeu, même si le bouton paraît correctement configuré dans la fenêtre Inspector.

## Signatures prises en charge [#supported-signatures]

La redirection prend en charge les méthodes qui acceptent zéro ou un argument.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Comme les appels persistants de Unity ne peuvent pas cibler directement une méthode à plusieurs arguments, regroupez les données dans un seul argument et appelez la méthode depuis le gestionnaire qui le reçoit.

## Intégration à la compilation [#integration-in-the-build-flow]

La redirection des événements clôt le traitement en trois étapes de `WasmBuildProcessor.BuildScripts`.

1. Chaque `WasmBehaviour` cède la place à un `WasmRuntimeBehaviour`, et le processeur conserve la correspondance entre les anciens et les nouveaux identifiants d’instance.
2. `RemapWasmBehaviourReferences(...)` fait pointer vers le comportement de remplacement toutes les références sérialisées à l’ancien comportement.
3. `RewireUnityEvents(...)` parcourt récursivement les propriétés de chaque Component à la recherche d’entrées `SerializedProperty` de type `PersistentCall`. La méthode réécrit, selon la table de redirection, les appels qui ciblent l’un des anciens identifiants d’instance.

## Journal de débogage [#debug-logging]

Pour chaque redirection, le processeur de compilation écrit dans le journal des lignes comme celles de cet exemple.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Si un appel persistant semble avoir échappé à la redirection, recherchez les lignes qui le concernent dans la fenêtre Console de Unity après la compilation avec le CCK.

## Limites de la redirection [#what-to-avoid]

Les gestionnaires ajoutés à la volée avec `UnityEvent.AddListener(lambda)` existent uniquement dans l’environnement d’exécution C# et ne constituent donc pas des appels persistants. Comme les comportements WASM utilisés en jeu ne proposent aucun équivalent, configurez les appels persistants dans la fenêtre Inspector ou gérez la transmission des événements dans le module invité.

La redirection exclut aussi les méthodes à plusieurs arguments appelées depuis l’interface et les arguments de type non sérialisable, comme les structures personnalisées. Elle couvre uniquement les cinq types d’arguments sérialisables par Unity qui figurent dans la table de redirection, dont `Object`.

## Source [#source]

| Type | Rôle |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` et le dictionnaire `RewireMap` qui associe chaque mode à sa paire de méthodes d’écriture et de déclenchement. |
| `WasmRuntimeBehaviour` | Les méthodes d’écriture `_InternalEventXxxArg` et les méthodes relais `TriggerScriptEvent` et `TriggerScriptEvent{String,Int,Float,Bool,Object}` vers lesquelles les appels sont redirigés. |
| `WasmScripting.ExternallyVisibleAttribute` | L’attribut recherché par le mécanisme de transmission du module invité. |

## Voir aussi [#related]

La page [Événements](events.md) répertorie les événements Unity et les événements de jeu que le processeur de compilation détecte indépendamment de la redirection. Les exports `scripting_call_trigger_script_event*` qui reçoivent les appels redirigés sont décrits dans [Cycle de vie à l’exécution](runtime-lifecycle.md). Les signatures de méthode recommandées pour les comportements figurent dans [Écriture d’un script WASM](authoring.md).
