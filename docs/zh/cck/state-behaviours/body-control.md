---
title: "BodyControl"
description: "在进入或退出 Animator 状态时，启用或禁用本地玩家头部、骨盆、手臂、腿部和移动步态的 IK 的状态行为。"
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

BodyControl 可以让 avatar 动画接管原本由追踪系统控制的身体部位。进入或退出状态时，该行为会设置本地玩家相应部位的 IK 权重。例如，表情动作可以带动双臂，坐姿可以固定双腿，跳舞时也可以阻止移动步态带动双脚迈步。在后续状态或退出任务中恢复权重，即可让追踪系统重新控制该部位。

## 字段 [#fields]

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | 空 | 进入状态时执行的任务。 |
| `ExitTasks` | `List<BodyControlTask>` | 空 | 退出状态时执行的任务。 |

同一个身体部位在每个列表中最多只能出现一次。编辑器只提供列表中尚未包含的部位，并会移除重复项。

## 任务字段 [#task-fields]

两个列表中的每个条目都包含以下字段。

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | 要控制的身体部位，可选 `Head`、`Pelvis`、`LeftArm`、`RightArm`、`LeftLeg`、`RightLeg` 或 `Locomotion`。 |
| `targetWeight` | `float`（0 到 1） | `1` | 要设定的 IK 权重。Inspector 中提供下拉菜单，选中 Enabled 时写入 `1`，选中 Disabled 时写入 `0`。 |
| `transitionDuration` | `float` | `0` | 当前游戏版本未使用此字段。 |
| `isBlend` | `bool` | `false` | 为编辑器中隐藏的混合模式预留。在当前游戏版本中，启用 `isBlend` 的任务不会产生任何效果。 |

## 各部位的控制效果 [#what-each-part-controls]

游戏保存本地玩家的各项权重，供 IK 系统每帧读取。只有相应部位已启用追踪且权重大于零时，该部位才会跟随追踪器。权重为 `0` 时，由动画控制该部位。

| 目标 | 权重为 `0` 时的效果 |
| --- | --- |
| `Head` | IK 不再使头部跟随头显。 |
| `Pelvis` | 骨盆不再跟随对应的追踪器。 |
| `LeftArm`、`RightArm` | 手臂不再伸向对应的手柄。 |
| `LeftLeg`、`RightLeg` | 腿部不再跟随对应的脚部追踪器。 |
| `Locomotion` | 停止程序化迈步，使双脚停留在动画指定的位置。 |

## 进入与退出状态 [#enter-and-exit]

进入或退出状态时，任务按列表顺序运行，并立即修改权重。状态结束时不会自动恢复权重，因此禁用的部位会一直保持禁用，直到其他任务或脚本重新启用该部位。清除本地玩家的 avatar 时，例如切换 avatar，游戏会将所有权重重置为 `1`，避免权重异常延续到下一个 avatar。

Lua 脚本也能通过 [Player API](/lua/api/player-api) 的 `SetBodyControl...Weight` 方法修改同一组权重，最终取值以最后一次写入为准。

## 同步规则 [#sync-rules]

BodyControl 仅在 Animator 位于本地玩家的层级下时生效，也就是在佩戴者本地客户端上的 avatar 中运行。其他客户端在该行为首次触发时检查这一条件，此后不会执行操作。其他玩家仍可看到结果，因为行为改变的是佩戴者本地的 avatar 姿势，其他客户端接收的正是这个姿势。该行为始终在本地生效，因此没有 Local Only 选项。

## avatar、道具和世界 [#avatars-props-and-worlds]

| 内容 | 支持情况 |
| --- | --- |
| avatar | 支持，对佩戴者生效，可添加到 avatar 的主 Animator 或任意其他 Animator 上。 |
| 道具 | 不支持。道具的 Animator 不在本地玩家的层级下。 |
| 世界 | 不支持。要在世界中修改这些权重，可改用 Lua 的 [Player API](/lua/api/player-api)。 |
