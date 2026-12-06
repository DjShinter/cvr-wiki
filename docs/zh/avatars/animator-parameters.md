---
title: "Animator 参数"
description: "ChilloutVR 读写的 avatar Animator 参数，包括 25 个核心参数在远端的取值方式、# 本地前缀和脚本读取接口。"
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

`AvatarDefinitions.CoreParameter` 列出了由游戏驱动的 25 个核心参数。只要 avatar 的 Animator 中声明了名称和类型都匹配的参数，游戏就会写入相应的值。核心参数对脚本、OSC 和 AAS 菜单均为只读。接收端从佩戴者发出的移动数据包取值，或在本地计算核心参数，其余参数通过 [Advanced Avatar Settings（AAS）](/avatars/aas-bookkeeping/) 同步。

## 核心参数 [#core-parameters]

这 25 个参数对所有外部写入接口均为只读，详见[参数写入方式](/avatars/parameter-setters/)。游戏通过 `AvatarAnimatorManager` 中与各参数类型对应的属性写入这些值。

| 名称 | 类型 | 远端取值方式 | 说明 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 移动数据包 | 横向移动输入。游戏将本地玩家的输入值乘以奔跑倍率，再除以世界的奔跑倍率，因此步行时低于 `1.0`，奔跑时达到 `1.0`。 |
| `MovementY` | `float` | 移动数据包 | 前后移动输入，缩放方式与横向输入相同。 |
| `Grounded` | `bool` | 移动标志位 | 玩家处于着地、游泳、就座或暂停状态时为真。 |
| `Crouching` | `bool` | 移动标志位 | 玩家下蹲时为真。 |
| `Prone` | `bool` | 移动标志位 | 玩家俯卧时为真。 |
| `Flying` | `bool` | 移动标志位 | 玩家正在飞行或使用零重力操控时为真。 |
| `Sitting` | `bool` | 移动标志位 | 玩家就座时为真。 |
| `Swimming` | `bool` | 移动标志位 | 移动控制器使用游泳动画时为真。 |
| `GestureLeft` | `float` | 移动数据包 | 左手手势值，参见[手势](/avatars/hand-gestures/)。 |
| `GestureRight` | `float` | 移动数据包 | 右手手势。 |
| `GestureLeftIdx` | `int` | 本地计算 | 值为 `Mathf.RoundToInt(GestureLeft)`，随 `GestureLeft` 一同写入。 |
| `GestureRightIdx` | `int` | 本地计算 | 右手手势的整数值，计算和写入方式与左手相同。 |
| `Toggle` | `int` | 移动数据包（字节） | 所选切换状态的索引，取值为 `0` 到 `7`。 |
| `Emote` | `int` | 移动数据包（字节） | `0` 表示未播放表情动作，`1` 到 `8` 对应 `Emote1` 到 `Emote8`。本地玩家的值在 0.1 秒后恢复为 `0`。 |
| `CancelEmote` | `bool` | 移动标志位 | 需要停止表情动作时为真。对远端 avatar，佩戴者移动时也会将其设为真。 |
| `AFK` | `bool` | 移动标志位 | 玩家启用 VR 离开检测并摘下头显，或手动打开 AFK 开关时为真。 |
| `IsLocal` | `bool` | 本地计算 | 本地 avatar 为 `true`，所有远端副本均为 `false`。 |
| `IsFriend` | `bool` | 本地计算 | 表示观看者和佩戴者是否为好友，本地 avatar 始终为 `false`。 |
| `DistanceTo` | `float` | 本地计算 | 本地玩家与该 avatar 相距的米数，本地 avatar 为 `0`。 |
| `VisemeIdx` | `int` | 本地计算 | 由接收端的口型同步计算出的当前音素口型索引，取值为 `0` 到 `14`。 |
| `VisemeLoudness` | `float` | 本地计算 | 音素口型的响度。采用音素口型同步时，静音响度取 `1 - peak`，此时音素口型为 `0`。若要让曲线在说话时升高，可将该值反转。单 Blend Shape 模式和下颌骨模式均使用原始权重。 |
| `VelocityX` | `float` | 本地计算 | 沿世界空间 X 轴的速度。本地 avatar 使用移动控制器的速度，远端 avatar 使用经网络同步的根节点速度。 |
| `VelocityY` | `float` | 本地计算 | 沿世界空间 Y 轴（竖直方向）的速度。 |
| `VelocityZ` | `float` | 本地计算 | 沿世界空间 Z 轴的速度。 |
| `IsAnimatorEnabled` | `bool` | 本地计算 | 远端 avatar 加载时设为 `true`，因视野、距离或等级条件被游戏剔除时设为 `false`。游戏不会在本地 avatar 上写入该参数，因此应将控制器默认值设为 `true`。 |

:::note[public-nightly 分支更新]
从构建版本 27075534（2026-12-02）起，游戏会另存一份核心参数值，并在 avatar 初始化、应用动画片段覆盖后（例如坐姿或死亡动画）、更换远端 avatar 的 Humanoid Avatar，以及隐藏的远端 avatar 重新显示时，将这些值写入 Animator，覆盖控制器中的核心参数默认值。这份副本中 `IsAnimatorEnabled` 的初始值是 `true`，`DistanceTo` 的初始值是 `-1`。因此，本地 avatar 初始化时也会将 `IsAnimatorEnabled` 写为 `true`，无需再依赖上表建议的控制器默认值。
:::

:::note[public-nightly 分支更新]
从构建版本 27075534（2026-12-02）起，即使控制器未声明 `GestureLeftIdx` 和 `GestureRightIdx`，游戏也会跟踪这两个值，因此 Lua 始终可通过 `Player.Core` 读取。接收端会在常规逐帧更新中直接计算远端 avatar 的 `CancelEmote`，无需应用佩戴者发来的标志位。只有表情动作正在播放、佩戴者有移动输入且战斗死亡动画未在播放时，该值才设为 `true`，其余情况均为 `false`。隐藏的远端 avatar 重新显示时，以及死亡动画开始和结束时，游戏仍会将该值强制设为 `true`，直到下一次常规更新。
:::

### 版本变化 [#what-changed]

`Swimming`、`AFK` 和 `IsAnimatorEnabled` 现已纳入核心参数。早期游戏版本中的 `Swimming` 和 `AFK` 可写且只在本地生效，现已改为只读，并通过移动标志位传到其他玩家的客户端。`IsAnimatorEnabled` 为新增参数。

## 核心参数的远端取值 [#how-core-values-reach-other-players]

佩戴者发出的移动数据包以浮点数传送 `MovementX`、`MovementY`、`GestureLeft` 和 `GestureRight`，以字节传送 `Emote` 和 `Toggle`，并以标志位传送 `Grounded`、`Sitting`、`Crouching`、`Flying`、`Prone`、`CancelEmote`、`Swimming` 和 `AFK`。各接收端会逐帧将这些值写入佩戴者 avatar 在本地的副本。

接收端根据本地状态计算其余参数，包括 `GestureLeftIdx`、`GestureRightIdx`、`IsLocal`、`IsFriend`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`VelocityX/Y/Z` 和 `IsAnimatorEnabled`。

战斗死亡动画播放期间，接收端会暂停向远端 avatar 写入移动数据包中的 `Grounded` 和 `Emote`，直到动画结束。

:::note[public-nightly 分支更新]
从构建版本 27075534（2026-12-02）起，移动数据包仍携带 `CancelEmote` 标志位，接收端则改为根据表情动作是否在播放以及佩戴者是否在移动，自行计算 `CancelEmote`，因此也应将其视为本地计算值。
:::

## 本地参数的 `#` 前缀 [#local-only--prefix]

参数名以 `#` 开头时，该参数只在当前客户端生效。

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

本地参数和 `Trigger` 参数均不参与同步，因此不占用 AAS 同步预算。菜单状态、调试开关或其他只需保留在当前客户端的值，可在参数名前加上 `#`。

## 自定义参数的 AAS 同步 [#everything-else-aas-sync]

要通过 Advanced Avatar Settings 同步参数，须在 `CVRAvatar` 上启用 Advanced Avatar Settings（`avatarUsesAdvancedSettings`），且 3200 位同步预算须有足够余量。本地参数、触发器、核心参数及受动画曲线控制的参数均不参与同步，详见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。

## 脚本读取接口 [#scripting-view]

Lua 脚本可通过 `Player.Core` 读取部分核心参数（参见 [PlayerAPI](/lua/api/player-api#core-parameters)），其中包括 `MovementX`、`MovementY`、`Grounded`、`Crouching`、`Prone`、`Flying`、`Sitting`、`Swimming`、`GestureLeft`、`GestureLeftIdx`、`GestureRight`、`GestureRightIdx`、`Toggle`、`Emote`、`CancelEmote`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness` 和 `AFK`。

`IsLocal`、`IsFriend`、`IsAnimatorEnabled` 和 `VelocityX/Y/Z` 未在 `Player.Core` 中公开。如果 avatar 声明了这些参数，可用 `Avatar.GetParameterAsBool` 或 `GetParameterAsFloat` 直接从该 avatar 读取。
