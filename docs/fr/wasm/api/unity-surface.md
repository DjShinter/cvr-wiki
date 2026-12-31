---
title: API UnityEngine disponible
description: "API Unity en WASM dans ChilloutVR : membres réservés aux mondes, limites de sécurité des textures, shaders, physique et audio, et noms sous Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

Les scripts utilisent l’API Unity habituelle, avec `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` et `UnityEngine.EventSystems`. La plupart de ces API se comportent comme dans Unity. Cette page détaille les différences entre les deux environnements, notamment les objets modifiables, les API réservées aux scripts de monde, les limites imposées par le jeu à certains appels et les anciens noms Unity à utiliser. La page [Liaisons disponibles](bindings-surface.mdx) répertorie tous les membres exposés et chaque type dispose d’une page dans la [Référence des types](/wasm/api/types/).

## Lecture et modification des objets [#reading-and-changing-objects]

Les membres de lecture (accesseurs en lecture et méthodes qui se limitent à renvoyer un résultat) acceptent aussi bien le contenu propre au script que les autres contenus de la scène. Les membres de modification (accesseurs en écriture et méthodes comme `SetActive`, `AddForce` ou `Play`) exigent que l’objet fasse partie du contenu propre au script. Le même contrôle s’applique aux objets passés en argument. Pour `renderer.sharedMaterial = material`, le renderer et le matériau doivent donc tous deux appartenir à ce contenu. Les membres statiques comme `Physics.Raycast`, `Time.time` ou `Camera.main` n’ont pas d’objet cible et fonctionnent dans tous les scripts de monde et de prop. La page [Référence de l’API](index.md#your-own-content) précise ce qui constitue le contenu propre au script.

Les ressources référencées dans les champs du script (matériaux, maillages, textures, clips audio) en font partie. Une ressource obtenue depuis un autre objet relève du même contenu que cet objet. Ainsi, un matériau récupéré sur le renderer d’un autre prop relève d’un contenu extérieur. Le script peut lire ses propriétés, mais ne peut ni le modifier ni l’attribuer à ses propres renderers.

Un appel refusé lève une exception avec un message comme `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Dans la version actuelle du jeu, tout membre soumis à un contrôle d’accès lève une exception dans les scripts d’avatar, y compris en lecture. Seuls `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` et `Object.GetHashCode` y fonctionnent.

### Objets renvoyés par les lancers de rayon et les tests de chevauchement [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` et les autres requêtes peuvent renvoyer des colliders de joueurs, d’avatars, d’autres props ou du jeu lui-même. Le script peut lire les propriétés `transform`, `gameObject`, `parent` ou `position` d’un tel collider, quel que soit son propriétaire. Un appel de modification sur ce collider lève une exception puisqu’il appartient à un autre contenu. Un appel lève également une exception si l’objet a été détruit depuis la requête. Vérifiez `WasmUtils.GetScopeContext(hit.collider)` avant de modifier un objet touché par le rayon. Le [Guide des scripts de props](../prop-scripting.md) contient un exemple complet de lancer de rayon.

## Types réservés aux mondes [#world-only-types]

Tous les membres de ces types fonctionnent uniquement dans les scripts de monde. Dans les props et les avatars, leurs appels compilent mais restent sans effet.

| Type | Fonction |
| --- | --- |
| `Input` | Lecture des commandes du clavier, de la souris et des boutons (voir [Input](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | Tampons GPU et lancement de calculs sur GPU, dont `GraphicsBuffer.SetData` et `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` et `BuildGenericAvatar` |
| `Graphics` | Rendu direct et `Blit`. Une surcharge est commune aux mondes et aux props : celle de `DrawMeshInstanced` à douze arguments, dont les trois derniers sont `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. Dans un prop, le maillage, le matériau, le bloc de propriétés, la caméra et le volume de la sonde doivent appartenir au contenu propre au script ou être `null` |
| `RenderParams` | Tous les constructeurs et toutes les propriétés, sauf `lightProbeProxyVolume`, que les props peuvent utiliser |

## Membres réservés aux mondes [#world-only-members]

Les membres suivants, issus de types communs, fonctionnent uniquement dans les scripts de monde. Ils créent des objets, modifient un état partagé par toute l’instance ou effectuent un rendu direct. Dans les props et les avatars, leurs appels compilent mais restent sans effet.

| Groupe | Membres |
| --- | --- |
| Création d’objets | `Object.Instantiate` (toutes les surcharges) et `GameObject.AddComponent` |
| Création d’objets | Constructeurs de `GameObject`, `Material`, `Mesh`, `Texture2D` (toutes les surcharges sauf `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Création d’objets | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` et `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| État partagé | Tous les accesseurs en écriture de `RenderSettings` (brouillard, éclairage ambiant, skybox, soleil, reflets) |
| État partagé | `Shader.SetGlobal*` |
| État partagé | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| État partagé | `Time.timeScale`, `Random.InitState` |
| État partagé | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| État partagé | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` et l’accesseur en écriture de `avoidancePredictionTime` |
| État partagé | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| État partagé | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Rendu direct | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, ainsi que `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Rendu direct | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Rendu direct | `Texture2D.ReadPixels` |
| Paramètres audio | Accesseurs en écriture de `AudioSource.priority` et `AudioSource.spatialize` |

La lecture de ces propriétés reste possible dans les props, par exemple `RenderSettings.fogColor`, `Time.timeScale` ou `AudioSource.priority`. Seule l’écriture est réservée aux mondes. Deux membres issus des anciens noms d’Unity 2022 fonctionnent dans les props bien que leur groupe soit réservé aux mondes : `new PhysicMaterial(...)` et le constructeur de `Texture2D` à huit arguments. Les constructeurs de valeurs tels que `new MaterialPropertyBlock()`, `new Gradient()` ou `new Keyframe(...)` fonctionnent également dans les props.

`AudioSource.SetSpatializerFloat` reste sans effet quel que soit le type de contenu et renvoie `false` (voir [API non exposées](not-exposed.md#in-the-module-but-not-callable)).

## Limites et règles de sécurité [#limits-and-safety-rules]

Le jeu contrôle ou borne les valeurs de certains appels. Les valeurs hors limites provoquent une exception contenant le message indiqué (le jeu la journalise sous la forme d’une `InvalidOperationException`) ou sont ramenées aux bornes sans message.

| Domaine | Règle | Conséquences du dépassement |
| --- | --- | --- |
| Taille des textures | Largeur, hauteur et profondeur comprises entre 1 et 16 384, au plus 1 Gio par texture ou texture de rendu (chaîne de mipmaps comprise) | Lève une exception avec `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` ou, pour une texture de rendu, `RenderTexture size is too large: ...` |
| Textures non initialisées | `createUninitialized: true` est refusé | Lève une exception avec `Uninitialized texture creation is not allowed ...` |
| Variables globales de shader | `Shader.SetGlobal*` accepte uniquement un identifiant issu de `Shader.PropertyToID` pour un nom commençant par `_CCK`, `_AudioTexture` ou `_Udon`. Seules les surcharges qui prennent un identifiant existent | Lève une exception avec `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Gravité | La norme de `Physics.gravity` et de `Physics2D.gravity` doit être finie et ne peut pas dépasser 1 000 | Lève une exception avec `Physics.gravity magnitude is capped at 1000.` ou `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` et `Physics2D.gravity must be a finite number.` pour `Physics2D.gravity`) |
| Ombres | `QualitySettings.shadowDistance` est borné entre 0 et 10 000, les seuils des cascades entre 0 et 1 | Valeur ramenée aux bornes |
| Calques et zones | Indices de calque de `Physics2D.SetLayerCollisionMask` et de zone de `NavMesh.SetAreaCost` compris entre 0 et 31 | Lève une exception avec `Layer index must be 0..31.` ou `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` est borné entre 0 et 60. `NavMesh.RemoveSettings` ne peut supprimer que les paramètres d’agent créés par le monde | Valeur ramenée aux bornes ou exception avec `Only agent settings created by this world's scripts can be removed.` |
| Éclairage | `Light.cullingMask` exclut les calques 13, 14 et 15, réservés par le jeu | Les bits correspondants sont mis à zéro |
| Clips audio | `AudioClip.Create` exige de 1 à 8 canaux, une fréquence de 1 000 à 192 000 Hz et au plus 48 000 000 d’échantillons sur l’ensemble des canaux | Lève une exception avec `AudioClip.Create: invalid length/channels/frequency.` ou `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` lit le clip avec une spatialisation entièrement 3D et un volume borné entre 0 et 1, via la sortie des effets sonores du monde. Selon le type de script à l’origine de la lecture, le jeu applique les mêmes réglages de priorité et de spatialisation que pour son propre son de monde ou de prop. Un `AudioSource` ajouté par un script de monde avec `AddComponent` utilise également la sortie des effets sonores du monde.

Ce script de monde pilote une variable globale de shader que tous les matériaux du monde peuvent lire sous le nom `_CCKPulse`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Réinitialisation au déchargement du monde [#what-resets-when-the-world-unloads]

Lorsque le joueur quitte le monde, le jeu rétablit l’état partagé afin qu’il ne se répercute pas sur le monde suivant. `Time.timeScale` revient à 1, la gravité à `(0, -9.81, 0)` en 3D et en 2D, tous les masques de collision des calques 2D incluent de nouveau tous les calques et la distance des ombres revient à 50, avec quatre cascades et les seuils par défaut. Le jeu efface les variables globales de shader écrites par les scripts, libère les textures de rendu temporaires qu’ils n’ont pas libérées et retire les données, les liens et les paramètres d’agent du NavMesh ajoutés par les scripts. Les paramètres de déplacement du joueur local sont eux aussi réinitialisés (voir [LocalPlayer.CharacterController](character-controller.md)). Rien ne se réinitialise automatiquement au sein du monde. Rétablissez donc les valeurs à la fin de la séquence scénarisée.

## Input [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` et les autres membres) fonctionne uniquement dans les scripts de monde. Dans la version actuelle du jeu, rien ne neutralise ces lectures. Une touche enfoncée par le joueur pendant qu’il utilise un menu est donc aussi transmise au script. Si cela pose problème, ignorez les touches tant que l’interface du script n’est pas utilisée. `Input` ne fournit pas d’informations exploitables sur les manettes VR et est totalement inaccessible aux props et aux avatars. Les [commandes de CVR](cvr-input.md) constituent donc généralement le meilleur choix.

## Noms d’Unity 2022 [#unity-2022-names]

Le module WASM du CCK a été généré à partir d’Unity 2022, tandis que le jeu utilise Unity 6, où plusieurs membres ont changé de nom. Le script doit employer les noms d’Unity 2022, que le jeu associe aux membres correspondants d’Unity 6. Ils fonctionnent dans les mondes et les props selon les règles habituelles relatives au contenu propre au script. Dans les avatars, ils lèvent une exception comme tous les membres soumis à un contrôle d’accès.

| Nom à utiliser | Membre correspondant en jeu |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`, et leurs équivalents sur `Rigidbody2D`, `AreaEffector2D` et `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, ses constructeurs et toutes ses propriétés | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (en lecture seule) | `Physics2D.bounceThreshold` |

Les membres suivants fonctionnent également sous leur forme d’Unity 2022 : `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` et `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` et `GetPhysicsShapePointCount`, `Physics.BakeMesh`, les accesseurs en lecture de `Physics` et `Physics2D` pour `autoSyncTransforms`, les méthodes de lancer de `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` et `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` et `valid`, `NavMeshLink.costModifier` (un `int` dans le script), le constructeur de `GlobalKeyword`, `Create`, `name` et `ToString` ainsi que les méthodes de gestion des mots-clés de `CommandBuffer` qui prennent ce type, les membres de `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` et `TMP_CharacterInfo` comme `TMP_Text.enableWordWrapping` et `enableKerning`, ainsi que les surcharges `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` et `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situation | Conséquences |
| --- | --- |
| Le script utilise un nom d’Unity 6 comme `linearVelocity`, `linearDamping`, `textWrappingMode` ou `PhysicsMaterial` | La compilation échoue, car le module ne possède pas ce membre |
| `Object.GetInstanceID`, les accesseurs en lecture de `TMP_Asset` pour `hashCode`, `instanceID` et `materialHashCode`, `TMP_FontAsset.version` ou `TMP_SpriteAsset.version` sur un contenu extérieur | Lève une exception, car ces lectures exigent le contenu propre au script. Comparez les objets avec `==` ou utilisez `GetHashCode()` |
| `TMP_TextInfo.Clear` ou `ClearLineInfo` | S’exécutent, mais n’effacent rien |

## Pages associées [#related]

La page [Liaisons disponibles](bindings-surface.mdx) répertorie chaque type et membre exposé, [API non exposées](not-exposed.md) décrit ceux qui manquent et [API CVR](cvr-bindings.md) documente les types de ChilloutVR.
