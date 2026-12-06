---
title: "Liaisons UnityEngine"
description: "Référence des types Unity que les modules UnityEngine, UnityEngine.AI et UnityEngine.UI exposent aux scripts Lua de ChilloutVR."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Les scripts Lua passent par trois modules pour la plupart de leurs opérations dans la scène. L’appel à `require("UnityEngine")` donne accès aux types de base de Unity, dont les structures mathématiques, les GameObjects et les types liés au rendu, à l’animation, à la physique, à l’audio et aux particules. Les types de navigation sont accessibles par `require("UnityEngine.AI")` et les composants uGUI par `require("UnityEngine.UI")`. Les membres exposés à Lua conservent le nom qu’ils portent dans Unity. Pour les modifier, il faut généralement que l’objet ciblé appartienne au même contenu que le script.

Le [catalogue des liaisons](./bindings) présente le rôle des enveloppes, dont les règles d’accès sont détaillées dans [Contexte et autorisations](./context-and-permissions). Comme la version actuelle du jeu utilise Unity 6, les enveloppes exposent des membres plus récents, dont `PhysicsMaterial` (qui remplace `PhysicMaterial`), `transformHandle`, `GetEntityId` et `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Les tableaux de ce module, le plus fourni des trois, résument chaque enveloppe en une ligne. Lorsqu’une classe d’enveloppe est nommée, elle fait foi pour la liste complète des membres dans cette version du jeu.

### Structures de base pour le calcul et la géométrie [#core-math--geometry-structs]

Le module expose ces structures sous la forme `_LUASTRUCT_Scripted<Name>`. Elles se transmettent par valeur et disposent de constructeurs propres au module, comme `UnityEngine.NewVector3(x, y, z)` et `UnityEngine.NewQuaternion(...)`.

| Type exposé | Membres |
| --- | --- |
| `Vector2` | `x`, `y`, opérations arithmétiques, produit scalaire, interpolation linéaire et norme. Voir `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Vecteur 2D à composantes entières. |
| `Vector3` | `x`, `y`, `z` et les opérations vectorielles (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Vecteur 3D à composantes entières. |
| `Vector4` | `x`, `y`, `z`, `w`, interpolation linéaire, projection, produit scalaire et distance. |
| `Quaternion` | `x`, `y`, `z`, `w`, ainsi que `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` et `RotateTowards`. |
| `Matrix4x4` | Opérations de base sur les matrices 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, ainsi que `Lerp`, `HSVToRGB` et `RGBToHSV`. |
| `Color32` | Couleur codée sur un octet par canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectangle à coordonnées entières. |
| `RectOffset` | Marges à gauche, à droite, en haut et en bas. |
| `Bounds` | Boîte englobante alignée sur les axes (`center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`). |
| `BoundsInt` | Boîte englobante alignée sur les axes, à coordonnées entières. |
| `BoneWeight` | Tuple de poids d’os pour un maillage déformé par un squelette. |
| `BoundingSphere` | Centre et rayon. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Point de contact lors d’une collision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structures de paramètres des articulations physiques. |
| `ArticulationDrive` | Paramètres du moteur d’articulation d’un corps articulé. |
| `SphericalHarmonicsL2` | Coefficients de la sonde d’éclairage ambiant. |
| `WheelHit` | Données de contact du collider de roue avec le sol. |
| `LayerMask` | Fonctions de manipulation des masques de calques. |

### Fonctions utilitaires statiques [#static-helpers]

Ces fonctions sont accessibles depuis l’instance unique du module, comme dans l’appel `UnityEngine.Mathf.Sin(x)`.

| Type exposé | Membres |
| --- | --- |
| `Mathf` | Tous les membres statiques de `Mathf` dans Unity, dont `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` et `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Voir `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Fonctions de copie de texture et de dessin. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Active ou désactive l’optimisation des Transform d’un humanoïde. |
| `AudioRenderer`, `AudioSettings` | Paramètres de lecture audio. |
| `RenderSettings` | Skybox, éclairage ambiant et brouillard. |
| `Compass` | Boussole pour appareils mobiles. Elle est accessible depuis Lua, mais peut rester sans effet sur ordinateur. |

### Hiérarchie des GameObjects, composants et Transform [#gameobject-tree-components-transforms]

| Type exposé | Principaux membres |
| --- | --- |
| `UnityEngine.Object` | Classe de base de tous les objets Unity. Expose `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (avec contrôle d’accès) et la comparaison d’égalité. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. La recherche de composants passe par les [fonctions communes de recherche de composants](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, parcours des enfants, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` et `TransformDirection`. Voir `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Ajoute `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` et `GetLocalCorners`. Voir `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Membres des classes de base, principalement `gameObject`, `transform`, `enabled` et la comparaison d’égalité. |

### Rendu et maillages [#rendering--mesh]

| Type exposé | Notes |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` et `shadowCastingMode`. Écrire dans `material` remplace le matériau. Cette écriture est limitée à la portée `SELF`. Voir `_LUAINSTANCE_ScriptedMeshRenderer` et `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` à `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` et `Clear`. Voir `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Types de base pour les textures. Exposent `width`, `height`, `format`, `filterMode` et `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) est disponible depuis la version actuelle du jeu. `Texture2D` ajoute `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` et `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Consultez `_LUAINSTANCE_ScriptedCamera` pour la liste complète des membres, dont `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` et `ViewportToWorldPoint`, ainsi que de nombreuses propriétés du pipeline de rendu en lecture seule. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Structure de paramètres d’exclusion du rendu. |

### Animation [#animation]

| Type exposé | Notes |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Composant d’animation hérité (lecture, fondu enchaîné, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | État d’animation hérité. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ressources de contrôleur d’Animator. Le contrôleur de remplacement propose l’indexeur `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Ressource d’avatar humanoïde et masque d’avatar. |
| `Motion` | Classe de base des mouvements d’un arbre de mélange. |

Les méthodes de consultation de l’Animator renvoient des valeurs de types `AnimatorClipInfo`, `AnimatorStateInfo` ou `AnimatorTransitionInfo`. Ces trois structures sont des types valeur et disposent elles aussi d’une enveloppe.

### Physique [#physics]

| Type exposé | Notes |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Enveloppe des articulations de Physics-X. Expose les paramètres des moteurs et des liaisons, ainsi que `linearVelocity` et `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` et des champs de dimensions propres à chaque type (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Membres standard des articulations physiques (`connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`), avec un moteur par axe. |
| `Collision`, `Collision2D` | Données de collision (`relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`). |
| `Cloth` | Composant de simulation de tissu. |
| `ConstantForce`, `ConstantForce2D` | Applique une force constante. |
| `PhysicsMaterial2D` | Matériau physique 2D. |
| `PhysicsUpdateBehaviour2D` | Classe de base des effecteurs 2D. |

### Physique 2D [#physics-2d]

| Type exposé | Notes |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Classes de base des articulations 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effecteurs de champ en 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders 2D. Exposent `size`, `radius`, `edgeRadius`, `usedByComposite` et des fonctions de recherche de contacts. |

### Audio [#audio]

| Type exposé | Notes |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Préréglage de réverbération pour une zone. |
| `AudioBehaviour` | Classe de base. |

### Particules [#particles]

L’enveloppe de `ParticleSystem` expose les structures imbriquées `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` et `VelocityOverLifetimeModule`. Chaque structure correspond au module Unity du même nom, dont elle expose les réglages d’activation et les courbes d’animation. La liste complète des membres figure dans `_LUAINSTANCE_ScriptedParticleSystem`.

### Scènes, ressources et autres types [#misc--scene--assets]

| Type exposé | Notes |
| --- | --- |
| `Scene` | Structure de scène. Expose `name`, `path`, `buildIndex`, `rootCount` et `GetRootGameObjects`. |
| `TextMesh` | Texte 3D hérité. Expose `text`, `font`, `fontSize`, `color` et `alignment`. |
| `BillboardAsset` | Billboard pour les arbres ou les imposteurs. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type exposé | Description |
| --- | --- |
| `NavMesh` | Membres statiques pour interroger le maillage de navigation (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) et gérer ses liens (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Vous y accédez via `UnityEngineAI.NavMesh.*`. Voir `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Composant d’agent de navigation. Expose `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` et `pathStatus`. Voir `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Ressource de maillage de navigation précalculé. |
| `NavMeshHit` | Structure renvoyée par `SamplePosition` ou `Raycast`. Contient `position`, `normal`, `distance`, `mask` et `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type exposé | Description |
| --- | --- |
| `UIBehaviour` | Classe de base uGUI avec `IsActive` et `IsDestroyed`. |
| `AnimationTriggers` | Noms des déclencheurs d’animation de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Classe de base des effets qui modifient le maillage d’un élément d’interface. |
| `BaseRaycaster` | Classe de base pour le lancer de rayon dans l’interface. |
| `Button` | Événement `onClick`, propriété `interactable`, transition et `OnSubmit`. Voir `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Structure de style du texte (`font`, `fontSize`, `fontStyle`, `alignment`). |
| `Graphic` | Classe de base des éléments graphiques de l’interface. Expose `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` et `SetLayoutDirty`. |
| `GraphicRaycaster` | Lancer de rayon dans un Canvas. Expose `ignoreReversedGraphics` et `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Option `maskable` pour les éléments graphiques enfants. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Classe de base des éléments d’interface sélectionnables. Expose `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` et `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
