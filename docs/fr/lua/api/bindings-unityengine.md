---
title: "Liaisons UnityEngine"
description: "Types Unity accessibles en Lua dans ChilloutVR via les modules UnityEngine, UnityEngine.AI et UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

La plupart des opérations d’un script dans la scène passent par ces trois modules. L’appel à `require("UnityEngine")` expose les principaux types Unity (structures mathématiques, GameObjects, rendu, animation, physique, audio et particules), `require("UnityEngine.AI")` expose les types liés à la navigation et `require("UnityEngine.UI")` les composants uGUI. Les membres gardent leur nom dans Unity, dont la documentation décrit le fonctionnement. Un script peut lire les membres de tout objet auquel il a accès, mais les méthodes d’écriture et la plupart des méthodes qui modifient un objet fonctionnent uniquement sur les objets appartenant au même contenu que le script (voir les exceptions dans [Contexte et autorisations](./context-and-permissions#reading-and-changing-objects)).

Seule une partie des membres de chaque type Unity est accessible. Les tableaux présentent les membres les plus couramment utilisés dans les scripts, sans recenser toutes les surcharges. L’utilisation d’un membre inaccessible provoque une erreur. Le jeu utilise Unity 6. Lua dispose donc des noms de cette version, comme `Rigidbody.linearVelocity`, `linearDamping` et `angularDamping` (les anciens noms `velocity`, `drag` et `angularDrag` fonctionnent encore comme alias), ainsi que de membres plus récents comme `GetEntityId` et `Time.timeAsRational`. Le [catalogue des liaisons](./bindings) explique le fonctionnement des valeurs, des opérateurs et des constructeurs. La page [Contexte et autorisations](./context-and-permissions) détaille les règles d’accès.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Ce module est le plus fourni des trois. Chaque ligne présente les principaux membres d’un type. Quatre types sont réservés aux scripts de monde : `Mesh`, `MeshFilter`, `CharacterController` et `RenderSettings`. Toute utilisation de ces types dans un script d’avatar ou de prop provoque une erreur.

### Structures de base pour le calcul et la géométrie [#core-math--geometry-structs]

Il s’agit de types valeur, dont la lecture renvoie une copie. Pour en créer, appelez directement le type, comme dans `UnityEngine.Vector3(x, y, z)`, ou la fonction correspondante, comme `UnityEngine.NewVector3(x, y, z)` et `UnityEngine.NewQuaternion(x, y, z, w)`.

| Type | Membres |
| --- | --- |
| `Vector2` | `x`, `y`, opérations arithmétiques, produit scalaire, interpolation linéaire et norme. |
| `Vector2Int` | Vecteur 2D à composantes entières. |
| `Vector3` | `x`, `y`, `z`, ensemble complet des opérations mathématiques (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Vecteur 3D à composantes entières. |
| `Vector4` | `x`, `y`, `z`, `w`, interpolation linéaire, projection, produit scalaire et distance. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Opérations élémentaires sur les matrices 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Couleur sur un octet par canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectangle à coordonnées entières. |
| `RectOffset` | Marges à gauche, à droite, en haut et en bas. |
| `Bounds` | Boîte englobante alignée sur les axes : `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Boîte englobante alignée sur les axes, à coordonnées entières. |
| `BoneWeight` | Ensemble de poids d’os pour la déformation d’un maillage par le squelette. |
| `BoundingSphere` | Centre et rayon. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Point de contact lors d’une collision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structures de paramètres des articulations physiques. |
| `ArticulationDrive` | Paramètres des moteurs d’un corps articulé. |
| `SphericalHarmonicsL2` | Coefficients de la sonde d’éclairage ambiant. |
| `WheelHit` | Données de contact du collider d’une roue avec le sol. |
| `LayerMask` | Fonctions de manipulation des masques de calques. |

### Fonctions utilitaires statiques [#static-helpers]

Ces fonctions sont accessibles via l’instance unique du module, par exemple avec `UnityEngine.Mathf.Sin(x)`.

| Type | Membres |
| --- | --- |
| `Mathf` | Tous les membres statiques de `Mathf` dans Unity : `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`, etc. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` fonctionne uniquement dans les scripts de monde. Avec une position et une direction, `Raycast` prend les arguments `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` et renvoie un booléen indiquant si le rayon a touché un objet, ainsi que le `RaycastHit`. |
| `Graphics` | Fonctions de copie de texture et de dessin. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Activation ou désactivation de l’optimisation des Transform d’un humanoïde. |
| `AudioRenderer`, `AudioSettings` | Paramètres de lecture audio. |
| `RenderSettings` | Réservé aux scripts de monde. `skybox`, éclairage ambiant (`ambientLight`, `ambientMode` et propriétés associées), brouillard (`fog`, `fogColor`, `fogDensity` et propriétés associées). |
| `Compass` | Boussole pour appareils mobiles. Accessible en Lua, mais peut rester sans effet sur ordinateur. |

### Hiérarchie des GameObjects, composants et Transform [#gameobject-tree-components-transforms]

| Type | Principaux membres |
| --- | --- |
| `UnityEngine.Object` | Classe de base de tous les objets Unity : `name`, `GetInstanceID`, `GetEntityId`, `ToString` et comparaison d’égalité. La méthode `Destroy` est absente. Masquez les objets avec `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. La méthode `AddComponent` est absente. Les recherches de composants prennent un nom de type, voir les [fonctions de recherche de composants](./bindings#component-helpers). `UnityEngine.GameObject(name)` crée un objet. `Instantiate` et `CreatePrimitive` sont réservées aux scripts de monde. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Ajoute `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Membres des classes de base, principalement `gameObject`, `transform`, `enabled` et la comparaison d’égalité. |

### Rendu et maillages [#rendering--mesh]

| Type | Remarques |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` ajoute `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` et `bones`. Un script peut modifier un matériau uniquement sur les renderers appartenant au même contenu que lui. |
| `Mesh` | Réservé aux scripts de monde. `vertices`, `normals`, `tangents`, `uv` à `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Créez un maillage avec `UnityEngine.Mesh()`. L’exemple de [génération de maillage en jeu](../examples/runtime-mesh-gen) construit un cube. |
| `MeshFilter` | Réservé aux scripts de monde. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. La création de matériaux depuis Lua est impossible. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` ajoute `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` et `Apply`. Seuls les types `Cubemap` et `CubemapArray` peuvent être instanciés depuis Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint`, ainsi que de nombreuses propriétés de rendu en lecture seule. `GetSkyboxMaterial` fonctionne uniquement dans les scripts de monde. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Structure de paramètres de l’exclusion d’objets du rendu. |

### Animation [#animation]

| Type | Remarques |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Composant d’animation hérité (lecture, fondu enchaîné, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | État d’animation hérité. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ressources de contrôleurs d’animation. Le contrôleur de remplacement d’animations dispose de l’indexeur `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Ressource d’Avatar humanoïde et masque d’avatar. |
| `Motion` | Type de base des mouvements d’un arbre de mélange. |

Les structures `AnimatorClipInfo`, `AnimatorStateInfo` et `AnimatorTransitionInfo` disposent elles aussi de liaisons. Il s’agit des types valeur renvoyés par les méthodes de consultation de l’Animator.

### Physique [#physics]

| Type | Remarques |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Corps articulé : réglages des moteurs et des articulations, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, champs de dimensions propres à chaque type (`size`, `radius`, `center`, `height`). `CharacterController` est réservé aux scripts de monde. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Membres standard des articulations physiques : `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, moteur par axe. |
| `Collision`, `Collision2D` | Données de collision : `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Composant de simulation de tissu. |
| `ConstantForce`, `ConstantForce2D` | Application d’une force constante. |
| `PhysicsMaterial2D` | Matériau physique 2D. |
| `PhysicsUpdateBehaviour2D` | Type de base des effecteurs 2D. |

### Physique 2D [#physics-2d]

| Type | Remarques |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Types de base des articulations 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effecteurs de champ en 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders 2D : `size`, `radius`, `edgeRadius`, fonctions de recherche de contacts. |

### Audio [#audio]

| Type | Remarques |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Membres du composant lui-même (`enabled`, `velocityUpdateMode`). Le volume global de l’écoute audio est inaccessible. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Préréglage de réverbération d’une zone. |
| `AudioBehaviour` | Classe de base. |

### Particules [#particles]

Les types suivants sont associés à `ParticleSystem` dans le module : `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Chacun correspond au module Unity du même nom et expose ses réglages d’activation et ses courbes.

### Scènes, ressources et autres types [#misc--scene--assets]

| Type | Remarques |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Texte 3D hérité : `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard pour les arbres ou les imposteurs. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type | Description |
| --- | --- |
| `NavMesh` | Requêtes sur le maillage de navigation : `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames`, ainsi que les fonctions de gestion des liens (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Accessibles via `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Composant d’agent de navigation : `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Ressource contenant un maillage de navigation précalculé. |
| `NavMeshHit` | Structure renvoyée par `SamplePosition` ou `Raycast` : `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type | Description |
| --- | --- |
| `UIBehaviour` | Classe de base uGUI, avec `IsActive` et `IsDestroyed`. |
| `AnimationTriggers` | Noms des déclencheurs d’animation de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Classe de base des effets d’interface qui modifient le maillage. |
| `BaseRaycaster` | Classe de base des composants de lancer de rayon dans l’interface. |
| `Button` | `interactable`, transition, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Structure de style du texte : `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Classe de base des éléments graphiques affichables de l’interface : `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Lancer de rayon dans un Canvas : `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Indicateur `maskable` pour les éléments graphiques enfants. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Classe de base des éléments d’interface sélectionnables : `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Les propriétés d’événement uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) sont inutilisables en Lua. Le jeu n’expose aucun équivalent Lua de ces objets d’événement, dont la lecture provoque une erreur et auxquels un script ne peut pas ajouter de gestionnaires. Lisez plutôt `value`, `isOn` ou `text` dans `Update`. Pour un élément sur lequel le joueur clique, utilisez un composant [CVR Interactable](/cck/components/cvr-interactable) avec une action Lua Function Call.
