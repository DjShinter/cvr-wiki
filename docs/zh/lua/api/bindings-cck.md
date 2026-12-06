---
title: "CCK 与 RCC 绑定"
description: "供 ChilloutVR Lua 通过 CVR.CCK 和 RCC 模块访问的 CCK 组件及 Realistic Car Controller 类型。"
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua 通过两个模块访问 CCK 组件和车辆。`require("CVR.CCK")` 提供 83 种 CCK 组件类型，以及相应的枚举和少量构造函数，`require("RCC")` 则提供 20 种 Realistic Car Controller 类型。移植旧脚本时需留意，当前游戏版本已不再开放 `CVRAvatarPickupMarker`、`SpawnablePickupMarker` 或视频播放器的 `ControlPermission`。

包装类的工作原理见[绑定目录](./bindings)，各组件的具体用途见 [CCK 组件文档](/cck/)。

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

此模块注册了 83 种 CCK 类型，以下按用途列出。

### avatar 与可拾取对象 [#avatar--pickup]

| 包装类型 | 说明 |
| --- | --- |
| `CVRAvatar` | avatar 的根组件，提供 `voicePitch`、`voiceGain`、音素口型设置、`CVRAvatarVisemeMode` 和 `CVRAvatarVoiceParent`。 |
| `CVRAvatarAdvancedTaggingEntry` | avatar 的一条高级标签条目，记录标签类型和标签掩码。 |
| `CVRPickupObject` | 使对象可拾取的组件，提供 `gripType`、`maximumGrabDistance`、`autoHold`、`disallowTheft`、`IsPickedUp`、`GrabbedBy`、`HeldBy`、`IsHeldByOther` 和 `IsGrabbedByMe`。 |
| `CVRAttachment` | 将对象附着到骨骼或追踪器，提供 `AttachmentType`、`BoneType` 和 `TrackerType`。 |
| `Pickupable`、`SnappingReference`、`CVRSnappingPoint` | 用于拾取和吸附道具。 |

### Advanced Avatar Settings（AAS） [#advanced-avatar-settings]

| 包装类型 | 说明 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | 指向菜单的指针实例。 |
| `CVRAdvancedAvatarSettingsTrigger` | 用作指针目标的 AAS 触发区域。 |

### 可生成道具与联网状态 [#spawnable--networked-state]

| 包装类型 | 说明 |
| --- | --- |
| `CVRSpawnable` | 道具的根组件，提供 `props`、`subSyncs`、生成元数据、`SpawnableType` 和 `PropPrivacy`。 |
| `CVRSpawnableValue` | 可生成道具的一项同步值。 |
| `CVRSpawnableMenuValue` | 与菜单绑定的道具值，可用 `CCK.NewCVRSpawnableMenuValue()` 创建。 |
| `CVRSpawnableSubSync` | 同步道具子对象变换的条目，可用 `CCK.NewCVRSpawnableSubSync()` 创建。 |
| `CVRSpawnableTrigger` | 道具上的触发区域。 |
| `CVRObjectSync`、`CVRObjectSyncTask` | 通用的对象网络同步组件及其驱动任务（`TaskType`）。 |
| `CVRParameterStream`、`CVRParameterStreamEntry` | 用于通过网络传输参数值，提供 `ReferenceType`。 |
| `CVRVariableBuffer` | 供多个脚本共享变量的缓冲区。 |

### 驱动组件 [#drivers]

| 包装类型 | 说明 |
| --- | --- |
| `AnimatorDriver`、`AnimatorDriverTask`、`CVRAnimatorDriver` | 将 CCK 数据源的值用于驱动 Animator 参数（`AnimatorType`）。 |
| `BodyControl`、`BodyControlTask` | 供启用或禁用身体 IK 的区域使用（`BodyMask`）。 |
| `CVRAudioDriver`、`CVRAudioMaterialParser` | 根据音频数据驱动材质（`AudioDataType`）。 |
| `CVRMaterialDriver`、`CVRMaterialDriverTask`、`CVRMaterialUpdater`、`CVRGlobalMaterialPropertyUpdater`、`CVRGlobalShaderUpdater` | 用于在运行时驱动材质和着色器（`Type`）。 |
| `CVRCustomRenderTextureUpdater` | 用于刷新 Custom Render Texture（CRT）。 |

:::note[public-nightly 即将推出的变更]
自构建版本 27128313（2026-12-03）起，`CVRCustomRenderTextureUpdater` 的包装类提供 `updatePeriod : float` 属性，以秒为单位指定更新间隔（`0` 表示每帧更新）。无论组件归谁所有，avatar、道具和世界脚本均可读取该属性，事件脚本则无法读取。只有组件位于脚本所在内容中时，脚本才能设置该属性（`SELF` 作用域）。详见 [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)。
:::

### 交互 [#interaction]

| 包装类型 | 说明 |
| --- | --- |
| `CVRInteractable` | 将对象标记为可交互。`CustomTrigger()` 会执行自定义触发器的操作，`CustomTriggerAtIndex(int)` 则只执行指定索引的一项。 |
| `CVRInteractableAction` | 表示一项可绑定的操作（`ActionRegister`、`ExecutionType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`）。 |
| `CVRInteractableActionData`、`CVRInteractableActionOperation` | 保存操作对应类型的执行数据（`ActionType`）。 |
| `CVRToggleStatePointer`、`CVRToggleStateTrigger` | 用于切换状态的指针和触发区域。 |
| `CVRAction` | 操作的标记组件。 |
| `CVRPointer` | 用于菜单和交互的指针组件。 |
| `Interactable` | 定义在 `ABI_RC.Core.InteractionSystem.Base` 中的可交互对象基类。 |

### 世界与实例 [#world--instance]

| 包装类型 | 说明 |
| --- | --- |
| `CVRBuilderSpawnable` | 用于在世界中注册可生成道具。 |
| `CVRDataStore` | 用于保存世界数据的组件。 |
| `CVRDistanceConstrain`、`CVRDistanceLod`、`CVRDistanceLodGroup` | 用于按距离施加约束和控制细节层级（LOD）。 |
| `CVRMovementParent` | 将指定 Transform 设为玩家移动的父级参照。 |
| `CVRNavController` | 让 AI 沿导航网格移动。 |
| `CVRObjectCatalogCategory`、`CVRObjectCatalogEntry`、`CVRObjectLibrary` | 用于管理世界中的对象目录和对象库。 |
| `CVRMirror` | 用于实现镜面反射的组件。 |
| `CVRPortalMarker` | 用于标记传送门目的地。 |
| `CVRSkyboxManipulator` | 用于在运行时控制天空盒。 |
| `CVRCameraHelper` | 用于处理摄像机视锥的辅助组件。 |
| `CVRBlitter` | 用于拷贝 RenderTexture。 |
| `CVRSharedPhysicsController` | 控制共享物理场景。 |
| `FluidVolume` | 允许玩家游泳的区域。 |
| `GravityZone` | 在指定区域内覆盖重力设置。 |
| `GameInstanceController` | 按实例运行的控制器。 |
| `ScoreBoardController`、`ScoreBoardDisplayElementsTeam` | 用于显示计分板界面。 |
| `ControlPoint` | 用作任务目标的占领点。 |

### 触觉反馈与面部追踪 [#haptics--face-tracking]

| 包装类型 | 说明 |
| --- | --- |
| `CVRHapticZone`、`CVRHapticAreaChest` | 用于划定触觉反馈区域。 |
| `CVRFaceTracking` | 用于访问面部追踪参数。 |
| `CVRParticleSound` | 在粒子发生碰撞时播放音效。 |

:::note[public-nightly 即将推出的变更]
自构建版本 27075534（2026-12-02）起，`CVRFaceTracking` 的包装类新增了下表所列成员。与现有属性一样，这些成员可由 avatar、道具和世界脚本读取，组件归谁所有均不影响读取权限，事件脚本则无法读取。两个 `PauseBuiltIn` 属性只能在脚本所在内容内的组件上设置（`SELF` 作用域）。通过 `CCK.CVRFaceTracking` 可调用静态辅助方法。各成员控制的行为见 [CVR Face Tracking](/cck/components/cvr-face-tracking)。

| 成员 | 说明 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 可读写，决定组件在映射闭眼表情时能否暂停内置的眨眼动作。 |
| `PauseBuiltInGaze : bool` | 可读写，决定组件在映射表示注视方向的表情时能否暂停内置的眼球转动。 |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | 静态方法。列表中只要有一个处于活动状态且启用了面部追踪的组件，在最近一次本地更新中执行了眼部或嘴部处理，就返回 true。眼部处理要求有眼动追踪数据、已设置 `FaceMesh` 且处于 Unified Expressions 模式，嘴部处理要求有嘴部追踪数据，两种模式均可。`eyes` 和 `mouth` 分别表示有无组件执行对应的处理，远端副本不计入结果。 |

构建版本 27128313（2026-12-03）移除了 27075534 新增的其余成员，即 `IsLocal`、`OverridesBlinking`、`OverridesGaze`、`SyncUpdatedEyeExpressions`、`SyncUpdatedMouthExpressions` 及静态成员 `AnyBlinkingOverride` 和 `AnyGazeOverride`。如果脚本在较早的 public-nightly 构建版本中用到了这些成员，必须移除相应引用。
:::

### 战斗与伤害 [#combat--damage]

| 包装类型 | 说明 |
| --- | --- |
| `CombatSystem` | 定义战斗规则（`RespawnBehavior`）。 |
| `Damage`、`DamageHit` | 表示伤害事件。 |
| `Health`、`ObjectHealth` | 用于记录生命值的组件。 |
| `GunController` | 用于控制枪械。 |
| `ForceApplicator` | 用于产生推力或击退效果。 |
| `PhysicsInfluencer` | 对单个对象施加物理影响。 |

### 视频播放 [#video]

| 包装类型 | 说明 |
| --- | --- |
| `CVRVideoPlayer` | 视频播放器，提供 `Play`、`Pause`、`Next`、`Previous`、`SetVideo`、`SetTime`、`IsPlaying`、`CurrentPlaylist` 和 `CurrentPlaylistVideo`（`PlayerState`）。 |
| `CVRVideoPlayerPlaylist`、`CVRVideoPlayerPlaylistEntity` | 用于按播放列表播放视频。 |

### 着色器 [#shaders]

| 包装类型 | 说明 |
| --- | --- |
| `PlayerMaterialParser` | 按玩家解析全局着色器属性值。 |

### 脚本桥接 [#scripting-bridge]

| 包装类型 | 说明 |
| --- | --- |
| `CVRBaseLuaBehaviour` | CVR 各类 Lua 脚本组件的基类，详见 [Lua 脚本组件](./lua-behaviour)。 |
| `CVRLuaClientBehaviour` | 道具和 avatar 上的客户端 Lua 脚本组件。 |
| `CVRBaseLuaBehaviour.BoundObject` | 表示 `BoundObjects` 中一项绑定的结构体，记录名称和引用。 |
| `CVRAssetInfo` | 记录资源根对象上的 `AssetType`、GUID 和上传信息。 |

### CCK 模块的静态枚举 [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` 使用 `UserData.CreateStatic` 注册枚举，访问时无需包装类实例，可直接写成 `CCK.PropPrivacy.Private`。这些枚举包括 `ActionRegister`、`ActionType`、`AnimatorType`、`AssetType`、`AttachmentType`、`AudioDataType`、`BodyMask`、`BoneType`、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent`、`ExecutionType`、`GripType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`、`PlayerState`、`PropPrivacy`、`ReferenceType`、`RespawnBehavior`、`SpawnableType`、`Tags`、`TaskType`、`TrackerType` 和 `Type`（`CVRMaterialDriverTask.Type`）。

### CCK 模块的构造函数 [#cck-module-constructors]

大多数 CCK 类型的对象都要从场景中获取，少数几种可以直接用 Lua 创建。

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC`（Realistic Car Controller） [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| 包装类型 | 说明 |
| --- | --- |
| `RCC` | RCC 的统一访问入口。 |
| `RCC_CarControllerV3` | 车辆控制器，提供油门、制动、转向、挡位、音频设置及车轮损伤相关接口。 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 用于配置物理子步的结构体。 |
| `RCC_CarControllerV3.Gear` | 用于记录单个挡位传动比的结构体。 |
| `RCC_Camera`、`RCC_CinematicCamera` | 用于车辆的摄像机系统。 |
| `RCC_Caliper`、`RCC_Exhaust`、`RCC_Light`、`RCC_Mirror` | 构成车辆外观的部件。 |
| `RCC_Core`、`RCC_Settings`、`RCC_Version`、`RCC_AssetPaths` | 用于访问 RCC 的全局状态与配置。 |
| `RCC_FuelStation`、`RCC_RepairStation`、`RCC_Teleporter`、`RCC_Waypoint`、`RCC_SceneManager` | 为车辆提供支持、放置于世界中的组件。 |
| `RCC_Inputs` | 记录油门、制动、转向、手刹及离合器输入的结构体。 |

模块提供的 `AudioType`、`IndicatorsOn`、`WheelDamage` 和 `WheelType` 均为 `RCC_CarControllerV3` 的嵌套枚举。
