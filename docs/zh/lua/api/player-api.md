---
title: "PlayerAPI"
description: "全局对象 PlayerAPI 与 Player 对象，用于查询玩家列表、Animator 核心参数和位置，以及控制本地玩家的移动、传送和 IK。"
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` 可列出实例中的玩家，并返回相应的 [Player](#player) 对象。所有玩家均可提供身份信息、Animator 核心参数和位置。本地玩家对象还可用于控制移动、传送、飞行、avatar 切换和 IK 权重，其中部分操作仅限内容所有者，移动操作还取决于玩家自身的设置。每个客户端只能移动自己的本地玩家，因此脚本无法推动其他玩家。加入和离开实例时的回调见[玩家事件](./events#player-events)。

## 静态函数 [#static-functions]

| 名称 | 说明 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 返回用户名完全匹配的玩家（区分大小写），未找到时返回 `nil`。 |
| `FindPlayerByUserId(string userId) : Player` | 返回具有指定用户 ID 的玩家，未找到时返回 `nil`。 |
| `GetClosestPlayer(Vector3 position) : Player` | 返回距离 `position` 最近的玩家（本地或远端），约 3 km 范围内没有玩家时返回 `nil`。 |
| `IsFriendsWith(string userId) : bool` | 指定用户是否为本地玩家的好友。传入本地玩家自己的用户 ID 时也返回 `true`。 |

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `LocalPlayer : Player` | 本地玩家。 |
| `AllPlayers : List<Player>` | 所有玩家，包括本地玩家。 |
| `RemotePlayers : List<Player>` | 所有远端玩家。 |
| `PlayerCount : int` | 玩家总数，包括本地玩家。 |

## Player [#player]

`Player` 可代表本地玩家或远端玩家，本节中的成员对两者均有效。使用先前保存的玩家引用前，先调用 `IsValid(player)` 检查其有效性，因为已离开实例的玩家引用不再有效。

### 属性 [#properties]

| 名称 | 说明 |
| --- | --- |
| `IsLocal : bool` | 是否为本地玩家。 |
| `IsRemote : bool` | 是否为远端玩家。 |
| `Username : string` | 玩家的用户名。 |
| `UserID : string` | 玩家的用户 ID。应以此 ID 标识玩家，避免使用用户名作为标识。 |
| `Avatar : Avatar` | 玩家的 [Avatar](./avatar-api#avatar) 对象。 |
| `Spawnables : List<Spawnable>` | 玩家生成的道具（见 [Spawnable](./spawnable-api#spawnable)）。 |
| `Core` | 玩家的[核心参数](#core-parameters)。 |
| `IsNameplateActive : bool` | 是否显示该玩家的头顶名牌（取决于本地或远端名牌设置）。 |

### 核心参数 [#core-parameters]

`Player.Core` 提供对 avatar 的 Animator 核心参数的只读访问。游戏通过这些值驱动 avatar 动画，因此其取值可能与玩家的原始输入不同。各参数的取值方式见 [Animator 参数](/avatars/animator-parameters/)。

| 名称 | 说明 |
| --- | --- |
| `Core.MovementX : float` | 左右移动值，范围为 `-1.0` 到 `1.0`。 |
| `Core.MovementY : float` | 前后移动值，范围为 `-1.0` 到 `1.0`。 |
| `Core.GestureLeft : float` | 左手手势值，范围为 `-1.0` 到 `6.0`。`0.0` 到 `1.0` 表示连续变化的握拳力度。见[手势取值](#gesture-values)。 |
| `Core.GestureLeftIdx : float` | 左手手势值取最接近的整数。 |
| `Core.GestureRight : float` | 右手手势值，取值范围与左手相同。 |
| `Core.GestureRightIdx : float` | 右手手势值取最接近的整数。 |
| `Core.Crouching : bool` | 玩家正在蹲伏。 |
| `Core.Prone : bool` | 玩家正在趴卧。 |
| `Core.Flying : bool` | 玩家正在飞行（或使用零重力操控）。 |
| `Core.Sitting : bool` | 玩家已就座。 |
| `Core.Swimming : bool` | 玩家正在游泳。 |
| `Core.Grounded : bool` | 玩家处于地面上（游泳、就座或暂停时也为真）。 |
| `Core.AFK : bool` | 玩家处于暂离状态（启用 AFK 检测后摘下 VR 头显，或开启 AFK 开关）。 |
| `Core.Toggle : int` | 当前选中的切换状态，范围为 `0` 到 `7`。 |
| `Core.Emote : int` | 要播放的表情动作编号，范围为 `0`（不播放）到 `8`。本地玩家的该值在设定后 0.1 秒内恢复为 `0`。 |
| `Core.CancelEmote : bool` | 需要停止表情动作时为真，例如玩家移动时。 |
| `Core.VisemeIdx : int` | 当前音素口型索引，范围为 `0` 到 `14`。见[音素口型取值](#viseme-values)。 |
| `Core.VisemeLoudness : float` | 音素口型对应的音量，范围为 `0.0` 到 `1.0`。 |
| `Core.DistanceTo : float` | 与本地玩家的距离，以米为单位。本地玩家自身始终为 `0.0`。 |

即使 avatar 的 Animator 控制器中没有同名参数，`Core.GestureLeftIdx` 和 `Core.GestureRightIdx` 也会随对应手势的舍入值更新。对于远端玩家，`Core.CancelEmote` 通常只在播放表情动作且玩家正在移动时为 `true`，其他情况下为 `false`。在 avatar 重新显示时或战斗死亡动画前后，游戏仍可能强制将其设为 `true`，直至下一次常规更新。2026.4.0 之前，这两个 `Idx` 值仅在控制器声明对应参数时才更新。

#### 手势取值 [#gesture-values]

这些值与 CCK 枚举 `ABI.CCK.Scripts.CVRCommon.GestureIndex`（位于 `Assembly-CSharp.dll`）一致。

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

各种输入设备如何得出这些值，见[手势](/avatars/hand-gestures/)。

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
| `GetRotation() : Quaternion` | 玩家当前的世界空间旋转值。 |
| `GetForward(): Vector3` | 玩家正前方的方向向量。 |

### 视点与语音点 [#view-and-voice-points]

| 名称 | 说明 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 视点的世界空间位置。 |
| `GetViewPointRotation() : Quaternion` | 视点的世界空间旋转值。 |
| `GetVoicePointPosition() : Vector3` | 语音点的世界空间位置。 |
| `GetVoicePointRotation() : Quaternion` | 语音点的世界空间旋转值。 |

当远端玩家在本地客户端上以 Lookalike 或备用形象显示时，这四个方法读取替代形象的视点和语音点，因此返回值会随替代形象的头部变化。

### 重力 [#gravity]

| 名称 | 说明 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 当前作用于玩家的重力向量。 |
| `GetGravityDirection() : Vector3` | 玩家所受重力的方向。 |

### 个人资料图片 [#profile-picture]

图片需要先下载，因此 `RequestProfileImage` 不返回结果，而是在请求结束时调用传入的函数。完整流程见[玩家个人资料图片与 avatar 图片示例](../examples/player-profile-picture)。

| 名称 | 说明 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | 请求玩家的个人资料图片。第二个参数传入 `true` 时，收到的是 `Texture` 而非 `Texture2D`（调用 `Material.SetTexture` 时需要）。 |
| `callback(texture, userId)` | 回调收到纹理（下载失败时为 `nil`）及玩家的用户 ID。 |

### 头顶名牌 [#nameplate]

| 名称 | 说明 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | 玩家上方名牌所在的世界空间位置。 |

## 本地玩家 [#local-player]

以下成员仅对本地玩家返回有效值。用于远端玩家时，读取方法返回 `nil`，操作方法均不生效。

### 调用权限 [#who-can-call-what]

除[上下文规则](./context-and-permissions)外，游戏还检查以下两项权限。

仅限所有者的方法（`Respawn`、`SetFlight`、`SetImmobilized`、`SwitchAvatar`、`SetBodyControl*`）要求本地玩家拥有脚本所在的内容。任何世界脚本、在佩戴者客户端运行的 avatar 脚本（`IsWornByMe`），以及在生成者客户端运行的道具脚本（`IsSpawnedByMe`）均满足这一条件。其他情况下，调用会报错 `Access to method Respawn denied in a OTHER owner context.`，并停止脚本。

任何脚本都可以调用移动方法（`SetPosition`、`SetRotation`、`SetControllerVelocity`、`AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint`、`TeleportPlayerTo`），但只有玩家的*允许无输入移动*设置放行脚本来源时，游戏才会执行对应操作。世界脚本和由世界生成的道具始终获准执行。avatar 和道具脚本则取决于该设置，默认允许本地玩家或好友佩戴的 avatar 和生成的道具。此外，avatar 或道具脚本调用 `AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint` 和大多数 `TeleportPlayerTo` 重载时，还要求世界允许飞行。如果 avatar 脚本调用移动方法后没有效果，先检查这两项设置。

### 属性 [#properties-1]

| 名称 | 说明 |
| --- | --- |
| `IsAuthenticated : bool` | 玩家是否已通过身份验证。 |
| `IsUsingVR : bool` | 玩家是否处于 VR 模式。 |
| `ImmersionDepth : float` | 玩家在水中的浸没程度，从 `0`（未浸没）到 `1`（完全浸没）。 |
| `IsImmobilized : bool` | 玩家的移动是否已锁定。 |
| `IsFlying : bool` | 玩家是否正在飞行。 |
| `IsFlyingWithNoClip : bool` | 玩家是否正在无碰撞飞行。 |
| `IsFlightAllowed : bool` | 当前世界是否允许飞行。 |

### 方法 [#methods]

| 名称 | 说明 |
| --- | --- |
| `GetHeadingOffset() : float` | 活动空间正前方与玩家当前正前方之间的夹角。 |
| `GetPlaySpaceScale() : float` | avatar 身高与玩家实际身高的比值。 |
| `GetPlaySpaceOffset() : Vector3` | 玩家位置相对于活动空间中心的局部偏移量。 |
| `GetControllerVelocity() : Vector3` | 玩家控制器的当前速度。 |

### 移动 [#movement]

| 名称 | 说明 |
| --- | --- |
| `Respawn() : void` | 使玩家重生。仅限所有者。 |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 开关飞行和无碰撞模式。仅限所有者。 |
| `SetImmobilized(bool isImmobilized) : void` | 锁定或解除玩家的移动限制。仅限所有者。 |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | 对玩家施加力。 |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 以指定速度弹射玩家。 |
| `ResetAllForces() : void` | 清除作用于玩家的所有力。 |
| `PauseGroundConstraint() : void` | 解除地面约束 0.1 秒，使玩家可以离开地面。 |
| `SetControllerVelocity(Vector3 velocity) : void` | 设置玩家控制器的速度。 |
| `SetPosition(Vector3 worldPosition) : void` | 直接移动玩家，不进行插值或贴地处理，也不保留速度。如需更细致地控制移动，使用[传送](#teleportation)。 |
| `SetRotation(Quaternion worldRotation) : void` | 以相同方式旋转玩家。 |

### 传送 [#teleportation]

| 名称 | 说明 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 传送到目标位置，可选择应用旋转差值。 |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 传送到目标位置，并按欧拉角设置旋转。 |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 传送到目标位置并设置旋转。该重载跳过世界飞行权限检查。 |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 传送到指定 Transform 的位置和朝向。 |

### avatar 管理 [#avatar-management]

| 名称 | 说明 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | 为本地玩家加载 avatar。共用的 3 秒 avatar 切换冷却时间未结束时返回 `false`。仅限所有者。 |

### IK 控制 [#ik-control]

#### 属性 [#properties-2]

| 名称 | 说明 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 左手骨骼局部空间中从手腕指向手掌的轴。 |
| `IKLeftPalmToThumbAxis : Vector3` | 左手骨骼局部空间中从手掌指向拇指的轴。 |
| `IKRightWristToPalmAxis : Vector3` | 右手骨骼局部空间中从手腕指向手掌的轴。 |
| `IKRightPalmToThumbAxis : Vector3` | 右手骨骼局部空间中从手掌指向拇指的轴。 |

#### 方法 [#methods-1]

以下方法均仅限所有者调用，所有权重的范围为 `0.0` 到 `1.0`。

| 名称 | 说明 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 身体控制系统的头部权重。 |
| `SetBodyControlPelvisWeight(float value) : void` | 身体控制系统的骨盆权重。 |
| `SetBodyControlLeftArmWeight(float value) : void` | 身体控制系统的左臂权重。 |
| `SetBodyControlRightArmWeight(float value) : void` | 身体控制系统的右臂权重。 |
| `SetBodyControlLeftLegWeight(float value) : void` | 身体控制系统的左腿权重。 |
| `SetBodyControlRightLegWeight(float value) : void` | 身体控制系统的右腿权重。 |
| `SetBodyControlLocomotionWeight(float value) : void` | 身体控制系统的移动步态权重。 |
