---
title: "Mga Binding ng UnityEngine"
description: "Mga type ng Unity na magagamit sa Lua ng ChilloutVR mula sa mga module na UnityEngine, UnityEngine.AI at UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Dumadaan sa tatlong module na ito ang karamihan sa ginagawa ng script sa scene. Nagbibigay ang `require("UnityEngine")` ng mga pangunahing type ng Unity, kabilang ang mga struct para sa math, mga GameObject, at mga type para sa rendering, animation, physics, audio at mga particle. Makukuha naman sa `require("UnityEngine.AI")` ang mga type para sa navigation, at sa `require("UnityEngine.UI")` ang mga component ng uGUI. Pareho sa Unity at sa wrapper ang mga pangalan ng member. Karaniwang maaari lamang baguhin ng script ang mga object sa content na kinalalagyan nito.

Ipinaliliwanag sa [Katalogo ng mga Binding](./bindings) kung paano gumagana ang mga wrapper, habang nakasaad sa [Context at mga Pahintulot](./context-and-permissions) ang mga patakaran sa access. Gumagamit ng Unity 6 ang kasalukuyang build ng laro, kaya kasama sa mga wrapper ang mga mas bagong member ng Unity, gaya ng `PhysicsMaterial` (kapalit ng `PhysicMaterial`), `transformHandle`, `GetEntityId` at `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Dahil ito ang pinakamalaking module, buod lamang ng wrapper ang nasa bawat hanay. Kung may tinukoy na wrapper class, ang class na iyon ang batayan ng kumpletong listahan ng mga member sa build ng laro.

### Mga pangunahing struct para sa math at geometry [#core-math--geometry-structs]

Magagamit sa Lua bilang `_LUASTRUCT_Scripted<Name>` ang mga struct na ito at ipinapasa ang mga ito bilang kopya ng value. May mga constructor din ang module para sa mga struct, gaya ng `UnityEngine.NewVector3(x, y, z)` at `UnityEngine.NewQuaternion(...)`.

| Uri | Mga member |
| --- | --- |
| `Vector2` | `x` at `y`, kasama ang mga arithmetic operation, dot product, lerp at magnitude. Tingnan ang `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | 2D vector na integer ang mga coordinate. |
| `Vector3` | `x`, `y` at `z`, kasama ang lahat ng member para sa math (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D vector na integer ang mga coordinate. |
| `Vector4` | `x`, `y`, `z` at `w`, kasama ang lerp, projection, dot product at distansya. |
| `Quaternion` | `x`, `y`, `z` at `w`, kasama ang `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` at `RotateTowards`. |
| `Matrix4x4` | Mga pangunahing member para sa 4×4 na matrix. |
| `Color` | `r`, `g`, `b` at `a`, kasama ang `Lerp`, `HSVToRGB` at `RGBToHSV`. |
| `Color32` | Kulay na isang byte ang bawat channel. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectangle na gumagamit ng mga integer na value. |
| `RectOffset` | Mga margin para sa kaliwa, kanan, itaas at ibabang gilid. |
| `Bounds` | Bounding box na nakahanay sa mga axis at may `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` at `SqrDistance`. |
| `BoundsInt` | Bounding box na nakahanay sa mga axis (AABB) at gumagamit ng mga integer na value. |
| `BoneWeight` | Tuple para sa mga weight ng bone ng skinned mesh. |
| `BoundingSphere` | Gitna at radius ng bounding sphere. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Punto kung saan nagdikit ang mga object sa collision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Mga struct na naglalaman ng mga parameter para sa physics joint. |
| `ArticulationDrive` | Mga parameter para sa drive ng articulation body. |
| `SphericalHarmonicsL2` | Mga coefficient para sa ambient probe. |
| `WheelHit` | Sample ng pagkakadikit ng wheel collider sa lupa. |
| `LayerMask` | Mga helper para gamitin ang mga layer bilang bitmask. |

### Mga static na helper [#static-helpers]

Direktang magagamit ang mga helper mula sa singleton ng module, gaya ng ipinapakita ng `UnityEngine.Mathf.Sin(x)`.

| Uri | Mga member |
| --- | --- |
| `Mathf` | Lahat ng static na member ng `Mathf` sa Unity, kabilang ang `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` at `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` at `gravity`. Nasa `_LUAINSTANCE_ScriptedPhysics` ang listahan ng mga member. |
| `Graphics` | Mga helper na ginagamit sa pag-blit at pag-draw. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Mga helper para i-optimize ang mga humanoid transform o alisin ang optimization sa mga ito. |
| `AudioRenderer`, `AudioSettings` | Mga setting para sa playback. |
| `RenderSettings` | Mga setting para sa skybox, ambient lighting at fog. |
| `Compass` | Compass para sa mobile na magagamit sa Lua, bagaman maaaring wala itong epekto sa desktop. |

### Hierarchy ng GameObject, mga component at transform [#gameobject-tree-components-transforms]

| Uri | Buod ng mga member |
| --- | --- |
| `UnityEngine.Object` | Base class ng lahat ng object ng Unity, na may `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (may pagsusuri ng access) at suporta sa paghahambing kung magkapareho ang mga object. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` at `TryGetComponent`. Ginagamit sa paghahanap ang [mga component helper](./bindings#component-helpers) na pinagsasaluhan ng mga wrapper. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, pagdaan sa bawat child, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` at `TransformDirection`. Tingnan ang `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Nagdaragdag ng `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` at `GetLocalCorners`. Tingnan ang `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Mga member ng mga base class, pangunahin ang `gameObject`, `transform`, `enabled` at paghahambing kung magkapareho ang mga object. |

### Rendering at mesh [#rendering--mesh]

| Uri | Mga detalye |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` at `shadowCastingMode`. Napapalitan ang material kapag itinakda ang `material`, na pinapayagan lamang sa saklaw na `SELF`. Tingnan ang `_LUAINSTANCE_ScriptedMeshRenderer` at `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` hanggang `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` at `Clear`. Nasa `_LUAINSTANCE_ScriptedMesh` ang listahan ng mga member. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Mga pangunahing type ng texture na may `width`, `height`, `format`, `filterMode` at `wrapMode`. Nadagdag sa kasalukuyang build ng laro ang `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`). Kabilang sa mga karagdagang member ng `Texture2D` ang `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` at `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Nasa `_LUAINSTANCE_ScriptedCamera` ang kumpletong listahan ng mga member, kabilang ang `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` at marami pang read-only na property ng rendering pipeline. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct na naglalaman ng mga parameter para sa culling pipeline. |

### Animation [#animation]

| Uri | Mga detalye |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Lumang component para sa animation na may pag-play, crossfade at IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | State sa lumang sistema ng animation. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Mga asset para sa controller ng Animator, kabilang ang override controller na may indexer na `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset ng humanoid avatar at ang mask nito. |
| `Motion` | Base class ng motion na ginagamit sa blend tree. |

May wrapper din ang mga struct na `AnimatorClipInfo`, `AnimatorStateInfo` at `AnimatorTransitionInfo`, na siyang mga value type na ibinabalik ng mga query sa Animator.

### Physics [#physics]

| Uri | Mga detalye |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper para sa articulation ng Physics-X, kasama ang mga setting ng drive at joint, `linearVelocity` at `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` at `bounds`, pati ang mga field ng sukat na nag-iiba ayon sa type (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Mga karaniwang member ng physics joint, gaya ng `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` at drive para sa bawat axis. |
| `Collision`, `Collision2D` | Payload na kasama sa collision, na may `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` at `rigidbody`. |
| `Cloth` | Component na nagsi-simulate ng tela. |
| `ConstantForce`, `ConstantForce2D` | Naglalapat ng puwersang hindi nagbabago. |
| `PhysicsMaterial2D` | Material na ginagamit sa 2D physics. |
| `PhysicsUpdateBehaviour2D` | Base class ng mga 2D effector. |

### 2D physics [#physics-2d]

| Uri | Mga detalye |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Mga base class para sa mga 2D joint. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Mga effector na gumagana sa mga 2D field. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Mga 2D collider na may `size`, `radius`, `edgeRadius`, `usedByComposite` at mga query para sa contact. |

### Audio [#audio]

| Uri | Mga detalye |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Preset para sa reverb sa loob ng zone. |
| `AudioBehaviour` | Base class para sa mga component ng audio. |

### Mga particle [#particles]

Kabilang sa mga nested na struct ng wrapper ng `ParticleSystem` ang `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` at `VelocityOverLifetimeModule`. Tumutugma ang bawat isa sa kapangalan nitong module sa Unity at nagbibigay ng access sa mga toggle at animation curve ng module. Makikita ang buong saklaw ng API sa `_LUAINSTANCE_ScriptedParticleSystem`.

### Mga scene, asset at iba pang type [#misc--scene--assets]

| Uri | Mga detalye |
| --- | --- |
| `Scene` | Struct para sa scene na may `name`, `path`, `buildIndex`, `rootCount` at `GetRootGameObjects`. |
| `TextMesh` | Lumang type para sa 3D text, na may `text`, `font`, `fontSize`, `color` at `alignment`. |
| `BillboardAsset` | Billboard na ginagamit para sa puno o impostor. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Uri | Buod |
| --- | --- |
| `NavMesh` | Mga static at global na helper para sa pag-query sa NavMesh (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) at mga helper para sa link (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Lahat ay magagamit bilang `UnityEngineAI.NavMesh.*`. Para sa mga member, tingnan ang `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Component para sa agent na may `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` at `pathStatus`. Tingnan ang `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset ng NavMesh na na-bake na. |
| `NavMeshHit` | Struct na naglalaman ng resulta ng `SamplePosition` o `Raycast`, kasama ang `position`, `normal`, `distance`, `mask` at `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Uri | Buod |
| --- | --- |
| `UIBehaviour` | Base class sa uGUI na nagbibigay ng `IsActive` at `IsDestroyed`. |
| `AnimationTriggers` | Koleksiyon ng mga pangalan ng trigger para sa `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Base class ng mga effect sa UI na nagbabago ng mesh. |
| `BaseRaycaster` | Base class ng mga raycaster ng UI. |
| `Button` | `onClick` na event, `interactable`, transition at `OnSubmit`. Tingnan ang `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct para sa estilo ng text, na may `font`, `fontSize`, `fontStyle` at `alignment`. |
| `Graphic` | Base class ng mga UI element na maaaring i-render, na may `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` at `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster para sa Canvas na may `ignoreReversedGraphics` at `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | May flag na `maskable` para sa mga graphic na child. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Base class ng mga UI widget na maaaring piliin, na may `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` at `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
