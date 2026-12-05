---
title: "UnityEngine 绑定"
description: "在 ChilloutVR Lua 中通过 UnityEngine、UnityEngine.AI 和 UnityEngine.UI 模块访问 Unity 类型。"
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

脚本在场景中的大部分操作都要用到这三个模块。`require("UnityEngine")` 提供 Unity 的核心类型，包括数学结构体、GameObject，以及渲染、动画、物理、音频和粒子相关类型。`require("UnityEngine.AI")` 提供导航类型，`require("UnityEngine.UI")` 提供 uGUI 组件。包装类中的成员沿用 Unity 的名称。写入时，目标对象通常要在你自己的内容中。

包装类的工作方式见[绑定目录](./bindings)，访问规则见[上下文与权限](./context-and-permissions)。当前游戏构建版本使用 Unity 6，因此包装类提供了较新的 Unity 成员，例如 `PhysicsMaterial`（替代了 `PhysicMaterial`）、`transformHandle`、`GetEntityId` 和 `Time.timeAsRational`。

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

这是最大的模块，表中每行只概述对应的包装类。表中给出了包装类名时，以当前游戏构建版本中该类的成员为准。

### 核心数学与几何类型（结构体）

这些结构体以 `_LUASTRUCT_Scripted<Name>` 的形式提供，按值传递。模块也提供相应的构造函数，例如 `UnityEngine.NewVector3(x, y, z)` 和 `UnityEngine.NewQuaternion(...)`。

| 包装类型 | 成员 |
| --- | --- |
| `Vector2` | `x`、`y`，以及算术运算、点积、线性插值和模长。参见 `_LUASTRUCT_ScriptedVector2`。 |
| `Vector2Int` | 二维整数向量。 |
| `Vector3` | `x`、`y`、`z`，以及完整的数学接口（`Cross`、`Dot`、`Lerp`、`Slerp`、`Project`、`Reflect`、`Distance`、`magnitude`、`normalized`）。 |
| `Vector3Int` | 三维整数向量。 |
| `Vector4` | `x`、`y`、`z`、`w`，以及线性插值、投影、点积和距离计算。 |
| `Quaternion` | `x`、`y`、`z`、`w`，以及 `Euler`、`AngleAxis`、`LookRotation`、`Slerp`、`Inverse`、`RotateTowards`。 |
| `Matrix4x4` | 4×4 矩阵的基本操作。 |
| `Color` | `r`、`g`、`b`、`a`，以及 `Lerp`、`HSVToRGB`、`RGBToHSV`。 |
| `Color32` | 每个颜色通道占一个字节。 |
| `Rect` | `x`、`y`、`width`、`height`、`Contains`、`Overlaps`。 |
| `RectInt` | 整数矩形。 |
| `RectOffset` | 左、右、上、下边距。 |
| `Bounds` | 轴对齐包围盒，提供 `center`、`extents`、`size`、`Contains`、`Encapsulate`、`Expand`、`Intersects` 和 `SqrDistance`。 |
| `BoundsInt` | 整数轴对齐包围盒。 |
| `BoneWeight` | 蒙皮网格的骨骼权重元组。 |
| `BoundingSphere` | 中心和半径。 |
| `RaycastHit`、`RaycastHit2D` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`textureCoord`。 |
| `ContactPoint` | 碰撞接触点（`point`、`normal`、`separation`、`thisCollider`、`otherCollider`）。 |
| `ConstraintSource` | `sourceTransform`、`weight`。 |
| `JointDrive`、`JointLimits`、`JointMotor`、`JointSpring`、`SoftJointLimit`、`SoftJointLimitSpring` | 物理关节参数的结构体。 |
| `ArticulationDrive` | 关节体的驱动参数。 |
| `SphericalHarmonicsL2` | 环境光探针系数。 |
| `WheelHit` | 车轮碰撞体的地面接触采样。 |
| `LayerMask` | 层遮罩的位运算辅助方法。 |

### 静态辅助方法

通过模块的单例访问这些成员，例如 `UnityEngine.Mathf.Sin(x)`。

| 包装类型 | 成员 |
| --- | --- |
| `Mathf` | Unity 中 `Mathf` 的所有静态成员，包括 `Sin`、`Cos`、`Lerp`、`Clamp`、`PerlinNoise` 和 `Approximately` 等。 |
| `Time` | `time`、`deltaTime`、`fixedDeltaTime`、`timeScale`、`frameCount`。 |
| `Random` | `value`、`Range`、`insideUnitSphere`、`onUnitSphere`、`rotation`。 |
| `Physics` | `Raycast`、`SphereCast`、`BoxCast`、`OverlapSphere`、`CheckSphere`、`gravity`。参见 `_LUAINSTANCE_ScriptedPhysics`。 |
| `Graphics` | 纹理拷贝和绘制的辅助方法。 |
| `ColorUtility` | `TryParseHtmlString`、`ToHtmlStringRGB`。 |
| `AnimatorUtility` | 优化人形骨架的 Transform，或还原优化。 |
| `AudioRenderer`、`AudioSettings` | 播放设置。 |
| `RenderSettings` | 天空盒、环境光和雾效。 |
| `Compass` | 移动设备的指南针。在桌面端可能不起作用。 |

### GameObject 层级、组件与变换

| 包装类型 | 主要成员 |
| --- | --- |
| `UnityEngine.Object` | 所有 Unity 对象的基类，提供 `name`、`GetInstanceID`、`ToString`、`Destroy`、`DestroyImmediate`（受权限限制）和相等性比较。 |
| `GameObject` | `name`、`tag`、`layer`、`activeSelf`、`activeInHierarchy`、`transform`、`SetActive`、`AddComponent(typeName)`、`GetComponent(typeName)`、`GetComponentInChildren`、`GetComponents`、`TryGetComponent`。查找组件时通过共用的[组件辅助方法](./bindings#component-helpers)完成。 |
| `Transform` | `position`、`localPosition`、`rotation`、`localRotation`、`eulerAngles`、`localScale`、`parent`、`forward`、`up`、`right`、`Translate`、`Rotate`、`LookAt`、`Find`，以及遍历子对象、`DetachChildren`、`SetParent`、`SetSiblingIndex`、`InverseTransformPoint` 和 `TransformDirection`。参见 `_LUAINSTANCE_ScriptedTransform`。 |
| `RectTransform` | 新增 `anchoredPosition`、`sizeDelta`、`pivot`、`anchorMin`、`anchorMax`、`offsetMin`、`offsetMax`、`GetWorldCorners` 和 `GetLocalCorners`。参见 `_LUAINSTANCE_ScriptedRectTransform`。 |
| `Component`、`Behaviour`、`MonoBehaviour`、`ScriptableObject`、`StateMachineBehaviour`、`TrackedReference` | 基类接口，主要提供 `gameObject`、`transform`、`enabled` 和相等性比较。 |

### 渲染与网格

| 包装类型 | 说明 |
| --- | --- |
| `Renderer`、`MeshRenderer`、`SkinnedMeshRenderer`、`BillboardRenderer`、`CanvasRenderer` | `enabled`、`material`、`sharedMaterial`、`materials`、`bounds`、`sortingLayer`、`sortingOrder`、`receiveShadows`、`shadowCastingMode`。设置 `material` 会替换材质，且仅限 `SELF` 作用域。参见 `_LUAINSTANCE_ScriptedMeshRenderer`、`_LUAINSTANCE_ScriptedSkinnedMeshRenderer`。 |
| `Mesh` | `vertices`、`normals`、`tangents`、`uv`、`uv2` 至 `uv8`、`colors`、`triangles`、`bounds`、`bindposes`、`boneWeights`、`blendShapeCount`、`GetBlendShapeName`、`SetVertices`、`SetTriangles`、`RecalculateNormals`、`RecalculateBounds`、`Clear`。参见 `_LUAINSTANCE_ScriptedMesh`。 |
| `MeshFilter` | `mesh`、`sharedMesh`。 |
| `Material` | `color`、`mainTexture`、`mainTextureOffset`、`mainTextureScale`、`shader`、`SetColor`、`SetFloat`、`SetInt`、`SetVector`、`SetMatrix`、`SetTexture`、`GetColor`、`GetFloat`、`GetVector`、`HasProperty`、`EnableKeyword`、`DisableKeyword`。 |
| `Texture`、`Texture2D`、`Texture3D`、`RenderTexture`、`Cubemap`、`CubemapArray`、`GraphicsTexture` | 基本纹理类型，提供 `width`、`height`、`format`、`filterMode` 和 `wrapMode`。`GraphicsTexture`（`UnityEngine.Rendering.GraphicsTexture`）是当前游戏构建版本新增的类型。`Texture2D` 还提供 `SetPixel`、`SetPixels`、`GetPixel`、`Apply`、`EncodeToPNG`、`EncodeToJPG` 和 `LoadImage`。 |
| `Shader` | `Find(name)`、`isSupported`、`passCount`、`renderQueue`。 |
| `Camera` | 完整接口见 `_LUAINSTANCE_ScriptedCamera`，包括 `fieldOfView`、`nearClipPlane`、`farClipPlane`、`orthographic`、`orthographicSize`、`clearFlags`、`backgroundColor`、`cullingMask`、`targetTexture`、`Render`、`ScreenPointToRay`、`WorldToScreenPoint`、`ScreenToWorldPoint`、`ViewportToWorldPoint`，以及多项只读的渲染管线属性。 |
| `Canvas` | `renderMode`、`worldCamera`、`sortingOrder`、`pixelPerfect`、`planeDistance`。 |
| `CanvasGroup` | `alpha`、`interactable`、`blocksRaycasts`。 |
| `LookAtConstraint`、`AimConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint` | `weight`、`constraintActive`、`AddSource`、`RemoveSource`、`SetSource`。 |
| `Gradient` | `colorKeys`、`alphaKeys`、`Evaluate`、`mode`。 |
| `ScriptableCullingParameters` | 剔除管线的参数结构体。 |

### 动画

| 包装类型 | 说明 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`、`avatar`、`rootPosition`、`rootRotation`、`applyRootMotion`、`speed`、`updateMode`、`cullingMode`、`GetFloat`／`SetFloat`、`GetBool`／`SetBool`、`GetInteger`／`SetInteger`、`SetTrigger`、`ResetTrigger`、`IsInTransition`、`Play`、`CrossFade`、`GetCurrentAnimatorStateInfo`、`GetLayerWeight`、`SetLayerWeight`、`GetIKPosition`、`SetIKPosition`、`SetIKRotation`、`GetBoneTransform`。 |
| `Animation` | 旧版动画组件（播放、交叉淡化、IsPlaying）。 |
| `AnimationClip` | `name`、`length`、`frameRate`、`wrapMode`、`events`。 |
| `AnimationCurve` | `keys`、`Evaluate`、`AddKey`、`MoveKey`。 |
| `AnimationEvent` | `functionName`、`time`、`floatParameter`、`intParameter`、`stringParameter`。 |
| `AnimationState` | 旧版动画状态。 |
| `AnimatorOverrideController`、`RuntimeAnimatorController` | Animator 控制器资源。其中覆盖控制器提供 `this[clipName]` 索引器。 |
| `AnimatorControllerParameter` | `name`、`type`、`defaultFloat`、`defaultInt`、`defaultBool`。 |
| `Avatar`、`AvatarMask` | 人形 Avatar 资源及其遮罩。 |
| `Motion` | 混合树中运动资源的基类。 |

`AnimatorClipInfo`、`AnimatorStateInfo` 和 `AnimatorTransitionInfo` 也有各自的包装类。查询 Animator 时会返回这些值类型。

### 物理

| 包装类型 | 说明 |
| --- | --- |
| `Rigidbody` | `mass`、`drag`、`angularDrag`、`useGravity`、`isKinematic`、`velocity`、`angularVelocity`、`position`、`rotation`、`AddForce`、`AddTorque`、`AddForceAtPosition`、`MovePosition`、`MoveRotation`、`Sleep`、`WakeUp`、`IsSleeping`。 |
| `ArticulationBody` | Physics-X 关节系统的包装类，提供驱动与关节设置、`linearVelocity` 和 `AddForce`。 |
| `Collider`、`BoxCollider`、`SphereCollider`、`CapsuleCollider`、`MeshCollider`、`WheelCollider`、`TerrainCollider`、`CharacterController` | `enabled`、`isTrigger`、`material`、`sharedMaterial`、`bounds`，以及各类型特有的尺寸字段（`size`、`radius`、`center`、`height`）。 |
| `CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`Joint` | 标准物理关节接口，提供 `connectedBody`、`anchor`、`breakForce`、`xMotion`、`yMotion`、`zMotion` 和各轴的驱动设置。 |
| `Collision`、`Collision2D` | 碰撞数据，包含 `relativeVelocity`、`contacts`、`impulse`、`gameObject`、`transform` 和 `rigidbody`。 |
| `Cloth` | 布料模拟组件。 |
| `ConstantForce`、`ConstantForce2D` | 施加恒定力。 |
| `PhysicsMaterial2D` | 二维物理材质。 |
| `PhysicsUpdateBehaviour2D` | 二维效应器的基类。 |

### 二维物理

| 包装类型 | 说明 |
| --- | --- |
| `AnchoredJoint2D`、`Joint2D` | 二维关节的基类。 |
| `AreaEffector2D`、`BuoyancyEffector2D`、`Effector2D` | 二维力场效应器。 |
| `BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`Collider2D` | 二维碰撞体，提供 `size`、`radius`、`edgeRadius`、`usedByComposite` 和接触查询。 |

### 音频

| 包装类型 | 说明 |
| --- | --- |
| `AudioSource` | `clip`、`outputAudioMixerGroup`、`volume`、`pitch`、`mute`、`loop`、`priority`、`spatialBlend`、`dopplerLevel`、`rolloffMode`、`minDistance`、`maxDistance`、`Play`、`PlayOneShot`、`Stop`、`Pause`、`UnPause`、`isPlaying`、`time`、`timeSamples`。 |
| `AudioListener` | `volume`、`pause`。 |
| `AudioClip` | `length`、`samples`、`channels`、`frequency`、`loadState`、`GetData`、`SetData`。 |
| `AudioReverbZone` | 混响区域的预设。 |
| `AudioBehaviour` | 音频行为的基类。 |

### 粒子

`ParticleSystem` 的包装类提供以下嵌套结构体：`Burst`、`ColliderData`、`CollisionModule`、`ColorBySpeedModule`、`ColorOverLifetimeModule`、`CustomDataModule`、`EmissionModule`、`EmitParams`、`ExternalForcesModule`、`ForceOverLifetimeModule`、`InheritVelocityModule`、`LifetimeByEmitterSpeedModule`、`LightsModule`、`LimitVelocityOverLifetimeModule`、`SubEmittersModule`、`MinMaxGradient`、`NoiseModule`、`Particle`、`PlaybackState`、`RotationBySpeedModule`、`RotationOverLifetimeModule`、`ShapeModule`、`SizeBySpeedModule`、`SizeOverLifetimeModule`、`TextureSheetAnimationModule`、`TrailModule`、`Trails`、`VelocityOverLifetimeModule`。它们各自对应 Unity 中的同名模块，并提供相应的开关和动画曲线。完整接口见 `_LUAINSTANCE_ScriptedParticleSystem`。

### 其他类型、场景与资源

| 包装类型 | 说明 |
| --- | --- |
| `Scene` | 场景结构体，提供 `name`、`path`、`buildIndex`、`rootCount` 和 `GetRootGameObjects`。 |
| `TextMesh` | 旧版三维文本，提供 `text`、`font`、`fontSize`、`color` 和 `alignment`。 |
| `BillboardAsset` | 用于树木等对象的公告板资源，以平面图代替模型。 |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 包装类型 | 概要 |
| --- | --- |
| `NavMesh` | 全局导航网格的静态查询方法，包括 `SamplePosition`、`Raycast`、`CalculatePath`、`FindClosestEdge`、`allAreas`、`GetAreaNames`，以及连接相关方法（`IsLinkActive`、`SetLinkActive`、`IsLinkOccupied`、`IsLinkValid`、`GetLinkOwner`、`SetLinkOwner`）。通过 `UnityEngineAI.NavMesh.*` 访问。参见 `_LUASTATIC_ScriptedNavMesh`。 |
| `NavMeshAgent` | 导航代理组件，提供 `destination`、`speed`、`angularSpeed`、`acceleration`、`stoppingDistance`、`SetDestination`、`ResetPath`、`Warp`、`isStopped`、`remainingDistance` 和 `pathStatus`。参见 `_LUAINSTANCE_ScriptedNavMeshAgent`。 |
| `NavMeshData` | 烘焙后的导航网格资源。 |
| `NavMeshHit` | `SamplePosition` 或 `Raycast` 返回的结构体，包含 `position`、`normal`、`distance`、`mask` 和 `hit`。 |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| 包装类型 | 概要 |
| --- | --- |
| `UIBehaviour` | uGUI 基类，提供 `IsActive` 和 `IsDestroyed`。 |
| `AnimationTriggers` | `Selectable` 使用的一组触发器名称（`normalTrigger`、`highlightedTrigger`、`pressedTrigger`、`selectedTrigger`、`disabledTrigger`）。 |
| `BaseMeshEffect` | 修改网格的 UI 效果的基类。 |
| `BaseRaycaster` | UI 射线检测器的基类。 |
| `Button` | `onClick` 事件、`interactable`、过渡效果和 `OnSubmit`。参见 `_LUAINSTANCE_ScriptedButton`。 |
| `CanvasScaler` | `uiScaleMode`、`referenceResolution`、`screenMatchMode`、`matchWidthOrHeight`、`dynamicPixelsPerUnit`。 |
| `Dropdown` | `value`、`options`、`captionText`、`captionImage`、`itemText`、`itemImage`、`template`、`onValueChanged`。 |
| `FontData` | 文本样式结构体，包含 `font`、`fontSize`、`fontStyle` 和 `alignment`。 |
| `Graphic` | 可渲染 UI 元素的基类，提供 `color`、`material`、`raycastTarget`、`canvas`、`SetVerticesDirty` 和 `SetLayoutDirty`。 |
| `GraphicRaycaster` | 用于 Canvas 的射线检测器，提供 `ignoreReversedGraphics` 和 `blockingObjects`。 |
| `GridLayoutGroup` | `cellSize`、`spacing`、`startCorner`、`startAxis`、`constraint`、`constraintCount`、`childAlignment`。 |
| `HorizontalLayoutGroup`、`VerticalLayoutGroup`、`HorizontalOrVerticalLayoutGroup`、`LayoutGroup` | `spacing`、`childAlignment`、`childForceExpandWidth`／Height、`childControlWidth`／Height。 |
| `Image` | `sprite`、`color`、`type`、`fillMethod`、`fillAmount`、`preserveAspect`、`raycastTarget`。 |
| `InputField` | `text`、`placeholder`、`characterLimit`、`contentType`、`lineType`、`onValueChanged`、`onEndEdit`、`ActivateInputField`、`DeactivateInputField`、`Select`。 |
| `LayoutElement` | `preferredWidth`、`preferredHeight`、`minWidth`、`minHeight`、`flexibleWidth`、`flexibleHeight`、`ignoreLayout`。 |
| `Mask` | `showMaskGraphic`、`IsRaycastLocationValid`。 |
| `MaskableGraphic` | 子图形的 `maskable` 标志。 |
| `Outline`、`Shadow` | `effectColor`、`effectDistance`、`useGraphicAlpha`。 |
| `Scrollbar` | `value`、`size`、`numberOfSteps`、`direction`、`onValueChanged`。 |
| `Selectable` | 可选中 UI 控件的基类，提供 `interactable`、`targetGraphic`、`transition`、`colors`、`spriteState`、`animationTriggers`、`navigation` 和 `Select`。 |
| `Slider` | `minValue`、`maxValue`、`value`、`wholeNumbers`、`direction`、`onValueChanged`。 |
| `Text` | `text`、`font`、`fontSize`、`fontStyle`、`alignment`、`color`、`supportRichText`、`horizontalOverflow`、`verticalOverflow`、`resizeTextForBestFit`。 |
| `Toggle` | `isOn`、`group`、`graphic`、`onValueChanged`。 |
| `ToggleGroup` | `allowSwitchOff`、`NotifyToggleOn`、`AnyTogglesOn`、`ActiveToggles`、`SetAllTogglesOff`。 |
