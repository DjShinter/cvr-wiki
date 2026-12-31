---
title: "UnityEngine 绑定"
description: "ChilloutVR Lua 通过 UnityEngine、UnityEngine.AI 和 UnityEngine.UI 模块开放的 Unity 类型。"
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

脚本在场景中的大多数操作都通过这三个模块完成。`require("UnityEngine")` 提供 Unity 的核心类型，包括数学结构体、GameObject，以及渲染、动画、物理、音频和粒子相关类型。`require("UnityEngine.AI")` 提供导航类型，`require("UnityEngine.UI")` 提供 uGUI 组件。成员沿用 Unity 的名称，可以查阅 Unity 官方文档了解具体用途。脚本可以读取能够访问的任何对象的成员，但写入方法和大多数修改方法只能用于脚本所在内容中的对象（例外情况见[上下文与权限](./context-and-permissions#reading-and-changing-objects)）。

每个 Unity 类型都只开放部分成员。下表列出大多数脚本所需的成员，未逐一列出所有重载。使用未开放的成员会引发错误。游戏使用 Unity 6，因此 Lua 中可使用 `Rigidbody.linearVelocity`、`linearDamping` 和 `angularDamping` 等 Unity 6 的名称（旧名称 `velocity`、`drag` 和 `angularDrag` 仍可作为别名使用），以及 `GetEntityId` 和 `Time.timeAsRational` 等较新的成员。值、运算符和构造函数的用法见[绑定目录](./bindings)，访问规则见[上下文与权限](./context-and-permissions)。

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

这是类型最多的模块，因此下表按类型概述成员。其中 `Mesh`、`MeshFilter`、`CharacterController` 和 `RenderSettings` 四种类型仅供世界脚本使用，在 avatar 或道具脚本中使用这些类型均会引发错误。

### 核心数学与几何类型（结构体） [#core-math--geometry-structs]

这些都是值类型，读取时得到的是副本。可以直接调用类型来创建，例如 `UnityEngine.Vector3(x, y, z)`，也可以调用对应的函数，例如 `UnityEngine.NewVector3(x, y, z)` 和 `UnityEngine.NewQuaternion(x, y, z, w)`。

| 类型 | 成员 |
| --- | --- |
| `Vector2` | `x`、`y`，支持算术运算、点积、线性插值和模长计算。 |
| `Vector2Int` | 整数二维向量。 |
| `Vector3` | `x`、`y`、`z`，提供完整的数学运算接口（`Cross`、`Dot`、`Lerp`、`Slerp`、`Project`、`Reflect`、`Distance`、`magnitude`、`normalized`）。 |
| `Vector3Int` | 整数三维向量。 |
| `Vector4` | `x`、`y`、`z`、`w`，支持线性插值、投影、点积和距离计算。 |
| `Quaternion` | `x`、`y`、`z`、`w`，以及 `Euler`、`AngleAxis`、`LookRotation`、`Slerp`、`Inverse`、`RotateTowards`。 |
| `Matrix4x4` | 4 × 4 矩阵及其基本运算。 |
| `Color` | `r`、`g`、`b`、`a`，以及 `Lerp`、`HSVToRGB`、`RGBToHSV`。 |
| `Color32` | 每个通道占一个字节的颜色。 |
| `Rect` | `x`、`y`、`width`、`height`、`Contains`、`Overlaps`。 |
| `RectInt` | 整数矩形。 |
| `RectOffset` | 左、右、上、下四个方向的边距。 |
| `Bounds` | 轴对齐包围盒，包括 `center`、`extents`、`size`、`Contains`、`Encapsulate`、`Expand`、`Intersects`、`SqrDistance`。 |
| `BoundsInt` | 整数轴对齐包围盒。 |
| `BoneWeight` | 蒙皮网格的一组骨骼权重。 |
| `BoundingSphere` | 包围球的中心和半径。 |
| `RaycastHit`、`RaycastHit2D` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`textureCoord`。 |
| `ContactPoint` | 碰撞接触点（`point`、`normal`、`separation`、`thisCollider`、`otherCollider`）。 |
| `ConstraintSource` | `sourceTransform`、`weight`。 |
| `JointDrive`、`JointLimits`、`JointMotor`、`JointSpring`、`SoftJointLimit`、`SoftJointLimitSpring` | 物理关节参数结构体。 |
| `ArticulationDrive` | 关节体的驱动参数。 |
| `SphericalHarmonicsL2` | 环境光探针系数。 |
| `WheelHit` | 车轮碰撞体的地面接触数据。 |
| `LayerMask` | 层遮罩辅助方法。 |

### 静态辅助类型 [#static-helpers]

通过模块单例访问这些类型，例如 `UnityEngine.Mathf.Sin(x)`。

| 类型 | 成员 |
| --- | --- |
| `Mathf` | Unity 中 `Mathf` 的所有静态成员，包括 `Sin`、`Cos`、`Lerp`、`Clamp`、`PerlinNoise`、`Approximately` 等。 |
| `Time` | `time`、`deltaTime`、`fixedDeltaTime`、`timeScale`、`frameCount`。 |
| `Random` | `value`、`Range`、`insideUnitSphere`、`onUnitSphere`、`rotation`。 |
| `Physics` | `Raycast`、`SphereCast`、`BoxCast`、`Linecast`、`OverlapSphere`、`CheckSphere`、`gravity`、`AllLayers`。`IgnoreLayerCollision` 仅供世界脚本使用。按位置和方向执行射线检测时，`Raycast` 接收 `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)`，返回是否命中的标志和 `RaycastHit`。 |
| `Graphics` | 纹理拷贝和绘制辅助方法。 |
| `ColorUtility` | `TryParseHtmlString`、`ToHtmlStringRGB`。 |
| `AnimatorUtility` | 优化人形骨架的 Transform 或取消优化。 |
| `AudioRenderer`、`AudioSettings` | 播放设置。 |
| `RenderSettings` | 仅限世界脚本。`skybox`、环境光（`ambientLight`、`ambientMode` 及相关成员）、雾效（`fog`、`fogColor`、`fogDensity` 及相关成员）。 |
| `Compass` | 移动设备的指南针。该类型已开放，但在桌面端可能无效果。 |

### GameObject 层级、组件和变换 [#gameobject-tree-components-transforms]

| 类型 | 成员概述 |
| --- | --- |
| `UnityEngine.Object` | 所有 Unity 对象的基类，包括 `name`、`GetInstanceID`、`GetEntityId`、`ToString` 和相等性比较。未开放 `Destroy`，可使用 `SetActive(false)` 隐藏对象。 |
| `GameObject` | `name`、`tag`、`layer`、`activeSelf`、`activeInHierarchy`、`transform`、`SetActive`、`GetComponent(typeName)`、`GetComponentInChildren`、`GetComponents`、`TryGetComponent`。未开放 `AddComponent`。查找组件时传入类型名称，详见[组件查找辅助方法](./bindings#component-helpers)。`UnityEngine.GameObject(name)` 可以创建对象，`Instantiate` 和 `CreatePrimitive` 仅供世界脚本使用。 |
| `Transform` | `position`、`localPosition`、`rotation`、`localRotation`、`eulerAngles`、`localEulerAngles`、`localScale`、`lossyScale`、`parent`、`root`、`forward`、`up`、`right`、`Translate`、`Rotate`、`LookAt`、`Find`、`childCount`、`GetChild`、`SetParent`、`IsChildOf`、`GetSiblingIndex`、`SetSiblingIndex`、`TransformPoint`、`InverseTransformPoint`、`TransformDirection`、`InverseTransformDirection`。 |
| `RectTransform` | 另外提供 `anchoredPosition`、`anchoredPosition3D`、`sizeDelta`、`pivot`、`anchorMin`、`anchorMax`、`offsetMin`、`offsetMax`。 |
| `Component`、`Behaviour`、`MonoBehaviour`、`ScriptableObject`、`StateMachineBehaviour`、`TrackedReference` | 基类接口，主要包括 `gameObject`、`transform`、`enabled` 和相等性比较。 |

### 渲染与网格 [#rendering--mesh]

| 类型 | 说明 |
| --- | --- |
| `Renderer`、`MeshRenderer`、`SkinnedMeshRenderer`、`BillboardRenderer`、`CanvasRenderer` | `enabled`、`material`、`sharedMaterial`、`materials`、`sharedMaterials`、`bounds`、`sortingLayerName`、`sortingLayerID`、`sortingOrder`、`receiveShadows`、`shadowCastingMode`。`SkinnedMeshRenderer` 另外提供 `GetBlendShapeWeight`、`SetBlendShapeWeight`、`rootBone` 和 `bones`。只有位于脚本所在内容中的渲染器才能修改材质。 |
| `Mesh` | 仅限世界脚本。`vertices`、`normals`、`tangents`、`uv` 到 `uv8`、`colors`、`triangles`、`bounds`、`bindposes`、`boneWeights`、`blendShapeCount`、`GetBlendShapeName`、`SetVertices`、`SetTriangles`、`RecalculateNormals`、`RecalculateBounds`、`Clear`。可用 `UnityEngine.Mesh()` 创建网格，[运行时网格生成](../examples/runtime-mesh-gen)示例展示了如何构建立方体。 |
| `MeshFilter` | 仅限世界脚本。`mesh`。 |
| `Material` | `color`、`mainTexture`、`mainTextureOffset`、`mainTextureScale`、`shader`、`renderQueue`、`SetColor`、`SetFloat`、`SetInteger`、`SetVector`、`SetMatrix`、`SetTexture`、`GetColor`、`GetFloat`、`GetInteger`、`GetVector`、`HasProperty`、`EnableKeyword`、`DisableKeyword`。Lua 无法创建材质。 |
| `Texture`、`Texture2D`、`Texture3D`、`RenderTexture`、`Cubemap`、`CubemapArray`、`GraphicsTexture` | `width`、`height`、`format`、`filterMode`、`wrapMode`。`Texture2D` 另外提供 `SetPixel`、`SetPixels`、`GetPixel`、`GetPixels`、`ReadPixels` 和 `Apply`。其中只有 `Cubemap` 和 `CubemapArray` 可以用 Lua 创建。 |
| `Shader` | `Find(name)`、`isSupported`、`passCount`、`renderQueue`。 |
| `Camera` | `fieldOfView`、`nearClipPlane`、`farClipPlane`、`orthographic`、`orthographicSize`、`clearFlags`、`backgroundColor`、`cullingMask`、`targetTexture`、`Render`、`ScreenPointToRay`、`WorldToScreenPoint`、`ScreenToWorldPoint`、`ViewportToWorldPoint`，以及多种只读渲染属性。`GetSkyboxMaterial` 仅供世界脚本使用。 |
| `Canvas` | `renderMode`、`worldCamera`、`sortingOrder`、`pixelPerfect`、`planeDistance`。 |
| `CanvasGroup` | `alpha`、`interactable`、`blocksRaycasts`。 |
| `LookAtConstraint`、`AimConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint` | `weight`、`constraintActive`、`AddSource`、`RemoveSource`。 |
| `Gradient` | `colorKeys`、`alphaKeys`、`Evaluate`、`mode`。 |
| `ScriptableCullingParameters` | 剔除流程的参数结构体。 |

### 动画 [#animation]

| 类型 | 说明 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`、`avatar`、`rootPosition`、`rootRotation`、`applyRootMotion`、`speed`、`updateMode`、`cullingMode`、`GetFloat`/`SetFloat`、`GetBool`/`SetBool`、`GetInteger`/`SetInteger`、`SetTrigger`、`ResetTrigger`、`IsInTransition`、`Play`、`CrossFade`、`GetCurrentAnimatorStateInfo`、`GetLayerWeight`、`SetLayerWeight`、`GetIKPosition`、`SetIKPosition`、`SetIKRotation`、`GetBoneTransform`。 |
| `Animation` | 旧版动画组件（play、crossfade、IsPlaying）。 |
| `AnimationClip` | `name`、`length`、`frameRate`、`wrapMode`、`events`。 |
| `AnimationCurve` | `keys`、`Evaluate`、`AddKey`、`MoveKey`。 |
| `AnimationEvent` | `functionName`、`time`、`floatParameter`、`intParameter`、`stringParameter`。 |
| `AnimationState` | 旧版动画状态。 |
| `AnimatorOverrideController`、`RuntimeAnimatorController` | Animator 控制器资源。覆盖控制器提供 `this[clipName]` 索引器。 |
| `AnimatorControllerParameter` | `name`、`type`、`defaultFloat`、`defaultInt`、`defaultBool`。 |
| `Avatar`、`AvatarMask` | 人形 Avatar 资源及遮罩。 |
| `Motion` | 混合树中动作的基类。 |

`AnimatorClipInfo`、`AnimatorStateInfo` 和 `AnimatorTransitionInfo` 结构体也已开放，是查询 Animator 时返回的值类型。

### 物理 [#physics]

| 类型 | 说明 |
| --- | --- |
| `Rigidbody` | `mass`、`linearDamping`、`angularDamping`、`useGravity`、`isKinematic`、`linearVelocity`、`angularVelocity`、`position`、`rotation`、`AddForce`、`AddTorque`、`AddForceAtPosition`、`MovePosition`、`MoveRotation`、`Sleep`、`WakeUp`、`IsSleeping`。 |
| `ArticulationBody` | 关节体，包括驱动和关节设置、`linearVelocity`、`AddForce`。 |
| `Collider`、`BoxCollider`、`SphereCollider`、`CapsuleCollider`、`MeshCollider`、`WheelCollider`、`TerrainCollider`、`CharacterController` | `enabled`、`isTrigger`、`material`、`sharedMaterial`、`bounds`，以及各类型特有的尺寸字段（`size`、`radius`、`center`、`height`）。`CharacterController` 仅供世界脚本使用。 |
| `CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`Joint` | 标准物理关节接口，包括 `connectedBody`、`anchor`、`breakForce`、`xMotion`、`yMotion`、`zMotion` 和各轴的驱动设置。 |
| `Collision`、`Collision2D` | 碰撞数据，包括 `relativeVelocity`、`contacts`、`impulse`、`gameObject`、`transform`、`rigidbody`。 |
| `Cloth` | 布料模拟组件。 |
| `ConstantForce`、`ConstantForce2D` | 施加恒定力的组件。 |
| `PhysicsMaterial2D` | 二维物理材质。 |
| `PhysicsUpdateBehaviour2D` | 二维效应器的基类。 |

### 二维物理 [#physics-2d]

| 类型 | 说明 |
| --- | --- |
| `AnchoredJoint2D`、`Joint2D` | 二维关节基类。 |
| `AreaEffector2D`、`BuoyancyEffector2D`、`Effector2D` | 二维力场效应器。 |
| `BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`Collider2D` | 二维碰撞体，包括 `size`、`radius`、`edgeRadius` 和接触查询方法。 |

### 音频 [#audio]

| 类型 | 说明 |
| --- | --- |
| `AudioSource` | `clip`、`outputAudioMixerGroup`、`volume`、`pitch`、`mute`、`loop`、`priority`、`spatialBlend`、`dopplerLevel`、`rolloffMode`、`minDistance`、`maxDistance`、`Play`、`PlayOneShot`、`Stop`、`Pause`、`UnPause`、`isPlaying`、`time`、`timeSamples`。 |
| `AudioListener` | 组件本身（`enabled`、`velocityUpdateMode`）。未开放全局监听器音量。 |
| `AudioClip` | `length`、`samples`、`channels`、`frequency`、`loadState`、`GetData`。 |
| `AudioReverbZone` | 区域混响预设。 |
| `AudioBehaviour` | 基类。 |

### 粒子 [#particles]

`ParticleSystem` 附带以下模块类型：`Burst`、`ColliderData`、`CollisionModule`、`ColorBySpeedModule`、`ColorOverLifetimeModule`、`CustomDataModule`、`EmissionModule`、`EmitParams`、`ExternalForcesModule`、`ForceOverLifetimeModule`、`InheritVelocityModule`、`LifetimeByEmitterSpeedModule`、`LightsModule`、`LimitVelocityOverLifetimeModule`、`SubEmittersModule`、`MinMaxGradient`、`NoiseModule`、`Particle`、`PlaybackState`、`RotationBySpeedModule`、`RotationOverLifetimeModule`、`ShapeModule`、`SizeBySpeedModule`、`SizeOverLifetimeModule`、`TextureSheetAnimationModule`、`TrailModule`、`Trails`、`VelocityOverLifetimeModule`。这些类型分别对应 Unity 中的同名模块，并开放相应的开关和曲线。

### 其他类型、场景与资源 [#misc--scene--assets]

| 类型 | 说明 |
| --- | --- |
| `Scene` | `name`、`path`、`buildIndex`、`rootCount`、`isLoaded`、`IsValid`。 |
| `TextMesh` | 旧版三维文本，包括 `text`、`font`、`fontSize`、`color`、`alignment`。 |
| `BillboardAsset` | 用于树木或替身模型的公告板资源。 |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 类型 | 概述 |
| --- | --- |
| `NavMesh` | 导航网格查询，包括 `SamplePosition`、`Raycast`、`CalculatePath`、`FindClosestEdge`、`AllAreas`、`GetAreaNames`，以及导航网格连接辅助方法（`IsLinkActive`、`SetLinkActive`、`IsLinkOccupied`、`IsLinkValid`、`GetLinkOwner`、`SetLinkOwner`）。通过 `UnityEngineAI.NavMesh.*` 访问。 |
| `NavMeshAgent` | 导航代理组件，包括 `destination`、`speed`、`angularSpeed`、`acceleration`、`stoppingDistance`、`SetDestination`、`ResetPath`、`Warp`、`isStopped`、`remainingDistance`、`pathStatus`。 |
| `NavMeshData` | 烘焙生成的导航网格资源。 |
| `NavMeshHit` | `SamplePosition` / `Raycast` 返回的结果结构体，包括 `position`、`normal`、`distance`、`mask`、`hit`。 |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| 类型 | 概述 |
| --- | --- |
| `UIBehaviour` | uGUI 基类，提供 `IsActive` 和 `IsDestroyed`。 |
| `AnimationTriggers` | `Selectable` 的一组触发器名称（`normalTrigger`、`highlightedTrigger`、`pressedTrigger`、`selectedTrigger`、`disabledTrigger`）。 |
| `BaseMeshEffect` | 修改 UI 网格的效果组件基类。 |
| `BaseRaycaster` | UI 射线检测器的基类。 |
| `Button` | `interactable`、过渡效果、`OnSubmit`。 |
| `CanvasScaler` | `uiScaleMode`、`referenceResolution`、`screenMatchMode`、`matchWidthOrHeight`、`dynamicPixelsPerUnit`。 |
| `Dropdown` | `value`、`options`、`captionText`、`captionImage`、`itemText`、`itemImage`、`template`。 |
| `FontData` | 文本样式结构体，包括 `font`、`fontSize`、`fontStyle`、`alignment`。 |
| `Graphic` | 可渲染 UI 图形的基类，包括 `color`、`raycastTarget`、`canvas`、`mainTexture`、`CrossFadeColor`、`CrossFadeAlpha`。 |
| `GraphicRaycaster` | Canvas 射线检测器，包括 `ignoreReversedGraphics`、`blockingObjects`。 |
| `GridLayoutGroup` | `cellSize`、`spacing`、`startCorner`、`startAxis`、`constraint`、`constraintCount`、`childAlignment`。 |
| `HorizontalLayoutGroup`、`VerticalLayoutGroup`、`HorizontalOrVerticalLayoutGroup`、`LayoutGroup` | `spacing`、`childAlignment`、`childForceExpandWidth`/Height、`childControlWidth`/Height。 |
| `Image` | `sprite`、`color`、`type`、`fillMethod`、`fillAmount`、`preserveAspect`、`raycastTarget`。 |
| `InputField` | `text`、`placeholder`、`characterLimit`、`contentType`、`lineType`、`ActivateInputField`、`DeactivateInputField`、`Select`。 |
| `LayoutElement` | `preferredWidth`、`preferredHeight`、`minWidth`、`minHeight`、`flexibleWidth`、`flexibleHeight`、`ignoreLayout`。 |
| `Mask` | `showMaskGraphic`、`IsRaycastLocationValid`。 |
| `MaskableGraphic` | 子图形的 `maskable` 标志。 |
| `Outline`、`Shadow` | `effectColor`、`effectDistance`、`useGraphicAlpha`。 |
| `Scrollbar` | `value`、`size`、`numberOfSteps`、`direction`。 |
| `Selectable` | 可选中 UI 控件的基类，包括 `interactable`、`targetGraphic`、`transition`、`colors`、`spriteState`、`animationTriggers`、`navigation`、`Select`。 |
| `Slider` | `minValue`、`maxValue`、`value`、`wholeNumbers`、`direction`。 |
| `Text` | `text`、`font`、`fontSize`、`fontStyle`、`alignment`、`color`、`supportRichText`、`horizontalOverflow`、`verticalOverflow`、`resizeTextForBestFit`。 |
| `Toggle` | `isOn`、`group`、`graphic`。 |
| `ToggleGroup` | `allowSwitchOff`、`NotifyToggleOn`、`AnyTogglesOn`、`ActiveToggles`、`SetAllTogglesOff`。 |

Lua 无法使用 uGUI 事件属性（`onClick`、`onValueChanged`、`onEndEdit`、`onSubmit`）。游戏未提供这些事件对象的 Lua 版本，因此读取属性会引发错误，脚本也无法向这些事件添加监听器。可以在 `Update` 中读取 `value`、`isOn` 或 `text`，需要让玩家点击对象时，使用 [CVR Interactable](/cck/components/cvr-interactable) 并配置 Lua Function Call 操作。
