---
title: "UnityEngine 绑定"
description: "列出 ChilloutVR Lua 通过 UnityEngine、UnityEngine.AI 和 UnityEngine.UI 模块开放的 Unity 类型。"
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Lua 脚本在场景中的大多数操作都通过这三个模块完成。`require("UnityEngine")` 提供 Unity 的核心类型，包括数学结构体、GameObject，以及渲染、动画、物理、音频和粒子相关类型。`require("UnityEngine.AI")` 提供导航相关类型，`require("UnityEngine.UI")` 则提供 uGUI 组件。包装类沿用 Unity 的成员名称，脚本通常只能修改其所在内容中的对象。

有关包装机制，参见[绑定目录](./bindings)。访问规则见[上下文与权限](./context-and-permissions)。由于当前游戏版本使用 Unity 6，包装类也公开了较新的 Unity 成员，包括 `PhysicsMaterial`（取代原来的 `PhysicMaterial`）、`transformHandle`、`GetEntityId` 和 `Time.timeAsRational`。

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

这是三个模块中类型最多的一个，因此下表按包装类概述主要成员。若表中列出包装类名，完整的成员列表以当前游戏版本中的类定义为准。

### 核心数学与几何类型（结构体） [#core-math--geometry-structs]

这些结构体通过值类型包装类 `_LUASTRUCT_Scripted<Name>` 公开，按值传递。模块也提供相应的构造函数，例如 `UnityEngine.NewVector3(x, y, z)` 和 `UnityEngine.NewQuaternion(...)`。

| 类型 | 成员 |
| --- | --- |
| `Vector2` | 提供 `x` 和 `y` 分量，支持算术运算、点积、线性插值和模长计算。完整成员见 `_LUASTRUCT_ScriptedVector2`。 |
| `Vector2Int` | 分量为整数的二维向量。 |
| `Vector3` | 提供 `x`、`y`、`z` 分量及完整的向量数学接口，包括 `Cross`、`Dot`、`Lerp`、`Slerp`、`Project`、`Reflect`、`Distance`、`magnitude`、`normalized`。 |
| `Vector3Int` | 分量为整数的三维向量。 |
| `Vector4` | 由 `x`、`y`、`z`、`w` 四个分量组成，支持线性插值、投影、点积和距离计算。 |
| `Quaternion` | 由 `x`、`y`、`z`、`w` 四个分量组成，提供 `Euler`、`AngleAxis`、`LookRotation`、`Slerp`、`Inverse` 和 `RotateTowards`。 |
| `Matrix4x4` | 4 × 4 矩阵及其基本操作。 |
| `Color` | 提供 `r`、`g`、`b`、`a` 通道，以及 `Lerp`、`HSVToRGB` 和 `RGBToHSV`。 |
| `Color32` | 以一个字节存储每个颜色通道。 |
| `Rect` | `x`、`y`、`width`、`height`、`Contains`、`Overlaps`。 |
| `RectInt` | 用整数表示的矩形。 |
| `RectOffset` | 表示左、右、上、下四个方向的边距。 |
| `Bounds` | 表示轴对齐包围盒，提供 `center`、`extents`、`size`、`Contains`、`Encapsulate`、`Expand`、`Intersects` 和 `SqrDistance`。 |
| `BoundsInt` | 用整数表示的轴对齐包围盒。 |
| `BoneWeight` | 表示蒙皮网格的一组骨骼权重。 |
| `BoundingSphere` | 以中心和半径描述包围球。 |
| `RaycastHit`、`RaycastHit2D` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`textureCoord`。 |
| `ContactPoint` | 记录碰撞接触点的数据，包括 `point`、`normal`、`separation`、`thisCollider` 和 `otherCollider`。 |
| `ConstraintSource` | `sourceTransform`、`weight`。 |
| `JointDrive`、`JointLimits`、`JointMotor`、`JointSpring`、`SoftJointLimit`、`SoftJointLimitSpring` | 存放物理关节参数的结构体。 |
| `ArticulationDrive` | 描述关节体的驱动参数。 |
| `SphericalHarmonicsL2` | 存放环境光探针的系数。 |
| `WheelHit` | 记录车轮碰撞体与地面接触时的采样值。 |
| `LayerMask` | 提供处理层遮罩的位运算辅助方法。 |

### 静态辅助方法 [#static-helpers]

这些静态成员可通过模块单例访问，例如 `UnityEngine.Mathf.Sin(x)`。

| 类型 | 成员 |
| --- | --- |
| `Mathf` | 公开 Unity `Mathf` 的全部静态成员，例如 `Sin`、`Cos`、`Lerp`、`Clamp`、`PerlinNoise` 和 `Approximately`。 |
| `Time` | `time`、`deltaTime`、`fixedDeltaTime`、`timeScale`、`frameCount`。 |
| `Random` | `value`、`Range`、`insideUnitSphere`、`onUnitSphere`、`rotation`。 |
| `Physics` | 提供 `Raycast`、`SphereCast`、`BoxCast`、`OverlapSphere`、`CheckSphere`、`gravity` 等成员，完整列表见 `_LUAINSTANCE_ScriptedPhysics`。 |
| `Graphics` | 提供纹理拷贝和绘制的辅助方法。 |
| `ColorUtility` | `TryParseHtmlString`、`ToHtmlStringRGB`。 |
| `AnimatorUtility` | 用于优化人形骨架的 Transform，也可撤销优化。 |
| `AudioRenderer`、`AudioSettings` | 用于设置音频播放。 |
| `RenderSettings` | 用于设置天空盒、环境光和雾效。 |
| `Compass` | 移动设备的指南针接口，桌面端虽可调用，但可能无效果。 |

### GameObject 层级、组件与变换 [#gameobject-tree-components-transforms]

| 类型 | 主要成员 |
| --- | --- |
| `UnityEngine.Object` | 所有 Unity 对象的基类，支持 `name`、`GetInstanceID`、`ToString`、`Destroy`、`DestroyImmediate`（调用受权限限制）及相等性比较。 |
| `GameObject` | 提供 `name`、`tag`、`layer`、`activeSelf`、`activeInHierarchy`、`transform`、`SetActive`、`AddComponent(typeName)`、`GetComponent(typeName)`、`GetComponentInChildren`、`GetComponents`、`TryGetComponent`。查找组件时，这些接口使用通用的[组件查找辅助方法](./bindings#component-helpers)。 |
| `Transform` | 提供 `position`、`localPosition`、`rotation`、`localRotation`、`eulerAngles`、`localScale`、`parent`、`forward`、`up`、`right`、`Translate`、`Rotate`、`LookAt`、`Find`，并支持遍历子对象及调用 `DetachChildren`、`SetParent`、`SetSiblingIndex`、`InverseTransformPoint` 和 `TransformDirection`。完整成员见 `_LUAINSTANCE_ScriptedTransform`。 |
| `RectTransform` | 在继承的成员之外，还提供 `anchoredPosition`、`sizeDelta`、`pivot`、`anchorMin`、`anchorMax`、`offsetMin`、`offsetMax`、`GetWorldCorners` 和 `GetLocalCorners`。完整成员见 `_LUAINSTANCE_ScriptedRectTransform`。 |
| `Component`、`Behaviour`、`MonoBehaviour`、`ScriptableObject`、`StateMachineBehaviour`、`TrackedReference` | 各基类的绑定主要涵盖 `gameObject`、`transform`、`enabled` 和相等性比较。 |

### 渲染与网格 [#rendering--mesh]

| 类型 | 说明 |
| --- | --- |
| `Renderer`、`MeshRenderer`、`SkinnedMeshRenderer`、`BillboardRenderer`、`CanvasRenderer` | 提供 `enabled`、`material`、`sharedMaterial`、`materials`、`bounds`、`sortingLayer`、`sortingOrder`、`receiveShadows`、`shadowCastingMode`。设置 `material` 会替换材质，此操作仅限 `SELF` 作用域。完整成员见 `_LUAINSTANCE_ScriptedMeshRenderer`、`_LUAINSTANCE_ScriptedSkinnedMeshRenderer`。 |
| `Mesh` | 提供 `vertices`、`normals`、`tangents`、`uv`、`uv2` 至 `uv8`、`colors`、`triangles`、`bounds`、`bindposes`、`boneWeights`、`blendShapeCount`、`GetBlendShapeName`、`SetVertices`、`SetTriangles`、`RecalculateNormals`、`RecalculateBounds` 和 `Clear`。完整成员见 `_LUAINSTANCE_ScriptedMesh`。 |
| `MeshFilter` | `mesh`、`sharedMesh`。 |
| `Material` | `color`、`mainTexture`、`mainTextureOffset`、`mainTextureScale`、`shader`、`SetColor`、`SetFloat`、`SetInt`、`SetVector`、`SetMatrix`、`SetTexture`、`GetColor`、`GetFloat`、`GetVector`、`HasProperty`、`EnableKeyword`、`DisableKeyword`。 |
| `Texture`、`Texture2D`、`Texture3D`、`RenderTexture`、`Cubemap`、`CubemapArray`、`GraphicsTexture` | 纹理基础类型，提供 `width`、`height`、`format`、`filterMode` 和 `wrapMode`。其中 `GraphicsTexture`（`UnityEngine.Rendering.GraphicsTexture`）为当前游戏版本新增的类型。`Texture2D` 还公开了 `SetPixel`、`SetPixels`、`GetPixel`、`Apply`、`EncodeToPNG`、`EncodeToJPG` 和 `LoadImage`。 |
| `Shader` | `Find(name)`、`isSupported`、`passCount`、`renderQueue`。 |
| `Camera` | `_LUAINSTANCE_ScriptedCamera` 列出了完整的绑定，包括 `fieldOfView`、`nearClipPlane`、`farClipPlane`、`orthographic`、`orthographicSize`、`clearFlags`、`backgroundColor`、`cullingMask`、`targetTexture`、`Render`、`ScreenPointToRay`、`WorldToScreenPoint`、`ScreenToWorldPoint`、`ViewportToWorldPoint`，以及多项渲染管线的只读属性。 |
| `Canvas` | `renderMode`、`worldCamera`、`sortingOrder`、`pixelPerfect`、`planeDistance`。 |
| `CanvasGroup` | `alpha`、`interactable`、`blocksRaycasts`。 |
| `LookAtConstraint`、`AimConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint` | `weight`、`constraintActive`、`AddSource`、`RemoveSource`、`SetSource`。 |
| `Gradient` | `colorKeys`、`alphaKeys`、`Evaluate`、`mode`。 |
| `ScriptableCullingParameters` | 用于设置剔除管线参数的结构体。 |

### 动画 [#animation]

| 类型 | 说明 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`、`avatar`、`rootPosition`、`rootRotation`、`applyRootMotion`、`speed`、`updateMode`、`cullingMode`、`GetFloat`／`SetFloat`、`GetBool`／`SetBool`、`GetInteger`／`SetInteger`、`SetTrigger`、`ResetTrigger`、`IsInTransition`、`Play`、`CrossFade`、`GetCurrentAnimatorStateInfo`、`GetLayerWeight`、`SetLayerWeight`、`GetIKPosition`、`SetIKPosition`、`SetIKRotation`、`GetBoneTransform`。 |
| `Animation` | 旧版动画组件，支持播放和交叉淡化，可通过 IsPlaying 查询播放状态。 |
| `AnimationClip` | `name`、`length`、`frameRate`、`wrapMode`、`events`。 |
| `AnimationCurve` | `keys`、`Evaluate`、`AddKey`、`MoveKey`。 |
| `AnimationEvent` | `functionName`、`time`、`floatParameter`、`intParameter`、`stringParameter`。 |
| `AnimationState` | 表示旧版动画的状态。 |
| `AnimatorOverrideController`、`RuntimeAnimatorController` | Animator 控制器资源，其中覆盖控制器可用 `this[clipName]` 索引器访问对应的动画片段。 |
| `AnimatorControllerParameter` | `name`、`type`、`defaultFloat`、`defaultInt`、`defaultBool`。 |
| `Avatar`、`AvatarMask` | Unity 的人形 Avatar 资源及其遮罩。 |
| `Motion` | 混合树所用的运动资源基类。 |

Animator 的查询方法会返回 `AnimatorClipInfo`、`AnimatorStateInfo` 或 `AnimatorTransitionInfo` 等值类型，这三种结构体也有对应的包装类。

### 物理 [#physics]

| 类型 | 说明 |
| --- | --- |
| `Rigidbody` | `mass`、`drag`、`angularDrag`、`useGravity`、`isKinematic`、`velocity`、`angularVelocity`、`position`、`rotation`、`AddForce`、`AddTorque`、`AddForceAtPosition`、`MovePosition`、`MoveRotation`、`Sleep`、`WakeUp`、`IsSleeping`。 |
| `ArticulationBody` | 包装 Physics-X 关节系统，提供驱动与关节设置、`linearVelocity` 和 `AddForce`。 |
| `Collider`、`BoxCollider`、`SphereCollider`、`CapsuleCollider`、`MeshCollider`、`WheelCollider`、`TerrainCollider`、`CharacterController` | 提供 `enabled`、`isTrigger`、`material`、`sharedMaterial`、`bounds`，各类型另有相应的尺寸字段，如 `size`、`radius`、`center` 和 `height`。 |
| `CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`Joint` | 标准物理关节的绑定，包括 `connectedBody`、`anchor`、`breakForce`、`xMotion`、`yMotion`、`zMotion` 以及各轴的驱动设置。 |
| `Collision`、`Collision2D` | 记录碰撞数据，包含 `relativeVelocity`、`contacts`、`impulse`、`gameObject`、`transform` 和 `rigidbody`。 |
| `Cloth` | 用于模拟布料的组件。 |
| `ConstantForce`、`ConstantForce2D` | 用于施加恒定力。 |
| `PhysicsMaterial2D` | 表示二维物理材质。 |
| `PhysicsUpdateBehaviour2D` | 供二维效应器使用的基类。 |

### 二维物理 [#physics-2d]

| 类型 | 说明 |
| --- | --- |
| `AnchoredJoint2D`、`Joint2D` | 供二维关节使用的基类。 |
| `AreaEffector2D`、`BuoyancyEffector2D`、`Effector2D` | 用于二维力场的效应器。 |
| `BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`Collider2D` | 二维碰撞体，可访问 `size`、`radius`、`edgeRadius`、`usedByComposite`，也可查询接触情况。 |

### 音频 [#audio]

| 类型 | 说明 |
| --- | --- |
| `AudioSource` | `clip`、`outputAudioMixerGroup`、`volume`、`pitch`、`mute`、`loop`、`priority`、`spatialBlend`、`dopplerLevel`、`rolloffMode`、`minDistance`、`maxDistance`、`Play`、`PlayOneShot`、`Stop`、`Pause`、`UnPause`、`isPlaying`、`time`、`timeSamples`。 |
| `AudioListener` | `volume`、`pause`。 |
| `AudioClip` | `length`、`samples`、`channels`、`frequency`、`loadState`、`GetData`、`SetData`。 |
| `AudioReverbZone` | 用于设置区域混响预设。 |
| `AudioBehaviour` | 各类音频行为的基类。 |

### 粒子系统 [#particles]

`ParticleSystem` 的包装类还公开了以下嵌套结构体：`Burst`、`ColliderData`、`CollisionModule`、`ColorBySpeedModule`、`ColorOverLifetimeModule`、`CustomDataModule`、`EmissionModule`、`EmitParams`、`ExternalForcesModule`、`ForceOverLifetimeModule`、`InheritVelocityModule`、`LifetimeByEmitterSpeedModule`、`LightsModule`、`LimitVelocityOverLifetimeModule`、`SubEmittersModule`、`MinMaxGradient`、`NoiseModule`、`Particle`、`PlaybackState`、`RotationBySpeedModule`、`RotationOverLifetimeModule`、`ShapeModule`、`SizeBySpeedModule`、`SizeOverLifetimeModule`、`TextureSheetAnimationModule`、`TrailModule`、`Trails`、`VelocityOverLifetimeModule`。它们与 Unity 中的同名模块一一对应，公开各自的开关和动画曲线。完整成员见 `_LUAINSTANCE_ScriptedParticleSystem`。

### 其他类型、场景与资源 [#misc--scene--assets]

| 类型 | 说明 |
| --- | --- |
| `Scene` | 表示场景的结构体，提供 `name`、`path`、`buildIndex`、`rootCount` 和 `GetRootGameObjects`。 |
| `TextMesh` | 旧版三维文本组件，可访问 `text`、`font`、`fontSize`、`color` 和 `alignment`。 |
| `BillboardAsset` | 可用平面替代图表现树木等模型的公告板资源。 |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 类型 | 说明 |
| --- | --- |
| `NavMesh` | 用于查询全局导航网格的静态成员，包括 `SamplePosition`、`Raycast`、`CalculatePath`、`FindClosestEdge`、`allAreas`、`GetAreaNames`，以及用于查询或设置导航网格连接的 `IsLinkActive`、`SetLinkActive`、`IsLinkOccupied`、`IsLinkValid`、`GetLinkOwner` 和 `SetLinkOwner`。这些成员通过 `UnityEngineAI.NavMesh.*` 访问，完整列表见 `_LUASTATIC_ScriptedNavMesh`。 |
| `NavMeshAgent` | 导航代理组件，可访问 `destination`、`speed`、`angularSpeed`、`acceleration`、`stoppingDistance`、`SetDestination`、`ResetPath`、`Warp`、`isStopped`、`remainingDistance` 和 `pathStatus`。完整成员见 `_LUAINSTANCE_ScriptedNavMeshAgent`。 |
| `NavMeshData` | 保存烘焙结果的导航网格资源。 |
| `NavMeshHit` | 保存 `SamplePosition` 或 `Raycast` 查询结果的结构体，包含 `position`、`normal`、`distance`、`mask` 和 `hit`。 |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| 类型 | 说明 |
| --- | --- |
| `UIBehaviour` | uGUI 的基类，可通过 `IsActive` 和 `IsDestroyed` 查询状态。 |
| `AnimationTriggers` | 保存 `Selectable` 使用的各个触发器名称，包括 `normalTrigger`、`highlightedTrigger`、`pressedTrigger`、`selectedTrigger` 和 `disabledTrigger`。 |
| `BaseMeshEffect` | 供修改网格的 UI 效果使用的基类。 |
| `BaseRaycaster` | 用于 UI 射线检测的基类。 |
| `Button` | 提供 `onClick` 事件、`interactable`、过渡效果和 `OnSubmit`，完整成员见 `_LUAINSTANCE_ScriptedButton`。 |
| `CanvasScaler` | `uiScaleMode`、`referenceResolution`、`screenMatchMode`、`matchWidthOrHeight`、`dynamicPixelsPerUnit`。 |
| `Dropdown` | `value`、`options`、`captionText`、`captionImage`、`itemText`、`itemImage`、`template`、`onValueChanged`。 |
| `FontData` | 存放文本样式的结构体，包含 `font`、`fontSize`、`fontStyle` 和 `alignment`。 |
| `Graphic` | 可渲染 UI 元素的基类，可访问 `color`、`material`、`raycastTarget`、`canvas`、`SetVerticesDirty` 和 `SetLayoutDirty`。 |
| `GraphicRaycaster` | 负责 Canvas 的射线检测，提供 `ignoreReversedGraphics` 和 `blockingObjects`。 |
| `GridLayoutGroup` | `cellSize`、`spacing`、`startCorner`、`startAxis`、`constraint`、`constraintCount`、`childAlignment`。 |
| `HorizontalLayoutGroup`、`VerticalLayoutGroup`、`HorizontalOrVerticalLayoutGroup`、`LayoutGroup` | `spacing`、`childAlignment`、`childForceExpandWidth`／Height、`childControlWidth`／Height。 |
| `Image` | `sprite`、`color`、`type`、`fillMethod`、`fillAmount`、`preserveAspect`、`raycastTarget`。 |
| `InputField` | `text`、`placeholder`、`characterLimit`、`contentType`、`lineType`、`onValueChanged`、`onEndEdit`、`ActivateInputField`、`DeactivateInputField`、`Select`。 |
| `LayoutElement` | `preferredWidth`、`preferredHeight`、`minWidth`、`minHeight`、`flexibleWidth`、`flexibleHeight`、`ignoreLayout`。 |
| `Mask` | `showMaskGraphic`、`IsRaycastLocationValid`。 |
| `MaskableGraphic` | 子图形可用 `maskable` 标志指示自身是否受遮罩影响。 |
| `Outline`、`Shadow` | `effectColor`、`effectDistance`、`useGraphicAlpha`。 |
| `Scrollbar` | `value`、`size`、`numberOfSteps`、`direction`、`onValueChanged`。 |
| `Selectable` | 可选中 UI 控件的基类，可访问 `interactable`、`targetGraphic`、`transition`、`colors`、`spriteState`、`animationTriggers`、`navigation` 和 `Select`。 |
| `Slider` | `minValue`、`maxValue`、`value`、`wholeNumbers`、`direction`、`onValueChanged`。 |
| `Text` | `text`、`font`、`fontSize`、`fontStyle`、`alignment`、`color`、`supportRichText`、`horizontalOverflow`、`verticalOverflow`、`resizeTextForBestFit`。 |
| `Toggle` | `isOn`、`group`、`graphic`、`onValueChanged`。 |
| `ToggleGroup` | `allowSwitchOff`、`NotifyToggleOn`、`AnyTogglesOn`、`ActiveToggles`、`SetAllTogglesOff`。 |
