---
title: Écrire un script WASM
description: "Créez un fichier C#, dérivez une classe de WasmBehaviour, définissez ses méthodes d’événement et enregistrez le script dans le descripteur de projet de CVR."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Un script WASM est une classe C# qui hérite de `WasmBehaviour`. Créez-la dans un projet Unity qui contient le package CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`). Ajoutez un `CCKWasmProjectDescriptor` à la racine de l’avatar, du prop ou du monde, puis placez le composant sur un objet enfant ou ajoutez le script à la liste `includedScripts` du descripteur. Les méthodes qui portent le nom d’une valeur de l’énumération `UnityEvents` ou `GameEvents` sont détectées automatiquement et appelées en jeu.

## Prérequis

Utilisez la version de Unity qui correspond au CCK de CVR et importez le package `CVR.CCK.Wasm` dans votre projet. La première compilation nécessite aussi une connexion Internet. La chaîne de compilation télécharge le SDK .NET 10 en préversion, WASI SDK 25 et le module WASM 0.0.86 du CCK dans `ChilloutVR/CVRBuildTools/`, sous votre dossier de données d’application locales (`%LOCALAPPDATA%` sous Windows).

## Créer un comportement

Dans Unity, sélectionnez Assets > Create > CVR Wasm Behavior (C#). Le nouveau fichier est créé à partir de ce modèle.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

La classe doit hériter de `WasmBehaviour`, directement ou par l’intermédiaire d’une autre classe. Si vous voulez l’ajouter à des GameObjects, elle doit être concrète. `WasmBuildProcessor` ignore les types abstraits dans la liste du descripteur.

Gardez le mot-clé `partial`. Il est obligatoire pour les sous-classes de `WasmBehaviour` et pour les classes personnalisées annotées avec `[WasmSerialized]`. La chaîne de compilation génère l’autre partie de la classe pour la raccorder au sérialiseur. Une classe `WasmBehaviour` sans `partial` compile quand même, mais la sérialisation échoue. L’erreur peut donc passer inaperçue à la compilation.

Vous pouvez utiliser un espace de noms à portée de fichier ou déclarer un seul type de premier niveau par fichier. La chaîne de compilation du CCK compile uniquement les fichiers qu’elle a recensés, sans prendre en compte l’ensemble du code associé à un `asmdef` Unity.

## Réagir aux événements

Le processeur de compilation repère les événements d’après le nom des méthodes. Donnez à une méthode publique ou privée le nom d’une valeur de l’une des deux énumérations pour qu’elle soit appelée automatiquement.

### Événements Unity courants

Voici les plus courants. La page [Événements](./events.md) donne la liste complète.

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

### Événements du jeu

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` se déclenche uniquement lors d’un changement de propriétaire. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Votre script ne peut donc pas s’appuyer sur ces appels pour connaître le propriétaire. Pour confier l’autorité sur l’état partagé à un seul joueur, choisissez celui dont l’identifiant réseau est le plus bas, comme indiqué dans la page [Réseau](networking.md#authority-patterns).

### Événements Unity non pris en charge

Dans `WasmBehaviour`, `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` et `OnApplicationPause(bool)` ont des implémentations vides. Ces méthodes ne s’exécutent jamais, même si vous les définissez. Les implémentations vides figurent dans le bloc `#if !CVR_SCRIPTING_ENVIRONMENT` de `WasmScripting.WasmBehaviour`.

## Sérialiser l’état

Les champs publics sont sérialisés par défaut. Les attributs de `WasmScripting` permettent de modifier ce comportement champ par champ.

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

Sans attribut, les types primitifs C# (`int`, `bool`, `string`, `float`, etc.), les références `UnityEngine.Object`, les tableaux, `IList<T>` et `IDictionary<K,V>` sont sérialisés par défaut, selon `WasmScripting.allow`. La page [Sérialisation](serialization.md) détaille les règles.

## Configurer la racine du contenu

Le GameObject racine de l’avatar, du prop ou du monde doit porter un `CCKWasmProjectDescriptor`. Ajoutez-le dans l’Inspector via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Voici les champs de `WasmScripting.CCKWasmProjectDescriptor`.

| Champ | Utilité |
| --- | --- |
| `enableDebugging` | Compile en configuration `Debug`, plus lente et avec les symboles de débogage. Le CCK bascule aussi cette option automatiquement en Play Mode. |
| `enableReflection` | Omet `<IlcDisableReflection>true</IlcDisableReflection>` dans le csproj généré. Active la réflexion à l’exécution et augmente fortement la taille du fichier `.wasm`. |
| `includedScripts[]` | Scripts C# compilés dans le module même si aucun composant de la hiérarchie ne les utilise. Chaque entrée contient `isActive` et une référence `MonoScript`. |
| `projectDefines[]` | Symboles de préprocesseur personnalisés (`isActive` et `define`). Les noms sont automatiquement corrigés pour former des identifiants valides. |
| `externalProjectPath` | Chemin vers votre propre fichier `.csproj`. Si vous le renseignez, la chaîne de compilation exécute directement `dotnet publish` sur ce projet, saute la génération du csproj et utilise le résultat comme module. |

La chaîne de compilation prend en compte un script de deux façons. Le plus courant est d’ajouter votre sous-classe de `WasmBehaviour` à un GameObject dans la hiérarchie de la racine, que le processeur de compilation parcourt. Vous pouvez aussi ajouter le `MonoScript` à `includedScripts`. Faites-le pour les types utilitaires et pour les rappels que vous appelez dynamiquement sans les rattacher à un composant.

## Symboles de compilation

Le csproj généré définit exactement un des symboles `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` ou `CVR_SCRIPTING_CONTEXT_WORLD`, selon le type de contenu que vous compilez. Il ajoute aussi les symboles personnalisés de `projectDefines`.

Depuis le CCK 4.0.2 Preview.3, le symbole de contexte est particulièrement important. Un module de monde utilise l’éditeur de liens des mondes. Les modules de prop et d’avatar utilisent celui des props, où la création d’objets, les réglages globaux de rendu et de physique, `Input`, le calcul sur GPU, `World`, `WorldSettings`, `WorldPermissions` et `FileStorage` ne sont pas disponibles. Dans un prop ou un avatar, ces appels compilent et restent sans effet en jeu. Placez donc le code réservé aux mondes dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD`. La [section sur l’éditeur de liens de la page Autorisations](permissions.md#layer-1-the-linker) détaille la différence.

L’environnement de script définit aussi `CVR_SCRIPTING_ENVIRONMENT` (`WasmScripting.WasmBehaviour` l’utilise en début de fichier). Ce symbole vous permet de séparer les outils de l’éditeur Unity du code compilé pour WASM. Placez par exemple les types réservés à l’éditeur dans un bloc `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Appels de méthodes

Au sein de votre script, utilisez les appels de méthode C# habituels. Si un événement `UnityEvent` (par exemple `Button.onClick`) appelle une méthode de votre comportement, le processeur de compilation s’en charge. Il redirige les appels persistants vers `TriggerScriptEvent(...)`. La page [Redirection des événements Unity](unity-events-rewiring.md) explique comment.

## Limites actuelles

Toute sous-classe de `WasmBehaviour` et toute classe personnalisée annotée avec `[WasmSerialized]` doivent être déclarées `partial`, comme l’exige le générateur de code de sérialisation.

Le CCK ne compile pas dans le module WASM les scripts des prefabs situés hors de la scène principale. Placez les objets dont vous avez besoin dans la scène principale, laissez-les inactifs jusqu’à ce qu’ils soient utiles et instanciez-les à partir de là. Parcourir les prefabs hors scène lève aussi des erreurs d’autorisation. La résolution de portée attribue `CVRScriptScopeContext.None` au contenu du prefab et tous les contrôles d’accès refusent cette portée.

Dans le client actuel, les scripts d’avatar échouent aux contrôles d’accès. La racine de l’avatar reçoit le contexte de propriétaire `None`. Toute liaison qui appelle `CheckAccess` lève donc une exception pour un avatar. La [section sur le contexte de script de la page Autorisations](permissions.md#layer-2-the-script-context) en explique la raison.

Les champs de type `ScriptableObject` ne sont pas pris en charge. Conservez vos données partagées dans des champs sérialisés sur un composant `WasmBehaviour`.

`[DefaultExecutionOrder]` ne modifie pas l’ordre d’exécution de vos scripts par rapport aux systèmes intégrés de Unity ou de CVR. Évitez aussi de vous appuyer sur l’ordre d’exécution des comportements d’une même machine virtuelle. Si un traitement doit passer après tous les autres, utilisez `PostUpdate`, `PostLateUpdate` ou `PostFixedUpdate` (voir [Ordre d’exécution dans Événements](events.md#execution-order)).

Un `Animator` ne peut pas animer les champs d’un `WasmBehaviour`. Pilotez cet état en appelant des méthodes depuis un script.

`StartCoroutine` et les traitements asynchrones s’exécutent sur l’unique thread WASM et ne rendent pas la main à Unity entre deux attentes. Effectuez les traitements périodiques dans `Update` ou `FixedUpdate`.

## Avant de compiler

Vérifiez que la racine porte un `CCKWasmProjectDescriptor` et que chaque type référencé par un `MonoScript` hérite de `WasmBehaviour` et est déclaré `partial`. Évitez les API indisponibles telles que `Application`, `System.IO` et `System.Net`, ainsi que les API réservées aux mondes dans un prop ou un avatar (voir [API non exposées](api/not-exposed.md)). Vérifiez aussi que votre script ne dépend d’aucun des événements Unity non pris en charge cités plus haut.

Conservez l’état qui doit persister en jeu dans des champs conformes aux règles de sérialisation par défaut ou annotés avec `[WasmSerialized]`. Tout GameObject que vous instanciez en jeu doit déjà figurer dans la scène principale, où il peut être désactivé. Votre `WasmBehaviour` doit être dépourvu de champs de type `ScriptableObject`.

## Source

| Source | Contenu |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Classe de base de type `MonoBehaviour` dont héritent les scripts WASM. Elle contient aussi les implémentations vides de `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Espace de noms `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Champs du descripteur (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Modèle utilisé par `Assets > Create > CVR Wasm Behavior (C#)`. |

## Voir aussi

La page [Événements](events.md) répertorie tous les événements et leurs signatures. La page [Autorisations](permissions.md) explique pourquoi un appel peut lever `WasmAccessDeniedException`. La page [Chaîne de compilation](build-pipeline.md) décrit ce qui se passe quand vous lancez la compilation dans le CCK.
