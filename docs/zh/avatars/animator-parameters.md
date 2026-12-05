---
title: "Animator 参数"
description: "ChilloutVR 读写的角色 Animator 参数，包括 25 个核心参数及其传输方式、# 本地前缀，以及脚本如何读取这些值。"
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

游戏会在你角色的 Animator 上控制 `AvatarDefinitions.CoreParameter` 列出的 25 个参数。你只需声明名称和类型一致的参数，游戏就会写入值。脚本、OSC 和 AAS 菜单都不能写入这些参数。其他玩家的客户端会从你的移动数据包取值，或在本地计算。其余参数通过 [Advanced Avatar Settings](/avatars/aas-bookkeeping/) 同步。

## 核心参数

对所有外部写入接口而言，这 25 个核心参数都是只读的，详见[参数写入方式](/avatars/parameter-setters/)。游戏本身通过 `AvatarAnimatorManager` 上具有对应类型的属性写入这些值。

| 名称 | 类型 | 远端取值方式 | 说明 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 移动数据包 | 横向移动输入。本地玩家的值为输入量乘以奔跑倍率，再除以世界的奔跑倍率，因此步行时低于 `1.0`，奔跑时达到 `1.0`。 |
| `MovementY` | `float` | 移动数据包 | 前后移动输入，按相同方式缩放。 |
| `Grounded` | `bool` | 移动标志位 | 着地、游泳、坐下或暂停时为真。 |
| `Crouching` | `bool` | 移动标志位 | 是否蹲下。 |
| `Prone` | `bool` | 移动标志位 | 是否趴下。 |
| `Flying` | `bool` | 移动标志位 | 飞行或使用零重力操控时为真。 |
| `Sitting` | `bool` | 移动标志位 | 坐在座位上时为真。 |
| `Swimming` | `bool` | 移动标志位 | 控制器使用游泳动画时为真。 |
| `GestureLeft` | `float` | 移动数据包 | 左手手势，见[手势](/avatars/hand-gestures/)。 |
| `GestureRight` | `float` | 移动数据包 | 右手手势。 |
| `GestureLeftIdx` | `int` | 本地计算 | 取值为 `Mathf.RoundToInt(GestureLeft)`，每次写入 `GestureLeft` 时一并写入。 |
| `GestureRightIdx` | `int` | 本地计算 | 对右手做同样的处理。 |
| `Toggle` | `int` | 移动数据包（字节） | 当前选中的切换状态，范围为 `0` 到 `7`。 |
| `Emote` | `int` | 移动数据包（字节） | `0` 表示不播放，`1` 到 `8` 分别播放 `Emote1` 到 `Emote8`。本地玩家的值会在 0.1 秒后恢复为 `0`。 |
| `CancelEmote` | `bool` | 移动标志位 | 需要停止表情动作时设为真。远端角色在玩家移动时也会将其设为真。 |
| `AFK` | `bool` | 移动标志位 | 开启 VR 离开检测且摘下头显时为真，手动打开 AFK 开关时也为真。 |
| `IsLocal` | `bool` | 本地计算 | 本地角色为 `true`，所有远端副本都为 `false`。 |
| `IsFriend` | `bool` | 本地计算 | 查看角色的玩家与使用角色的玩家是否为好友。本地角色始终为 `false`。 |
| `DistanceTo` | `float` | 本地计算 | 本地玩家到此角色的距离，单位为米。本地角色为 `0`。 |
| `VisemeIdx` | `int` | 本地计算 | 接收端通过自己的口型同步计算出的当前音素口型，范围为 `0` 到 `14`。 |
| `VisemeLoudness` | `float` | 本地计算 | 音素口型的响度。在音素口型同步模式下，`1 - peak` 是口型为 `0`（静音）时的响度值。如果你希望曲线在说话时升高，就把值反过来用。单 Blend Shape 模式和下颌骨模式使用原始权重。 |
| `VelocityX` | `float` | 本地计算 | 世界空间 X 轴速度。本地角色取控制器速度，远端角色取网络同步的根节点速度。 |
| `VelocityY` | `float` | 本地计算 | 世界空间 Y 轴（竖直方向）速度。 |
| `VelocityZ` | `float` | 本地计算 | 世界空间 Z 轴速度。 |
| `IsAnimatorEnabled` | `bool` | 本地计算 | 远端角色加载时设为 `true`，因离开视野、距离或等级被游戏剔除时设为 `false`。游戏不会在本地角色上写入这个参数，因此将默认值设为 `true`。 |

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，游戏会为每个核心参数保留一份值，并在角色初始化、应用动画片段覆盖后（如坐姿或死亡动画）、更换远端角色的 Humanoid Avatar，以及隐藏的远端角色重新显示时，把这些值写入 Animator。此时控制器里的核心参数默认值会被覆盖。游戏保留的 `IsAnimatorEnabled` 初始值为 `true`，`DistanceTo` 为 `-1`。因此本地角色在初始化时也会收到 `IsAnimatorEnabled` 的 `true` 值，无需再依赖上表建议的控制器默认值。
:::

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，即使控制器未声明 `GestureLeftIdx` 和 `GestureRightIdx`，游戏也会记录它们，所以 Lua 始终能通过 `Player.Core` 读到这两个值。远端角色在常规逐帧更新中自行计算 `CancelEmote`。表情动作正在播放、玩家有移动输入且未播放战斗死亡动画时设为 `true`，其他时候设为 `false`，无需读取角色使用者发来的标志位。隐藏的远端角色重新显示时，以及死亡动画开始和结束时，游戏仍会强制将其设为 `true`，直到下一次常规更新。
:::

### 版本变化

`Swimming`、`AFK` 和 `IsAnimatorEnabled` 现为核心参数。在较早的游戏版本中，`Swimming` 和 `AFK` 可写，且只在本地生效。如今它们都是只读的，并通过移动标志位传给远端玩家。`IsAnimatorEnabled` 是新增参数。

## 核心参数如何传给其他玩家

你的移动数据包用浮点数携带 `MovementX`、`MovementY`、`GestureLeft` 和 `GestureRight`，用字节携带 `Emote` 和 `Toggle`，并用标志位携带 `Grounded`、`Sitting`、`Crouching`、`Flying`、`Prone`、`CancelEmote`、`Swimming` 和 `AFK`。每个远端客户端都会逐帧把这些值写入自己的角色副本。

其余值由接收端根据自身状态计算，包括 `GestureLeftIdx`、`GestureRightIdx`、`IsLocal`、`IsFriend`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`VelocityX/Y/Z` 和 `IsAnimatorEnabled`。

战斗死亡动画播放期间有一项例外。远端角色会暂停应用数据包中的 `Grounded` 和 `Emote`，直到动画结束。

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，你的移动数据包仍会发送 `CancelEmote` 标志位，但接收端不再应用它。每个接收端会根据你是否在播放表情动作以及是否正在移动，自行计算 `CancelEmote`。因此它也属于上面所说的本地计算值。
:::

## 仅本地生效的 `#` 前缀

名称以 `#` 开头的参数只在本地生效。

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

本地参数和 `Trigger` 参数都不会同步，也不占 AAS 预算。如果菜单状态、调试开关或其他值只需留在你的客户端上，就在参数名开头加上 `#`。

## 其余参数的 AAS 同步

要通过 Advanced Avatar Settings 同步，参数必须符合以下条件：它不是仅本地生效的参数、触发器或核心参数，也不受动画曲线控制。此外，你必须在 `CVRAvatar` 上启用 Advanced Avatar Settings（`avatarUsesAdvancedSettings`），且参数必须能放进 3200 位预算。详见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。

## 在脚本中读取参数

Lua 脚本可以通过 `Player.Core` 读取其中一部分参数，参见 [PlayerAPI](/lua/api/player-api#core-parameters)。可读参数有 `MovementX`、`MovementY`、`Grounded`、`Crouching`、`Prone`、`Flying`、`Sitting`、`Swimming`、`GestureLeft`、`GestureLeftIdx`、`GestureRight`、`GestureRightIdx`、`Toggle`、`Emote`、`CancelEmote`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness` 和 `AFK`。

`IsLocal`、`IsFriend`、`IsAnimatorEnabled` 和 `VelocityX/Y/Z` 无法通过 `Player.Core` 读取。如果角色声明了这些参数，可以用 `Avatar.GetParameterAsBool` 或 `GetParameterAsFloat` 直接从角色读取。
