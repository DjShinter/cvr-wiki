---
title: API UnityEngine disponible
description: Comment le jeu génère et nomme les liaisons Unity et TMPro, lesquelles sont réservées aux scripts de monde et comment les contrôles d’accès et les garde-fous les limitent.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Quand votre script utilise un type Unity, l’appel passe par une classe de liaison générée. Chaque type exposé possède une classe `<Type>Links` dotée des méthodes `BindWorld` et `BindProp` pour l’enregistrement dans deux éditeurs de liens distincts. Les scripts de monde ont accès à environ 6 970 fonctions Unity, contre environ 6 640 pour les scripts d’avatar et de prop. La création d’objets, la modification de l’état global, le calcul sur GPU et le rendu direct sont réservés aux mondes. Chaque appel est soumis à un contrôle de portée. Les appels les plus sensibles passent aussi par des garde-fous qui bornent ou refusent certaines valeurs.

La page [Liaisons disponibles](bindings-surface.mdx) répertorie tous les types exposés. Vous trouverez ici le détail du fonctionnement des liaisons.

## Emplacement des classes de liaison

| Emplacement | Espace de noms (dans `Assembly-CSharp.dll`) | Contenu |
| --- | --- | --- |
| CCK et jeu | `WasmScripting.Bindings.<Namespace>` (par exemple `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Une classe de liaison générée par type |
| CCK et jeu | `WasmScripting.Bindings.Manual` | Classes écrites à la main, `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK et jeu | `WasmScripting` | Classes de garde-fous |
| Jeu uniquement, branche public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Imports de compatibilité avec Unity 2022, absents des liaisons enregistrées dans la version public-scripting |

`WasmScripting.Bindings.RegisterBindings` appelle chaque classe de liaison et son en-tête indique qu’il est généré automatiquement. Le CCK dispose de sa propre copie pour exécuter les scripts en mode de test dans l’éditeur. Le client utilise celle du jeu.

## Modules et noms d’import

Les liaisons Unity sont définies dans des modules d’importation WASM qui reprennent le nom de leur espace de noms .NET.

| Module d’importation | Fonctions (éditeur de liens des mondes) |
| --- | --- |
| `UnityEngine` | Environ 5 110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Ces nombres correspondent aux fonctions générées dans la version du jeu. Les classes de liaison écrites à la main en ajoutent quelques-unes (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, etc.).

Les noms des fonctions suivent le modèle `<Type>_<kind>_<Member>_<overload>`.

| Type de membre | Exemple | Signification |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Méthode de lecture d’une propriété |
| `set` | `Transform_set_position_1` | Méthode d’écriture d’une propriété |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Méthode dont le suffixe indique le numéro de surcharge |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructeur |

Pour les types imbriqués, un tiret bas sépare les noms dans la partie réservée au type (`ParticleSystem_MainModule_get_duration_1`). Vous pouvez utiliser l’API Unity habituelle. L’environnement d’exécution du module invité que télécharge le CCK (module 0.0.86) se charge de faire le lien avec ces noms.

## Deux éditeurs de liens

`BindingManager` crée les éditeurs de liens une fois par session.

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

`BindProp` appelle uniquement `RegisterBindings.RegisterProp` et les classes de liaison communes écrites à la main. Les mondes utilisent `WasmManager.WorldLinker`. Les avatars et les props utilisent tous deux `WasmManager.PropLinker`. C’est `WasmScriptingBridge` qui choisit l’éditeur de liens. Un script d’avatar voit donc exactement la même API qu’un script de prop.

L’absence d’une fonction dans l’éditeur de liens n’empêche pas le chargement. Avant l’instanciation, `WasmVM` remplace chaque import non résolu par une implémentation vide qui renvoie des valeurs à zéro. Si un script de prop appelle une fonction réservée aux mondes, il reçoit `0`, `false`, une structure dont les champs sont à zéro ou une chaîne vide, sans exception. Lorsqu’un appel doit renvoyer un objet, il renvoie la référence `0`. Comme seul `-1` représente la référence nulle, le module crée une enveloppe d’objet non nulle qui ne désigne pas l’objet demandé. Si vous partagez du code susceptible de s’exécuter dans un prop, vérifiez le type de contenu avant de vous appuyer sur un appel réservé aux mondes.

## Types réservés aux mondes

Sept classes de liaison ont une méthode `BindProp` vide. Elles correspondent à `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` et `AvatarBuilder`. Les liaisons écrites à la main pour `GraphicsBuffer.SetData` et `GetData` sont aussi réservées aux mondes. Dans les anciennes versions, la classe de liaison de compatibilité avec Unity 2022 rendait deux membres accessibles aux props. Il s’agissait de la surcharge à douze arguments de `Graphics.DrawMeshInstanced` (celle qui se termine par `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) et de `RenderParams.lightProbeProxyVolume`. La version actuelle du jeu a cessé d’enregistrer cette classe. Ces deux membres n’ont donc plus de liaison et tous les appels à `Graphics` passent par des implémentations vides dans les props.

## Membres réservés aux mondes

Même dans les classes de liaison communes, certains membres sont absents de l’éditeur de liens des props. Ils concernent la création d’objets, l’état global et le rendu direct.

| Groupe | Membres |
| --- | --- |
| Création d’objets | `Object.Instantiate` (les quatre surcharges) et `GameObject.AddComponent` (liaisons écrites à la main, `BindWorldOnly`) |
| Création d’objets | Constructeurs de `GameObject`, `Material`, `Mesh`, `Texture2D` (toutes les surcharges), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. La classe de liaison de compatibilité exposait `new PhysicMaterial(...)` aux props. La version actuelle du jeu ne l’expose plus à aucun type de contenu. |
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

Vous pouvez lire ces propriétés (par exemple `RenderSettings.fogColor` ou `Time.timeScale`) depuis n’importe quel type de contenu. Seule l’écriture est réservée aux mondes.

## Contrôles d’accès

Chaque fonction générée résout ses références et appelle `CheckAccess` avant d’accéder à Unity, comme dans cet exemple.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

L’éditeur de liens détermine déjà les fonctions que le script peut appeler. Le contrôle n’a donc plus besoin du type de contenu. Il vérifie deux éléments.

| Élément contrôlé | Valeurs |
| --- | --- |
| Portée de chaque référence utilisée par l’appel | `Self` (dans votre propre contenu), `ExternalContent` (le reste de la scène, y compris les objets de CVR) ou `None` (ressources de prefab, toujours inaccessibles) |
| Propriétaire du script en cours d’exécution | `Self` ou `Other` pour les props, `Any` pour les mondes |

Les classes de liaison générées utilisent les masques suivants.

| Type de membre | Masque de portée | Effet |
| --- | --- | --- |
| Méthodes de lecture de propriété et méthodes en lecture seule | `Self` ou `ExternalContent` | Vous pouvez lire tout ce qui se trouve dans la scène, y compris les joueurs et les objets du jeu. Les ressources de prefab font exception. |
| Méthodes d’écriture de propriété et autres méthodes de modification | `Self` | Vous pouvez modifier uniquement les objets de votre propre contenu. Le contrôle s’applique aussi aux objets passés en argument. |
| Membres statiques | `Self` ou `Self` / `ExternalContent` | La portée de la cible est passée comme `Any`. Le contrôle de portée réussit toujours et seul le contrôle de propriétaire s’applique. |

Toutes les classes de liaison générées utilisent le masque de propriétaire `Any`. Dans cette version du jeu, `CVRScriptContext` reconnaît uniquement `CVRSpawnable` (prop) et `CVRWorld` (monde). Une racine d’avatar reçoit donc le contexte de propriétaire `None`, qui échoue même avec le masque `Any`. Les scripts d’avatar se voient ainsi refuser tout appel Unity qui exécute `CheckAccess`. Consultez la page [Autorisations](../permissions.md).

Si le contrôle échoue, le module invité lève `WasmAccessDeniedException` avec un message comme `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Toute liaison appelée hors du thread principal lève aussi `InvalidOperationException`.

### Objets renvoyés par les lancers de rayon et les tests de chevauchement

`Physics.Raycast`, `OverlapSphere` et les autres requêtes peuvent renvoyer des colliders appartenant à des joueurs, des avatars, d’autres props ou au jeu lui-même. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` attribue à chaque objet de la scène qui existe encore la portée `Self` (votre contenu) ou `ExternalContent` (tout le reste, y compris les objets portant le tag `ABI_INTERNAL_OBJECT`). Dans la version actuelle du jeu, la lecture de `transform`, `gameObject`, `parent` ou `position` sur un tel collider passe donc le contrôle. L’énumération du jeu déclare aussi `GameInternal`, une valeur qui n’est jamais attribuée.

Un appel lève une exception dans trois cas. La référence a la portée `None` (ressource de prefab), l’objet a été détruit depuis que vous avez obtenu la référence (`WasmInvalidHandleException`, référence périmée), ou vous appelez sur l’objet une méthode d’écriture, qui exige la portée `Self`. Vérifiez `WasmUtils.GetScopeContext(obj)` avant de parcourir la hiérarchie de l’objet touché pour éviter ces trois cas. Consultez le [Guide des scripts de props](../prop-scripting.md#raycasting-from-a-prop).

## Garde-fous

Certaines liaisons passent par des classes de garde-fous avant d’appeler Unity. Il s’agit de `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` et `WasmScripting.WasmInputGate`. Le CCK en possède une copie dans son espace de noms `WasmScripting` (Assembly-CSharp.dll).

| Garde-fou | Règles appliquées |
| --- | --- |
| `WasmTextureGuards` | Les constructeurs de textures et `RenderTexture.GetTemporary` refusent toute dimension supérieure à 16 384 et toute texture de plus de 1 Gio. Créer une texture non initialisée (`createUninitialized: true`) lève une exception. Le jeu libère au déchargement du monde les textures temporaires que le script n’a pas libérées. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepte uniquement un identifiant fourni par `Shader.PropertyToID` pour un nom qui commence par `_CCK`, `_AudioTexture` ou `_Udon`. Le jeu réinitialise les variables globales modifiées au déchargement du monde. |
| `WasmGlobalStateGuards` | La norme de la gravité doit être finie et ne peut pas dépasser 1 000. La distance des ombres est bornée entre 0 et 10 000, et les seuils des cascades entre 0 et 1. Les indices de calque et de zone doivent être compris entre 0 et 31. Le jeu garde la trace des données, des liens et des paramètres d’agent du NavMesh ajoutés par les scripts. `RemoveSettings` supprime uniquement les paramètres créés par ce monde. |
| `WasmEngineGuards` | L’écriture dans `Light.cullingMask` exclut les calques 13 à 15 (masque `57344`). `AudioClip.Create` exige 1 à 8 canaux, une fréquence de 1 000 à 192 000 Hz et au plus 48 000 000 d’échantillons au total. `AudioSource.PlayClipAtPoint` et `GameObject.AddComponent<AudioSource>` envoient le son vers le groupe de mixage audio du monde. `Destroy` retire aussi l’objet de la liste des objets à nettoyer pour ce contenu. |
| `WasmInputGate` | Les lectures de `Input` renvoient `0`, `false` ou une chaîne vide lorsque CVR bloque les commandes, par exemple quand un menu a le focus. |

Au déchargement du monde, `WasmGlobalStateGuards.RestoreAll` rétablit l’état global. Il remet `Time.timeScale = 1` et la gravité à `(0, -9.81, 0)`, rétablit tous les masques de collision des calques 2D, la distance des ombres et les cascades, puis effectue le nettoyage des shaders, des textures et du NavMesh décrit ci-dessus.

## Imports de compatibilité

Les anciennes versions du jeu appelaient `Legacy2022Links.Register` à la fin de `RegisterWorld` et de `RegisterProp`, en autorisant le remplacement de définitions déjà présentes dans l’éditeur de liens. Cette méthode définissait environ 130 noms d’import issus de l’ancienne classe de liaison Unity 2022 pour que les modules compilés avec l’ancienne API continuent à se charger. Elle couvrait les noms `PhysicMaterial_*` (Unity 6 appelle ce type `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, d’anciens membres de `Physics2D` et de `Rigidbody2D` et plusieurs membres de `TMP_Text`. Cette classe de liaison n’a existé que dans le jeu.

La version public-scripting documentée ici a cessé de l’enregistrer. La branche public-nightly l’enregistre encore. Le module WASM du CCK importe toujours ces noms, que le jeu remplace par des implémentations vides. Un script qui en utilise un compile et se charge, puis l’appel reste sans effet et renvoie une valeur par défaut. La page [API non exposées](not-exposed.md#unity-2022-names-the-game-no-longer-binds) présente la liste et les solutions de remplacement.

## Voir aussi

La page [Liaisons disponibles](bindings-surface.mdx) répertorie chaque type exposé et indique ceux qui sont réservés aux mondes. La page [API non exposées](not-exposed.md) présente les API sans liaison. La page [Autorisations](../permissions.md) détaille les règles de portée et de propriétaire, et la page [Fonctions hôtes de CVR](cvr-bindings.md) documente le module d’importation `CVR`.
