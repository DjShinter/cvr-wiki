---
title: Écriture d’un script WASM
description: "Création d’un script C# pour CVR à partir de WasmBehaviour, de la gestion des événements à l’enregistrement dans le descripteur de projet."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Un script WASM est une classe C# qui hérite de `WasmBehaviour`. La commande `Assets > Create > CVR Wasm Behavior (C#)` crée le script dans un projet Unity qui contient le paquet CCK Wasm. Une fois le `CCKWasmProjectDescriptor` ajouté à la racine de l’avatar, du prop ou du monde, il suffit de placer le composant sur un GameObject enfant ou d’inscrire le script dans la liste `includedScripts` du descripteur. Les méthodes dont le nom correspond à une valeur de l’énumération `UnityEvents` ou `GameEvents` sont repérées automatiquement, puis appelées en jeu.

## Prérequis [#prerequisites]

Le projet doit utiliser la version de Unity qui correspond au CCK de CVR et contenir le paquet `CVR.CCK.Wasm`. La première compilation requiert une connexion Internet, car la chaîne de compilation télécharge la préversion du SDK .NET 10, le SDK WASI 25 et le module WASM 0.0.86 du CCK dans `ChilloutVR/CVRBuildTools/`, sous le dossier local des données d’application (`%LOCALAPPDATA%` sous Windows).

## Création d’un comportement [#create-a-behaviour]

Dans Unity, choisissez Assets > Create > CVR Wasm Behavior (C#) pour créer un fichier à partir du modèle ci-dessous.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

La classe doit hériter de `WasmBehaviour`, directement ou par l’intermédiaire d’une autre classe. Seules les classes concrètes peuvent être ajoutées à un GameObject, puisque `WasmBuildProcessor` ignore les types abstraits inscrits dans le descripteur.

Conservez le mot-clé `partial` dans les sous-classes de `WasmBehaviour` comme dans les classes personnalisées qui portent l’attribut `[WasmSerialized]`. La chaîne de compilation génère en effet une seconde partie de la classe pour l’intégrer au sérialiseur. Une classe `WasmBehaviour` dépourvue de `partial` peut tout de même compiler, ce qui permet à l’erreur de passer inaperçue jusqu’à la sérialisation.

Les espaces de noms à portée de fichier et les fichiers qui déclarent un seul type de premier niveau sont pris en charge. La chaîne de compilation se limite aux fichiers recensés par le CCK. Un `asmdef` Unity peut donc inclure d’autres fichiers que le CCK ne compile pas.

## Gestion des événements [#hook-events]

Le processeur de compilation associe les méthodes aux événements d’après leur nom. Donnez à une méthode publique ou privée le nom d’une valeur de l’une des deux énumérations pour que le jeu l’appelle automatiquement.

### Événements Unity courants [#unity-events-subset]

Les signatures ci-dessous correspondent aux événements les plus courants. Le catalogue complet figure dans la page [Événements](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Événements du jeu [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` se déclenche uniquement lorsque le propriétaire change et, dans le build actuel du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Aucun des deux ne permet donc au script d’identifier le propriétaire. Pour confier l’autorité sur l’état partagé à un seul joueur, choisissez celui dont l’identifiant réseau est le plus bas, selon le modèle décrit dans la page [Réseau](networking.md#authority-patterns).

### Événements Unity non pris en charge [#disallowed-unity-events]

La classe `WasmBehaviour` fournit des implémentations vides de `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` et `OnApplicationPause(bool)`, de sorte que ces méthodes ne sont jamais appelées, même si le script les définit. Ces implémentations figurent dans le bloc `#if !CVR_SCRIPTING_ENVIRONMENT` de `WasmScripting.WasmBehaviour`.

## Sérialisation de l’état [#serialize-state]

Les champs publics sont sérialisés par défaut, avec la possibilité d’ajuster ce comportement pour chaque champ au moyen des attributs de `WasmScripting`.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

En l’absence d’attribut, la sérialisation s’applique par défaut aux types primitifs C# (`int`, `bool`, `string`, `float`, etc.), aux références `UnityEngine.Object`, aux tableaux, ainsi qu’aux types `IList<T>` et `IDictionary<K,V>`, conformément à `WasmScripting.allow`. Les règles complètes figurent dans la page [Sérialisation](serialization.md).

## Descripteur à la racine du contenu [#attach-to-a-content-root]

Le GameObject racine de l’avatar, du prop ou du monde doit porter un `CCKWasmProjectDescriptor`. Pour l’ajouter, choisissez `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` dans la fenêtre Inspector. Le tableau répertorie les champs de `WasmScripting.CCKWasmProjectDescriptor`.

| Champ | Utilité |
| --- | --- |
| `enableDebugging` | Compile en configuration `Debug`, plus lente et avec les symboles de débogage. Le CCK bascule aussi cette option automatiquement en Play Mode. |
| `enableReflection` | Omet `<IlcDisableReflection>true</IlcDisableReflection>` dans le csproj généré. Active la réflexion à l’exécution et augmente fortement la taille du fichier `.wasm`. |
| `includedScripts[]` | Scripts C# compilés dans le module même si aucun composant de la hiérarchie ne les utilise. Chaque entrée contient `isActive` et une référence `MonoScript`. |
| `projectDefines[]` | Symboles de préprocesseur personnalisés (`isActive` et `define`). Les noms sont automatiquement corrigés pour former des identifiants valides. |
| `externalProjectPath` | Chemin vers votre propre fichier `.csproj`. Si vous le renseignez, la chaîne de compilation exécute directement `dotnet publish` sur ce projet, saute la génération du csproj et utilise le résultat comme module. |

Comme le processeur de compilation parcourt la hiérarchie sous la racine, la méthode habituelle consiste à placer le composant qui dérive de `WasmBehaviour` sur un GameObject de cette hiérarchie. Pour inclure un type utilitaire ou une fonction de rappel appelée dynamiquement sans passer par un composant, inscrivez directement le `MonoScript` dans `includedScripts`.

## Symboles de compilation [#compile-defines]

Le fichier csproj généré définit toujours un seul des symboles de contexte, `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` ou `CVR_SCRIPTING_CONTEXT_WORLD`, selon le type de contenu compilé. Il y ajoute les symboles personnalisés de `projectDefines`.

Depuis le CCK 4.0.2 Preview.3, le symbole de contexte a davantage d’importance. Les modules de monde sont liés par l’éditeur de liens des mondes, tandis que les modules de prop et d’avatar passent par l’éditeur de liens des props, qui exclut la création d’objets, les réglages globaux du rendu et de la physique, `Input`, le calcul sur GPU, `World`, `WorldSettings`, `WorldPermissions` et `FileStorage`. Dans un prop ou un avatar, ces appels compilent sans produire d’effet en jeu. Placez donc le code réservé aux mondes dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD`. La page [Autorisations](permissions.md#layer-1-the-linker) détaille le rôle des deux éditeurs de liens.

L’environnement de script définit également `CVR_SCRIPTING_ENVIRONMENT`, que `WasmScripting.WasmBehaviour` utilise en tête de fichier. Ce symbole permet d’isoler les outils de l’éditeur Unity du code compilé pour WASM. Placez par exemple les types réservés à l’éditeur dans un bloc `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Appels de méthodes [#invoke-and-call]

Les appels internes au script suivent les règles habituelles de C#. Lorsqu’un événement du système `UnityEvent`, comme `Button.onClick`, cible une méthode du comportement, le processeur de compilation réécrit les appels persistants pour les faire passer par `TriggerScriptEvent(...)`. Le mécanisme est détaillé dans la page [Redirection des événements Unity](unity-events-rewiring.md).

## Limites actuelles [#current-limitations]

Comme indiqué plus haut, le générateur de sérialisation exige que chaque sous-classe de `WasmBehaviour` et chaque classe personnalisée annotée avec `[WasmSerialized]` soient déclarées `partial`.

Le CCK exclut du module WASM les scripts des prefabs situés hors de la scène principale. Placez les objets nécessaires dans cette scène, laissez-les inactifs jusqu’à ce qu’ils soient utiles et instanciez-les à partir de là. Le parcours de prefabs hors scène déclenche aussi des erreurs d’autorisation, car leur contenu reçoit la portée `CVRScriptScopeContext.None`, que tous les contrôles d’accès refusent.

Dans le client actuel, la racine d’un avatar reçoit le contexte de propriétaire `None`. Toute liaison qui appelle `CheckAccess` échoue donc au contrôle d’accès et lève une exception lorsqu’elle est utilisée par un script d’avatar. La page [Autorisations](permissions.md#layer-2-the-script-context) explique comment ce contexte est déterminé.

Les champs de type `ScriptableObject` sont exclus. Stockez les données partagées dans des champs sérialisés d’un composant `WasmBehaviour`.

L’attribut `[DefaultExecutionOrder]` est sans effet sur l’ordre dans lequel les scripts s’exécutent par rapport aux systèmes intégrés de Unity ou de CVR. Évitez également de supposer un ordre d’exécution entre les comportements d’une même machine virtuelle. Pour exécuter un traitement après tous les autres, utilisez `PostUpdate`, `PostLateUpdate` ou `PostFixedUpdate` (voir la rubrique [Ordre d’exécution](events.md#execution-order) de la page Événements).

Comme un composant `Animator` ne peut pas animer les champs d’un `WasmBehaviour`, faites évoluer cet état au moyen d’appels de méthodes depuis un script.

`StartCoroutine` et les traitements asynchrones s’exécutent sur l’unique thread WASM, sans rendre la main à Unity pendant les attentes. Effectuez les traitements périodiques dans `Update` ou `FixedUpdate`.

## Vérifications avant compilation [#before-you-build]

Vérifiez que la racine porte un `CCKWasmProjectDescriptor` et que chaque type référencé par un `MonoScript` hérite de `WasmBehaviour` et porte le mot-clé `partial`. Écartez les API indisponibles, comme `Application`, `System.IO` et `System.Net`, ainsi que les API réservées aux mondes si le script est destiné à un prop ou à un avatar (voir [API non exposées](api/not-exposed.md)). Vérifiez aussi que le script fonctionne sans les événements Unity signalés plus haut comme non pris en charge.

Placez l’état qui doit être conservé en jeu dans des champs qui suivent les règles de sérialisation par défaut ou portent l’attribut `[WasmSerialized]`. Tout GameObject à instancier en jeu doit déjà figurer dans la scène principale, où il peut rester désactivé. Le composant `WasmBehaviour` doit être dépourvu de champs de type `ScriptableObject`.

## Source [#source]

| Source | Contenu |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Classe de base de type `MonoBehaviour` dont héritent les scripts WASM. Elle contient aussi les implémentations vides de `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Espace de noms `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Champs du descripteur (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Modèle utilisé par `Assets > Create > CVR Wasm Behavior (C#)`. |

## Pages connexes [#related]

Le catalogue des [événements](events.md) donne toutes les signatures. La page [Autorisations](permissions.md) explique dans quels cas un appel peut lever une exception `WasmAccessDeniedException`, et la page [Chaîne de compilation](build-pipeline.md) décrit ce que fait le CCK lorsqu’une compilation est lancée.
