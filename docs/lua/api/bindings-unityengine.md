---
title: "UnityEngine Bindings"
description: "Unity types reachable from ChilloutVR Lua through the UnityEngine, UnityEngine.AI and UnityEngine.UI modules."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
---

Most of what a script does in the scene goes through these three modules. `require("UnityEngine")` gives you the core Unity types (math structs, GameObjects, rendering, animation, physics, audio, particles), `require("UnityEngine.AI")` gives you the navigation types, and `require("UnityEngine.UI")` gives you the uGUI components. Wrapped members keep Unity's names, and writes usually need the object to be inside your own content.

The [Bindings Catalog](./bindings) explains how wrappers work, and [Context & Permissions](./context-and-permissions) has the access rules. Because the current game build is on Unity 6, the wrappers carry newer Unity members such as `PhysicsMaterial` (instead of `PhysicMaterial`), `transformHandle`, `GetEntityId` and `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

This is the largest module, so each row summarises a wrapper instead of listing every member. Where a row names a wrapper class, that class is the authoritative member list in the game build.

### Core math & geometry (structs)

These are exposed as `_LUASTRUCT_Scripted<Name>` and passed by value. The module also has constructors for them, such as `UnityEngine.NewVector3(x, y, z)` and `UnityEngine.NewQuaternion(...)`.

| Wrapped type | Members |
| --- | --- |
| `Vector2` | `x`, `y`; arithmetic, dot, lerp, magnitude. See `_LUASTRUCT_ScriptedVector2`. |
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

| Wrapped type | Members |
| --- | --- |
| `Mathf` | All Unity `Mathf` statics: `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`, etc. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. See `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Blit/draw helpers. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimize or deoptimize humanoid transforms. |
| `AudioRenderer`, `AudioSettings` | Playback settings. |
| `RenderSettings` | Skybox, ambient, fog. |
| `Compass` | Mobile compass. It is exposed, but may do nothing on desktop. |

### GameObject tree, components, transforms

| Wrapped type | Members (summary) |
| --- | --- |
| `UnityEngine.Object` | Base of all Unity objects: `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (gated), equality. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Component lookups go through the shared [component helpers](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, child iteration, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. See `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Adds `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`. See `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Base class surfaces, mostly `gameObject`, `transform`, `enabled` and equality. |

### Rendering & mesh

| Wrapped type | Notes |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Setting `material` swaps the material and is gated to scope `SELF`. See `_LUAINSTANCE_ScriptedMeshRenderer`, `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. See `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Texture primitives. `width`, `height`, `format`, `filterMode`, `wrapMode`; `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) is new in the current game build. `Texture2D` adds `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | See `_LUAINSTANCE_ScriptedCamera` for the full surface: `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint`, and many read-only rendering-pipeline properties. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Culling pipeline parameter struct. |

### Animation

| Wrapped type | Notes |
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

| Wrapped type | Notes |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Physics-X articulation wrapper: drive/joint settings, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, type-specific size fields (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standard physics joint surface: `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, per-axis drive. |
| `Collision`, `Collision2D` | Collision payload: `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Cloth simulation component. |
| `ConstantForce`, `ConstantForce2D` | Constant force applier. |
| `PhysicsMaterial2D` | 2D material. |
| `PhysicsUpdateBehaviour2D` | Base for 2D effectors. |

### Physics 2D

| Wrapped type | Notes |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D joint bases. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D field effectors. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D colliders: `size`, `radius`, `edgeRadius`, `usedByComposite`, contact queries. |

### Audio

| Wrapped type | Notes |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Zone reverb preset. |
| `AudioBehaviour` | Base class. |

### Particles

The `ParticleSystem` wrapper comes with these nested-type structs: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Each one matches the Unity module of the same name and exposes its toggles and animation curves. The full surface is on `_LUAINSTANCE_ScriptedParticleSystem`.

### Misc / scene / assets

| Wrapped type | Notes |
| --- | --- |
| `Scene` | Scene struct: `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Legacy 3D text: `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Tree/imposter billboard. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Wrapped type | Summary |
| --- | --- |
| `NavMesh` | Static global nav-mesh query helpers: `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`, and link helpers (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Exposed as `UnityEngineAI.NavMesh.*`. See `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agent component: `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. See `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Baked nav-mesh asset. |
| `NavMeshHit` | Struct result of `SamplePosition` / `Raycast`: `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Wrapped type | Summary |
| --- | --- |
| `UIBehaviour` | uGUI base class with `IsActive` and `IsDestroyed`. |
| `AnimationTriggers` | `Selectable` trigger-name bundle (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Base for mesh-modifying UI effects. |
| `BaseRaycaster` | Base for UI raycasters. |
| `Button` | `onClick` event, `interactable`, transition, `OnSubmit`. See `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Text-style struct: `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Base UI renderable: `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Canvas raycaster: `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | `maskable` flag for child graphics. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Base for selectable UI widgets: `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
