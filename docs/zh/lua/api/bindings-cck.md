---
title: "CCK 与 RCC 绑定"
description: "在 ChilloutVR Lua 中通过 CVR.CCK 和 RCC 模块访问 CCK 组件和 Realistic Car Controller 类型。"
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua 可以通过两个模块访问 CCK 组件和车辆。`require("CVR.CCK")` 提供 83 种 CCK 组件类型，以及它们的枚举和几个构造函数。`require("RCC")` 提供 20 种 Realistic Car Controller 类型。如果你要移植旧脚本，请留意当前构建版本已无法访问 `CVRAvatarPickupMarker`、`SpawnablePickupMarker` 和视频播放器的 `ControlPermission`。

包装类的工作方式见[绑定目录](./bindings)。各组件的具体用途见 [CCK 组件页面](/cck/)。

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

这个模块注册了 83 种 CCK 类型。下表按用途分类。

### 角色与可拾取对象

| 包装类型 | 概要 |
| --- | --- |
| `CVRAvatar` | 角色的根组件。提供 `voicePitch`、`voiceGain`、音素口型设置、`CVRAvatarVisemeMode` 和 `CVRAvatarVoiceParent`。 |
| `CVRAvatarAdvancedTaggingEntry` | 角色上的一条高级标签记录，包含标签类型和标签遮罩。 |
| `CVRPickupObject` | 拾取组件，提供 `gripType`、`maximumGrabDistance`、`autoHold`、`disallowTheft`、`IsPickedUp`、`GrabbedBy`、`HeldBy`、`IsHeldByOther` 和 `IsGrabbedByMe`。 |
| `CVRAttachment` | 将对象附着到骨骼或追踪器上。提供 `AttachmentType`、`BoneType` 和 `TrackerType`。 |
| `Pickupable`、`SnappingReference`、`CVRSnappingPoint` | 支持道具的拾取和吸附。 |

### Advanced Avatar Settings（AAS，高级角色设置）

| 包装类型 | 概要 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | 菜单指针实例。 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS 的触发区域，也是指针的目标。 |

### 可生成道具与网络同步状态

| 包装类型 | 概要 |
| --- | --- |
| `CVRSpawnable` | 道具的根组件。提供 `props`、`subSyncs`、生成时的元数据、`SpawnableType` 和 `PropPrivacy`。 |
| `CVRSpawnableValue` | 可生成道具上的一个同步值。 |
| `CVRSpawnableMenuValue` | 绑定到菜单的可生成道具值，通过 `CCK.NewCVRSpawnableMenuValue()` 创建。 |
| `CVRSpawnableSubSync` | 可生成道具上的子对象同步条目，用于同步子对象的变换，通过 `CCK.NewCVRSpawnableSubSync()` 创建。 |
| `CVRSpawnableTrigger` | 可生成道具上的触发区域。 |
| `CVRObjectSync`、`CVRObjectSyncTask` | 通用的网络对象同步组件及其驱动任务（`TaskType`）。 |
| `CVRParameterStream`、`CVRParameterStreamEntry` | 通过网络同步的参数流，提供 `ReferenceType`。 |
| `CVRVariableBuffer` | 脚本之间共用的变量缓冲区。 |

### 驱动器

| 包装类型 | 概要 |
| --- | --- |
| `AnimatorDriver`、`AnimatorDriverTask`、`CVRAnimatorDriver` | 用 CCK 的数据源驱动 Animator 参数（`AnimatorType`）。 |
| `BodyControl`、`BodyControlTask` | 启用或禁用身体 IK 的区域（`BodyMask`）。 |
| `CVRAudioDriver`、`CVRAudioMaterialParser` | 用音频驱动材质（`AudioDataType`）。 |
| `CVRMaterialDriver`、`CVRMaterialDriverTask`、`CVRMaterialUpdater`、`CVRGlobalMaterialPropertyUpdater`、`CVRGlobalShaderUpdater` | 在运行时驱动材质或着色器（`Type`）。 |
| `CVRCustomRenderTextureUpdater` | 刷新 Custom Render Texture（CRT）。 |

:::note[Coming in public-nightly]
从构建版本 27128313（2026-12-03）起，`CVRCustomRenderTextureUpdater` 的包装类提供 `updatePeriod : float` 属性，用秒数表示更新间隔（`0` 表示每帧更新）。角色、道具和世界脚本可以读取任意所有者的组件上的这个属性，事件脚本无法读取。只有你自己的内容中的组件才能设置该属性（`SELF` 作用域）。参见 [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)。
:::

### 交互

| 包装类型 | 概要 |
| --- | --- |
| `CVRInteractable` | 将对象标记为可交互对象。`CustomTrigger()` 会触发其自定义触发器的操作，`CustomTriggerAtIndex(int)` 则按索引触发其中一个操作。 |
| `CVRInteractableAction` | 一个可绑定的操作（`ActionRegister`、`ExecutionType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`）。 |
| `CVRInteractableActionData`、`CVRInteractableActionOperation` | 操作中按类型保存的执行数据（`ActionType`）。 |
| `CVRToggleStatePointer`、`CVRToggleStateTrigger` | 切换状态的区域。 |
| `CVRAction` | 用于标记操作的组件。 |
| `CVRPointer` | 用于菜单或交互的指针组件。 |
| `Interactable` | `ABI_RC.Core.InteractionSystem.Base` 中的可交互对象基类。 |

### 世界与实例

| 包装类型 | 概要 |
| --- | --- |
| `CVRBuilderSpawnable` | 在世界中注册可生成道具。 |
| `CVRDataStore` | 世界数据存储组件。 |
| `CVRDistanceConstrain`、`CVRDistanceLod`、`CVRDistanceLodGroup` | 基于距离的约束和细节层级（LOD）。 |
| `CVRMovementParent` | 将一个 Transform 设为玩家移动的父级。 |
| `CVRNavController` | 驱动 AI 在导航网格上移动。 |
| `CVRObjectCatalogCategory`、`CVRObjectCatalogEntry`、`CVRObjectLibrary` | 世界的对象目录和对象库。 |
| `CVRMirror` | 镜子组件。 |
| `CVRPortalMarker` | 标记传送门的目的地。 |
| `CVRSkyboxManipulator` | 在运行时控制天空盒。 |
| `CVRCameraHelper` | 摄像机视锥体辅助组件。 |
| `CVRBlitter` | 用于 RenderTexture 的纹理拷贝组件。 |
| `CVRSharedPhysicsController` | 共享物理场景的控制器。 |
| `FluidVolume` | 可以游泳的区域。 |
| `GravityZone` | 覆盖区域内的重力。 |
| `GameInstanceController` | 每个实例各自使用的控制器。 |
| `ScoreBoardController`、`ScoreBoardDisplayElementsTeam` | 计分板界面。 |
| `ControlPoint` | 可占领的目标点。 |

### 触觉反馈与面部追踪

| 包装类型 | 概要 |
| --- | --- |
| `CVRHapticZone`、`CVRHapticAreaChest` | 触觉区域。 |
| `CVRFaceTracking` | 访问面部追踪参数。 |
| `CVRParticleSound` | 粒子发生碰撞时播放声音。 |

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，`CVRFaceTracking` 的包装类新增了下列成员。访问规则与现有属性相同：角色、道具和世界脚本可以读取任意所有者的组件上的这些成员，事件脚本无法读取。两个 `PauseBuiltIn` 属性只能在你自己的内容中的组件上设置（`SELF` 作用域）。静态辅助方法通过 `CCK.CVRFaceTracking` 访问。各成员控制的行为见 [CVR Face Tracking](/cck/components/cvr-face-tracking)。

| 成员 | 说明 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 可读写。映射闭眼表情时，是否允许此组件暂停内置眨眼。 |
| `PauseBuiltInGaze : bool` | 可读写。映射视线方向的表情时，是否允许此组件暂停内置眼球转动。 |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | 静态方法。如果列表中有已启用面部追踪的活动组件，并且该组件在最近一次本地更新中，用可用的眼动追踪数据执行了眼部处理（已设置 `FaceMesh`，且处于 Unified Expressions 模式），或用可用的嘴部追踪数据执行了嘴部处理（两种模式均可），则返回 true。`eyes` 和 `mouth` 分别标明哪一部分执行了处理。远端副本一律不计入。 |

构建版本 27128313（2026-12-03）移除了构建版本 27075534 新增的其他成员，包括 `IsLocal`、`OverridesBlinking`、`OverridesGaze`、`SyncUpdatedEyeExpressions`、`SyncUpdatedMouthExpressions`，以及静态成员 `AnyBlinkingOverride` 和 `AnyGazeOverride`。如果你的脚本在较早的每夜构建中用到了这些成员，请删掉相关调用。
:::

### 战斗与伤害

| 包装类型 | 概要 |
| --- | --- |
| `CombatSystem` | 战斗规则（`RespawnBehavior`）。 |
| `Damage`、`DamageHit` | 伤害事件。 |
| `Health`、`ObjectHealth` | 生命值组件。 |
| `GunController` | 枪械控制器。 |
| `ForceApplicator` | 施加推力或击退效果。 |
| `PhysicsInfluencer` | 为单个对象施加物理影响。 |

### 视频

| 包装类型 | 概要 |
| --- | --- |
| `CVRVideoPlayer` | 视频播放器，提供 `Play`、`Pause`、`Next`、`Previous`、`SetVideo`、`SetTime`、`IsPlaying`、`CurrentPlaylist` 和 `CurrentPlaylistVideo`（`PlayerState`）。 |
| `CVRVideoPlayerPlaylist`、`CVRVideoPlayerPlaylistEntity` | 按播放列表播放。 |

### 着色器

| 包装类型 | 概要 |
| --- | --- |
| `PlayerMaterialParser` | 解析各玩家对应的全局着色器属性值。 |

### 脚本桥接

| 包装类型 | 概要 |
| --- | --- |
| `CVRBaseLuaBehaviour` | 所有 CVR Lua 行为的基类。参见 [Lua 行为](./lua-behaviour)。 |
| `CVRLuaClientBehaviour` | 用于道具和角色的客户端 Lua 行为。 |
| `CVRBaseLuaBehaviour.BoundObject` | 结构体，对应 `BoundObjects` 中的一条记录，包含名称和引用。 |
| `CVRAssetInfo` | 资源根对象上的 `AssetType`、GUID 和上传信息。 |

### CCK 模块的枚举（无需包装类实例）

`CVR_CCKLuaModule` 通过 `UserData.CreateStatic` 注册这些枚举，所以你可以直接写 `CCK.PropPrivacy.Private`。已注册的枚举有 `ActionRegister`、`ActionType`、`AnimatorType`、`AssetType`、`AttachmentType`、`AudioDataType`、`BodyMask`、`BoneType`、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent`、`ExecutionType`、`GripType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`、`PlayerState`、`PropPrivacy`、`ReferenceType`、`RespawnBehavior`、`SpawnableType`、`Tags`、`TaskType`、`TrackerType` 和 `Type`（`CVRMaterialDriverTask.Type`）。

### CCK 模块的构造函数

大多数 CCK 对象都要从场景中获取，其中几种可以直接在 Lua 中创建。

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

| 包装类型 | 概要 |
| --- | --- |
| `RCC` | 主要访问入口。 |
| `RCC_CarControllerV3` | 车辆控制器，提供油门、制动、转向、挡位、音频设置和车轮损伤数据。 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 物理子步配置结构体。 |
| `RCC_CarControllerV3.Gear` | 记录单个挡位传动比的结构体。 |
| `RCC_Camera`、`RCC_CinematicCamera` | 车辆摄像机系统。 |
| `RCC_Caliper`、`RCC_Exhaust`、`RCC_Light`、`RCC_Mirror` | 车辆外观部件。 |
| `RCC_Core`、`RCC_Settings`、`RCC_Version`、`RCC_AssetPaths` | RCC 的全局状态和配置。 |
| `RCC_FuelStation`、`RCC_RepairStation`、`RCC_Teleporter`、`RCC_Waypoint`、`RCC_SceneManager` | 放置在世界中、为车辆提供支持的组件。 |
| `RCC_Inputs` | 输入结构体，包含油门、制动、转向、手刹和离合器。 |

这个模块提供 `AudioType`、`IndicatorsOn`、`WheelDamage` 和 `WheelType` 四种枚举，都嵌套在 `RCC_CarControllerV3` 下。
