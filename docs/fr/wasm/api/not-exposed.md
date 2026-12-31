---
title: API non exposées
description: "API indisponibles en WASM dans ChilloutVR : effets d’un appel (erreur de compilation, appel sans effet ou exception) et solutions de remplacement."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

Un script WASM a uniquement accès aux types Unity dotés d’une liaison, à l’API de ChilloutVR et au C# standard. Cette page présente les API manquantes les plus courantes, les conséquences de leur utilisation et les solutions de remplacement.

## Comportement des API indisponibles [#how-a-missing-api-behaves]

Unity compile le script avec l’API Unity complète. L’éditeur accepte donc des éléments dont le jeu ne dispose pas. Le résultat dépend ensuite de la nature de l’indisponibilité.

| Cas | Comportement |
| --- | --- |
| Le type ou le membre est absent de l’API utilisée à la compilation du contenu (`Application`, `StartCoroutine`, `FindObjectOfType` et les autres membres de cette page) | La compilation échoue avec CS0103, CS0117, CS0246 ou CS1061, même si Unity a compilé le script |
| Le membre existe mais est réservé aux mondes, et le script est sur un prop ou un avatar | L’appel compile et reste sans effet. Il renvoie 0, `false`, une structure dont les champs sont à zéro, `null` (y compris pour les chaînes et tableaux issus de membres Unity) ou un objet qui ne correspond à aucun objet réel |
| Le membre existe mais le jeu ne le prend pas en charge | L’appel lève une exception ou reste sans effet dans tous les contextes, voir [API déclarées dans le module et indisponibles en jeu](#in-the-module-but-not-callable) |

La [référence de l’API](index.md#when-a-call-does-not-work-where-you-are) détaille chaque situation et les messages d’erreur.

## Application, Screen, PlayerPrefs et chargement de ressources [#application-screen-playerprefs-and-loading]

Aucun de ces membres ne dispose de liaison et tout code qui les utilise échoue à la compilation du contenu.

| API | Solution de remplacement |
| --- | --- |
| `Application.platform`, `version`, `productName` | Utilisez la compilation conditionnelle avec `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` ou `_AVATAR`, ou appelez `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Impossible. Le jeu contrôle le processus |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Stockage de fichiers](../file-storage.md) dans les mondes. Les props et les avatars ne disposent pas de stockage |
| `Screen`, `Cursor` | Indisponibles. La fenêtre appartient au jeu |
| `Resources.Load`, `AssetBundle` | Référencez les ressources dans les champs du script. Un contenu ne peut pas charger de ressources qui n’étaient pas incluses lors de son envoi |
| `SceneManager`, `Scene` | Indisponibles. Le jeu charge lui-même les scènes des mondes |

## Recherche d’objets [#finding-objects]

`GameObject.Find(string)` fonctionne dans les mondes et les props et parcourt les objets actifs de toutes les scènes chargées. La méthode peut donc renvoyer des objets d’autres contenus, accessibles en lecture seule. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` et `DontDestroyOnLoad` sont absents de l’API utilisée à la compilation du contenu. Référencez les objets nécessaires dans des champs ou effectuez la recherche sous l’objet racine du contenu propre au script avec `Transform.Find` et `GetComponentsInChildren<T>()`.

## Commandes dans les props et les avatars [#input-in-props-and-avatars]

`UnityEngine.Input` est réservé aux mondes. Dans les props et les avatars, toute lecture compile et renvoie `0`, `false` ou `null` pour `Input.inputString`. Pour lire les commandes du joueur, utilisez les [commandes de CVR](cvr-input.md), disponibles pour tous les types de contenu, ou des composants d’interaction associés à des UnityEvents (voir [Redirection des événements Unity](../unity-events-rewiring.md)).

## Mixeurs audio et AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` et `AudioListener` ne disposent pas de liaison. `AudioMixerGroup` n’est accessible qu’en tant que valeur de `AudioSource.outputAudioMixerGroup`. Pour modifier cette propriété, la source audio et le groupe doivent tous deux appartenir au contenu propre au script. Un composant de type `AudioSource` ajouté en jeu par un script de monde, ainsi que celui utilisé par `AudioSource.PlayClipAtPoint`, sont routés vers la sortie des effets sonores du monde.

## Coroutines et Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` et les types `WaitFor*` sont absents de l’API utilisée à la compilation du contenu. Pour les traitements différés, utilisez un minuteur dans `Update` ou faites-y avancer une petite machine à états.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Types disponibles dans UnityEngine.Rendering [#most-of-unityenginerendering]

Neuf types de `UnityEngine.Rendering` disposent d’une liaison : `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` et `SphericalHarmonicsL2`. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` et les types de tracé de rayons sont indisponibles. L’ajout d’un tampon de commandes à une caméra est réservé aux mondes.

## API réservées aux mondes [#world-only-apis]

Ces API existent, mais seuls les scripts de monde peuvent les utiliser. Dans les avatars et les props, les appels compilent et restent sans effet.

| Groupe | API |
| --- | --- |
| Création d’objets | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, les constructeurs de textures de rendu, tous les constructeurs de textures sauf celui de `Texture2D` à huit arguments, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| État partagé | Les accesseurs en écriture de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, les accesseurs en écriture des paramètres d’ombre de `QualitySettings`, les données et liens NavMesh |
| GPU et rendu direct | `Graphics` (sauf une surcharge de `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, les constructeurs de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Paramètres des sources audio | Les accesseurs en écriture de `AudioSource.priority` et `AudioSource.spatialize` (la lecture fonctionne dans les props) |
| Commandes et avatars | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

La liste complète figure dans la section [Membres réservés aux mondes](unity-surface.md#world-only-members).

## API déclarées dans le module et indisponibles en jeu [#in-the-module-but-not-callable]

Ces noms n’existent que dans l’un des deux environnements où le script est compilé, ou existent dans les deux mais restent inutilisables en jeu.

| API | Comportement dans la version actuelle du jeu |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` et les autres membres) | Existe dans le build mais pas dans Unity, où un script qui l’utilise ne compile donc pas. Même dans le build, le jeu ne fournit aucune fonctionnalité correspondante : chaque appel reste sans effet et `Create` renvoie un clone qui ne correspond à aucun objet réel |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Existent dans Unity mais pas dans le build, ce qui provoque un échec de la compilation du contenu. Voir [Caméras CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` et les autres membres) | Existe dans le build mais pas dans Unity. Tous les membres ont une implémentation vide, renvoient `null` ou `0` et restent sans effet |
| `CVR.CVRUtils.CrashVM()` | Existe dans le build mais pas dans Unity. Placez donc l’appel dans un bloc `#if CVR_SCRIPTING_ENVIRONMENT`. En jeu, il fonctionne et arrête tous les scripts du monde, ou de cette copie du prop ou de l’avatar, sur ce client jusqu’au prochain chargement du contenu (voir [Limites](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | La classe existe dans Unity mais pas sous ce nom dans le build, ce qui provoque un échec de la compilation du contenu. Interceptez `Exception` |
| `UnityEngine.PhysicsMaterial` | La compilation échoue. Utilisez le nom d’Unity 2022, `PhysicMaterial`, qui fonctionne dans les mondes et les props (voir [Noms d’Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Lèvent toujours une exception. Le jeu consigne `NotImplementedException`, mais le script reçoit une exception dont le message est `The method or operation is not implemented.` (une erreur d’accès dans un avatar). Interceptez donc `Exception`. Utilisez `LocalPlayer.CharacterController.SetPosition` et `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Réservés aux scripts de monde, où ils lèvent toujours la même exception de membre non implémenté. Interceptez donc `Exception`. Dans un prop ou un avatar, `GetCurrentWorld` renvoie un objet qui ne correspond à aucun objet réel, et `Name` et `ContentId` lèvent `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Renvoie un objet joueur qui ne correspond à aucun joueur réel, voir [Réseau](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Reste sans effet dans tous les types de contenu et renvoie `false`. La lecture avec `GetSpatializerFloat` fonctionne toujours. Réglez le son 3D avec `spatialBlend`, `spread`, `minDistance` et `maxDistance` |
| `GameObject.AddComponent<T>()` avec une classe `WasmBehaviour` propre au script | Lève une exception dans les mondes et les props. L’appel fonctionne dans le Play Mode de Unity, et seul un test en jeu révèle l’échec. Ajoutez le comportement à l’objet dans Unity et activez-le avec `enabled` au moment voulu |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Voir [Attributs disponibles](available-attributes.md) |

## Noms d’Unity 2022 [#unity-2022-names]

Le module WASM du CCK a été conçu à partir d’Unity 2022 et propose donc les anciens noms (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` et d’autres), tandis que le jeu utilise Unity 6. Le jeu fait correspondre ces noms aux membres d’Unity 6. Ainsi, `velocity`, `drag` et `angularDrag` donnent accès à `linearVelocity`, `linearDamping` et `angularDamping`. Ils fonctionnent dans les mondes et les props, sous réserve des règles habituelles relatives au contenu propre au script. La section [Noms d’Unity 2022](unity-surface.md#unity-2022-names) de la page API UnityEngine disponible donne la liste complète.

| Situation | Comportement |
| --- | --- |
| Utilisation d’un nom d’Unity 6 comme `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` ou `PhysicsMaterial` | La compilation échoue. Utilisez le nom d’Unity 2022 |
| `TMP_TextInfo.Clear` ou `ClearLineInfo` | L’appel s’exécute sans effacer de données |
| `Object.GetInstanceID` sur un objet d’un autre contenu | Lève une exception, car l’objet doit appartenir au contenu propre au script. Comparez les objets avec `==` ou utilisez `GetHashCode()` |
| Utilisation de l’un de ces noms dans un script d’avatar | Lève une exception, comme tout membre soumis à un contrôle d’accès |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` ou `PointEffector2D` dans un prop | Les membres existent, mais le jeu ne conserve ces composants que dans les mondes. Aucun composant de ce type n’est donc disponible pour ces appels dans un prop |

## API exposées avec restrictions [#bound-but-restricted]

Ces API fonctionnent sous certaines conditions. `Object.Destroy` et `DestroyImmediate` exigent un objet du contenu propre au script. Les appels sur des objets d’autres contenus permettent de les lire, sans les modifier. Tout appel sur une ressource de type prefab qui n’appartient à aucune scène est refusé, même en lecture. Cela vaut aussi pour `Instantiate`. Pour faire apparaître des copies dans un monde, conservez un objet modèle désactivé dans la scène du monde et instanciez-le.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject et Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` compile mais aucun de ses membres ne dispose d’une liaison. Un script ne peut donc pas lire les données d’une ressource ScriptableObject. Conservez les paramètres partagés dans des classes `[Serializable]` `partial` ou sur un comportement de configuration (voir [Sérialisation](../serialization.md#your-own-classes-and-structs)). `Gizmos` existe pour permettre la compilation du code de `OnDrawGizmos`, mais chaque appel à `Gizmos` reste sans effet en jeu.

## Accès aux fichiers, au réseau et au système [#files-network-and-system-access]

Aucun système de fichiers n’est accessible. Le code qui utilise `System.IO` compile, mais rien n’est écrit sur le disque. Enregistrez les données avec le [stockage de fichiers](../file-storage.md) dans les mondes. Le seul accès au réseau est l’[API réseau](../networking.md) qui permet aux copies du script de communiquer entre elles. Les sockets et HTTP sont indisponibles. Les autorisations de monde `HttpApiAllowed` et `HttpAllowedDomains` existent, mais la version actuelle du jeu ne fournit aucune API HTTP correspondante.

`DateTime.UtcNow` et `Stopwatch` lisent les horloges réelles. Les données aléatoires que l’environnement d’exécution demande au système, notamment pour `Guid.NewGuid()`, `RandomNumberGenerator` et les graines par défaut, proviennent d’un générateur non sécurisé sur le plan cryptographique. Ne l’utilisez donc pas pour des secrets. Affichez les messages avec `Debug.Log`, qui les écrit dans le journal du jeu.

| API | État |
| --- | --- |
| `System.Diagnostics.Process` | Aucun processus accessible |
| `[DllImport]` | Compile, mais l’appel de la méthode lève `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Aucun code natif n’est accessible |
| `System.Reflection.Emit` | Non pris en charge par le compilateur utilisé par le CCK. La réflexion standard est désactivée sauf si elle est activée dans le `CCKWasmProjectDescriptor`, ce qui augmente fortement la taille du module |
| `System.Threading.Thread`, `Task`, `async` | Compilent, mais le script dispose d’un seul thread. Aucun traitement ne s’exécute donc en parallèle. Tout appel à Unity ou à CVR doit provenir du thread principal |

## Événements jamais transmis [#events-that-never-run]

Le jeu n’appelle jamais `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ni `OnConnectedToServer` sur un `WasmBehaviour`. La page [Événements](../events.md) présente les événements transmis.

## Solutions par opération [#summary]

| Opération | Solution |
| --- | --- |
| Lire ou écrire un fichier | [Stockage de fichiers](../file-storage.md) (dans un monde, avec l’autorisation du joueur) |
| Envoyer des données à d’autres joueurs | [Réseau](../networking.md) |
| Lire les commandes du clavier, de la souris ou des manettes | [Commandes de CVR](cvr-input.md) partout, `Input` dans les mondes |
| Faire apparaître des objets en jeu | `Instantiate` d’un objet modèle de la scène dans les mondes. Impossible dans les props et les avatars |
| Attendre avant d’effectuer une action | Un minuteur dans `Update` |
| Lire l’identité du joueur | `Player.GetUserId()` avec l’autorisation de monde `AccessUserIdentity` |
| Charger une ressource en jeu | Référencez-la dans un champ avant la compilation |
| Exécuter un traitement sur un autre thread | Impossible |

## Pages associées [#related]

La page [Liaisons disponibles](bindings-surface.mdx) répertorie toutes les liaisons. La page [API UnityEngine disponible](unity-surface.md) présente les membres réservés aux mondes et les limites, et la page [Autorisations](../permissions.md) explique pourquoi un appel peut lever une exception même si le membre dispose d’une liaison.
