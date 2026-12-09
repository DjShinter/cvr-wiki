---
title: "BodyControl"
description: "在进入或退出 Animator 状态时，启用或禁用本地玩家头部、骨盆、手臂、腿部和移动步态 IK 的状态行为。"
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl 允许 avatar 动画接管追踪中的身体部位。进入或退出状态时，它会设置本地玩家相应部位的 IK 权重，使表情动作可以控制手臂，坐姿可以固定双腿，舞蹈也可以阻止移动步态带动双脚。可在后续状态或退出任务中恢复权重，将相应部位交还追踪系统。

## 字段 [#fields]

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | 空 | 在 `OnStateEnter` 中执行的任务。 |
| `ExitTasks` | `List<BodyControlTask>` | 空 | 在 `OnStateExit` 中执行的任务。 |

每个身体部位在同一列表中最多出现一次。编辑器只提供尚未加入列表的部位，`OnValidate` 会移除重复项。

## 任务字段 [#task-fields]

每个条目均为 `ABI.CCK.Components.BodyControlTask`。

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | 身体部位，可选 `Head`、`Pelvis`、`LeftArm`、`RightArm`、`LeftLeg`、`RightLeg` 或 `Locomotion`。 |
| `targetWeight` | `float`（0 到 1） | `1` | 要设置的 IK 权重。Inspector 中显示为下拉选项，Enabled 写入 `1`，Disabled 写入 `0`。 |
| `transitionDuration` | `float` | `0` | 当前游戏版本未使用。 |
| `isBlend` | `bool` | `false` | 为编辑器隐藏的混合模式保留。当前游戏版本不执行启用了 `isBlend` 的任务。 |

## 各部位的控制效果 [#what-each-part-controls]

权重保存在本地玩家对象上，由 IK 系统每帧读取。某部位只有在追踪已启用且权重大于零时才跟随其追踪器。权重为 `0` 时由动画接管。

| 目标 | 权重为 `0` 时的效果 |
| --- | --- |
| `Head` | 头部不再通过 IK 跟随头显。 |
| `Pelvis` | 骨盆不再跟随追踪器。 |
| `LeftArm`、`RightArm` | 手臂不再伸向对应的手柄。 |
| `LeftLeg`、`RightLeg` | 腿部不再跟随对应的脚部追踪器。 |
| `Locomotion` | 关闭程序化迈步，双脚保持在动画指定的位置。 |

## 进入与退出状态 [#enter-and-exit]

进入或退出状态时，任务按列表顺序执行并立即设置权重。状态结束时权重不会自动恢复，禁用的部位会保持禁用，直到其他任务或脚本重新启用。清除本地 avatar 时，例如切换 avatar，游戏会将所有权重重置为 `1`，上一 avatar 的权重不会沿用到下一个 avatar。

Lua 脚本也可通过 [Player API](/lua/api/player-api) 的 `SetBodyControl...Weight` 方法设置这些权重，以最后一次写入为准。

## 同步规则 [#sync-rules]

BodyControl 仅在 Animator 位于本地玩家对象下方时生效，即只在佩戴者自己的客户端上运行。其他客户端会在行为首次触发时检查此条件，随后不执行任务。其他玩家仍能看到效果，因为佩戴者客户端改变的 avatar 姿态会通过网络发送。该行为始终在本地执行，因此没有 Local Only 选项。

## Avatar、道具和世界 [#avatars-props-and-worlds]

| 内容 | 支持情况 |
| --- | --- |
| Avatar | 支持，仅对佩戴者生效，可用于 avatar 的主 Animator 或其他 Animator。 |
| 道具 | 不支持，道具的 Animator 不在本地玩家对象下方。 |
| 世界 | 不支持。如需从世界修改权重，使用 Lua 的 [Player API](/lua/api/player-api)。 |
