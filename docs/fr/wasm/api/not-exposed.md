---
title: API non exposées
description: Les API hors de portée des scripts WASM de CVR avec le CCK 4.0.3-Preview.2-WASM, les effets d’un appel à ces API et les solutions de remplacement.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

L’accès depuis un script WASM se limite aux types Unity dotés d’une classe de liaison, aux fonctions hôtes de `CVR` et à quelques implémentations vides de WASI. En dehors de ce périmètre, soit l’environnement d’exécution du module invité ne fournit pas le membre et la compilation échoue, soit l’appel aboutit à une implémentation vide qui renvoie des valeurs à zéro. Les cas les plus courants et leurs solutions de remplacement figurent ci-dessous.

## Comportement des API indisponibles [#how-a-missing-api-behaves]

L’API repose sur une liste d’autorisation. Pour qu’un appel ait l’effet attendu, l’éditeur de liens associé au contenu doit définir l’import correspondant. Ces définitions proviennent des classes de liaison Unity générées dans `WasmScripting.Bindings.*` (voir [Liaisons disponibles](bindings-surface.mdx)), des fonctions hôtes de `CVR` (voir [Fonctions hôtes de CVR](cvr-bindings.md)) et des implémentations vides de WASI et de l’environnement d’exécution dans `WasmStubs`.

Avant d’instancier le module, le jeu remplace chaque import que l’éditeur de liens ne définit pas par une implémentation vide (`WasmVM.FillNonLinkedWithEmptyStubs`). Celle-ci remet les résultats à zéro, si bien que l’appel renvoie `0`, `false`, une structure dont les champs sont à zéro ou une chaîne vide, sans jamais lever d’exception. Lorsque l’appel doit renvoyer un objet, le module reçoit la référence `0` et l’encapsule dans un objet non nul. Comme seule la référence `-1` représente la valeur nulle, un test de nullité ne détecte pas l’absence de l’objet demandé. Il en va de même lorsqu’un script d’avatar ou de prop appelle une fonction réservée aux mondes, puisque l’éditeur de liens des props ne la définit pas. Consultez la section [Deux éditeurs de liens](unity-surface.md#two-linkers) de la page API UnityEngine disponible.

## UnityEngine.Application [#unityengineapplication]

Aucun membre de ce type ne dispose d’une liaison.

| Membre | Solution de remplacement |
| --- | --- |
| `Application.platform`, `version`, `productName` | Indisponibles. Utilisez la compilation conditionnelle avec les symboles `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` et `_WORLD`. |
| `Application.Quit`, `OpenURL` | Indisponibles. CVR contrôle le processus. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Indisponibles. Utilisez le [stockage de fichiers](../file-storage.md). |

## UnityEngine.Input (avatars et props) [#unityengineinput-avatars-and-props]

Dans les mondes, la liaison de `Input` donne accès à `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` et aux membres associés. Lorsque CVR bloque les commandes, par exemple si un menu a le focus, tous ces membres renvoient `0`, `false` ou une chaîne vide, selon le type de résultat.

Les scripts d’avatar et de prop ne disposent d’aucune liaison pour `Input`. Dans ces scripts, utilisez l’API des commandes de CVR (voir [Commandes de CVR](cvr-input.md)) ou des composants d’interaction associés à des UnityEvents persistants (voir [Redirection des événements Unity](../unity-events-rewiring.md)). L’API des commandes de CVR est également préférable dans les mondes, car `Input` ne fournit pas d’état exploitable pour les boutons des manettes VR.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Ces types sont tous absents des liaisons WASM.

| Type | Remarques |
| --- | --- |
| `Screen` | CVR contrôle la fenêtre. |
| `PlayerPrefs` | Utilisez le [stockage de fichiers](../file-storage.md) dans les mondes. Les avatars et les props n’ont pas de stockage persistant. |
| `Resources.Load`, `AssetBundle` | Un contenu peut uniquement charger des ressources incluses lors de son envoi. Référencez vos ressources dans des champs sérialisés. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

L’API WASM n’expose aucun type de cet espace de noms, y compris la structure `Scene`, qui était disponible dans les versions précédentes. CVR prend directement en charge le chargement des scènes des mondes.

## Mixeurs audio et AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` et `AudioListener` ne sont plus exposés. Le seul accès à `AudioMixerGroup` passe par la propriété `AudioSource.outputAudioMixerGroup`, qu’un script peut modifier uniquement si la source et le groupe appartiennent tous deux au même contenu que lui. Le jeu achemine automatiquement vers le groupe de mixage du monde les sons joués par un composant de type `AudioSource` ajouté en jeu ou déclenchés avec `AudioSource.PlayClipAtPoint`.

## Coroutines et instructions yield [#coroutines-and-yield-instructions]

En l’absence de liaisons pour `Coroutine`, `MonoBehaviour.StartCoroutine` et les types `WaitFor*`, les traitements qui dépendent du temps doivent être gérés par le script. Utilisez des minuteurs dans `Update` ou faites avancer une petite machine à états depuis le script.

## Types disponibles dans UnityEngine.Rendering [#most-of-unityenginerendering]

Dans cet espace de noms, seuls neuf types disposent d’une liaison, à savoir `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` et `SphericalHarmonicsL2`. Le jeu a retiré plusieurs liaisons présentes dans les versions précédentes, dont celles de `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` et des types de tracé de rayons de `UnityEngine.Experimental.Rendering`. L’ajout d’un tampon de commandes à une caméra est réservé aux scripts de monde.

## API réservées aux mondes [#world-only-apis]

L’éditeur de liens des mondes est le seul à définir ces API, de sorte qu’un appel depuis un avatar ou un prop aboutit à une implémentation vide.

| Groupe | API |
| --- | --- |
| Création d’objets | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, les constructeurs de textures de rendu et tous les constructeurs de textures sauf celui de `Texture2D` à huit arguments, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Modification de l’état global | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, les paramètres d’ombre de `QualitySettings`, les données et liens NavMesh |
| GPU et rendu direct | `Graphics.Blit` et toutes les surcharges de `Graphics.DrawMeshInstanced` sauf celle à douze arguments dont le dernier est `LightProbeProxyVolume`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, les constructeurs de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Commandes et avatars | `Input`, `AvatarBuilder` |
| API de monde de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

La liste complète figure dans la section [Membres réservés aux mondes](unity-surface.md#world-only-members) de la page API UnityEngine disponible.

## API déclarées dans le module et indisponibles en jeu [#in-the-module-but-not-callable]

Certains noms restent inutilisables dans tous les contextes, car les API du module WASM du CCK et celles de la version du jeu diffèrent sur ces points.

| API | Comportement dans la version actuelle du jeu |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` et les autres membres) | Le module déclare ce type, mais aucun des deux éditeurs de liens ne définit d’import `CVRClone_*`. Chaque appel aboutit à une implémentation vide dans les mondes, les props et les avatars. `Create` renvoie un clone portant la référence `0`, sans rien cloner. |
| `UnityEngine.PhysicsMaterial` | Le jeu fournit des liaisons sous le nom d’Unity 6, `PhysicsMaterial`, mais le module ne connaît que le nom d’Unity 2022, `PhysicMaterial`. Un script qui emploie `PhysicsMaterial` ne compile donc pas. Utilisez `PhysicMaterial`. Les imports de compatibilité du jeu transmettent ces appels à `PhysicsMaterial`. Dans les mondes et les props, `new PhysicMaterial()` fonctionne, tout comme l’accès aux propriétés de friction et de rebond du matériau et son affectation à un collider du même contenu que le script (voir [Noms d’Unity 2022](#unity-2022-names)). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Ces membres ont une liaison, mais lèvent toujours une exception `NotImplementedException`. Utilisez `LocalPlayer.CharacterController.SetPosition` et `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Ces membres ont une liaison pour les mondes, mais lèvent toujours une exception `NotImplementedException`. Dans les props et les avatars, ils aboutissent à des implémentations vides. |

## Noms d’Unity 2022 [#unity-2022-names]

Généré pour Unity 2022, le module WASM du CCK expose les anciens noms (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` et d’autres), tandis que le jeu tourne sous Unity 6. La classe `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, dans `Assembly-CSharp.dll`, assure la compatibilité entre les deux versions en enregistrant les imports correspondants dans les éditeurs de liens des mondes et des props. Ces noms sont donc utilisables dans les mondes et les props, sous réserve des contrôles d’accès habituels. Ainsi, `velocity`, `drag` et `angularDrag` donnent accès aux propriétés `linearVelocity`, `linearDamping` et `angularDamping` d’Unity 6. La section [Imports de compatibilité](unity-surface.md#compatibility-imports) de la page API UnityEngine disponible donne la liste complète de ces imports et leurs correspondances.

Certains appels restent soumis à des restrictions particulières.

| Situation | Comportement |
| --- | --- |
| Utilisation d’un nom d’Unity 6 comme `Rigidbody.linearVelocity`, `Rigidbody.linearDamping`, `Rigidbody.angularDamping`, `TMP_Text.textWrappingMode` ou `PhysicsMaterial` | La compilation échoue, car le module ne fournit pas ce membre. Utilisez le nom d’Unity 2022. |
| `TMP_TextInfo.Clear` ou `ClearLineInfo` | Ces membres ont une liaison, mais le jeu effectue uniquement le contrôle d’accès, sans effacer de données. |
| Appel à `Object.GetInstanceID` sur un objet d’un autre contenu | L’appel lève `WasmAccessDeniedException`, car il exige la portée `Self`. Pour les objets d’un autre contenu, utilisez une comparaison directe ou appelez `GetHashCode()`. |
| Utilisation de ces noms dans un script d’avatar | Les appels lèvent une exception, comme tout appel à un membre soumis à un contrôle d’accès (voir [Autorisations](../permissions.md)). |
| Appel à un membre de `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` ou `PointEffector2D` dans un prop | Ces appels ont une liaison, mais le jeu ne conserve ces composants que dans les mondes. Aucun composant de ce type n’est donc disponible dans un prop. |

## API soumises à un contrôle de portée [#things-that-exist-but-are-restricted]

Pour ces API, la présence d’une liaison donne accès à des opérations que le contrôle de portée peut restreindre.

`GameObject.Find` dispose d’une liaison pour chaque type de contenu et peut renvoyer des objets qui appartiennent à d’autres contenus. Leur portée `ExternalContent` autorise la lecture seule. Pour `Object.Destroy` et `DestroyImmediate`, la cible doit appartenir au même contenu que le script.

Les ressources de type prefab ont la portée `None`, qui interdit tout appel sur une référence à ces ressources, y compris en lecture. Le seul moyen d’utiliser un prefab consiste à appeler `Instantiate`, une opération réservée aux scripts de monde.

## ScriptableObject [#scriptableobject]

`ScriptableObject` n’apparaît que comme type de base référencé et ne dispose d’aucune classe de liaison. Les champs qui contiennent un `ScriptableObject` ne sont pas transmis au module. Pour partager des données, placez-les dans des classes marquées `[WasmSerialized]` sur un `WasmBehaviour` ou dans des champs ordinaires sur un comportement chargé de la configuration. Consultez la page [Sérialisation](../serialization.md).

## System.IO [#systemio]

Les scripts n’ont pas accès à un système de fichiers. Le tableau détaille le comportement des implémentations vides que `WasmStubs` fournit pour les imports WASI.

| Import | Comportement |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, etc. | Renvoient `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Renvoient `0` sans produire de données |
| `environ_get`, `environ_sizes_get` | Renvoient `0` avec une sortie vide |
| `clock_time_get` | Utilise les horloges réelles |
| `random_get`, `mono_wasm_browser_entropy` | Remplissent le tampon avec des valeurs de `System.Random` |
| `sched_yield`, `poll_oneoff` | Renvoient `0` |

Dans un monde, utilisez le [stockage de fichiers](../file-storage.md) pour conserver des données d’une exécution à l’autre. Les valeurs que `random_get` tire de `System.Random` ne constituent pas une source d’aléa sûre pour un usage cryptographique.

## System.Net et sockets [#systemnet-and-sockets]

Les scripts ne disposent d’aucun accès direct à TCP, UDP ou HTTP. Pour communiquer avec les autres joueurs de l’instance, utilisez l’[API réseau](../networking.md). Cette version reconnaît les autorisations de monde `HttpApiAllowed` et `HttpAllowedDomains` sans fournir de fonction hôte pour les appels HTTP. Consultez la page [Autorisations des mondes](../world-permissions.md).

## Processus, P/Invoke et Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | État |
| --- | --- |
| `System.Diagnostics.Process` | Impossible de lancer un sous-processus. |
| `[DllImport]` | Le module peut uniquement importer les fonctions définies par l’éditeur de liens de CVR. Tout autre import aboutit à une implémentation vide. |
| `System.Reflection.Emit` | Incompatible avec la chaîne d’outils NativeAOT. Le projet généré définit aussi `IlcDisableReflection`, sauf si vous activez la réflexion sur `CCKWasmProjectDescriptor`. Cette option augmente fortement la taille du module. |

## Threads et exécution asynchrone [#threads-and-async]

Les threads WASM sont désactivés dans la configuration de Wasmtime, de sorte que `System.Threading.Thread` ne peut pas lancer de thread. Le code qui utilise `Task` ou `async` se compile, mais le traitement s’exécute sur l’unique thread de la machine virtuelle, pendant l’appel à l’événement qui l’a déclenché. Toute liaison Unity ou CVR appelée en dehors du thread principal lève par ailleurs une exception `InvalidOperationException`.

## Événements indisponibles [#disallowed-events]

Les événements `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` et `OnConnectedToServer` ne sont jamais transmis par l’hôte. Consultez la page [Événements](../events.md).

## Solutions par opération [#summary]

| Vous voulez | Solution |
| --- | --- |
| Lire ou écrire un fichier | [Stockage de fichiers](../file-storage.md) (dans un monde, avec autorisation) |
| Envoyer des données à d’autres joueurs | [Réseau](../networking.md) |
| Lire les commandes du clavier ou de la souris | `Input` dans les mondes, [Commandes de CVR](cvr-input.md) dans tous les contextes |
| Faire apparaître des objets en jeu | `Instantiate` dans les mondes uniquement |
| Lire l’identité de l’utilisateur | `Player.GetUserId()` avec l’autorisation de monde `AccessUserIdentity` |
| Charger une ressource en jeu | Référencez-la à la compilation |
| Exécuter un traitement sur un autre thread | Impossible |

## Pages associées [#related]

La page [Liaisons disponibles](bindings-surface.mdx) réunit l’ensemble des liaisons, tandis que la page [API UnityEngine disponible](unity-surface.md) présente les membres réservés aux mondes et les garde-fous. La page [Autorisations](../permissions.md) décrit les conditions dans lesquelles un appel peut lever une exception même s’il dispose d’une liaison.
