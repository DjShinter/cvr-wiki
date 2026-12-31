---
title: "Animator Driver（状态行为）"
description: "在进入或退出 Animator 状态时设置、复制、随机生成或计算 Animator 参数的状态行为。"
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Animator Driver 是一种状态行为，在进入 Animator 状态和退出状态时分别执行一个参数任务列表。每项任务写入一个参数，其值可以来自常量、另一个参数、随机数或简单的计算。适用于计数器、随机待机动画、菜单逻辑，以及其他每次状态变化时只需执行一次的操作。

另一个名称相近的组件 [CVR Animator Driver](/cck/components/cvr-animator-driver) 挂载在 GameObject 上，每帧将由动画控制的浮点槽位复制到其他 Animator。本页介绍的 Animator Driver 则添加在 Animator 的状态上。

## 字段 [#fields]

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | 空 | 进入状态时按列表顺序执行的任务，界面中显示为 On Enter Tasks。 |
| `ExitTasks` | `List<AnimatorDriverTask>` | 空 | 退出状态时按列表顺序执行的任务，界面中显示为 On Exit Tasks。 |
| `localOnly` | `bool` | `false` | 跳过 avatar 远端副本上的任务以及非本地玩家生成的道具上的任务。详见[同步规则](#sync-rules)。 |

Inspector 窗口以算式的形式显示每项任务，例如 `Counter = Counter + 1`，并提供菜单项，可以在进入和退出任务列表之间移动某项任务或全部任务。在 Play Mode 下无法编辑 Animator Driver。

## 任务字段 [#task-fields]

两个列表中的每个条目都包含以下字段。

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | 要写入的参数类型，可为 `None`、`Float`、`Int`、`Bool` 或 `Trigger`。选定参数后，编辑器会根据 Animator 控制器填入类型。 |
| `targetName` | `string` | 空 | 要写入的参数名称。 |
| `op` | `Operator` | `Set` | 要执行的运算，见下表。 |
| `aType`、`bType`、`cType` | `SourceType` | `Static` | 各操作数的来源，可为 `Static`、`Parameter` 或 `Random`。 |
| `aValue`、`bValue`、`cValue` | `float` | `0` | `Static` 所用的常量，或 `Random` 所用的最小值。 |
| `aMax`、`bMax`、`cMax` | `float` | `1` | `Random` 所用的最大值。 |
| `aParamType`、`bParamType`、`cParamType` | `ParameterType` | `None` | `Parameter` 所用源参数的类型。 |
| `aName`、`bName`、`cName` | `string` | 空 | `Parameter` 所用源参数的名称。 |

`Random` 操作数通过浮点数版本的 `Random.Range(min, max)` 取值。`Parameter` 操作数将 Bool 读为 `1` 或 `0`，通过 `GetInteger` 读取 Int，通过 `GetFloat` 读取 Float。源参数类型为 Trigger 或 `None` 时，读取的值为 `0`。

## 运算符 [#operators]

所有运算均读取操作数 A。除 `Set`、`IPart` 和 `FPart` 外，所有运算均读取 B，只有 `Conditional` 会读取 C。结果在写入前均以浮点数表示。

| 运算符 | 结果 |
| --- | --- |
| `Set` | A |
| `Addition`、`Subtraction`、`Multiplication`、`Division` | `A + B`、`A - B`、`A * B`、`A / B` |
| `Modulo` | A % B（C# 浮点数余数运算，保留 A 的符号） |
| `Power` | A 的 B 次幂 |
| `Log` | 以 B 为底 A 的对数 |
| `Equal`、`NotEqual` | 使用 `Mathf.Approximately` 比较，结果为 `1` 或 `0` |
| `LessThan`、`LessEqual`、`MoreThan`、`MoreEqual` | `1` 或 `0` |
| `IPart` | A 向下取整 |
| `FPart` | A 减去自身向下取整后的值 |
| `LogicalAnd`、`LogicalOr` | 大于或等于 `0.5` 的值视为真，结果为 `1` 或 `0` |
| `BitwiseAnd`、`BitwiseOr`、`BitwiseXor` | 将 A 和 B 截断为 `int` 后执行位运算 |
| `LeftShift`、`RightShift` | 将 A 截断为 `int`，然后移位 B 位 |
| `RotateLeft`、`RotateRight` | 将 A 截断为 `int` 后循环移位，位数为 B 对 32 取模的结果 |
| `Conditional` | A 大于或等于 `0.5` 时返回 B，否则返回 C |

游戏版本中有两个运算符拼写为 `LessThen` 和 `MoreThen`。运算符按数值存储，因此拼写差异不会影响 Animator 控制器。

写入结果时，Bool 目标参数在结果大于或等于 `0.5` 时设为真。Int 目标参数取最接近的整数（恰好位于两个整数的中点时，如 `2.5`，取其中的偶数）。Trigger 目标参数在结果大于或等于 `0.5` 时触发。结果低于该值时，在道具和世界的 Animator 或 avatar 的子 Animator 上不执行任何操作，但在 avatar 的主 Animator 上（本地 avatar 或其他玩家 avatar 的本地副本），会重置 Trigger，清除已设置但尚未被状态过渡使用的 Trigger。

## 进入与退出状态 [#enter-and-exit]

进入状态时，按列表顺序执行全部进入任务，之后一直到退出状态才会按顺序执行全部退出任务。任务在执行时读取参数，只要前一项任务是直接向 Animator 写入参数的，同一列表中的后续任务就能读取写入后的值。在 Unity 的 Play Mode 下通过 CCK 运行时，Animator Driver 直接写入 Animator，无需应用同步规则。

## 同步规则 [#sync-rules]

状态行为首次触发时会判断所在 Animator 的类型，详见[状态行为](/cck/state-behaviours/)。该类型同时决定任务是否执行以及结果的写入方式。

| Animator | 运行条件 | 写入方式 |
| --- | --- | --- |
| 本地 avatar 的主 Animator | 始终运行 | 与 Advanced Settings 菜单的写入方式相同。同步参数照常发送给其他玩家，只读参数被忽略（详见[参数写入方式](/avatars/parameter-setters)）。 |
| 其他玩家 avatar 的主 Animator | 仅在关闭 Local Only 时运行 | 只写入其他玩家 avatar 的本地副本，写入结果仅在本地客户端生效。 |
| 道具 Animator，生成者客户端 | 始终运行 | 如果 [CVR Spawnable](/cck/components/cvr-spawnable) 有同名同步值，则设置该同步值并同步给其他玩家，否则直接写入 Animator。 |
| 道具 Animator，其他玩家的客户端 | 仅在关闭 Local Only 时运行 | 直接写入 Animator，结果仅在对应客户端生效。 |
| 世界 Animator 和 avatar 子 Animator | 始终运行，忽略 Local Only | 在每个客户端上直接写入 Animator。 |

向同步参数写入结果时，通常应开启 Local Only。所有者只需计算一次，其余玩家通过同步接收该值，避免远端客户端相互争用该参数。需要每个客户端自行计算时，则应关闭 Local Only，例如写入 avatar 的本地 `#` 参数时。随机操作数在每个执行任务的客户端上独立生成，因此只有由所有者生成随机值并写入同步参数时，各玩家才能获得相同的随机值。

avatar 的子 Animator 归为其他 Animator。无论 Local Only 是否开启，其上的 Animator Driver 都会在每个客户端上运行，且始终不经过 avatar 参数同步流程。

## Avatar、道具和世界 [#avatars-props-and-worlds]

| 内容类型 | 说明 |
| --- | --- |
| avatar | 可在主 Animator 上运行，佩戴者写入的参数支持完整同步。写入结果如何传到其他玩家，详见[参数写入方式](/avatars/parameter-setters)。 |
| 道具 | 生成者按参数名称驱动同步值。其他玩家仅在 Local Only 关闭时执行任务，写入结果在各自的客户端上生效。 |
| 世界 | 在每个客户端上运行。Animator Driver 本身不同步数据，因此应使用各客户端已有一致取值的参数来驱动任务。 |

## 相关内容 [#related]

Lua 也可访问该类型，详见 [CCK 绑定](/lua/api/bindings-cck)。
