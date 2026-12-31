---
title: "CCK 与 RCC 绑定"
description: "ChilloutVR Lua 通过 CVR.CCK 和 RCC 模块开放的 CCK 组件及 Realistic Car Controller 类型。"
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua 通过两个模块访问 CCK 组件和车辆。`require("CVR.CCK")` 提供 83 种 CCK 组件类型及其枚举和少量构造函数，`require("RCC")` 提供 20 种 Realistic Car Controller 类型。移植旧脚本时需注意，当前游戏版本已无法访问 `CVRAvatarPickupMarker`、`SpawnablePickupMarker` 和视频播放器的 `ControlPermission`。

下表概述各类型的用途。Unity 和 CCK 类型在 Lua 中的行为见[绑定目录](./bindings)，各组件的具体功能见 [CCK 组件文档](/cck/)。脚本可以读取能够访问的任何组件。设置字段和调用大多数方法都要求组件位于脚本所在的内容中，但部分方法也可对其他内容中的组件调用，例如 `CVRSpawnable.SetValue`、`CVRPickupObject` 的大多数方法（`ForcePickup`、`ForceRelease`、`ResetLocation`、`SetAutoHold`、重生设置方法、`UseDown` 和 `UseUp`）、`CVRAttachment.DeAttach`、`Health`、`ObjectHealth` 和 `CombatSystem` 中处理伤害的方法、`CVRAudioDriver.PlaySound`，以及 `CVRLuaClientBehaviour` 的 `CallGlobalFunction`、`Crash` 和 `Destroy`。其他内容中的脚本也能对创作者制作的道具调用这些方法，因此道具的设计应能承受外部调用，避免因此无法正常工作。

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

模块包含 83 种 CCK 类型，下文按用途分类。其中 `CVRVideoPlayer` 及其播放列表，还有 `CVRVariableBuffer`，仅供世界脚本使用。

### avatar 与可拾取对象 [#avatar--pickup]

| 类型 | 概述 |
| --- | --- |
| `CVRAvatar` | avatar 的根组件，包括 `viewPosition`、`voicePosition`、`voiceParent`、`useVisemeLipsync`、`visemeMode`、眨眼和眼球转动设置、`WornByMe`、`WornByFriend`、`GetViewWorldPosition`、`GetVoiceWorldPosition`。 |
| `CVRAvatarAdvancedTaggingEntry` | avatar 的一条细分内容标签条目（标签类型和标签掩码）。 |
| `CVRPickupObject` | 可拾取对象组件，包括 `gripType`、`maximumGrabDistance`、`autoHold`、`disallowTheft`、`IsPickedUp`、`GrabbedBy`、`HeldBy`、`IsHeldByOther`、`IsGrabbedByMe`、`ControllerRay`。 |
| `CVRAttachment` | 将对象附着到骨骼或追踪器，包括 `attachmentType`、`boneType`、`trackerType`、`IsAttached`、`Attach`、`DeAttach`。 |
| `Pickupable`、`SnappingReference`、`CVRSnappingPoint` | 支持道具的拾取和吸附。 |

### Advanced Avatar Settings [#advanced-avatar-settings]

| 类型 | 概述 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | 菜单指针实例。 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS 触发区域，可作为指针的目标。 |

### 可生成道具与联网状态 [#spawnable--networked-state]

| 类型 | 概述 |
| --- | --- |
| `CVRSpawnable` | 道具的根组件，包括 `syncValues`、`subSyncs`、`SetValue`、`IsMine`、`SpawnedByMe`、`ownerId`、`propPrivacy`、`spawnableType`、`Delete`。对脚本所在道具调用 `Delete()` 时，如果调用发生在生成者的客户端，道具会从所有玩家的客户端移除。在其他客户端调用则只会在当前客户端隐藏道具。为兼容旧脚本，仍保留 `ForceUpdate` 和 `SetSyncTickRate`，但两者均无效果。 |
| `CVRSpawnableValue` | 道具的一项同步值。 |
| `CVRSpawnableMenuValue` | 绑定到菜单的道具值（通过 `CCK.NewCVRSpawnableMenuValue()` 创建）。 |
| `CVRSpawnableSubSync` | 道具的子对象同步条目（通过 `CCK.NewCVRSpawnableSubSync()` 创建）。 |
| `CVRSpawnableTrigger` | 道具上的触发区域。 |
| `CVRObjectSync`、`CVRObjectSyncTask` | 在实例中的所有玩家之间同步世界对象的位置、旋转、激活状态和持有者。详见 [CVR Object Sync](/cck/components/cvr-object-sync)。 |
| `CVRParameterStream`、`CVRParameterStreamEntry` | 将时间、输入或追踪数据等游戏数值传入 Animator 参数、变量缓冲区或同步值。详见 [CVR Parameter Stream](/cck/components/cvr-parameter-stream)。 |
| `CVRVariableBuffer` | 其他 CCK 组件可以读取和驱动的浮点值，包括 `value`、`defaultValue`、`SetValue`。仅限世界脚本。 |

### 驱动组件 [#drivers]

| 类型 | 概述 |
| --- | --- |
| `AnimatorDriver`、`AnimatorDriverTask`、`CVRAnimatorDriver` | `AnimatorDriver` 是进入或离开动画状态时设置 Animator 参数的状态行为，`CVRAnimatorDriver` 则将动画控制的槽位值复制到其他 Animator 的参数中。详见 [Animator Driver](/cck/state-behaviours/animator-driver) 和 [CVR Animator Driver](/cck/components/cvr-animator-driver)。 |
| `BodyControl`、`BodyControlTask` | 用于启用或禁用本地玩家指定身体部位 IK 的状态行为。详见 [BodyControl](/cck/state-behaviours/body-control)。 |
| `CVRAudioDriver`、`CVRAudioMaterialParser` | `CVRAudioDriver` 在 AudioSource 中切换音频片段（`PlaySound`、`PlayNext`、`PlayPrev`），`CVRAudioMaterialParser` 则将音频数据复制到着色器参数中。 |
| `CVRMaterialDriver`、`CVRMaterialDriverTask`、`CVRMaterialUpdater`、`CVRGlobalMaterialPropertyUpdater`、`CVRGlobalShaderUpdater` | 根据动画控制的槽位、对象速度或全局数值设置材质和着色器属性。 |
| `CVRCustomRenderTextureUpdater` | 刷新 Custom Render Texture（CRT）。 |

`CVRCustomRenderTextureUpdater` 提供 `updatePeriod : float` 属性，以秒为单位指定两次更新之间的间隔（`0` 表示每帧更新）。任何脚本均可读取此属性，但只有组件位于脚本所在的内容中时才能设置。详见 [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)。

### 交互 [#interaction]

| 类型 | 概述 |
| --- | --- |
| `CVRInteractable` | 将对象标记为可交互。`CustomTrigger()` 执行自定义触发器的操作，`CustomTriggerAtIndex(int)` 执行指定索引的一项操作。 |
| `CVRInteractableAction` | 一项可绑定的操作（`ActionRegister`、`ExecutionType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`）。 |
| `CVRInteractableActionData`、`CVRInteractableActionOperation` | 操作中按类型区分的执行数据（`ActionType`）。 |
| `CVRToggleStatePointer`、`CVRToggleStateTrigger` | 用于切换状态的区域。 |
| `CVRAction` | 操作的标记组件。 |
| `CVRPointer` | 用于菜单和交互的指针组件。 |
| `Interactable` | `CVRInteractable` 的基类，因此 `CVRInteractable` 也具有下列只读成员。`IsHovering` 和 `IsInteracting` 分别表示本地玩家是否指向该对象、是否正在对其持续按住交互键。`HoveringController` 和 `InteractingController` 返回本地玩家执行相应操作的 [`ControllerRay`](./bindings#cvr)（没有对应射线时返回空对象，因此应先检查 `IsHovering` 或 `IsInteracting`），`HoveringControllers` 和 `InteractingControllers` 则列出所有对应的射线。`IsInteractable` 表示交互按钮对该对象是否有效，`CanInteract` 表示当前是否可以使用，`AllowMultipleInteractions` 表示能否同时通过多条射线使用（`CVRInteractable` 始终不允许），`IsInteractableWithinRange(position)` 表示 `position` 是否在可交互距离以内。 |

### 世界与实例 [#world--instance]

| 类型 | 概述 |
| --- | --- |
| `CVRBuilderSpawnable` | 在世界中注册可生成道具。 |
| `CVRDataStore` | 世界数据存储组件。 |
| `CVRDistanceConstrain`、`CVRDistanceLod`、`CVRDistanceLodGroup` | 根据距离施加约束和控制细节层级（LOD）。 |
| `CVRMovementParent` | 将指定 Transform 设为玩家移动的父级参照。 |
| `CVRNavController` | 驱动 AI 沿导航网格移动。 |
| `CVRObjectCatalogCategory`、`CVRObjectCatalogEntry`、`CVRObjectLibrary` | 世界对象目录和对象库。 |
| `CVRMirror` | 镜面反射组件。 |
| `CVRPortalMarker` | 传送门目的地标记。 |
| `CVRSkyboxManipulator` | 在运行时控制天空盒。 |
| `CVRCameraHelper` | 摄像机视锥辅助组件。 |
| `CVRBlitter` | 用于拷贝 RenderTexture。 |
| `CVRSharedPhysicsController` | 共享物理场景控制器。 |
| `FluidVolume` | 可供玩家游泳的区域。 |
| `GravityZone` | 覆盖区域内的重力设置。 |
| `GameInstanceController` | 按实例运行的控制器。 |
| `ScoreBoardController`、`ScoreBoardDisplayElementsTeam` | 计分板 UI。 |
| `ControlPoint` | 用作任务目标的占领点。 |

### 触觉反馈与面部追踪 [#haptics--face-tracking]

| 类型 | 概述 |
| --- | --- |
| `CVRHapticZone`、`CVRHapticAreaChest` | 触觉区域。 |
| `CVRFaceTracking` | 访问面部追踪参数。 |
| `CVRParticleSound` | 粒子发生碰撞时播放音效。 |

除组件的常规字段之外，`CVRFaceTracking` 还提供下列成员。任何脚本均可读取这些成员，两个 `PauseBuiltIn` 属性只能在脚本所在内容中的组件上设置。各成员控制的功能见 [CVR Face Tracking](/cck/components/cvr-face-tracking)。

| 成员 | 说明 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 可读写。表示组件映射闭眼表情时能否暂停内置的眨眼动作。 |
| `PauseBuiltInGaze : bool` | 可读写。表示组件映射注视方向表情时能否暂停内置的眼球转动。 |
| `AnySyncExpressions(components) : bool, bool, bool` | 静态方法，通过 `CCK.CVRFaceTracking.AnySyncExpressions` 访问。此方法需要 C# 的面部追踪组件列表，Lua 无法创建这种列表。将通过 `GetComponent` 获取的组件放入 Lua 表并传入会引发错误。当前游戏版本的 Lua 脚本无法使用该辅助方法。 |

如果脚本是针对 2026.4.0 之前的 nightly 构建编写的，需移除 `IsLocal`、`OverridesBlinking`、`OverridesGaze`、`SyncUpdatedEyeExpressions`、`SyncUpdatedMouthExpressions`、`AnyBlinkingOverride` 和 `AnyGazeOverride`，这些成员在稳定版发布前已再次移除。

### 战斗与伤害 [#combat--damage]

| 类型 | 概述 |
| --- | --- |
| `CombatSystem` | 世界的战斗规则，包括本地玩家的生命值、护甲、护盾和重生机制。详见 [Combat System](/cck/components/combat-system)。 |
| `Damage`、`DamageHit` | 伤害事件。 |
| `Health`、`ObjectHealth` | 生命值组件。 |
| `GunController` | 枪械控制器。 |
| `ForceApplicator` | 推力或击退效果的来源。 |
| `PhysicsInfluencer` | 对单个对象施加物理影响。 |

### 视频播放 [#video]

| 类型 | 概述 |
| --- | --- |
| `CVRVideoPlayer` | 仅限世界脚本。视频播放器，包括 `Play`、`Pause`、`Next`、`Previous`、`SetVideo`、`SetTime`、`IsPlaying`、`CurrentPlaylist`、`CurrentPlaylistVideo`、`PlayerState`。 |
| `CVRVideoPlayerPlaylist`、`CVRVideoPlayerPlaylistEntity` | 仅限世界脚本。播放列表及其条目。 |

### 着色器 [#shaders]

| 类型 | 概述 |
| --- | --- |
| `PlayerMaterialParser` | 解析每位玩家对应的全局着色器属性值。 |

### 脚本桥接 [#scripting-bridge]

| 类型 | 概述 |
| --- | --- |
| `CVRBaseLuaBehaviour` | CVR 各类 Lua 脚本组件的基类。详见 [Lua 脚本组件](./lua-behaviour)。 |
| `CVRLuaClientBehaviour` | 道具和 avatar 上的客户端 Lua 脚本组件。 |
| `CVRBaseLuaBehaviour.BoundObject` | Bound Objects 中的一项绑定条目（名称和引用）。 |
| `CVRAssetInfo` | 资源根对象上的 `AssetType`、GUID 和上传信息。 |

### CCK 枚举 [#cck-enums]

模块也提供 CCK 枚举，可以直接写 `CCK.PropPrivacy.owner`（另一个值为 `CCK.PropPrivacy.everyone`）。这些枚举包括 `ActionRegister`、`ActionType`、`AnimatorType`、`AssetType`、`AttachmentType`、`AudioDataType`、`BodyMask`、`BoneType`、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent`、`ExecutionType`、`GripType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`、`PlayerState`、`PropPrivacy`、`ReferenceType`、`RespawnBehavior`、`SpawnableType`、`Tags`、`TaskType`、`TrackerType`、`Type`（`CVRMaterialDriverTask.Type`）。

### CCK 对象的创建 [#creating-cck-objects]

大多数 CCK 类型的对象需要从场景中获取，少数可以用 Lua 创建：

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

| 类型 | 概述 |
| --- | --- |
| `RCC` | 统一访问入口。创建该类型的对象以及使用其静态成员均仅限世界脚本。 |
| `RCC_CarControllerV3` | 车辆控制器，包括油门、制动、转向、挡位、音频设置和车轮损伤相关接口。 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 物理子步配置结构体。 |
| `RCC_CarControllerV3.Gear` | 单个挡位的传动比结构体。 |
| `RCC_Camera`、`RCC_CinematicCamera` | 车辆摄像机系统。 |
| `RCC_Caliper`、`RCC_Exhaust`、`RCC_Light`、`RCC_Mirror` | 车辆外观部件。 |
| `RCC_Core`、`RCC_Settings`、`RCC_Version`、`RCC_AssetPaths` | RCC 全局状态和配置。 |
| `RCC_FuelStation`、`RCC_RepairStation`、`RCC_Teleporter`、`RCC_Waypoint`、`RCC_SceneManager` | 放置在世界中为车辆提供支持的组件。 |
| `RCC_Inputs` | 输入结构体（油门、制动、转向、手刹、离合器）。 |

模块中的枚举 `AudioType`、`IndicatorsOn`、`WheelDamage` 和 `WheelType` 均嵌套在 `RCC_CarControllerV3` 下。
