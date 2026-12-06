---
title: "手势"
description: "GestureLeft 和 GestureRight 的取值、各类 VR 手柄的手势判定方式，以及被屏蔽的 avatar 所用的手势映射。"
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

游戏将左右手的手势值分别写入 `GestureLeft` 和 `GestureRight`，均为 `-1` 到 `6` 的浮点数。其中 `-1` 表示张开手掌，`0` 表示中立，`0` 到 `1` 对应连续变化的握拳力度，`2` 到 `6` 则依次表示竖起拇指、手枪手势、伸出食指、V 字手势和摇滚手势。各手势值对应的按键或手指弯曲状态取决于手柄类型，下文按设备说明判定方式。

## 手势值 [#gesture-values]

下表列出 CCK 的 `ABI.CCK.Scripts.CVRCommon.GestureIndex` 中各手势对应的值。

| 值 | 手势 |
| --- | --- |
| `-1` | 张开手掌 |
| `0` | 中立 |
| `0` 到 `1` | 握拳，力度连续变化（`1` 表示完全握紧） |
| `2` | 竖起拇指 |
| `3` | 手枪手势 |
| `4` | 伸出食指 |
| `5` | V 字手势（胜利手势） |
| `6` | 摇滚手势 |

`GestureLeftIdx` 和 `GestureRightIdx` 分别保存左右手手势值取最近整数后的结果，具体计算方式见 [Animator 参数](/avatars/animator-parameters/)。在 Lua 中，可通过 `Player.Core` 读取这两个值，参见 [PlayerAPI](/lua/api/player-api#gesture-values)。

## 各设备的手势判定 [#per-device-behaviour]

`CVRXRModule.Update_Gestures()` 按手柄类型从以下三种规则中选择一种来判定手势。

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### 默认判定规则（Touch 类手柄） [#default-touch-style-controllers]

默认规则适用于 Index、手部追踪、Vive 和 Windows Mixed Reality 以外的输入设备。游戏根据三类输入的组合判定手势。拇指接触以 `Primary2DAxisTouch`、`PrimaryTouch` 或 `SecondaryTouch` 任一项成立为准，扳机和握持输入则分别在 `TriggerTouch` 或 `Trigger > 0`、`GripTouch` 或 `Grip > 0` 时生效。

| 拇指接触 | 扳机输入 | 握持输入 | 手势 |
| --- | --- | --- | --- |
| 否 | 否 | 否 | `-1` 张开手掌 |
| 是 | 是 | 是 | 握拳，力度随握持轴的值连续变化 |
| 否 | 是 | `> 0.5` | `2` 竖起拇指 |
| 否 | 否 | `> 0.5` | `3` 手枪手势 |
| 是 | 否 | `> 0.5` | `4` 伸出食指 |
| 是 | 否 | 否 | `5` V 字手势 |
| 是 | `> 0.5` | 否 | `6` 摇滚手势 |

其余组合均返回 `0`。只有三种输入同时有效时，才会得到力度连续变化的握拳手势，此时以握持轴的值确定力度，扳机仅参与判定。

### Vive 和 Windows Mixed Reality [#vive-and-windows-mixed-reality]

游戏将触控板输入（`Primary2DAxis`，按住表情动作覆盖键时取覆盖输入）换算为角度，再按拇指所在的扇区判定手势。落在 `VrViveGestureDeadZone` 死区内时，扳机输入决定连续变化的握拳力度。如果未按下触控板且握持轴的值超过 `0.5`，手势值为 `-1`。

| 触控板扇区 | 左手 | 右手 |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` 和 `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| 位于死区内，未按下触控板 | 扳机输入值 | 扳机输入值 |
| 握持轴 `> 0.5`，未按下触控板 | `-1` | `-1` |

### Index 和 XR 手部追踪 [#index-and-xr-hand-tracking]

`Update_Gestures_Index` 分别比较五根手指归一化后的弯曲度。低于 `VrIndexLowerBound` 时记为低，达到或超过 `VrIndexUpperBound` 时记为高。

| 拇指 | 食指 | 中指 | 无名指 | 小指 | 手势 |
| --- | --- | --- | --- | --- | --- |
| 低 | 低 | 低 | 低 | 低 | `-1` 张开手掌 |
| 任一手指为高 | | | | | 下方各行均不匹配时，握拳力度取扳机输入值 |
| 低 | 高 | 高 | 高 | 高 | `2` 竖起拇指 |
| 低 | 低 | 高 | 高 | 高 | `3` 手枪手势 |
| 高 | 低 | 高 | 高 | 高 | `4` 伸出食指 |
| 高 | 低 | 低 | 高 | 高 | `5` V 字手势 |
| 高 | 高 | 低 | 高 | 高 | `6` |
| 高 | 低于上限 | 达到或超过下限 | 高 | 低于上限 | `6` 摇滚手势 |

游戏将判定结果存入 `GestureRaw`。使用 Index 手柄时，只要打开骨骼追踪开关，或启用根据手指追踪推断手势的功能，游戏就会采用该值。使用 XR 手部追踪时，则只有在骨骼追踪开关已打开且手未与按钮交互的情况下，游戏才会采用 `GestureRaw`。

## 屏蔽状态下的 avatar 手势映射 [#blocked-avatars]

avatar 被屏蔽时，`CVRBlockedAvatarController` 会显示一个带有 7 个 Blend Shape 的手部网格。组件先按下表将 `GestureLeft` 和 `GestureRight` 的手势值换算为 Blend Shape 索引，再用对应的 Blend Shape 驱动手部网格。

| 手势 | Blend Shape 索引 |
| --- | --- |
| `-1` 张开手掌 | `0` |
| `4` 伸出食指 | `1` |
| `3` 手枪手势 | `2` |
| `5` V 字手势 | `3` |
| 其余非零值（例如表示握拳力度的值） | `4` |
| `2` 竖起拇指 | `5` |
| `6` 摇滚手势 | `6` |
