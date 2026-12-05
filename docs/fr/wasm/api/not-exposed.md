---
title: API non exposées
description: Les API inaccessibles aux scripts WASM de CVR dans le CCK 4.0.3-Preview.2-WASM, le comportement des appels à ces API et les solutions de remplacement.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Un script WASM a seulement accès aux types Unity qui disposent d’une classe de liaison, aux fonctions hôtes de `CVR` et à quelques implémentations vides de WASI. Tout autre appel échoue à la compilation avec l’environnement d’exécution du module invité ou aboutit à une implémentation vide qui renvoie des zéros. Vous trouverez ici les cas les plus courants et les solutions de remplacement.

## Comportement des API indisponibles

L’API disponible suit une liste d’autorisation. Un appel fonctionne uniquement si son import est défini dans l’éditeur de liens utilisé par votre contenu. Les définitions proviennent des classes de liaison Unity générées dans `WasmScripting.Bindings.*` (voir [Liaisons disponibles](bindings-surface.mdx)), des fonctions hôtes de `CVR` (voir [Fonctions hôtes de CVR](cvr-bindings.md)) et des implémentations vides de WASI et de l’environnement d’exécution dans `WasmStubs`.

Avant l’instanciation, le jeu fournit une implémentation vide pour chaque import dont le module a besoin et que l’éditeur de liens ne définit pas (`WasmVM.FillNonLinkedWithEmptyStubs`). Elle remet le résultat à zéro. L’appel renvoie donc `0`, `false`, une structure remplie de zéros ou une chaîne vide, sans jamais lever d’exception. Si le résultat est un objet, le module reçoit la référence `0` et l’enveloppe dans un objet non nul. Seule la référence `-1` représente une valeur nulle. Un test de nullité ne détecte donc pas ce cas. Il en va de même quand un script d’avatar ou de prop appelle une fonction réservée aux mondes, car l’éditeur de liens des props ne la définit pas. Consultez la section [Les deux éditeurs de liens dans la page API UnityEngine disponible](unity-surface.md#two-linkers).

## UnityEngine.Application

Ce type n’a pas de liaison.

| Membre | Solution de remplacement |
| --- | --- |
| `Application.platform`, `version`, `productName` | Indisponibles. Utilisez la compilation conditionnelle avec les symboles `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` et `_WORLD`. |
| `Application.Quit`, `OpenURL` | Indisponibles. CVR contrôle le processus. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Indisponibles. Utilisez le [stockage de fichiers](../file-storage.md). |

## UnityEngine.Input (avatars et props)

Les liaisons de `Input` sont réservées aux mondes. Un script de monde peut utiliser `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` et les membres associés. Quand CVR bloque les commandes, par exemple lorsqu’un menu a le focus, ces membres renvoient tous `0`, `false` ou une chaîne vide.

Les scripts d’avatar et de prop n’ont pas de liaison pour `Input`. Utilisez l’API des commandes de CVR (voir [Commandes de CVR](cvr-input.md)) ou des composants d’interaction avec des UnityEvents persistants (voir [Redirection des événements Unity](../unity-events-rewiring.md)). Comme `Input` ne restitue pas correctement l’état des boutons des manettes VR, l’API des commandes de CVR est aussi préférable dans les mondes.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Aucun de ces types n’a de liaison.

| Type | Remarques |
| --- | --- |
| `Screen` | CVR contrôle la fenêtre. |
| `PlayerPrefs` | Utilisez le [stockage de fichiers](../file-storage.md) dans les mondes. Les avatars et les props n’ont pas de stockage persistant. |
| `Resources.Load`, `AssetBundle` | Un contenu peut uniquement charger des ressources incluses lors de son envoi. Référencez vos ressources dans des champs sérialisés. |

## UnityEngine.SceneManagement

Cet espace de noms n’a pas de liaison. Cela inclut la structure `Scene`, exposée dans les versions précédentes. CVR charge lui-même les scènes des mondes.

## Mixeurs audio et AudioListener

`AudioMixer`, `AudioMixerSnapshot` et `AudioListener` n’ont plus de liaison. `AudioMixerGroup` apparaît uniquement comme valeur de `AudioSource.outputAudioMixerGroup`. Vous pouvez modifier cette propriété si la source et le groupe appartiennent tous deux à votre propre contenu. Si vous ajoutez un `AudioSource` en jeu ou lancez un son avec `AudioSource.PlayClipAtPoint`, le son est automatiquement dirigé vers le groupe de mixage du monde.

## Coroutines et instructions yield

`Coroutine`, `MonoBehaviour.StartCoroutine` et les types `WaitFor*` n’ont aucune classe de liaison. Pour exécuter une action après un délai, utilisez vos propres minuteurs dans `Update` ou faites avancer vous-même une petite machine à états.

## Types disponibles dans UnityEngine.Rendering

Seuls neuf types de Rendering disposent d’une liaison. Il s’agit de `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` et `SphericalHarmonicsL2`. Depuis les versions précédentes, `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, les types de lancer de rayons de `UnityEngine.Experimental.Rendering` et d’autres types ont perdu leur liaison. Seuls les scripts de monde peuvent associer un tampon de commandes à une caméra.

## API réservées aux mondes

Ces API ne sont définies que dans l’éditeur de liens des mondes. Un appel depuis un avatar ou un prop aboutit donc à une implémentation vide.

| Groupe | API |
| --- | --- |
| Création d’objets | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, les constructeurs de textures et de textures de rendu, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Modification de l’état global | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, les paramètres d’ombre de `QualitySettings`, les données et liens NavMesh |
| GPU et rendu direct | `Graphics.Blit` et toutes les surcharges de `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, les constructeurs de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Commandes et avatars | `Input`, `AvatarBuilder` |
| API de monde de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

La section [Membres réservés aux mondes](unity-surface.md#world-only-members) de la page API UnityEngine disponible contient la liste complète.

## API présentes dans le module et inutilisables en jeu

Certains noms sont acceptés à la compilation, mais les appels correspondants ne fonctionnent dans aucun contexte. Le module WASM du CCK et la version du jeu ne concordent pas sur ces API.

| API | Comportement dans la version actuelle du jeu |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` et les autres membres) | Le module déclare ce type, mais aucun des deux éditeurs de liens ne définit d’import `CVRClone_*`. Chaque appel aboutit à une implémentation vide dans les mondes, les props et les avatars. `Create` renvoie un clone portant la référence `0`, sans rien cloner. |
| `UnityEngine.PhysicsMaterial` et `PhysicMaterial` | Le jeu fournit les liaisons de `PhysicsMaterial`, mais le module ne connaît que le nom utilisé dans Unity 2022, `PhysicMaterial`. Un script qui mentionne `PhysicsMaterial` ne compile donc pas. Dans la version actuelle du jeu, les liaisons de `PhysicMaterial` ont été retirées. Chaque appel à `PhysicMaterial` aboutit donc à une implémentation vide. Les scripts ne peuvent ni créer ni modifier de matériaux physiques. Configurez-les sur le collider dans l’éditeur. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Ces membres ont une liaison, mais lèvent toujours une exception `NotImplementedException`. Utilisez `LocalPlayer.CharacterController.SetPosition` et `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Ces membres ont une liaison pour les mondes, mais lèvent toujours une exception `NotImplementedException`. Dans les props et les avatars, ils aboutissent à des implémentations vides. |

## Noms de Unity 2022 dont le jeu a retiré les liaisons

Le module WASM du CCK a été généré à partir des anciennes liaisons Unity 2022 du jeu. Il propose toujours les noms correspondants. Le jeu a retiré ces liaisons dans sa version actuelle, si bien que 125 de ces fonctions hôtes ont disparu des deux éditeurs de liens. Un script qui utilise l’une de ces fonctions compile et se charge quand même. Dans les mondes, les props et les avatars, l’appel aboutit à une implémentation vide. Il est sans effet et renvoie `0`, `false`, un vecteur nul ou un objet de référence `0`, sans erreur. Les noms qui en remplacent certains dans Unity 6 (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) n’ont pas de liaison non plus. La page de chaque membre dans la [Référence des types](/wasm/api/types/) indique qu’il est sans effet et le [validateur](../validator.mdx) le signale.

| Membre retiré | Solution de remplacement |
| --- | --- |
| `Rigidbody.velocity` | Lisez la vitesse avec `rb.GetPointVelocity(rb.worldCenterOfMass)`. Modifiez-la avec `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` fonctionne toujours. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Réglez l’amortissement et la masse dans l’Inspector ou utilisez `mass`, dont la liaison existe toujours. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Utilisez `AddForce` et `bodyType`. Réglez l’amortissement dans l’Inspector. |
| `ArticulationBody.velocity` | Aucun équivalent ne dispose d’une liaison. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Comparez les objets directement, utilisez `GetHashCode()` ou lisez `RaycastHit.collider`. |
| `PhysicMaterial` (tous les membres) | Définissez le matériau sur le collider dans l’éditeur. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Aucun équivalent ne dispose d’une liaison. |
| `Physics2D` (`BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` et certaines surcharges de `RaycastNonAlloc` et `GetRayIntersectionNonAlloc`) | Utilisez les méthodes de lancer qui allouent de la mémoire, comme `Physics2D.Raycast` et `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, et, pour `AreaEffector2D` et `PointEffector2D`, `drag` et `angularDrag` | Aucun équivalent ne dispose d’une liaison. |
| `Light.shape`, `Light.cookieSize` | Réglez ces propriétés dans l’Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Aucun équivalent ne dispose d’une liaison. |
| `OffMeshLink` (tous les membres), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Utilisez `NavMeshLink` de `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Réglez le retour à la ligne et le crénage dans l’Inspector. `SetText(string)` et `text` fonctionnent toujours. |
| `TMP_Asset` (`hashCode`, `instanceID`, `materialHashCode`), `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` (`spriteAsset` et `spriteIndex`), `TMP_TextInfo.Clear`, `ClearLineInfo` | Aucun équivalent ne dispose d’une liaison. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` avec un `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Utilisez les autres surcharges du même membre. |

## API soumises à un contrôle de portée

Ces API disposent de liaisons. Le contrôle de portée limite les opérations autorisées.

`GameObject.Find` dispose d’une liaison pour chaque type de contenu et peut renvoyer des objets d’autres contenus. La portée de ces objets vaut `ExternalContent`. Vous pouvez les lire, mais pas les modifier. Avec `Object.Destroy` et `DestroyImmediate`, la cible doit appartenir à votre propre contenu.

Les ressources de type prefab ont la portée `None`. Tout appel sur une référence à l’une de ces ressources est refusé, y compris en lecture. Pour utiliser un prefab, vous devez appeler `Instantiate` dans un script de monde.

## ScriptableObject

Ce type n’est pas pris en charge. `ScriptableObject` figure uniquement comme type de base référencé et ne possède aucune classe de liaison. Un champ contenant un `ScriptableObject` n’est pas transmis au module. Placez les données partagées dans des classes marquées `[WasmSerialized]` sur un `WasmBehaviour`, ou dans de simples champs sur un comportement qui sert à la configuration. Consultez la page [Sérialisation](../serialization.md).

## System.IO

Le module n’a pas de système de fichiers. Les imports WASI correspondent à des implémentations vides dans `WasmStubs` dont voici le comportement.

| Import | Comportement |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, etc. | Renvoient `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Renvoient `0` sans produire de données |
| `environ_get`, `environ_sizes_get` | Renvoient `0` avec une sortie vide |
| `clock_time_get` | Utilise les horloges réelles |
| `random_get`, `mono_wasm_browser_entropy` | Remplissent le tampon avec des valeurs de `System.Random` |
| `sched_yield`, `poll_oneoff` | Renvoient `0` |

Pour conserver des données dans les mondes, utilisez le [stockage de fichiers](../file-storage.md). Comme `random_get` tire ses valeurs de `System.Random`, l’entropie obtenue ne convient pas à un usage cryptographique.

## System.Net et sockets

Les scripts n’ont pas d’accès direct à TCP, UDP ou HTTP. Pour communiquer avec les autres joueurs de l’instance, utilisez le [réseau](../networking.md). Les autorisations de monde `HttpApiAllowed` et `HttpAllowedDomains` existent, mais aucune fonction hôte HTTP ne les accompagne dans cette version. Consultez les [Autorisations des mondes](../world-permissions.md).

## Processus, P/Invoke et Reflection.Emit

| API | État |
| --- | --- |
| `System.Diagnostics.Process` | Impossible de lancer un sous-processus. |
| `[DllImport]` | Le module peut uniquement importer les fonctions définies par l’éditeur de liens de CVR. Tout autre import aboutit à une implémentation vide. |
| `System.Reflection.Emit` | Incompatible avec la chaîne d’outils NativeAOT. Le projet généré définit aussi `IlcDisableReflection`, sauf si vous activez la réflexion sur `CCKWasmProjectDescriptor`. Cette option augmente fortement la taille du module. |

## Threads et async

La configuration de Wasmtime désactive les threads WASM et `System.Threading.Thread` ne peut pas démarrer de véritable thread. `Task` et `async` compilent, mais tout s’exécute sur l’unique thread de la machine virtuelle pendant l’appel à l’événement qui a lancé le traitement. De plus, toute liaison Unity ou CVR lève une exception `InvalidOperationException` si vous l’appelez en dehors du thread principal.

## Événements indisponibles

L’hôte ne transmet jamais les événements `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ou `OnConnectedToServer`. Consultez la page [Événements](../events.md).

## Résumé

| Vous voulez | Solution |
| --- | --- |
| Lire ou écrire un fichier | [Stockage de fichiers](../file-storage.md) (dans un monde, avec autorisation) |
| Envoyer des données à d’autres joueurs | [Réseau](../networking.md) |
| Lire les commandes du clavier ou de la souris | `Input` dans les mondes, [Commandes de CVR](cvr-input.md) dans tous les contextes |
| Faire apparaître des objets en jeu | `Instantiate` dans les mondes uniquement |
| Lire l’identité de l’utilisateur | `Player.GetUserId()` avec l’autorisation de monde `AccessUserIdentity` |
| Charger une ressource en jeu | Référencez-la à la compilation |
| Exécuter un traitement sur un autre thread | Impossible |

## Voir aussi

La page [Liaisons disponibles](bindings-surface.mdx) répertorie toutes les liaisons. La page [API UnityEngine disponible](unity-surface.md) couvre les membres réservés aux mondes et leurs contrôles. La page [Autorisations](../permissions.md) explique pourquoi un appel peut lever une exception même si sa liaison existe.
