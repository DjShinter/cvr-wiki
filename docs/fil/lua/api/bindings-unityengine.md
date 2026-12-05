---
title: "Mga Binding ng UnityEngine"
description: "Mga Unity type na magagamit sa ChilloutVR Lua sa pamamagitan ng mga module na UnityEngine, UnityEngine.AI at UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Karamihan sa ginagawa ng script sa scene ay dumadaan sa tatlong module na ito. Sa `require("UnityEngine")`, makukuha mo ang mga pangunahing type ng Unity (mga math struct, GameObject, rendering, animation, physics, audio at mga particle). Nasa `require("UnityEngine.AI")` ang mga type para sa navigation, at nasa `require("UnityEngine.UI")` ang mga uGUI component. Pareho ang mga pangalan ng mga miyembro sa Unity at sa wrapper. Karaniwang puwede ka lang magsulat sa object kung nasa sarili mong content ito.

Nasa [Katalogo ng mga Binding](./bindings) kung paano gumagana ang mga wrapper, at nasa [Konteksto at mga Pahintulot](./context-and-permissions) ang mga patakaran sa access. Dahil Unity 6 ang gamit ng kasalukuyang build ng laro, kasama sa mga wrapper ang mga mas bagong miyembro ng Unity gaya ng `PhysicsMaterial` (kapalit ng `PhysicMaterial`), `transformHandle`, `GetEntityId` at `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Ito ang pinakamalaking module, kaya buod ng isang wrapper ang bawat row. Kung may binanggit na wrapper class sa isang row, doon mo makikita ang kumpletong listahan ng mga miyembro sa build ng laro.

### Mga pangunahing type para sa math at geometry (mga struct)

Magagamit ang mga ito bilang `_LUASTRUCT_Scripted<Name>` at ipinapasa bilang value. May mga constructor din ang module para sa mga ito, gaya ng `UnityEngine.NewVector3(x, y, z)` at `UnityEngine.NewQuaternion(...)`.

| Type na may wrapper | Mga miyembro |
| --- | --- |
| `Vector2` | `x`, `y`, mga arithmetic operation, dot product, lerp at magnitude. Tingnan ang `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | 2D vector na may mga integer. |
| `Vector3` | `x`, `y`, `z` at ang buong hanay ng mga operasyon sa math (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D vector na may mga integer. |
| `Vector4` | `x`, `y`, `z`, `w`, pati lerp, projection, dot product at distansya. |
| `Quaternion` | `x`, `y`, `z`, `w`, pati `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` at `RotateTowards`. |
| `Matrix4x4` | Mga pangunahing operasyon sa 4x4 matrix. |
| `Color` | `r`, `g`, `b`, `a`, pati `Lerp`, `HSVToRGB` at `RGBToHSV`. |
| `Color32` | Kulay na may tig-isang byte sa bawat color channel. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectangle na may mga integer. |
| `RectOffset` | Mga margin sa kaliwa, kanan, itaas at ibaba. |
| `Bounds` | Bounding box na nakahanay sa mga axis (`center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`). |
| `BoundsInt` | AABB na may mga integer. |
| `BoneWeight` | Tuple ng mga weight ng bone sa skinned mesh. |
| `BoundingSphere` | Center at radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Punto ng contact sa collision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Mga struct ng parameter ng physics joint. |
| `ArticulationDrive` | Mga parameter ng drive ng articulation body. |
| `SphericalHarmonicsL2` | Mga coefficient ng ambient probe. |
| `WheelHit` | Sample ng contact ng wheel collider sa lupa. |
| `LayerMask` | Mga helper para sa bitmask ng layer. |

### Mga static na helper

Magagamit mo ang mga ito sa pamamagitan ng singleton ng module, gaya ng `UnityEngine.Mathf.Sin(x)`.

| Type na may wrapper | Mga miyembro |
| --- | --- |
| `Mathf` | Lahat ng static na miyembro ng Unity `Mathf`, gaya ng `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` at `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Tingnan ang `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Mga helper para sa pag-blit at pag-draw. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Pang-optimize o pang-deoptimize ng mga humanoid transform. |
| `AudioRenderer`, `AudioSettings` | Settings ng playback. |
| `RenderSettings` | Skybox, ambient lighting at fog. |
| `Compass` | Compass para sa mobile. Magagamit ito sa Lua, pero maaaring wala itong gawin sa desktop. |

### Hierarchy ng GameObject, mga component at mga transform

| Type na may wrapper | Mga miyembro (buod) |
| --- | --- |
| `UnityEngine.Object` | Base ng lahat ng Unity object. `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (may pagsusuri ng access) at pagsusuri kung pareho ang dalawang object. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Dumadaan sa mga pinaghahatiang [component helper](./bindings#component-helpers) ang paghahanap ng component. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, pag-iterate sa mga child, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Tingnan ang `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Idinadagdag ang `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`. Tingnan ang `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Mga miyembro ng base class, karaniwan ay `gameObject`, `transform`, `enabled` at pagsusuri kung pareho ang dalawang object. |

### Rendering at mesh

| Type na may wrapper | Mga detalye |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Napapalitan ang material kapag sine-set mo ang `material`, at puwede mo lang itong gawin sa saklaw na `SELF`. Tingnan ang `_LUAINSTANCE_ScriptedMeshRenderer` at `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` hanggang `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Tingnan ang `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Mga pangunahing texture type. `width`, `height`, `format`, `filterMode`, `wrapMode`. Bago sa kasalukuyang build ng laro ang `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`). Idinadagdag ng `Texture2D` ang `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Tingnan ang `_LUAINSTANCE_ScriptedCamera` para sa kumpletong listahan, kasama ang `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` at marami pang read-only na property ng rendering pipeline. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct ng mga parameter ng culling pipeline. |

### Animation

| Type na may wrapper | Mga detalye |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Lumang animation component (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Lumang animation state. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Mga asset ng controller ng Animator. May indexer na `this[clipName]` ang override controller. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset at mask ng humanoid avatar. |
| `Motion` | Base para sa motion sa blend tree. |

May mga wrapper din ang mga struct na `AnimatorClipInfo`, `AnimatorStateInfo` at `AnimatorTransitionInfo`. Sila ang mga value type na ibinabalik ng mga query sa Animator.

### Physics

| Type na may wrapper | Mga detalye |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper ng Physics-X articulation na may settings ng drive at joint, `linearVelocity` at `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, at mga field ng sukat na depende sa type (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Mga karaniwang miyembro ng physics joint. `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` at drive para sa bawat axis. |
| `Collision`, `Collision2D` | Payload ng collision. `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Component para sa simulation ng tela. |
| `ConstantForce`, `ConstantForce2D` | Naglalapat ng palagiang puwersa. |
| `PhysicsMaterial2D` | Material para sa 2D physics. |
| `PhysicsUpdateBehaviour2D` | Base para sa mga 2D effector. |

### 2D physics

| Type na may wrapper | Mga detalye |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Mga base class ng 2D joint. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Mga effector para sa 2D field. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Mga 2D collider. `size`, `radius`, `edgeRadius`, `usedByComposite` at mga query sa contact. |

### Audio

| Type na may wrapper | Mga detalye |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Preset ng reverb para sa zone. |
| `AudioBehaviour` | Base class ng mga audio component. |

### Mga particle

Kasama sa wrapper ng `ParticleSystem` ang mga nested na struct na ito. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Katumbas ng bawat isa ang Unity module na kapangalan nito, kasama ang mga toggle at animation curve. Nasa `_LUAINSTANCE_ScriptedParticleSystem` ang kumpletong listahan ng mga miyembro.

### Scene, mga asset at iba pa

| Type na may wrapper | Mga detalye |
| --- | --- |
| `Scene` | Struct ng scene. `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Lumang 3D text. `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard para sa puno o impostor. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type na may wrapper | Buod |
| --- | --- |
| `NavMesh` | Mga static at global na helper para sa mga query sa NavMesh (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) at para sa mga link (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Magagamit ang mga ito bilang `UnityEngineAI.NavMesh.*`. Tingnan ang `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Component ng agent. `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. Tingnan ang `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | NavMesh asset na na-bake na. |
| `NavMeshHit` | Struct na ibinabalik ng `SamplePosition` o `Raycast`. `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Type na may wrapper | Buod |
| --- | --- |
| `UIBehaviour` | Base class ng uGUI na may `IsActive` at `IsDestroyed`. |
| `AnimationTriggers` | Mga pangalan ng trigger ng `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Base para sa mga UI effect na nagbabago ng mesh. |
| `BaseRaycaster` | Base para sa mga raycaster ng UI. |
| `Button` | Event na `onClick`, `interactable`, transition at `OnSubmit`. Tingnan ang `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct para sa estilo ng text. `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Base class para sa mga UI element na puwedeng i-render. `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster ng Canvas. `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flag na `maskable` para sa mga child graphic. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Base para sa mga UI widget na puwedeng piliin. `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
