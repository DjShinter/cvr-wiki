---
title: "Animator Driver（状态行为）"
description: "进入或退出 Animator 状态时设置、复制、随机生成或计算 Animator 参数的状态行为。"
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Animator Driver 状态行为在进入 Animator 状态时执行一组参数任务，退出时执行另一组。每项任务写入一个参数，值可以是常量、其他参数、随机数或简单运算结果。适用于计数器、随机待机动画、菜单逻辑等每次状态变化只需执行一次的操作。

[CVR Animator Driver](/cck/components/cvr-animator-driver) 组件挂在 GameObject 上，每帧将动画驱动的浮点槽位复制到其他 Animator。此处的 Animator Driver 则挂在 Animator 状态上。

## 字段 [#fields]

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | 空 | 在 `OnStateEnter` 中按列表顺序执行的任务。界面标签为 On Enter Tasks。 |
| `ExitTasks` | `List<AnimatorDriverTask>` | 空 | 在 `OnStateExit` 中按列表顺序执行的任务。界面标签为 On Exit Tasks。 |
| `localOnly` | `bool` | `false` | 跳过 avatar 远端副本上的任务，以及并非由本地玩家生成的道具上的任务。详见[同步规则](#sync-rules)。 |

Inspector 将每项任务显示为算式，例如 `Counter = Counter + 1`。可通过工具菜单在进入任务列表与退出任务列表之间移动单项任务或全部任务。播放模式下无法编辑驱动器。

## 任务字段 [#task-fields]

每个条目均为 `ABI.CCK.Components.AnimatorDriverTask`。

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | 写入参数的类型，可选 `None`、`Float`、`Int`、`Bool` 或 `Trigger`。选定参数后，编辑器会根据控制器填入类型。 |
| `targetName` | `string` | 空 | 要写入的参数名称。 |
| `op` | `Operator` | `Set` | 要执行的运算，见下表。 |
| `aType`、`bType`、`cType` | `SourceType` | `Static` | 各操作数的来源，可选 `Static`、`Parameter` 或 `Random`。 |
| `aValue`、`bValue`、`cValue` | `float` | `0` | `Static` 的常量，或 `Random` 的最小值。 |
| `aMax`、`bMax`、`cMax` | `float` | `1` | `Random` 的最大值。 |
| `aParamType`、`bParamType`、`cParamType` | `ParameterType` | `None` | `Parameter` 所用源参数的类型。 |
| `aName`、`bName`、`cName` | `string` | 空 | `Parameter` 所用源参数的名称。 |

`Random` 操作数通过浮点版本的 `Random.Range(min, max)` 取值。`Parameter` 操作数将 Bool 读为 `1` 或 `0`，通过 `GetInteger` 读取 Int，通过 `GetFloat` 读取 Float，Trigger 或 `None` 则读为 `0`。

## 运算符 [#operators]

所有运算都会读取操作数 A。除 `Set`、`IPart` 和 `FPart` 外，其他运算都读取 B，只有 `Conditional` 读取 C。运算结果在写入前均为浮点数。

| 运算符 | 结果 |
| --- | --- |
| `Set` | A |
| `Addition`、`Subtraction`、`Multiplication`、`Division` | `A + B`、`A - B`、`A * B`、`A / B` |
| `Modulo` | A % B（C# 浮点余数，保留 A 的符号） |
| `Power` | A 的 B 次幂 |
| `Log` | 以 B 为底的 A 的对数 |
| `Equal`、`NotEqual` | 通过 `Mathf.Approximately` 比较，结果为 `1` 或 `0` |
| `LessThan`、`LessEqual`、`MoreThan`、`MoreEqual` | `1` 或 `0` |
| `IPart` | A 向下取整 |
| `FPart` | A 减去其向下取整的值 |
| `LogicalAnd`、`LogicalOr` | 将大于或等于 `0.5` 的值视为真，结果为 `1` 或 `0` |
| `BitwiseAnd`、`BitwiseOr`、`BitwiseXor` | 将 A 和 B 截断为 `int` 后执行位运算 |
| `LeftShift`、`RightShift` | 将 A 截断为 `int`，然后移动 B 位 |
| `RotateLeft`、`RotateRight` | 将 A 截断为 `int`，然后循环移位，位数为 B 对 32 取模 |
| `Conditional` | A 大于或等于 `0.5` 时返回 B，否则返回 C |

游戏版本中有两个运算符拼写为 `LessThen` 和 `MoreThen`。运算符按数值存储，因此拼写差异不影响控制器。

写入 Bool 目标时，结果大于或等于 `0.5` 即为真。Int 目标通过 `Mathf.RoundToInt` 舍入。结果大于或等于 `0.5` 时触发 Trigger，低于该值时不执行操作。

## 进入与退出状态 [#enter-and-exit]

进入状态时按顺序执行所有进入任务，直到退出状态时才按顺序执行退出任务。任务在执行时读取参数，因此前一项任务若直接写入 Animator，同一列表中的后续任务就能读到该值。在 Unity 的 CCK 播放模式下，驱动器直接写入 Animator，无需执行同步规则。

## 同步规则 [#sync-rules]

行为首次触发时，会判定所在 Animator 的类型，详见[状态行为](/cck/state-behaviours/)。此类型决定是否执行任务，以及如何写入结果。

| Animator | 运行条件 | 写入方式 |
| --- | --- | --- |
| 本地玩家 avatar 的主 Animator | 始终运行 | 调用 `PlayerSetup.ChangeAnimatorParam`，与菜单使用相同的路径。同步参数照常发送给其他玩家，只读参数被忽略。 |
| 其他玩家 avatar 的主 Animator | 仅在 Local Only 关闭时运行 | 通过远端副本的 Animator 管理器写入，仅在本地客户端生效。 |
| 道具 Animator，生成者客户端 | 始终运行 | [CVR Spawnable](/cck/components/cvr-spawnable) 若有同名同步值，则写入该同步值并同步给其他玩家，否则直接写入 Animator。 |
| 道具 Animator，其他客户端 | 仅在 Local Only 关闭时运行 | 直接写入 Animator，仅在对应客户端生效。 |
| 世界 Animator 和 avatar 子 Animator | 始终运行，忽略 Local Only | 在每个客户端上直接写入 Animator。 |

驱动器写入同步参数时，建议开启 Local Only。所有者只需计算一次，其他客户端通过同步接收，避免各客户端争相改写。若需由各客户端独立计算，例如写入 avatar 的本地 `#` 参数，可关闭此项。随机操作数在各个执行任务的客户端上分别生成，只有经所有者生成并写入同步参数，才能让所有玩家得到同一随机值。

avatar 的子 Animator 归为其他 Animator。其驱动器在每个客户端上都运行，不受 Local Only 影响，也不经过 avatar 参数同步流程。

## Avatar、道具和世界 [#avatars-props-and-worlds]

| 内容 | 说明 |
| --- | --- |
| Avatar | 可在主 Animator 上运行，佩戴者的写入支持完整同步。写入如何传到其他玩家，见[参数写入方式](/avatars/parameter-setters)。 |
| 道具 | 生成者按参数名称驱动同步值。其他玩家只在 Local Only 关闭时执行，写入仅在各自客户端生效。 |
| 世界 | 在每个客户端上运行。驱动器自身不同步任何数据，应使用各客户端已取得一致的值作为输入。 |

## 相关内容 [#related]

Lua 也可访问同一类型，详见 [CCK 绑定](/lua/api/bindings-cck)。
