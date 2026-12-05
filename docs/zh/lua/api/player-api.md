---
title: "PlayerAPI"
description: "通过全局对象 PlayerAPI 和 Player 对象获取玩家列表、Animator 核心参数和位置，并控制本地玩家的移动、传送和 IK。"
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` 列出实例中的玩家，并提供对应的 [Player](#player) 对象。你可以读取每位玩家的身份信息、Animator 核心参数和位置。本地玩家还支持移动、传送、飞行、切换角色和设置 IK 权重，其中大多数操作受所有者权限和玩家自身的移动设置限制。玩家加入和离开时触发的回调见[玩家事件](./events#player-events)。

## 静态函数 [#static-functions]

| 名称 | 说明 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 返回用户名匹配的玩家，找不到时返回 `nil`。 |
| `FindPlayerByUserId(string userId) : Player` | 返回用户 ID 匹配的玩家，找不到时返回 `nil`。 |
| `GetClosestPlayer(Vector3 position) : Player` | 距离 `position` 最近的玩家，可以是本地玩家，也可以是远端玩家。 |
| `IsFriendsWith(string userId) : bool` | 本地玩家是否与该用户互为好友。 |

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `LocalPlayer : Player` | 本地玩家。 |
| `AllPlayers : List<Player>` | 实例中的所有玩家，包括本地玩家。 |
| `RemotePlayers : List<Player>` | 所有远端玩家。 |
| `PlayerCount : int` | 玩家人数，包括本地玩家。 |

## Player

`Player` 可以代表本地玩家或远端玩家，本节的成员对两者都适用。如果你之前保存了玩家引用，使用前先调用 `IsValid(player)`，因为玩家离开后引用就会失效。

### 属性

| 名称 | 说明 |
| --- | --- |
| `IsLocal : bool` | 是否为本地玩家。 |
| `IsRemote : bool` | 是否为远端玩家。 |
| `Username : string` | 玩家的用户名。 |
| `UserID : string` | 玩家的用户 ID。用这个 ID 来识别玩家。 |
| `Avatar : Avatar` | 玩家的 [Avatar](./avatar-api#avatar)。 |
| `Spawnables : List<Spawnable>` | 玩家生成的道具，见 [Spawnable](./spawnable-api#spawnable)。 |
| `Core` | 玩家的[核心参数](#core-parameters)。 |
| `IsNameplateActive : bool` | 是否显示这位玩家的头顶名牌，取决于对应的本地或远端名牌设置。 |

### 核心参数 [#core-parameters]

`Player.Core` 提供对角色 Animator 核心参数的只读访问。游戏用这些值驱动角色动画，所以它们可能和玩家的原始输入不同。每个值的来源见 [Animator 参数](/avatars/animator-parameters/)。

| 名称 | 说明 |
| --- | --- |
| `Core.MovementX : float` | 横向移动量，范围为 `-1.0` 到 `1.0`。 |
| `Core.MovementY : float` | 前后移动量，范围为 `-1.0` 到 `1.0`。 |
| `Core.GestureLeft : float` | 左手手势，范围为 `-1.0` 到 `6.0`。`0.0` 到 `1.0` 表示连续变化的握拳力度。见[手势取值](#gesture-values)。 |
| `Core.GestureLeftIdx : float` | 左手手势值四舍五入后的整数。 |
| `Core.GestureRight : float` | 右手手势，取值范围与左手相同。 |
| `Core.GestureRightIdx : float` | 右手手势值四舍五入后的整数。 |
| `Core.Crouching : bool` | 玩家正处于蹲伏状态。 |
| `Core.Prone : bool` | 玩家正处于趴卧状态。 |
| `Core.Flying : bool` | 玩家正在飞行，或正在使用零重力操控。 |
| `Core.Sitting : bool` | 玩家正坐着。 |
| `Core.Swimming : bool` | 玩家正在游泳。 |
| `Core.Grounded : bool` | 玩家在地面上。游泳、坐下或暂停时也为真。 |
| `Core.AFK : bool` | 玩家处于离开状态。启用 AFK 检测后摘下 VR 头显，或手动打开 AFK 开关，都会进入此状态。 |
| `Core.Toggle : int` | 选中的切换状态，范围为 `0` 到 `7`。 |
| `Core.Emote : int` | 要播放的表情动作，范围为 `0`（无）到 `8`。本地玩家的值会在设置后 0.1 秒内回到 `0`。 |
| `Core.CancelEmote : bool` | 应停止播放表情动作时为真，例如玩家移动时。 |
| `Core.VisemeIdx : int` | 当前音素口型的索引，范围为 `0` 到 `14`。见[音素口型取值](#viseme-values)。 |
| `Core.VisemeLoudness : float` | 音素口型的音量，范围为 `0.0` 到 `1.0`。 |
| `Core.DistanceTo : float` | 到本地玩家的距离，以米为单位。本地玩家的值始终为 `0.0`。 |

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，即使角色的控制器没有同名参数，`Core.GestureLeftIdx` 和 `Core.GestureRightIdx` 也会随手势值更新为四舍五入后的整数。此前只有存在同名参数时才会更新。对于远端玩家，`Core.CancelEmote` 通常只在播放表情动作的同时移动时为 `true`，其余时候为 `false`。角色重新显示时，或战斗死亡动画前后，游戏仍可将它强制设为 `true`，持续到下一次常规更新。
:::

#### 手势取值 [#gesture-values]

这些值与 CCK 的枚举 `ABI.CCK.Scripts.CVRCommon.GestureIndex` 一致，该枚举位于 `Assembly-CSharp.dll`。

| 值 | 手势 |
| --- | --- |
| `-1` | 张开手掌 |
| `0` | 自然放松 |
| `0` 到 `1` | 握拳（力度连续变化，`1` 为完全握紧） |
| `2` | 竖起拇指 |
| `3` | 手枪手势 |
| `4` | 食指指向 |
| `5` | 比 V 字 |
| `6` | 摇滚手势 |

各类输入设备如何产生这些值，见[手势](/avatars/hand-gestures/)。

#### 音素口型取值 [#viseme-values]

| 索引 | 音素口型 | 索引 | 音素口型 | 索引 | 音素口型 |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### 位置与朝向

| 名称 | 说明 |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | 玩家当前在世界空间中的位置。 |
| `GetRotation() : Quaternion` | 玩家当前在世界空间中的旋转。 |
| `GetForward(): Vector3` | 玩家前方的方向向量。 |

### 视点与语音点

| 名称 | 说明 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 视点在世界空间中的位置。 |
| `GetViewPointRotation() : Quaternion` | 视点在世界空间中的旋转。 |
| `GetVoicePointPosition() : Vector3` | 语音点在世界空间中的位置。 |
| `GetVoicePointRotation() : Quaternion` | 语音点在世界空间中的旋转。 |

### 重力

| 名称 | 说明 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 当前作用于玩家的重力向量。 |
| `GetGravityDirection() : Vector3` | 作用于玩家的重力方向。 |

### 个人资料图片 [#profile-picture]

图片需要先下载。`RequestProfileImage` 没有返回值，请求结束后会调用你传入的函数。完整流程见[玩家个人资料与角色图片示例](../examples/player-profile-picture)。

| 名称 | 说明 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | 请求玩家的个人资料图片。第二个参数传入 `true` 时，收到的是 `Texture`，否则是 `Texture2D`。使用 `Material.SetTexture` 时需要传入前一种类型。 |
| `callback(texture, userId)` | 调用时传入纹理和玩家的用户 ID。下载失败时，纹理参数为 `nil`。 |

### 头顶名牌

| 名称 | 说明 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | 玩家头顶名牌在世界空间中的位置。 |

## 本地玩家 [#local-player]

以下成员只对本地玩家生效。用在远端玩家上时，读取方法返回 `nil`，其他方法不执行操作。

### 调用权限 [#who-can-call-what]

除了[上下文规则](./context-and-permissions)，游戏还会做两类检查。

仅限所有者调用的方法（`Respawn`、`SetFlight`、`SetImmobilized`、`SwitchAvatar`、`SetBodyControl*`）要求脚本的所有者上下文为本地。世界脚本、由本地玩家佩戴的角色上的脚本（`IsWornByMe`），以及由本地玩家生成的道具上的脚本（`IsSpawnedByMe`）都满足这个条件。其他脚本调用时会遇到权限错误。

任何脚本都可以调用移动方法（`SetPosition`、`SetRotation`、`SetControllerVelocity`、`AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint`、`TeleportPlayerTo`），但只有玩家的 *允许在没有用户输入时移动* 设置放行该脚本来源时，游戏才会执行移动。世界脚本和由世界生成的道具始终获准。角色和道具脚本则取决于该设置，默认允许本地玩家或好友佩戴的角色和生成的道具。此外，角色和道具脚本调用 `AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint` 或大多数 `TeleportPlayerTo` 重载时，世界还必须允许飞行。如果角色脚本调用移动方法后没有反应，先检查这两项设置。

### 属性

| 名称 | 说明 |
| --- | --- |
| `IsAuthenticated : bool` | 玩家是否已通过身份验证。 |
| `IsUsingVR : bool` | 玩家是否处于 VR 模式。 |
| `ImmersionDepth : float` | 玩家在水中的浸没程度，从 `0`（未浸没）到 `1`（完全浸没）。 |
| `IsImmobilized : bool` | 玩家是否被限制移动。 |
| `IsFlying : bool` | 玩家是否正在飞行。 |
| `IsFlyingWithNoClip : bool` | 玩家是否正在无碰撞飞行。 |
| `IsFlightAllowed : bool` | 当前世界是否允许飞行。 |

### 方法

| 名称 | 说明 |
| --- | --- |
| `GetHeadingOffset() : float` | 活动空间的正前方与玩家当前朝向之间的夹角。 |
| `GetPlaySpaceScale() : float` | 角色身高与玩家实际身高的比值。 |
| `GetPlaySpaceOffset() : Vector3` | 从活动空间中心到玩家位置的局部偏移。 |
| `GetControllerVelocity() : Vector3` | 玩家控制器的当前速度。 |

### 移动

| 名称 | 说明 |
| --- | --- |
| `Respawn() : void` | 让玩家重生。仅限所有者调用。 |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 打开或关闭飞行及无碰撞模式。仅限所有者调用。 |
| `SetImmobilized(bool isImmobilized) : void` | 限制或恢复玩家移动。仅限所有者调用。 |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | 给玩家施加力。 |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 以指定速度将玩家弹射出去。 |
| `ResetAllForces() : void` | 清除施加在玩家身上的所有力。 |
| `PauseGroundConstraint() : void` | 解除地面约束 0.1 秒，让玩家可以离地。 |
| `SetControllerVelocity(Vector3 velocity) : void` | 设置玩家控制器的速度。 |
| `SetPosition(Vector3 worldPosition) : void` | 直接移动玩家，不做插值或贴地处理，也不保留速度。需要更细的控制时，请用[传送](#teleportation)。 |
| `SetRotation(Quaternion worldRotation) : void` | 以同样的方式旋转玩家。 |

### 传送 [#teleportation]

| 名称 | 说明 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 传送到指定位置，可选择应用旋转差值。 |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 传送到指定位置，并按欧拉角设置旋转。 |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 传送到指定位置并设置旋转。这个重载会跳过世界的飞行权限检查。 |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 传送到指定 Transform 的位置和朝向。 |

### 角色管理

| 名称 | 说明 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | 为本地玩家加载角色。共用的 3 秒角色切换冷却尚未结束时返回 `false`。仅限所有者调用。 |

### IK 控制 [#ik-control]

#### 属性

| 名称 | 说明 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 左手骨骼的局部轴，从手腕指向手掌。 |
| `IKLeftPalmToThumbAxis : Vector3` | 左手骨骼的局部轴，从手掌指向拇指。 |
| `IKRightWristToPalmAxis : Vector3` | 右手骨骼的局部轴，从手腕指向手掌。 |
| `IKRightPalmToThumbAxis : Vector3` | 右手骨骼的局部轴，从手掌指向拇指。 |

#### 方法

所有权重的取值范围都是 `0.0` 到 `1.0`，以下方法均仅限所有者调用。

| 名称 | 说明 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 身体控制系统的头部权重。 |
| `SetBodyControlPelvisWeight(float value) : void` | 身体控制系统的骨盆权重。 |
| `SetBodyControlLeftArmWeight(float value) : void` | 身体控制系统的左臂权重。 |
| `SetBodyControlRightArmWeight(float value) : void` | 身体控制系统的右臂权重。 |
| `SetBodyControlLeftLegWeight(float value) : void` | 身体控制系统的左腿权重。 |
| `SetBodyControlRightLegWeight(float value) : void` | 身体控制系统的右腿权重。 |
| `SetBodyControlLocomotionWeight(float value) : void` | 身体控制系统的移动权重。 |
