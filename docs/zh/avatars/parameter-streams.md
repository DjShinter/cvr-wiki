---
title: "参数流"
description: "CVRParameterStreamEntry.Type 的完整数据源参考，涵盖 CVRParameterStream 组件可在运行时写入 Animator 参数、变量缓冲区、自定义浮点值或 avatar Animator 参数的数据。"
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

需要在内容中使用时间、头显状态、网络延迟、速度或生命值等游戏数据时，可通过 `CVRParameterStream` 组件接入。每个条目从下文列出的一种数据源取值，再把结果写入 Animator 参数、`CVRVariableBuffer`、道具的自定义浮点值或 avatar 的 Animator 参数。下文列出了 `CVRParameterStreamEntry.Type` 的所有枚举值及其数字 ID。由于 Unity 会序列化这些 ID，编号并不连续。

## 参数流条目的字段与更新机制 [#how-a-stream-entry-works]

每个条目均通过下列字段指定数据源、应用模式和写入目标。

| 字段 | 用途 |
|-------|---------|
| `type` | 指定要读取哪种数据，取值见下文的数据源一览。 |
| `targetType` | 指定写入目标的类型，可用 `Animator`、`VariableBuffer`、`AvatarAnimator` 或 `CustomFloat`。 |
| `applicationType` | 指定写入前如何处理读到的值，例如 `Override`、`AddToCurrent`、`MultiplyWithStatic`、`Clamp`、`Remap` 或 `CompareEquals`。 |
| `staticValue`（以及后续字段，最多到 `staticValue4`） | 为加法、乘法、比较、限幅或重映射提供操作数。 |
| `parameterName`、`target` | 指定结果写到哪里。 |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` 在 Unity 每次更新时运行，目标为 `VariableBuffer` 时则改为每次低频更新时运行。该方法先读取数据源，将读数存入局部变量 `value`（种子数据源用 `intValue`），再按所选应用模式处理并写入结果。

目标为 `AvatarAnimator` 时，只有属于本地玩家 avatar 的参数流才会写入，且会通过 `PlayerSetup.ChangeAnimatorParam` 跳过核心参数，并将启用了同步的参数值传到其他玩家的客户端（参见[参数写入方式](/avatars/parameter-setters/)）。目标为 `Animator` 时，参数流直接写入 Unity 的 `Animator`，目标为 `CustomFloat` 时则写入道具 `syncValues` 中的对应值。

## 数据源一览 [#source-catalogue]

### 时间 [#time]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `0` | `TimeSeconds` | 按本地时间计算，从当天零点起累计的秒数。 |
| `10` | `TimeSecondsUtc` | 按 UTC 计算，从当天零点起累计的秒数。 |
| `11` | `DateTimeSecondsUtc` | 从 1970 年 1 月 1 日 UTC 零点起累计的秒数，按 Unix 时间戳计法。 |

### 头显状态、窗口焦点与缩放 [#headset-focus-zoom]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `20` | `DeviceMode` | 在 VR 模式下取 `1`，在桌面模式下取 `0`。 |
| `30` | `HeadsetOnHead` | 头显接近传感器处于触发状态时为 `1`。 |
| `31` | `GameFocused` | 焦点位于游戏窗口时为 `1`。 |
| `40` | `ZoomFactor` | 当前的瞄准镜或视角缩放倍率。 |
| `50` | `ZoomFactorCurve` | 将 `ZoomFactor` 经曲线映射后得到的值。 |
| `130` | `TimeSinceHeadsetRemoved` | 按 `Time.time - HeadsetLastOnHead` 计算经过的秒数。 |
| `131` | `TimeSinceGameUnfocused` | 按 `Time.time - LastFocusChangeTime` 计算经过的秒数。 |
| `132` | `TimeSinceAFK` | 玩家处于暂离状态时取 `Time.time - TimeAFKStarted`，否则取 `0`。 |

### 眼部动作与音素口型 [#vision-eye--viseme]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `60`／`70` | `EyeMovementLeftX`／`EyeMovementLeftY` | 分别读取左眼的 `EyeAngleInOut` 和 `EyeAngleDownUp`。 |
| `80`／`90` | `EyeMovementRightX`／`EyeMovementRightY` | 分别读取右眼对应的两个转动角度。 |
| `100`／`110` | `EyeBlinkingLeft`／`EyeBlinkingRight` | 左右眼的眨眼进度，分别取自 `blinkProgressLeft` 和 `blinkProgressRight`。 |
| `120` | `VisemeLevel` | 读取 `LipSyncManager._visemeLoudness` 的值。 |

### avatar 测量数据 [#avatar-metrics]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `400` | `AvatarHeight` | 通过自动校准得出的 avatar 身高。 |
| `401` | `AvatarUpright` | avatar 与世界空间各自朝上的向量的点积。 |
| `140` | `TimeSinceLocalAvatarLoaded` | 本地 avatar 加载后经过的时间，按 `Time.time - timeAvatarLoaded` 计算。 |

### 本地玩家状态 [#local-player-state]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | 世界加载期间的下载进度，以 `0..1` 表示。 |
| `160` | `LocalFPS` | 本地帧率，按 `1f / Time.deltaTime` 计算。 |
| `170` | `LocalPing` | 本地网络延迟，取自 `NetworkManager.GameNetworkPing`。 |
| `180` | `LocalPlayerCount` | 玩家总数，按 `NetworkPlayers.Count + 1` 计算，包括本地玩家。 |
| `190`／`200` | `LocalTimeSinceFirstWorldJoin`／`LocalTimeSinceWorldJoin` | 前者从本次会话首次进入世界时起计，后者从进入当前世界时起计，单位均为秒。 |
| `210` | `LocalPlayerMuted` | 表示麦克风是否静音，判断时也考虑文字转语音是否正在播放。 |
| `220` | `LocalPlayerHudEnabled` | 读取 `GeneralShowHud` 的设置值。 |
| `230` | `LocalPlayerNameplatesEnabled` | 是否显示远端玩家的头顶名牌，取 `ShouldDisplayRemoteNameplate()` 的返回值。 |
| `240` | `LocalPlayerHeight` | 本地玩家身高，取自 `playerHeight`。 |
| `250`／`251` | `LocalPlayerLeftControllerType`／`LocalPlayerRightControllerType` | 左右手柄的类型，分别以 `eXRControllerType` 枚举值表示。 |
| `260` | `LocalPlayerFullBodyEnabled` | 全身追踪是否启用，取自 `BodySystem.FullBodyActive`。 |

### 扳机、握持键与抓取状态 [#trigger-grip-grabbed-object]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `270`／`280` | `TriggerLeftValue`／`TriggerRightValue` | 左右手的扳机输入分别取自 `interactLeftValue` 和 `interactRightValue`，其中左手输入仅在 VR 模式下可用。 |
| `290`／`300` | `GripLeftValue`／`GripRightValue` | 左右手的握持输入分别取自 `gripLeftValue` 和 `gripRightValue`，其中左手输入仅在 VR 模式下可用。 |
| `310`／`320` | `GrippedObjectLeft`／`GrippedObjectRight` | 对应的手仍持有抓取的对象时为 `1`。 |

### Transform [#transform]

以下数据均取自 `target` 所指 GameObject 的 Transform。

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `500`／`501`／`502` | `TransformGlobalPositionX/Y/Z` | 世界空间中的各轴位置。 |
| `510`／`511`／`512` | `TransformGlobalRotationX/Y/Z` | 世界空间中的各轴欧拉角。 |
| `520`／`521`／`522` | `TransformLocalPositionX/Y/Z` | 局部空间中的各轴位置。 |
| `530`／`531`／`532` | `TransformLocalRotationX/Y/Z` | 局部空间中的各轴欧拉角。 |

### 流体区域 [#fluid-volume]

引用类型决定数据从哪里读取。`Avatar` 读取 `BetterBetterCharacterController`，`Spawnable` 则读取绑定的 `FluidInfluencer`。

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | avatar 浸没至肩部，或绑定的 FluidInfluencer 处于流体中时，取值为 `1`。 |
| `601` | `FluidVolumeDepth` | 浸没深度，分别由 `GetImmersionDepth()` 和 `GetDepth()` 提供。 |
| `602` | `FluidVolumeTimeSinceEntered` | 从进入流体区域的事件触发时起累计的秒数。 |
| `603` | `FluidVolumeTimeSinceExit` | 从离开流体区域的事件触发时起累计的秒数。 |

### 输入 [#input]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1000`／`1001`／`1002`／`1003`／`1004` | `InputCarSteering`／`Accelerate`／`Brake`／`Handbrake`／`Boost` | 载具的各项操控输入。 |
| `1100`／`1101` | `InputMovementX`／`InputMovementY` | 移动输入，分别取 `movementVector.x` 和 `.z` 的原始值。 |
| `1110`／`1111` | `InputLookX`／`InputLookY` | 控制视角的输入轴原始值。 |
| `1120` | `InputJump` | 跳跃键保持按下时为 `1`。 |

### 实例 [#instance]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | 当前实例类型，以 `InstancePrivacyType` 枚举值表示。 |
| `1401` | `IsPrivateInstance` | 当前实例为私有实例时取 `1`。 |
| `1402` | `IsPublicInstance` | 当前实例为非私有实例时取 `1`。 |
| `1403` | `IsGroupInstance` | 当前实例为群组实例时取 `1`。 |

### Rigidbody [#rigidbody]

以下数据均取自绑定到 `stream.rigidBody` 的 Rigidbody。

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | 速度大小，取自 `velocity.magnitude`。 |
| `1601`／`1602`／`1603` | `RigidBodyVelocityX/Y/Z` | 速度在世界空间各轴上的分量。 |
| `1604`／`1605`／`1606` | `RigidBodyLocalVelocityX/Y/Z` | 用 `InverseTransformDirection` 转到局部空间后得到的各轴速度分量。 |
| `1610` | `RigidBodyAcceleration` | 取 `deltaVelocity.magnitude` 的值。 |
| `1611`／`1612`／`1613` | `RigidBodyAccelerationX/Y/Z` | 加速度在世界空间各轴上的分量。 |
| `1614`／`1615`／`1616` | `RigidBodyLocalAccelerationX/Y/Z` | 加速度在局部空间各轴上的分量。 |

### 车轮控制器 [#wheel-controllers]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | 前向速度，取 `GetForwardSpeed()` 的返回值。 |
| `1701` | `WheelHubControllerSpeedFactor` | 速度系数，取 `GetSpeedFactor()` 的返回值。 |
| `1710` | `WheelHubControllerGrounded` | 只要有一个车轮接地，就取 `1`。 |
| `1720` | `WheelControllerGrounded` | 表示对应车轮是否接地。 |
| `1721` | `WheelControllerRPM` | 对应车轮的转速，以每分钟转数表示。 |

### 战斗数值 [#combat]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1800` | `CurrentHealth` | avatar 的生命值取自 `CombatSystem.currentHealth`，道具的生命值取自 `objectHealth.currentHealth`。 |
| `1801` | `CurrentArmor` | 沿用生命值的读取方式，取对应的护甲值。 |
| `1802` | `CurrentShield` | 沿用生命值的读取方式，取对应的护盾值。 |

### NavMesh Agent [#navmesh-agent]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | 速度大小，取自 `velocity.magnitude`。 |
| `1901` | `NavMeshAgentRemainingDistance` | 剩余距离，取自 `remainingDistance`。 |
| `1902` | `NavMeshAgentHasPath` | 当 `hasPath` 为真时取 `1`。 |
| `1903` | `NavMeshAgentOnOffMeshLink` | 处于网格外连接上时取 `1`。 |
| `1904` | `NavMeshAgentOffMeshLinkType` | 当前网格外连接有效时，取该连接的类型。 |

### 其他 [#misc]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | 单脚的接地状态，取自 `CVRLeg.IsFootOnGround()`。 |
| `3000` | `IsAnyMenuOpen` | 是否有任一菜单处于打开状态，取自 `ViewManager.IsAnyMenuOpen`。 |
| `3001` | `IsMainMenuOpen` | 主菜单是否打开，取自 `ViewManager.IsViewShown`。 |
| `3002` | `IsQuickMenuOpen` | 快捷菜单是否打开，取自 `CVR_MenuManager.IsViewShown`。 |
| `10000` | `ChatBoxIsTyping` | 聊天框的输入状态指示是否启用，取自 `LocalPlayerBubble.IsTypingIndicatorActive`。 |

### 固定种子与所有权 [#stable-seeds--ownership]

| ID | 数据源 | 说明 |
|----|--------|-------------|
| `90000` | `SeedOwner` | 对所有者的用户 ID 计算 CRC32。远端 avatar 取 `PlayerDescriptor.ownerId`，本地 avatar 取本地 `ownerId`，道具则取自身的 `ownerId`。结果存入 `intValue`，以便 `Mod` 按整数取余。 |
| `90001` | `SeedInstance` | 对道具的 `instanceId` 计算 CRC32，仅适用于道具。 |
| `90010` | `IsOwner` | 观看者就是该 avatar 或道具的所有者时取 `1`。 |

:::note[public-nightly 分支的新增数据源]
从构建版本 27128313（2026 年 12 月 3 日）起，新增的九个数据源按通道读取所有者的玩家颜色，每个通道的取值范围为 `0` 至 `1`。主色对应 `OwnerPrimaryColorR`、`G` 和 `B`（`90100` 至 `90102`），辅色对应 `OwnerSecondaryColorR`、`G` 和 `B`（`90103` 至 `90105`），自发光颜色对应 `OwnerEmissionColorR`、`G` 和 `B`（`90106` 至 `90108`）。游戏根据 avatar 的 `PlayerDescriptor.ownerId` 确定其所有者，缺少该值时使用本地 `ownerId`，道具则使用自身的 `ownerId`。自发光通道默认读取辅色，只有在所有者选择用主色作为自发光颜色时才读取主色。引用类型为 `World` 时，这些数据源的读数始终为 `0`。所有者不在当前实例内时，数据源会读取 ChilloutVR 的默认颜色。
:::

## 应用模式 [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)`（处理种子时执行整数取余） |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | 使用全部四个 `staticValue*` 操作数，先做限幅，再对限幅结果进行重映射。 |
