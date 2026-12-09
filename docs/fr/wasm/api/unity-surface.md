---
title: API UnityEngine disponible
description: Génération et nommage des liaisons Unity et TMPro, accès réservé aux mondes, contrôles d’accès et garde-fous.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Lorsqu’un script utilise un type Unity exposé, ses appels passent par une classe de liaison `<Type>Links` générée pour ce type. Les méthodes `BindWorld` et `BindProp` de cette classe enregistrent les liaisons dans deux éditeurs de liens distincts. Les scripts de monde ont accès à environ 7 100 fonctions Unity, contre 6 770 environ pour les scripts d’avatar et de prop, car la création d’objets, la modification de l’état global, le calcul sur GPU et le rendu direct sont réservés aux mondes. Tous les appels font l’objet d’un contrôle de portée, auquel s’ajoutent, pour les plus sensibles, des garde-fous qui limitent ou refusent certaines valeurs.

Cette page décrit le fonctionnement des liaisons Unity. La liste complète des types exposés figure dans la page [Liaisons disponibles](bindings-surface.mdx).

## Emplacement des classes de liaison [#where-the-binders-live]

| Emplacement | Espace de noms (dans `Assembly-CSharp.dll`) | Contenu |
| --- | --- | --- |
| CCK et jeu | `WasmScripting.Bindings.<Namespace>` (par exemple `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Une classe de liaison générée par type |
| CCK et jeu | `WasmScripting.Bindings.Manual` | Classes écrites à la main, `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK et jeu | `WasmScripting` | Classes de garde-fous |
| Jeu uniquement | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Imports de compatibilité avec Unity 2022, enregistrés dans les deux éditeurs de liens |

La classe `WasmScripting.Bindings.RegisterBindings`, dont l’en-tête indique qu’elle est générée automatiquement, appelle chaque classe de liaison. Le CCK en possède une copie pour exécuter les scripts en mode de test dans l’éditeur, tandis que le client utilise la copie intégrée au jeu.

## Modules d’importation et noms de fonctions [#import-modules-and-names]

Les modules d’importation WASM qui définissent les liaisons Unity portent le nom de l’espace de noms .NET correspondant.

| Module d’importation | Fonctions (éditeur de liens des mondes) |
| --- | --- |
| `UnityEngine` | Environ 5 200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Ces chiffres comptent les fonctions générées dans le build du jeu, y compris les [imports de compatibilité](#compatibility-imports). Les classes de liaison écrites à la main en ajoutent quelques-unes (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, etc.).

Le nom de chaque fonction suit le modèle `<Type>_<kind>_<Member>_<overload>`.

| Type de membre | Exemple | Signification |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Méthode de lecture d’une propriété |
| `set` | `Transform_set_position_1` | Méthode d’écriture d’une propriété |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Méthode dont le suffixe indique le numéro de surcharge |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructeur |

Pour les types imbriqués, un tiret bas sépare les noms qui composent la partie réservée au type, comme dans `ParticleSystem_MainModule_get_duration_1`. Les scripts utilisent directement l’API Unity habituelle, car l’environnement d’exécution du module invité que télécharge le CCK (module 0.0.86) assure la correspondance avec ces noms.

## Éditeurs de liens des mondes et des props [#two-linkers]

`BindingManager` construit les deux éditeurs de liens une seule fois par session.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` appelle uniquement `RegisterBindings.RegisterProp` et les classes de liaison communes écrites à la main. Pour les mondes, `WasmManager.WorldLinker` sert à résoudre les imports, alors que les avatars et les props partagent `WasmManager.PropLinker` (`WasmScriptingBridge`). Les scripts d’avatar disposent donc de la même API que les scripts de prop.

L’absence d’une fonction dans l’éditeur de liens n’empêche pas le chargement, car `WasmVM` remplace chaque import non résolu par une implémentation vide avant l’instanciation. Lorsqu’un script de prop appelle une fonction réservée aux mondes, l’appel ne lève donc aucune exception et renvoie `0`, `false`, une structure dont tous les champs sont à zéro ou une chaîne vide. Si le résultat attendu est un objet, la fonction renvoie la référence `0` à la place de l’objet demandé. Comme seul `-1` désigne la référence nulle, le module crée une enveloppe d’objet non nulle à partir de cette valeur. Dans le code partagé susceptible de s’exécuter dans un prop, vérifiez le type de contenu avant de faire appel à une fonction réservée aux mondes.

## Types réservés aux mondes [#world-only-types]

La méthode `BindProp` reste vide dans les classes de liaison de sept types : `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` et `AvatarBuilder`. Les liaisons écrites à la main pour `GraphicsBuffer.SetData` et `GetData` sont elles aussi réservées aux mondes. Comme la classe de liaison de compatibilité enregistre les mêmes fonctions dans les deux éditeurs de liens, deux membres de ces types sont de nouveau disponibles dans les props. Il s’agit de la surcharge de `Graphics.DrawMeshInstanced` à douze arguments (dont les trois derniers sont `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) et de `RenderParams.lightProbeProxyVolume`. Pour appeler cette surcharge de `DrawMeshInstanced` dans un prop, le maillage, le matériau, le bloc de propriétés, la caméra et le volume de la sonde doivent appartenir au prop ou être nuls. Tous les autres appels à `Graphics` et tous les constructeurs de `RenderParams` aboutissent à des implémentations vides dans les props.

## Membres réservés aux mondes [#world-only-members]

Certaines classes de liaison communes contiennent aussi des membres qui ne sont pas enregistrés dans l’éditeur de liens des props. Ces membres servent à créer des objets, à modifier l’état global ou à effectuer un rendu direct.

| Groupe | Membres |
| --- | --- |
| Création d’objets | `Object.Instantiate` (les quatre surcharges) et `GameObject.AddComponent` (liaisons écrites à la main, `BindWorldOnly`) |
| Création d’objets | Constructeurs de `GameObject`, `Material`, `Mesh`, `Texture2D` (toutes les surcharges sauf `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. La classe de liaison de compatibilité ajoute `new PhysicMaterial(...)` et le constructeur de `Texture2D` à huit arguments aux deux éditeurs de liens, ce qui permet de les utiliser dans les props. |
| Création d’objets | Méthodes de création et de gestion des objets temporaires, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| État global | Toutes les méthodes d’écriture de `RenderSettings` (brouillard, éclairage ambiant, skybox, soleil, reflets) |
| État global | `Shader.SetGlobal*` |
| État global | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| État global | `Time.timeScale`, `Random.InitState` |
| État global | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| État global | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| État global | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| État global | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Rendu direct | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` et les méthodes de la famille `AddCommandBuffer` / `RemoveCommandBuffer` |
| Rendu direct | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Rendu direct | `Texture2D.ReadPixels` |

Les scripts de tous les types de contenu peuvent lire ces propriétés, comme `RenderSettings.fogColor` ou `Time.timeScale`, dont l’écriture reste réservée aux mondes.

## Contrôles d’accès [#access-checks]

Avant de faire appel à Unity, chaque fonction générée résout les références qu’elle utilise, puis appelle `CheckAccess` selon le modèle suivant.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

L’éditeur de liens ayant déjà déterminé quelles fonctions sont accessibles au script, le contrôle ne prend plus le type de contenu en argument. Il porte sur les deux éléments suivants.

| Élément contrôlé | Valeurs |
| --- | --- |
| Portée de chaque référence utilisée par l’appel | `Self` (dans votre propre contenu), `ExternalContent` (le reste de la scène, y compris les objets de CVR) ou `None` (ressources de prefab, toujours inaccessibles) |
| Propriétaire du script en cours d’exécution | `Self` ou `Other` pour les props, `Any` pour les mondes |

Les classes de liaison générées appliquent un masque de portée qui dépend du type de membre appelé.

| Type de membre | Masque de portée | Effet |
| --- | --- | --- |
| Méthodes de lecture de propriété et méthodes en lecture seule | `Self` ou `ExternalContent` | Vous pouvez lire tout ce qui se trouve dans la scène, y compris les joueurs et les objets du jeu. Les ressources de prefab font exception. |
| Méthodes d’écriture de propriété et autres méthodes de modification | `Self` | Vous pouvez modifier uniquement les objets de votre propre contenu. Le contrôle s’applique aussi aux objets passés en argument. |
| Membres statiques | `Self` ou `Self` / `ExternalContent` | La portée de la cible est passée comme `Any`. Le contrôle de portée réussit toujours et seul le contrôle de propriétaire s’applique. |

Toutes les classes de liaison générées utilisent le masque de propriétaire `Any`. Dans ce build du jeu, `CVRScriptContext` ne reconnaît que `CVRSpawnable` (prop) et `CVRWorld` (monde), si bien que la racine d’un avatar reçoit le contexte de propriétaire `None`, que même le masque `Any` refuse. Tout appel Unity effectué par un script d’avatar échoue donc dès lors qu’il passe par `CheckAccess`. Consultez la page [Autorisations](../permissions.md).

Lorsque le contrôle échoue, le module invité lève une exception `WasmAccessDeniedException` accompagnée, par exemple, du message `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Si l’appel a lieu hors du thread principal, toute liaison lève également une exception `InvalidOperationException`.

### Objets renvoyés par les lancers de rayon et les tests de chevauchement [#objects-returned-by-raycasts-and-overlaps]

Les colliders renvoyés par `Physics.Raycast`, `OverlapSphere` ou les autres requêtes peuvent appartenir à un joueur, à un avatar, à un autre prop ou au jeu lui-même. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` attribue à chaque objet encore présent dans la scène la portée `Self` s’il appartient au contenu qui exécute le script, ou `ExternalContent` dans les autres cas, y compris pour les objets portant le tag `ABI_INTERNAL_OBJECT`. Dans le build actuel du jeu, la lecture des propriétés `transform`, `gameObject`, `parent` ou `position` d’un collider renvoyé par ces requêtes est donc autorisée. L’énumération du jeu prévoit aussi la portée `GameInternal`, qui n’est attribuée à aucun objet.

L’appel lève toutefois une exception si la référence a la portée `None` (ressource de prefab), si l’objet a été détruit depuis l’obtention de la référence (`WasmInvalidHandleException`, référence périmée) ou si un accesseur en écriture est appelé sur un objet dont la portée n’est pas `Self`. Avant de parcourir la hiérarchie de l’objet touché, appelez `WasmUtils.GetScopeContext(obj)` pour effectuer une vérification peu coûteuse qui permet d’éviter ces trois cas. Consultez le [Guide des scripts de props](../prop-scripting.md#raycasting-from-a-prop) pour le détail.

## Garde-fous [#guards]

Certaines liaisons font appel à des classes qui contrôlent les valeurs avant de les transmettre à Unity. Ces garde-fous sont `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` et `WasmScripting.WasmInputGate`. Le CCK dispose des mêmes classes dans son propre espace de noms `WasmScripting` (Assembly-CSharp.dll).

| Garde-fou | Règles appliquées |
| --- | --- |
| `WasmTextureGuards` | Les constructeurs de textures et `RenderTexture.GetTemporary` refusent toute dimension supérieure à 16 384 et toute texture de plus de 1 Gio. Créer une texture non initialisée (`createUninitialized: true`) lève une exception. Le jeu libère au déchargement du monde les textures temporaires que le script n’a pas libérées. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepte uniquement un identifiant fourni par `Shader.PropertyToID` pour un nom qui commence par `_CCK`, `_AudioTexture` ou `_Udon`. Le jeu réinitialise les variables globales modifiées au déchargement du monde. |
| `WasmGlobalStateGuards` | La norme de la gravité doit être finie et ne peut pas dépasser 1 000. La distance des ombres est bornée entre 0 et 10 000, et les seuils des cascades entre 0 et 1. Les indices de calque et de zone doivent être compris entre 0 et 31. Le jeu garde la trace des données, des liens et des paramètres d’agent du NavMesh ajoutés par les scripts. `RemoveSettings` supprime uniquement les paramètres créés par ce monde. |
| `WasmEngineGuards` | L’écriture dans `Light.cullingMask` exclut les calques 13 à 15 (masque `57344`). `AudioClip.Create` exige 1 à 8 canaux, une fréquence de 1 000 à 192 000 Hz et au plus 48 000 000 d’échantillons au total. `AudioSource.PlayClipAtPoint` et `GameObject.AddComponent<AudioSource>` envoient le son vers le groupe de mixage audio du monde. `Destroy` retire aussi l’objet de la liste des objets à nettoyer pour ce contenu. |
| `WasmInputGate` | Les lectures de `Input` renvoient `0`, `false` ou une chaîne vide lorsque CVR bloque les commandes, par exemple quand un menu a le focus. |

Lorsque le monde se décharge, `WasmGlobalStateGuards.RestoreAll` rétablit l’état global en remettant `Time.timeScale = 1` et la gravité à `(0, -9.81, 0)`. La méthode rétablit également tous les masques de collision des calques 2D, la distance et les seuils des cascades d’ombres, puis effectue le nettoyage des shaders, des textures et du NavMesh décrit ci-dessus.

## Imports de compatibilité [#compatibility-imports]

Le module WASM du CCK a été généré pour Unity 2022, tandis que le jeu tourne sous Unity 6, où plusieurs de ces membres ont changé de nom ou de signature. `RegisterBindings.RegisterWorld` et `RegisterBindings.RegisterProp` se terminent par un appel à `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`, qui peut remplacer les définitions déjà présentes dans les éditeurs de liens. Les mêmes 134 fonctions sont ainsi enregistrées dans les éditeurs de liens des mondes et des props. Cette classe de liaison est propre au jeu, où les builds public-scripting et public-nightly l’enregistrent tous les deux.

La plupart de ces fonctions traitent des imports qu’aucune classe de liaison d’Unity 6 ne définit et transmettent l’appel au membre renommé.

| Nom dans le module du CCK | Membre appelé par le jeu |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (également sur `Rigidbody2D`, `AreaEffector2D` et `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (constructeurs et toutes les propriétés) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (lecture seule) | `Physics2D.bounceThreshold` |

Les autres fonctions appellent le membre de même nom. Cela concerne `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` et `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` et `GetPhysicsShapePointCount`, ainsi que `Physics.BakeMesh` et les accesseurs en lecture de `Physics` et `Physics2D` pour `autoSyncTransforms`. Il en va de même pour les méthodes de lancer de `Physics2D` (`BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` et `LinecastNonAlloc`), quatre surcharges de `RaycastNonAlloc` et deux de `GetRayIntersectionNonAlloc`, ainsi que `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` et `valid`. S’y ajoutent les membres de `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` et `TMP_CharacterInfo`, ainsi que quelques surcharges (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, le constructeur de `Texture2D` à huit arguments et `BaseMeshEffect.ModifyMesh(Mesh)`). Les liaisons de `TMP_TextInfo.Clear` et `ClearLineInfo` se limitent au contrôle d’accès, sans effacer de données.

Neuf fonctions remplacent des liaisons générées, car la signature utilisée par le module diffère de celle du jeu. Il s’agit de `NavMeshLink.costModifier` (un entier dans le module, un nombre à virgule flottante dans Unity 6), des surcharges de `CommandBuffer` pour `EnableKeyword`, `DisableKeyword` et `SetKeyword` qui prennent un `GlobalKeyword`, ainsi que du constructeur de `GlobalKeyword` et de ses membres `Create`, `name` et `ToString`. Le module représente `GlobalKeyword` par une référence, que les liaisons de compatibilité acceptent sous cette forme.

Toutes les fonctions de compatibilité utilisent le masque de propriétaire `Any` et les masques de portée habituels. La plupart des accesseurs en lecture acceptent les cibles de portée `Self` ou `ExternalContent`, tandis que les accesseurs en écriture et les méthodes qui modifient leur cible exigent la portée `Self`. Certaines lectures exigent aussi `Self`. C’est le cas de `Object.GetInstanceID`, des accesseurs en lecture de `TMP_Asset` pour `hashCode`, `instanceID` et `materialHashCode`, ainsi que de `TMP_FontAsset.version` et `TMP_SpriteAsset.version`. Un appel à `GetInstanceID` sur un objet d’un autre joueur ou d’un autre prop lève donc une exception. Dans un avatar, toutes ces fonctions lèvent une exception, comme tout appel soumis à un contrôle d’accès.

## Pages associées [#related]

La page [Liaisons disponibles](bindings-surface.mdx) recense les types exposés en signalant ceux qui sont réservés aux mondes, tandis que la page [API non exposées](not-exposed.md) couvre les API dépourvues de liaison. Les règles de portée et de propriétaire sont détaillées dans la page [Autorisations](../permissions.md), et le module d’importation `CVR` est décrit dans la page [Fonctions hôtes de CVR](cvr-bindings.md).
