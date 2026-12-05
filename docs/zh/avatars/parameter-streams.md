---
title: "参数流"
description: "列出 CVRParameterStreamEntry.Type 的所有数据源。CVRParameterStream 组件可以在运行时将这些数据写入 Animator 参数、变量缓冲区、自定义浮点值或角色的 Animator。"
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

`CVRParameterStream` 组件可以把时间、头显状态、网络延迟、速度、生命值等游戏数据传给你的内容。每个条目从下文列出的一种数据源读取数据，再把结果写入 Animator 参数、`CVRVariableBuffer`、可生成道具的自定义浮点值或角色的 Animator 参数。下表列出了 `CVRParameterStreamEntry.Type` 枚举的全部取值及其数字 ID。Unity 会序列化这些 ID，因此编号并不连续。

## 参数流条目如何工作

每个条目包含以下字段。

| 字段 | 用途 |
|-------|---------|
| `type` | 要读取的数据源，见下表。 |
| `targetType` | 可选 `Animator`、`VariableBuffer`、`AvatarAnimator` 或 `CustomFloat`。 |
| `applicationType` | 可选 `Override`、`AddToCurrent`、`MultiplyWithStatic`、`Clamp`、`Remap`、`CompareEquals` 等。 |
| `staticValue`（以及后续字段，最多到 `staticValue4`） | 加法、乘法、比较、限幅和重映射等模式所用的操作数。 |
| `parameterName`、`target` | 写入目标。 |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` 在 Unity 每次更新时运行。目标为 `VariableBuffer` 时，它在每次低频更新时运行。它先从数据源读取数据并存入局部变量 `value`（种子数据源用 `intValue`），再按选定的应用模式计算并写入结果。

写入方式取决于目标。对于 `AvatarAnimator`，只有参数流属于本地玩家自己的角色时才会写入。写入会经过 `PlayerSetup.ChangeAnimatorParam`，因此会跳过核心参数，并把启用了同步的参数值传给其他玩家（参见[参数写入方式](/avatars/parameter-setters/)）。`Animator` 直接写入 Unity 的 `Animator`，而 `CustomFloat` 写入可生成道具的 `syncValues` 中的值。

## 数据源一览

### 时间

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `0` | `TimeSeconds` | 自本地时间当天零点起经过的秒数。 |
| `10` | `TimeSecondsUtc` | 自 UTC 当天零点起经过的秒数。 |
| `11` | `DateTimeSecondsUtc` | 自 1970 年 1 月 1 日 UTC 零点起经过的秒数，采用 Unix 时间戳的计法。 |

### 头显、窗口焦点和缩放

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `20` | `DeviceMode` | VR 模式为 `1`，桌面模式为 `0`。 |
| `30` | `HeadsetOnHead` | 头显的接近传感器触发时为 `1`。 |
| `31` | `GameFocused` | 游戏窗口有焦点时为 `1`。 |
| `40` | `ZoomFactor` | 当前瞄准镜倍率或缩放倍率。 |
| `50` | `ZoomFactorCurve` | 经过曲线调整的 `ZoomFactor`。 |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`，单位为秒。 |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`，单位为秒。 |
| `132` | `TimeSinceAFK` | 暂离时为 `Time.time - TimeAFKStarted`，其余时间为 `0`。 |

### 眼部动作和音素口型

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `60`／`70` | `EyeMovementLeftX`／`EyeMovementLeftY` | 左眼的 `EyeAngleInOut`／`EyeAngleDownUp`。 |
| `80`／`90` | `EyeMovementRightX`／`EyeMovementRightY` | 对应的右眼数据。 |
| `100`／`110` | `EyeBlinkingLeft`／`EyeBlinkingRight` | `blinkProgressLeft`／`blinkProgressRight`。 |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`。 |

### 角色测量值

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `400` | `AvatarHeight` | 自动校准后的角色身高。 |
| `401` | `AvatarUpright` | 角色的向上向量与世界空间的向上向量的点积。 |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`。 |

### 本地玩家状态

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | 加载时的下载进度，取值为 `0..1`。 |
| `160` | `LocalFPS` | `1f / Time.deltaTime`。 |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`。 |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1`，包含你自己。 |
| `190`／`200` | `LocalTimeSinceFirstWorldJoin`／`LocalTimeSinceWorldJoin` | 分别为本次会话首次进入世界以来和进入当前世界以来经过的秒数。 |
| `210` | `LocalPlayerMuted` | 麦克风静音状态，会考虑文字转语音是否正在播放。 |
| `220` | `LocalPlayerHudEnabled` | `GeneralShowHud` 设置。 |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`。 |
| `240` | `LocalPlayerHeight` | `playerHeight`。 |
| `250`／`251` | `LocalPlayerLeftControllerType`／`LocalPlayerRightControllerType` | `eXRControllerType` 的枚举值。 |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`。 |

### 扳机、握键和抓取的对象

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `270`／`280` | `TriggerLeftValue`／`TriggerRightValue` | `interactLeftValue`／`interactRightValue`，左手值仅在 VR 模式下可用。 |
| `290`／`300` | `GripLeftValue`／`GripRightValue` | `gripLeftValue`／`gripRightValue`，左手值仅在 VR 模式下可用。 |
| `310`／`320` | `GrippedObjectLeft`／`GrippedObjectRight` | 对应的手抓着对象时为 `1`。 |

### Transform

这些数据源读取 `target` 指定的 GameObject 的 Transform。

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `500`／`501`／`502` | `TransformGlobalPositionX/Y/Z` | 世界空间位置。 |
| `510`／`511`／`512` | `TransformGlobalRotationX/Y/Z` | 世界空间欧拉角。 |
| `520`／`521`／`522` | `TransformLocalPositionX/Y/Z` | 局部空间位置。 |
| `530`／`531`／`532` | `TransformLocalRotationX/Y/Z` | 局部空间欧拉角。 |

### 流体区域

引用类型为 `Avatar` 时，这些数据源读取 `BetterBetterCharacterController`。引用类型为 `Spawnable` 时，它们读取绑定的 `FluidInfluencer`。

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | 角色浸到肩部，或绑定的 FluidInfluencer 进入流体时，读数为 `1`。 |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()`／`GetDepth()`。 |
| `602` | `FluidVolumeTimeSinceEntered` | 触发进入事件后经过的秒数。 |
| `603` | `FluidVolumeTimeSinceExit` | 触发离开事件后经过的秒数。 |

### 输入

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1000`／`1001`／`1002`／`1003`／`1004` | `InputCarSteering`／`Accelerate`／`Brake`／`Handbrake`／`Boost` | 载具操作输入。 |
| `1100`／`1101` | `InputMovementX`／`InputMovementY` | 原始的 `movementVector.x`／`.z`。 |
| `1110`／`1111` | `InputLookX`／`InputLookY` | 视角轴的原始输入。 |
| `1120` | `InputJump` | 按住跳跃键时为 `1`。 |

### 实例

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | `InstancePrivacyType` 的枚举值。 |
| `1401` | `IsPrivateInstance` | 私有实例为 `1`。 |
| `1402` | `IsPublicInstance` | 非私有实例为 `1`。 |
| `1403` | `IsGroupInstance` | 群组实例为 `1`。 |

### Rigidbody

这些数据源读取 `stream.rigidBody` 绑定的 Rigidbody。

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`。 |
| `1601`／`1602`／`1603` | `RigidBodyVelocityX/Y/Z` | 世界空间速度分量。 |
| `1604`／`1605`／`1606` | `RigidBodyLocalVelocityX/Y/Z` | 局部空间速度（`InverseTransformDirection`）。 |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`。 |
| `1611`／`1612`／`1613` | `RigidBodyAccelerationX/Y/Z` | 世界空间加速度分量。 |
| `1614`／`1615`／`1616` | `RigidBodyLocalAccelerationX/Y/Z` | 局部空间加速度。 |

### 车轮控制器

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`。 |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`。 |
| `1710` | `WheelHubControllerGrounded` | 任一车轮接地时为 `1`。 |
| `1720` | `WheelControllerGrounded` | 单个车轮的接地状态。 |
| `1721` | `WheelControllerRPM` | 单个车轮每分钟的转数。 |

### 战斗

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1800` | `CurrentHealth` | 角色读取 `CombatSystem.currentHealth`，可生成道具读取 `objectHealth.currentHealth`。 |
| `1801` | `CurrentArmor` | 与生命值的读取方式相同，读取的是护甲值。 |
| `1802` | `CurrentShield` | 与生命值的读取方式相同，读取的是护盾值。 |

### NavMesh Agent

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`。 |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`。 |
| `1902` | `NavMeshAgentHasPath` | `hasPath` 为真时为 `1`。 |
| `1903` | `NavMeshAgentOnOffMeshLink` | 正在通过 Off Mesh Link 时为 `1`。 |
| `1904` | `NavMeshAgentOffMeshLinkType` | 当前连接有效时，返回该连接的类型。 |

### 其他

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | 通过 `CVRLeg.IsFootOnGround()` 读取单只脚的接地状态。 |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`。 |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`。 |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`。 |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`。 |

### 固定种子和所有权

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `90000` | `SeedOwner` | 所有者用户 ID 的 CRC32。远端角色使用 `PlayerDescriptor.ownerId`，本地角色使用本地 `ownerId`，可生成道具使用其 `ownerId`。结果存入 `intValue`，以便 `Mod` 按整数取余。 |
| `90001` | `SeedInstance` | 可生成道具的 `instanceId` 的 CRC32。仅适用于可生成道具。 |
| `90010` | `IsOwner` | 查看者是角色或可生成道具的所有者时为 `1`。 |

:::note[Coming in public-nightly]
从构建版本 27128313（2026 年 12 月 3 日）起，新增九个数据源，将所有者的玩家颜色按通道读为 `0` 到 `1` 的数值。主色对应 `OwnerPrimaryColorR`、`G` 和 `B`（`90100` 到 `90102`），辅色对应 `OwnerSecondaryColorR`、`G` 和 `B`（`90103` 到 `90105`），自发光颜色对应 `OwnerEmissionColorR`、`G` 和 `B`（`90106` 到 `90108`）。角色使用 `PlayerDescriptor.ownerId` 确定所有者，没有该值时使用本地 `ownerId`。可生成道具使用其 `ownerId`。所有者选择用主色作为自发光颜色时读取主色，否则读取辅色。引用类型为 `World` 时，这些数据源始终为 `0`。所有者不在当前实例中时，读取 ChilloutVR 的默认颜色。
:::

## 应用模式

| ID | 模式 | 效果 |
|----|------|--------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91`／`101`／`111`／`121`／`131` | `CompareLessThen`／`CompareLessThenEquals`／`CompareEquals`／`CompareMoreThenEquals`／`CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)`（种子按整数取余） |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | 用四个 `staticValue*` 操作数先限幅，再重映射。 |
