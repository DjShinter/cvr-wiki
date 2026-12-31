---
title: "UnityEngine Bindings"
description: "Unity types reachable from ChilloutVR Lua through the UnityEngine, UnityEngine.AI and UnityEngine.UI modules."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
---

Most of what a script does in the scene goes through these three modules. `require("UnityEngine")` gives you the core Unity types (math structs, GameObjects, rendering, animation, physics, audio, particles), `require("UnityEngine.AI")` gives you the navigation types, and `require("UnityEngine.UI")` gives you the uGUI components. Members keep Unity's names, so Unity's own documentation tells you what they do. You can read members of any object you can reach, but setters, and most methods that change something, only work on objects inside your own content ([Context & Permissions](./context-and-permissions#reading-and-changing-objects) lists the exceptions).

Only part of each Unity type is available. The tables name the members most scripts need, not every overload; a member that isn't available raises an error when you use it. The game runs Unity 6, so Lua has Unity 6 names such as `Rigidbody.linearVelocity`, `linearDamping` and `angularDamping` (the old `velocity`, `drag` and `angularDrag` still work as aliases), plus newer members such as `GetEntityId` and `Time.timeAsRational`. The [Bindings Catalog](./bindings) explains how values, operators and constructors work, and [Context & Permissions](./context-and-permissions) has the access rules.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

This is the largest module, so each row summarises a type instead of listing every member. Four types only work in world scripts: `Mesh`, `MeshFilter`, `CharacterController` and `RenderSettings`. In an avatar or prop script every use of them raises an error.

### Core math & geometry (structs)

These are values: reading one gives you a copy. Create them by calling the type, as in `UnityEngine.Vector3(x, y, z)`, or with the matching function such as `UnityEngine.NewVector3(x, y, z)` and `UnityEngine.NewQuaternion(x, y, z, w)`.

| Type | Members |
| --- | --- |
| `Vector2` | `x`, `y`; arithmetic, dot, lerp, magnitude. |
| `Vector2Int` | Integer 2D vector. |
| `Vector3` | `x`, `y`, `z`; full math surface (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Integer 3D vector. |
| `Vector4` | `x`, `y`, `z`, `w`; lerp/project/dot/distance. |
| `Quaternion` | `x`, `y`, `z`, `w`; `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | 4x4 matrix primitives. |
| `Color` | `r`, `g`, `b`, `a`; `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Byte-channel color. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Integer rect. |
| `RectOffset` | Left/right/top/bottom margins. |
| `Bounds` | Axis-aligned bounding box: `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Integer AABB. |
| `BoneWeight` | Skinned-mesh bone weight tuple. |
| `BoundingSphere` | Center and radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Collision contact (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Physics joint parameter structs. |
| `ArticulationDrive` | Articulation-body drive parameters. |
| `SphericalHarmonicsL2` | Ambient probe coefficients. |
| `WheelHit` | Wheel-collider ground contact sample. |
| `LayerMask` | Layer bitmask helpers. |

### Static helpers

You reach these through the module singleton, for example `UnityEngine.Mathf.Sin(x)`.

| Type | Members |
| --- | --- |
| `Mathf` | All Unity `Mathf` statics: `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`, etc. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` only works in world scripts. With a position and direction, `Raycast` takes `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` and returns the hit flag and the `RaycastHit`. |
| `Graphics` | Blit/draw helpers. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimize or deoptimize humanoid transforms. |
| `AudioRenderer`, `AudioSettings` | Playback settings. |
| `RenderSettings` | World scripts only. `skybox`, ambient light (`ambientLight`, `ambientMode` and related), fog (`fog`, `fogColor`, `fogDensity` and related). |
| `Compass` | Mobile compass. It is exposed, but may do nothing on desktop. |

### GameObject tree, components, transforms

| Type | Members (summary) |
| --- | --- |
| `UnityEngine.Object` | Base of all Unity objects: `name`, `GetInstanceID`, `GetEntityId`, `ToString`, equality. There is no `Destroy`, so hide objects with `SetActive(false)` instead. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. There is no `AddComponent`. Component lookups take a type name, see [component helpers](./bindings#component-helpers). `UnityEngine.GameObject(name)` creates an object; `Instantiate` and `CreatePrimitive` only work in world scripts. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Adds `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Base class surfaces, mostly `gameObject`, `transform`, `enabled` and equality. |

### Rendering & mesh

| Type | Notes |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` adds `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` and `bones`. Changing a material only works on renderers in your own content. |
| `Mesh` | World scripts only. `vertices`, `normals`, `tangents`, `uv` to `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Create one with `UnityEngine.Mesh()`; the [Runtime Mesh Generation](../examples/runtime-mesh-gen) example builds a cube. |
| `MeshFilter` | World scripts only. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Materials can't be created from Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` adds `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` and `Apply`. Only `Cubemap` and `CubemapArray` can be created from Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint`, and many read-only rendering properties. `GetSkyboxMaterial` only works in world scripts. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Culling pipeline parameter struct. |

### Animation

| Type | Notes |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Legacy animation component (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Legacy animation state. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator controller assets. The override controller has a `this[clipName]` indexer. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid avatar asset and mask. |
| `Motion` | Blend-tree motion base. |

The structs `AnimatorClipInfo`, `AnimatorStateInfo` and `AnimatorTransitionInfo` are wrapped too. They are the value types that animator queries return.

### Physics

| Type | Notes |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Articulation body: drive and joint settings, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, type-specific size fields (`size`, `radius`, `center`, `height`). `CharacterController` only works in world scripts. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standard physics joint surface: `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, per-axis drive. |
| `Collision`, `Collision2D` | Collision payload: `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Cloth simulation component. |
| `ConstantForce`, `ConstantForce2D` | Constant force applier. |
| `PhysicsMaterial2D` | 2D material. |
| `PhysicsUpdateBehaviour2D` | Base for 2D effectors. |

### Physics 2D

| Type | Notes |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D joint bases. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D field effectors. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D colliders: `size`, `radius`, `edgeRadius`, contact queries. |

### Audio

| Type | Notes |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | The component itself (`enabled`, `velocityUpdateMode`). The global listener volume is not available. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Zone reverb preset. |
| `AudioBehaviour` | Base class. |

### Particles

`ParticleSystem` comes with these module types: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Each one matches the Unity module of the same name and exposes its toggles and curves.

### Misc / scene / assets

| Type | Notes |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Legacy 3D text: `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Tree/imposter billboard. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type | Summary |
| --- | --- |
| `NavMesh` | Nav-mesh queries: `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames`, and link helpers (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Reached as `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Agent component: `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Baked nav-mesh asset. |
| `NavMeshHit` | Struct result of `SamplePosition` / `Raycast`: `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Type | Summary |
| --- | --- |
| `UIBehaviour` | uGUI base class with `IsActive` and `IsDestroyed`. |
| `AnimationTriggers` | `Selectable` trigger-name bundle (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Base for mesh-modifying UI effects. |
| `BaseRaycaster` | Base for UI raycasters. |
| `Button` | `interactable`, transition, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Text-style struct: `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Base UI renderable: `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Canvas raycaster: `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | `maskable` flag for child graphics. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Base for selectable UI widgets: `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

The uGUI event properties (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) can't be used from Lua: the game has no Lua version of these event objects, so reading one raises an error and a script can't add listeners to it. Read `value`, `isOn` or `text` in `Update` instead, and for something the player clicks use a [CVR Interactable](/cck/components/cvr-interactable) with a Lua Function Call action.
