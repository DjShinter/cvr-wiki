---
title: Redirection des événements Unity
description: Comment le CCK redirige les gestionnaires persistants des événements Unity à la compilation pour que les boutons, les cases à cocher et les curseurs puissent appeler des méthodes WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Quand vous reliez un bouton à un script dans l’inspecteur, Unity enregistre ce lien sous forme d’appel persistant dans son `UnityEvent`. Ce mécanisme sert notamment à `Button.onClick`, à `Slider.onValueChanged` et aux déclencheurs du CCK. Les données sérialisées de l’appel désignent un `Object` précis et une méthode par son nom. Comme chaque `WasmBehaviour` est remplacé à la compilation, le CCK réécrit aussi chaque appel persistant qui le cible. L’appel cible alors le `WasmRuntimeBehaviour` de remplacement et utilise l’une des méthodes relais prévues pour appeler une méthode WASM par son nom.

## Table de redirection

Le processeur de compilation s’appuie sur `WasmBuildProcessor.RewireMap` pour rediriger les appels.

| Type de l’argument d’origine (`m_Mode`) | Méthode d’écriture | Méthode de déclenchement | Champ de l’argument sérialisé |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Les valeurs de `m_Mode` correspondent à l’énumération `PersistentListenerMode` de Unity.

| Valeur | Nom | Action |
| --- | --- | --- |
| 0 | EventDefined | Utilise le type générique de l’argument de l’événement. Le CCK utilise la paire de méthodes d’écriture et de déclenchement correspondante ou, en l’absence d’argument, `TriggerScriptEvent` en mode Void. |
| 1 | Void | Aucun argument. Le CCK produit un seul appel à `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Le CCK utilise `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Les deux appels successifs

Pour chaque mode qui transmet un argument, le processeur de compilation remplace l’appel sérialisé par deux appels successifs.

1. La méthode d’écriture, `set__InternalEventXxxArg(value)`, stocke l’argument saisi en dur ou fourni par l’événement dans le comportement d’exécution.
2. La méthode de déclenchement, `TriggerScriptEventXxx("MethodName")`, transmet l’appel au module invité, qui récupère l’argument stocké et appelle sa méthode.

Le mode du premier appel correspond au type de l’argument d’origine (de 2 à 6). Le second appel utilise toujours le mode `5` (String), car son argument sérialisé est le nom de la méthode sous forme de chaîne.

## Arguments saisis en dur ou fournis par l’événement

Un argument saisi en dur est enregistré dans l’appel persistant sérialisé. C’est le cas, par exemple, si vous saisissez `42` dans l’inspecteur pour un événement qui attend un entier. Dans ce cas, `isHardcoded = true` et la méthode d’écriture reçoit la valeur enregistrée.

Un argument fourni par l’événement est déterminé au moment de l’appel, comme la valeur courante transmise par `Slider.onValueChanged(float)`. Dans ce cas, `isHardcoded = false`. Le CCK met à zéro le champ de l’argument de la méthode d’écriture à la compilation, puis le jeu le renseigne à l’exécution.

## `m_TargetAssemblyTypeName`

Pour chaque appel réécrit, le CCK donne à ce champ la valeur `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, le nom complet du type hôte du comportement d’exécution. Unity s’en sert pour retrouver la méthode par réflexion à l’exécution, même si le MonoScript d’origine n’existe plus.

## L’attribut `[ExternallyVisible]` est obligatoire

L’attribut `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) permet à l’hôte d’appeler une méthode depuis l’extérieur du module WASM via `TriggerScriptEvent(methodName)`. Depuis Preview.11-WASM, c’est le seul moyen pour l’hôte d’appeler une méthode par son nom.

Toute méthode que vous reliez à un gestionnaire persistant de UnityEvent (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, événements d’animation, CVRInteractable, etc.) doit donc être `public` et porter l’attribut `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Méthodes qui exigent l’attribut

Toute méthode référencée par un gestionnaire persistant de UnityEvent a besoin de l’attribut, même si le gestionnaire ne prend aucun argument (`UnityEngine.UI.Button.onClick`). Il en va de même pour les méthodes que l’hôte appelle par leur nom, notamment les appels de méthode de `CVRInteractable`, les événements de `CVRPointer` transmis via `TriggerScriptEvent` et les rappels d’événements d’animation.

### Méthodes dispensées de l’attribut

Les méthodes du cycle de vie Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` et les familles `OnTrigger*` et `OnCollision*`) n’en ont pas besoin. `WasmBuildProcessor.ScanForUnityEvents` les repère grâce aux noms d’une énumération. Les événements de jeu (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) sont repérés de la même façon par `ScanForGameEvents`. Le CCK détecte aussi `OnInstanceOwnerChange`, mais `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans la version actuelle du jeu. Pour désigner le joueur qui fait autorité, suivez le modèle décrit dans [Réseau](networking.md#authority-patterns).

Les abonnements par délégué, comme `Networking.OnReceiveMessage += HandleMessage`, se passent aussi de l’attribut. L’hôte appelle la méthode via le pointeur du délégué, sans recherche par nom. Les appels directs entre comportements dans la même VM (`other.RunMethod()`) sont de simples appels C# qui ne passent pas par l’hôte.

### Si l’attribut manque

Si vous oubliez l’attribut sur une méthode ciblée par un UnityEvent, aucune erreur ne s’affiche dans l’éditeur ni à la compilation. Le CCK remplace quand même le gestionnaire par `TriggerScriptEvent("YourMethod")`, mais le code de transmission généré par la chaîne d’outils du CCK dans le module invité ne contient aucune entrée à ce nom. En jeu, l’appel reste donc sans effet et ne signale aucune erreur. Le bouton semble bien relié dans l’inspecteur, mais il ne déclenche jamais votre code.

## Signatures prises en charge

Le CCK ne peut rediriger que les appels vers des méthodes à un argument au maximum.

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

Les appels persistants de Unity ne peuvent pas cibler de méthodes à plusieurs arguments. Appelez ces méthodes depuis un gestionnaire qui reçoit les données regroupées dans un seul argument.

## Place dans la chaîne de compilation

Dans `WasmBuildProcessor.BuildScripts`, la redirection intervient à la dernière de ces trois étapes.

1. Le processeur remplace chaque `WasmBehaviour` par un `WasmRuntimeBehaviour` et mémorise la correspondance entre les identifiants d’instance.
2. `RemapWasmBehaviourReferences(...)` redirige vers le nouveau comportement d’exécution chaque référence sérialisée qui pointait vers l’ancien comportement.
3. `RewireUnityEvents(...)` parcourt récursivement chaque Component à la recherche de propriétés `SerializedProperty` de type `PersistentCall`. La méthode repère celles qui ciblent un identifiant d’instance remplacé et les réécrit selon la table ci-dessus.

## Journal de débogage

Le processeur de compilation consigne chaque redirection dans le journal, comme dans cet exemple.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Si vous pensez qu’un appel persistant n’a pas été redirigé, cherchez les lignes correspondantes dans la console Unity après la compilation avec le CCK.

## Cas à éviter

Les gestionnaires ajoutés à la volée avec `UnityEvent.AddListener(lambda)` n’existent que dans l’environnement d’exécution C#. Le comportement d’exécution WASM ne prenant pas en charge ces gestionnaires, configurez des appels persistants dans l’inspecteur ou transmettez vous-même les événements dans le module invité. La redirection ne fonctionne ni pour les méthodes à plusieurs arguments appelées depuis l’interface ni pour les arguments de type non sérialisable, comme une structure que vous avez définie. La table de redirection couvre seulement les types sérialisables par Unity qui y figurent, dont `Object`.

## Source

| Type | Rôle |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` et le dictionnaire `RewireMap` qui associe chaque mode à sa paire de méthodes d’écriture et de déclenchement. |
| `WasmRuntimeBehaviour` | Les méthodes d’écriture `_InternalEventXxxArg` et les méthodes relais `TriggerScriptEvent` et `TriggerScriptEvent{String,Int,Float,Bool,Object}` vers lesquelles les appels sont redirigés. |
| `WasmScripting.ExternallyVisibleAttribute` | L’attribut recherché par le mécanisme de transmission du module invité. |

## Voir aussi

La page [Événements](events.md) répertorie les événements Unity et les événements de jeu que le processeur de compilation détecte par un autre mécanisme. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) décrit les exports `scripting_call_trigger_script_event*` qui reçoivent ces appels. La page [Écrire un script WASM](authoring.md) indique les signatures de méthode recommandées pour vos comportements.
