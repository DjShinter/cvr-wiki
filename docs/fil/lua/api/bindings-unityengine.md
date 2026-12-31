---
title: "Mga binding ng UnityEngine"
description: "Mga type ng Unity na magagamit sa Lua ng ChilloutVR mula sa mga module na UnityEngine, UnityEngine.AI at UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Sa tatlong module na ito dumadaan ang karamihan sa mga ginagawa ng script sa scene. Mula sa `require("UnityEngine")`, makukuha ang mga pangunahing type ng Unity (mga struct para sa math, mga GameObject at mga type para sa rendering, animation, physics, audio at mga particle). Mula sa `require("UnityEngine.AI")`, makukuha ang mga type para sa navigation, at mula sa `require("UnityEngine.UI")` ang mga component ng uGUI. Pareho ang mga pangalan ng member sa Unity, kaya puwedeng sumangguni sa dokumentasyon ng Unity para malaman ang gamit ng mga ito. Mababasa ang mga member ng anumang object na maa-access ng script, pero sa mga object lamang na nasa sariling content gumagana ang mga setter at karamihan sa mga method na may binabago (nakalista sa [Context at mga Pahintulot](./context-and-permissions#reading-and-changing-objects) ang mga pagbubukod).

Bahagi lamang ng bawat type ng Unity ang magagamit. Nasa mga talahanayan ang mga member na karaniwang kailangan sa mga script at hindi kasama rito ang lahat ng overload. Lalabas ang error kapag ginamit ang member na hindi magagamit. Gumagamit ng Unity 6 ang laro, kaya nasa Lua ang mga pangalan mula sa Unity 6 gaya ng `Rigidbody.linearVelocity`, `linearDamping` at `angularDamping` (gumagana pa rin bilang alias ang lumang `velocity`, `drag` at `angularDrag`), pati ang mga mas bagong member gaya ng `GetEntityId` at `Time.timeAsRational`. Ipinaliliwanag sa [Katalogo ng mga binding](./bindings) kung paano gumagana ang mga value, operator at constructor, at nasa [Context at mga Pahintulot](./context-and-permissions) ang mga patakaran sa access.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Ito ang pinakamalaking module, kaya buod ng type ang nasa bawat hanay. Sa mga script ng world lamang gumagana ang apat na type na `Mesh`, `MeshFilter`, `CharacterController` at `RenderSettings`. Sa script ng avatar o prop, naglalabas ng error ang bawat paggamit sa mga ito.

### Mga pangunahing struct para sa math at geometry [#core-math--geometry-structs]

Mga value ang mga ito, kaya kopya ang makukuha sa pagbasa. Para gumawa ng instance, tawagin ang type gaya ng `UnityEngine.Vector3(x, y, z)`, o gamitin ang katumbas na function gaya ng `UnityEngine.NewVector3(x, y, z)` at `UnityEngine.NewQuaternion(x, y, z, w)`.

| Uri | Mga member |
| --- | --- |
| `Vector2` | `x`, `y`; mga arithmetic operation, dot product, lerp at magnitude. |
| `Vector2Int` | 2D vector na integer ang mga coordinate. |
| `Vector3` | `x`, `y`, `z`; lahat ng member para sa math (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D vector na integer ang mga coordinate. |
| `Vector4` | `x`, `y`, `z`, `w`; lerp, projection, dot product at distansya. |
| `Quaternion` | `x`, `y`, `z`, `w`; `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Mga pangunahing member para sa 4x4 na matrix. |
| `Color` | `r`, `g`, `b`, `a`; `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Kulay na isang byte ang bawat channel. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectangle na gumagamit ng mga integer na value. |
| `RectOffset` | Mga margin sa kaliwa, kanan, itaas at ibaba. |
| `Bounds` | Bounding box na nakahanay sa mga axis na may `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | AABB na gumagamit ng mga integer na value. |
| `BoneWeight` | Tuple ng mga weight ng bone ng skinned mesh. |
| `BoundingSphere` | Gitna at radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Contact point sa collision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Mga struct ng mga parameter ng physics joint. |
| `ArticulationDrive` | Mga parameter ng drive ng articulation body. |
| `SphericalHarmonicsL2` | Mga coefficient ng ambient probe. |
| `WheelHit` | Sample ng pagkakadikit ng wheel collider sa lupa. |
| `LayerMask` | Mga helper para sa bitmask ng layer. |

### Mga static na helper [#static-helpers]

Magagamit ang mga ito mula sa singleton ng module, gaya ng `UnityEngine.Mathf.Sin(x)`.

| Uri | Mga member |
| --- | --- |
| `Mathf` | Lahat ng static na member ng `Mathf` sa Unity, gaya ng `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`, at iba pa. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. Sa mga script ng world lamang gumagana ang `IgnoreLayerCollision`. Para sa posisyon at direksiyon, tinatanggap ng `Raycast` ang `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` at ibinabalik ang hit flag at ang `RaycastHit`. |
| `Graphics` | Mga helper para sa blit at draw. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Pag-optimize o pag-alis ng optimization sa mga humanoid transform. |
| `AudioRenderer`, `AudioSettings` | Mga setting ng playback. |
| `RenderSettings` | Sa mga script ng world lamang. `skybox`, ambient light (`ambientLight`, `ambientMode` at mga kaugnay na member), fog (`fog`, `fogColor`, `fogDensity` at mga kaugnay na member). |
| `Compass` | Compass para sa mobile. Magagamit ito, pero maaaring wala itong epekto sa desktop. |

### Hierarchy ng GameObject, mga component at transform [#gameobject-tree-components-transforms]

| Uri | Buod ng mga member |
| --- | --- |
| `UnityEngine.Object` | Base class ng lahat ng object ng Unity na may `name`, `GetInstanceID`, `GetEntityId`, `ToString`, at paghahambing kung magkapareho ang mga object. Walang `Destroy`, kaya gamitin ang `SetActive(false)` upang itago ang mga object. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Walang `AddComponent`. Pangalan ng type ang tinatanggap sa paghahanap ng component. Tingnan ang [mga component helper](./bindings#component-helpers). Gumagawa ng object ang `UnityEngine.GameObject(name)`. Sa mga script ng world lamang gumagana ang `Instantiate` at `CreatePrimitive`. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Karagdagan ang `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Mga member ng mga base class, pangunahin ang `gameObject`, `transform`, `enabled` at paghahambing kung magkapareho ang mga object. |

### Rendering at mesh [#rendering--mesh]

| Uri | Mga detalye |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. May mga karagdagang member ang `SkinnedMeshRenderer`, kabilang ang `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` at `bones`. Sa mga renderer lamang na nasa sariling content puwedeng baguhin ang material. |
| `Mesh` | Sa mga script ng world lamang. `vertices`, `normals`, `tangents`, `uv` hanggang `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Gumamit ng `UnityEngine.Mesh()` para gumawa ng mesh. Gumagawa ng cube ang halimbawang [Pagbuo ng mesh sa runtime](../examples/runtime-mesh-gen). |
| `MeshFilter` | Sa mga script ng world lamang. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Hindi puwedeng gumawa ng material mula sa Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. May karagdagan ang `Texture2D` na `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` at `Apply`. `Cubemap` at `CubemapArray` lamang ang puwedeng gawin mula sa Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint`, at marami pang read-only na property para sa rendering. Sa mga script ng world lamang gumagana ang `GetSkyboxMaterial`. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct ng mga parameter para sa culling pipeline. |

### Animation [#animation]

| Uri | Mga detalye |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Lumang component para sa animation (pag-play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | State ng lumang sistema ng animation. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Mga asset ng controller ng Animator. May indexer na `this[clipName]` ang override controller. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset ng humanoid avatar at ang mask nito. |
| `Motion` | Base class ng motion sa blend tree. |

May wrapper din ang mga struct na `AnimatorClipInfo`, `AnimatorStateInfo` at `AnimatorTransitionInfo`. Ito ang mga value type na ibinabalik ng mga query sa Animator.

### Physics [#physics]

| Uri | Mga detalye |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Articulation body na may mga setting ng drive at joint, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, mga field ng sukat na nakadepende sa type (`size`, `radius`, `center`, `height`). Sa mga script ng world lamang gumagana ang `CharacterController`. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Mga karaniwang member ng physics joint na kinabibilangan ng `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, drive para sa bawat axis. |
| `Collision`, `Collision2D` | Payload ng collision na may `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Component para sa simulation ng tela. |
| `ConstantForce`, `ConstantForce2D` | Naglalapat ng puwersang hindi nagbabago. |
| `PhysicsMaterial2D` | Material para sa 2D physics. |
| `PhysicsUpdateBehaviour2D` | Base class ng mga 2D effector. |

### 2D physics [#physics-2d]

| Uri | Mga detalye |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Mga base class ng 2D joint. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Mga effector para sa 2D field. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Mga 2D collider na may `size`, `radius`, `edgeRadius`, mga query para sa contact. |

### Audio [#audio]

| Uri | Mga detalye |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Ang mismong component (`enabled`, `velocityUpdateMode`). Hindi magagamit ang global na volume ng listener. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Preset ng reverb sa loob ng zone. |
| `AudioBehaviour` | Base class. |

### Mga particle [#particles]

Kabilang sa `ParticleSystem` ang mga type ng module na ito: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Tumutugma ang bawat isa sa kapangalan nitong module ng Unity at nagbibigay ng access sa mga toggle at curve nito.

### Mga scene, asset at iba pang type [#misc--scene--assets]

| Uri | Mga detalye |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Lumang type para sa 3D text na may `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard para sa puno o impostor. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Uri | Buod |
| --- | --- |
| `NavMesh` | Mga query sa NavMesh na kinabibilangan ng `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames`, at mga helper para sa link (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Magagamit bilang `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Component ng agent na may `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Asset ng NavMesh na na-bake na. |
| `NavMeshHit` | Struct ng resulta ng `SamplePosition` o `Raycast` na may `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Uri | Buod |
| --- | --- |
| `UIBehaviour` | Base class sa uGUI na may `IsActive` at `IsDestroyed`. |
| `AnimationTriggers` | Koleksiyon ng mga pangalan ng trigger ng `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Base class ng mga effect sa UI na nagbabago ng mesh. |
| `BaseRaycaster` | Base class ng mga raycaster ng UI. |
| `Button` | `interactable`, transition, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struct para sa estilo ng text, na may `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Base class ng mga UI element na puwedeng i-render, na may `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Raycaster para sa Canvas na may `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flag na `maskable` para sa mga graphic na child. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Base class ng mga UI widget na puwedeng piliin, na may `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Hindi magagamit mula sa Lua ang mga event property ng uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`). Walang bersiyon para sa Lua ang mga event object na ito sa laro, kaya naglalabas ng error kapag binasa ang isa sa mga ito, at hindi makapagdaragdag ng listener ang script dito. Basahin na lamang ang `value`, `isOn` o `text` sa `Update`. Para naman sa bagay na iki-click ng manlalaro, gumamit ng [CVR Interactable](/cck/components/cvr-interactable) na may action na Lua Function Call.
