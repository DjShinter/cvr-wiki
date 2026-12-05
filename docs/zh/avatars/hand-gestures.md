---
title: "手势"
description: "游戏写入 GestureLeft 和 GestureRight 的值、不同 VR 手柄如何产生这些值，以及被屏蔽的角色如何使用它们。"
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

游戏将两只手的手势分别写入 `GestureLeft` 和 `GestureRight`，取值为 `-1` 到 `6` 的浮点数。`-1` 表示张开手掌，`0` 表示中立，`0` 到 `1` 表示逐渐握紧拳头，`2` 到 `6` 依次表示竖拇指、比手枪、伸食指、比 V 字和摇滚手势。要做出某个手势，需要按哪个键或弯曲哪根手指，取决于你用的手柄。

## 手势值

CCK 在 `ABI.CCK.Scripts.CVRCommon.GestureIndex` 中为这些手势命名。

| 值 | 手势 |
| --- | --- |
| `-1` | 张开手掌 |
| `0` | 中立 |
| `0` 到 `1` | 握拳，力度连续变化（`1` 为完全握紧） |
| `2` | 竖拇指 |
| `3` | 比手枪 |
| `4` | 伸食指 |
| `5` | 比 V 字 |
| `6` | 摇滚手势 |

`GestureLeftIdx` 和 `GestureRightIdx` 分别保存两只手的手势值四舍五入后的整数，参见 [Animator 参数](/avatars/animator-parameters/)。Lua 可以通过 `Player.Core` 读取它们，参见 [PlayerAPI](/lua/api/player-api#gesture-values)。

## 各设备的手势判定

`CVRXRModule.Update_Gestures()` 根据手柄类型选用三套判定方式之一。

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

### 默认方式（Touch 类手柄）

除 Index、手部追踪、Vive 和 Mixed Reality 外，其他手柄都采用默认方式。游戏检查拇指是否接触（`Primary2DAxisTouch`、`PrimaryTouch` 或 `SecondaryTouch` 中任一项成立）、扳机是否有输入（`TriggerTouch` 或 `Trigger > 0`），以及握持键是否有输入（`GripTouch` 或 `Grip > 0`）。

| 拇指接触 | 扳机 | 握持键 | 手势 |
| --- | --- | --- | --- |
| 否 | 否 | 否 | `-1` 张开手掌 |
| 是 | 是 | 是 | 握拳，力度随握持键的输入值变化 |
| 否 | 是 | `> 0.5` | `2` 竖拇指 |
| 否 | 否 | `> 0.5` | `3` 比手枪 |
| 是 | 否 | `> 0.5` | `4` 伸食指 |
| 是 | 否 | 否 | `5` 比 V 字 |
| 是 | `> 0.5` | 否 | `6` 摇滚手势 |

其他组合都得到 `0`。连续握拳需要三种输入同时有效，握拳力度取决于握持轴的值。

### Vive 和 Windows Mixed Reality

游戏将触控板输入（`Primary2DAxis`，按住表情动作覆盖键时取覆盖输入）读成角度，按拇指所在的扇区判定手势。在 `VrViveGestureDeadZone` 范围内，握拳力度随扳机值变化。如果没按下触控板，且握持键的输入值超过 `0.5`，就会得到 `-1`。

| 触控板扇区 | 左手 | 右手 |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` 和 `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| 在死区内，未按下触控板 | 扳机值 | 扳机值 |
| 握持键 `> 0.5`，未按下触控板 | `-1` | `-1` |

### Index 和 XR 手部追踪

`Update_Gestures_Index` 将五根手指归一化后的弯曲度与两个阈值比较。低于 `VrIndexLowerBound` 的手指记为低，达到或超过 `VrIndexUpperBound` 的手指记为高。

| 拇指 | 食指 | 中指 | 无名指 | 小指 | 手势 |
| --- | --- | --- | --- | --- | --- |
| 低 | 低 | 低 | 低 | 低 | `-1` 张开手掌 |
| 任一手指为高 | | | | | 如果不匹配下方任何一行，取扳机值作为握拳力度 |
| 低 | 高 | 高 | 高 | 高 | `2` 竖拇指 |
| 低 | 低 | 高 | 高 | 高 | `3` 比手枪 |
| 高 | 低 | 高 | 高 | 高 | `4` 伸食指 |
| 高 | 低 | 低 | 高 | 高 | `5` 比 V 字 |
| 高 | 高 | 低 | 高 | 高 | `6` |
| 高 | 低于上限 | 达到或超过下限 | 高 | 低于上限 | `6` 摇滚手势 |

游戏将结果存入 `GestureRaw`。使用 Index 手柄时，只要开启骨骼追踪开关或启用根据手指追踪推断手势，手势就会采用这个值。使用 XR 手部追踪时，只有开启骨骼追踪开关且手未在与按钮交互，才会采用 `GestureRaw`。

## 被屏蔽的角色

角色被屏蔽时，`CVRBlockedAvatarController` 会显示一个有七个 Blend Shape 的手部网格，并用 `GestureLeft` 和 `GestureRight` 驱动它。各手势值会按下表映射到 Blend Shape 索引。

| 手势 | Blend Shape 索引 |
| --- | --- |
| `-1` 张开手掌 | `0` |
| `4` 伸食指 | `1` |
| `3` 比手枪 | `2` |
| `5` 比 V 字 | `3` |
| 其他非零值（如连续握拳的值） | `4` |
| `2` 竖拇指 | `5` |
| `6` 摇滚手势 | `6` |
