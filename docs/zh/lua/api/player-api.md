---
title: "PlayerAPI"
description: "使用全局对象 PlayerAPI 和 Player 对象查询玩家列表、Animator 核心参数和位置，以及控制本地玩家的移动、传送和 IK。"
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` 可列出实例中的玩家并提供相应的 [Player](#player) 对象，供脚本读取各玩家的身份信息、Animator 核心参数和位置。脚本还可通过本地玩家对象控制移动、传送、飞行、avatar 切换和 IK 权重，其中大多数操作受所有权和本地玩家的移动设置限制。玩家加入或离开实例时触发的回调见[玩家事件](./events#player-events)。

## 静态函数 [#static-functions]

| 名称 | 说明 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 按用户名查找玩家，未找到时返回 `nil`。 |
| `FindPlayerByUserId(string userId) : Player` | 按用户 ID 查找玩家，未找到时返回 `nil`。 |
| `GetClosestPlayer(Vector3 position) : Player` | 返回离 `position` 最近的玩家，查找范围包括本地玩家和远端玩家。 |
| `IsFriendsWith(string userId) : bool` | 判断指定用户是否为本地玩家的好友。 |

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `LocalPlayer : Player` | 当前客户端上的玩家。 |
| `AllPlayers : List<Player>` | 实例内的完整玩家列表，包含本地玩家。 |
| `RemotePlayers : List<Player>` | 实例内的远端玩家列表。 |
| `PlayerCount : int` | 实例内的玩家总数，包含本地玩家。 |

## Player [#player]

本节的成员既适用于代表本地玩家的 `Player` 对象，也适用于代表远端玩家的对象。玩家离开实例后，保存的玩家引用便会失效，因此再次使用引用前应先用 `IsValid(player)` 检查。

### 属性 [#properties]

| 名称 | 说明 |
| --- | --- |
| `IsLocal : bool` | 该对象是否代表本地玩家。 |
| `IsRemote : bool` | 该对象是否代表远端玩家。 |
| `Username : string` | 该玩家的用户名。 |
| `UserID : string` | 标识玩家时应使用此用户 ID，用户名不适合作为标识。 |
| `Avatar : Avatar` | 玩家当前使用的 [Avatar](./avatar-api#avatar) 对象。 |
| `Spawnables : List<Spawnable>` | 该玩家生成的道具，参见 [Spawnable](./spawnable-api#spawnable)。 |
| `Core` | 该玩家的 Animator [核心参数](#core-parameters)。 |
| `IsNameplateActive : bool` | 该玩家的头顶名牌是否显示，由相应的本地或远端名牌设置决定。 |

### 核心参数 [#core-parameters]

`Player.Core` 可读取 avatar 的 Animator 核心参数，但不能写入。游戏会更新这些参数来驱动 avatar 动画，因此参数值可能与玩家的原始输入不同。各项参数的取值方式见 [Animator 参数](/avatars/animator-parameters/)。

| 名称 | 说明 |
| --- | --- |
| `Core.MovementX : float` | 左右移动值，取值为 `-1.0` 到 `1.0`。 |
| `Core.MovementY : float` | 前后移动值，取值为 `-1.0` 到 `1.0`。 |
| `Core.GestureLeft : float` | 左手手势值，范围为 `-1.0` 到 `6.0`，其中 `0.0` 到 `1.0` 表示连续变化的握拳力度。各值的含义见[手势取值](#gesture-values)。 |
| `Core.GestureLeftIdx : float` | 左手手势值舍入到最接近的整数。 |
| `Core.GestureRight : float` | 右手手势值，范围与左手手势值相同。 |
| `Core.GestureRightIdx : float` | 右手手势值舍入到最接近的整数。 |
| `Core.Crouching : bool` | 玩家是否蹲伏。 |
| `Core.Prone : bool` | 玩家是否趴卧。 |
| `Core.Flying : bool` | 玩家飞行或使用零重力操控时为真。 |
| `Core.Sitting : bool` | 玩家是否就座。 |
| `Core.Swimming : bool` | 玩家是否在游泳。 |
| `Core.Grounded : bool` | 玩家处于地面上时为真，游泳、就座或暂停时也为真。 |
| `Core.AFK : bool` | 玩家是否处于暂离状态。启用 AFK 检测后摘下 VR 头显，或手动开启 AFK 开关，都会进入暂离状态。 |
| `Core.Toggle : int` | 当前选中的切换状态，取值为 `0` 到 `7`。 |
| `Core.Emote : int` | 待播放的表情动作编号，取值为 `0`（不播放）到 `8`。本地玩家的编号会在设定后 0.1 秒内恢复为 `0`。 |
| `Core.CancelEmote : bool` | 需要停止播放表情动作时为真，例如玩家移动时。 |
| `Core.VisemeIdx : int` | 当前音素口型的索引，取值为 `0` 到 `14`。各索引对应的口型见[音素口型取值](#viseme-values)。 |
| `Core.VisemeLoudness : float` | 音素口型对应的音量，取值为 `0.0` 到 `1.0`。 |
| `Core.DistanceTo : float` | 与本地玩家相距多少米。对本地玩家自身，此值恒为 `0.0`。 |

:::note[public-nightly 即将推出的变更]
自构建版本 27075534（2026-12-02）起，即使 avatar 的 Animator 控制器没有同名参数，`Core.GestureLeftIdx` 和 `Core.GestureRightIdx` 也会更新为相应手势值舍入后的整数，以前则只有存在同名参数时才更新。对远端玩家，`Core.CancelEmote` 通常只有在播放表情动作且玩家同时移动时才为 `true`，其余情况为 `false`。avatar 恢复显示时，或在战斗死亡动画前后，游戏仍可将该值强制设为 `true`，直到下一次常规更新。
:::

#### 手势取值 [#gesture-values]

手势值采用 CCK 枚举 `ABI.CCK.Scripts.CVRCommon.GestureIndex` 的定义，该枚举位于 `Assembly-CSharp.dll` 中。

| 值 | 手势 |
| --- | --- |
| `-1` | 张开手掌 |
| `0` | 中立 |
| `0` 到 `1` | 握拳（力度连续变化，`1` 表示完全握紧） |
| `2` | 竖起拇指 |
| `3` | 手枪手势 |
| `4` | 伸出食指 |
| `5` | V 字手势 |
| `6` | 摇滚手势 |

各类输入设备如何得出这些值，参见[手势](/avatars/hand-gestures/)。

#### 音素口型取值 [#viseme-values]

| 索引 | 音素口型 | 索引 | 音素口型 | 索引 | 音素口型 |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### 位置与朝向 [#position-and-orientation]

| 名称 | 说明 |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | 玩家当前的世界空间位置。 |
| `GetRotation() : Quaternion` | 玩家当前在世界空间中的旋转值。 |
| `GetForward(): Vector3` | 指向玩家正前方的向量。 |

### 视点与语音点 [#view-and-voice-points]

| 名称 | 说明 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 视点的世界空间位置。 |
| `GetViewPointRotation() : Quaternion` | 视点在世界空间中的旋转值。 |
| `GetVoicePointPosition() : Vector3` | 语音点的世界空间位置。 |
| `GetVoicePointRotation() : Quaternion` | 语音点在世界空间中的旋转值。 |

### 重力 [#gravity]

| 名称 | 说明 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 当前施加于玩家的重力向量。 |
| `GetGravityDirection() : Vector3` | 玩家所受重力的方向。 |

### 个人资料图片 [#profile-picture]

个人资料图片需要先下载，因此 `RequestProfileImage` 没有返回值，等请求完成后才会调用传入的回调函数。完整流程见[玩家个人资料图片与 avatar 图片示例](../examples/player-profile-picture)。

| 名称 | 说明 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | 请求玩家的个人资料图片。第二个参数设为 `true` 时，回调收到 `Texture`，否则收到 `Texture2D`。调用 `Material.SetTexture` 需要前一种类型。 |
| `callback(texture, userId)` | 回调会收到纹理（下载失败时为 `nil`）和该玩家的用户 ID。 |

### 头顶名牌 [#nameplate]

| 名称 | 说明 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | 头顶名牌在玩家上方的世界空间位置。 |

## 本地玩家 [#local-player]

以下成员仅对本地玩家生效。用于远端玩家时，读取方法会返回 `nil`，其他方法则不会产生效果。

### 调用权限 [#who-can-call-what]

除了[上下文规则](./context-and-permissions)中的限制，游戏还会按方法类型检查所有者和移动权限。

`Respawn`、`SetFlight`、`SetImmobilized`、`SwitchAvatar` 和 `SetBodyControl*` 仅限所有者调用，要求脚本的所有者上下文为本地。任何世界脚本都满足此条件，avatar 和道具脚本则分别要求本地玩家为佩戴者（`IsWornByMe`）或生成者（`IsSpawnedByMe`）。其他脚本调用这些方法时，游戏会报访问权限错误。

任何脚本都能调用移动方法（`SetPosition`、`SetRotation`、`SetControllerVelocity`、`AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint`、`TeleportPlayerTo`）。世界脚本及由世界生成的道具始终可以控制玩家移动，其他 avatar 或道具脚本能否控制移动，则取决于玩家的*允许无输入移动*设置。该设置默认放行本地玩家或好友佩戴的 avatar，以及由这些玩家生成的道具。avatar 或道具脚本调用 `AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint` 或大多数 `TeleportPlayerTo` 重载时，还要求当前世界允许飞行。如果 avatar 脚本调用移动方法后未生效，先检查这两项设置。

### 属性 [#properties-1]

| 名称 | 说明 |
| --- | --- |
| `IsAuthenticated : bool` | 玩家是否已完成身份验证。 |
| `IsUsingVR : bool` | 玩家当前是否使用 VR 模式。 |
| `ImmersionDepth : float` | 玩家在水中的浸没程度，范围为 `0`（未浸没）到 `1`（完全浸没）。 |
| `IsImmobilized : bool` | 玩家的移动是否已锁定。 |
| `IsFlying : bool` | 玩家当前是否在飞行。 |
| `IsFlyingWithNoClip : bool` | 玩家当前是否在无碰撞模式下飞行。 |
| `IsFlightAllowed : bool` | 所在世界是否允许玩家飞行。 |

### 方法 [#methods]

| 名称 | 说明 |
| --- | --- |
| `GetHeadingOffset() : float` | 玩家当前的朝向与活动空间正前方之间的夹角。 |
| `GetPlaySpaceScale() : float` | avatar 身高与玩家实际身高之比。 |
| `GetPlaySpaceOffset() : Vector3` | 玩家位置相对活动空间中心的局部偏移量。 |
| `GetControllerVelocity() : Vector3` | 玩家控制器当前的速度。 |

### 移动 [#movement]

| 名称 | 说明 |
| --- | --- |
| `Respawn() : void` | 使玩家重生，仅限所有者调用。 |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 设置飞行和无碰撞模式的开关，仅限所有者调用。 |
| `SetImmobilized(bool isImmobilized) : void` | 锁定或解锁玩家的移动，仅限所有者调用。 |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | 向玩家施加力。 |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 按给定速度弹射玩家。 |
| `ResetAllForces() : void` | 清除玩家受到的全部作用力。 |
| `PauseGroundConstraint() : void` | 暂时解除地面约束，让玩家能在这 0.1 秒内离开地面。 |
| `SetControllerVelocity(Vector3 velocity) : void` | 更改玩家控制器的速度。 |
| `SetPosition(Vector3 worldPosition) : void` | 直接将玩家移到指定位置，既不做插值或贴地处理，也不保留速度。如需更细致地控制移动过程，使用[传送](#teleportation)。 |
| `SetRotation(Quaternion worldRotation) : void` | 直接设置玩家的旋转，处理方式与上面的移动方法相同。 |

### 传送 [#teleportation]

| 名称 | 说明 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 将玩家传送到目标位置，并可按需应用旋转差值。 |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 将玩家传送到目标位置，并用欧拉角指定目标旋转。 |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 将玩家传送到目标位置并设定旋转。此重载会跳过世界飞行权限检查。 |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 以指定 Transform 的位置和朝向为传送目标。 |

### avatar 管理 [#avatar-management]

| 名称 | 说明 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | 为本地玩家加载 avatar。若共用的 3 秒 avatar 切换冷却期尚未结束，则返回 `false`。此方法仅限所有者调用。 |

### IK 控制 [#ik-control]

#### 属性 [#properties-2]

| 名称 | 说明 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 左手骨骼局部空间中从手腕指向手掌的轴。 |
| `IKLeftPalmToThumbAxis : Vector3` | 左手骨骼局部空间中从手掌指向拇指的轴。 |
| `IKRightWristToPalmAxis : Vector3` | 右手骨骼局部空间中从手腕指向手掌的轴。 |
| `IKRightPalmToThumbAxis : Vector3` | 右手骨骼局部空间中从手掌指向拇指的轴。 |

#### 方法 [#methods-1]

以下方法仅限所有者调用，权重统一取 `0.0` 到 `1.0`。

| 名称 | 说明 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 设置身体控制系统的头部权重。 |
| `SetBodyControlPelvisWeight(float value) : void` | 设置身体控制系统的骨盆权重。 |
| `SetBodyControlLeftArmWeight(float value) : void` | 设置身体控制系统的左臂权重。 |
| `SetBodyControlRightArmWeight(float value) : void` | 设置身体控制系统的右臂权重。 |
| `SetBodyControlLeftLegWeight(float value) : void` | 设置身体控制系统的左腿权重。 |
| `SetBodyControlRightLegWeight(float value) : void` | 设置身体控制系统的右腿权重。 |
| `SetBodyControlLocomotionWeight(float value) : void` | 设置身体控制系统的移动权重。 |
