---
title: "状态行为"
description: "CCK 为 Animator 状态提供的 StateMachineBehaviours，包括 Animator Driver、BodyControl 和 StateMachineCallbackSender 及其共用规则。"
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

状态行为是附加到 Animator Controller 中的状态或子状态机上的脚本，无需挂在 GameObject 上。当 Animator 进入或退出该状态时，脚本会运行，适合实现每次状态切换只需执行一次的逻辑。

在 Unity 的 Animator 窗口中打开控制器，选中状态并在 Inspector 中点击 Add Behaviour，即可添加状态行为。加在子状态机上的行为适用于其中的所有状态。

## CCK 提供的状态行为 [#behaviours-in-the-cck]

CCK 提供三种状态行为，均位于 `ABI.CCK.Components` 命名空间，编译到 `Assembly-CSharp.dll`。

| 状态行为 | 作用 | avatar | 道具 | 世界 |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | 进入和退出状态时设置、复制、随机生成或计算 Animator 参数。 | 支持 | 支持 | 支持 |
| [BodyControl](/cck/state-behaviours/body-control) | 启用或禁用本地玩家头部、骨盆、手臂、腿部和移动步态的 IK。 | 仅佩戴者 | 不支持 | 不支持 |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | 将进入和退出状态的事件转发给 CVR Interactable 或 Lua 脚本。 | Lua 接收器 | 支持 | 支持 |

Animator Driver 状态行为与 [CVR Animator Driver](/cck/components/cvr-animator-driver) 组件用途不同。组件挂在 GameObject 上，每帧将 16 个可由动画驱动的浮点槽位复制到其他 Animator。状态行为则附加在 Animator 状态上，进入和退出时各执行一次对应的参数任务列表。

## 进入与退出状态 [#enter-and-exit]

游戏使用 Unity 的标准回调 `OnStateEnter` 和 `OnStateExit`。Unity 在进入状态的过渡开始时调用进入回调，在离开状态的过渡结束时调用退出回调。因此在过渡期间，新状态已经触发进入回调，旧状态尚未触发退出回调。两个状态写入同一参数时，应考虑此执行顺序。

## Animator 类型判定 [#which-animator-is-running]

Animator Driver 和 StateMachineCallbackSender 在首次触发时都会按相同顺序判定所在 Animator 的类型。

| 类型 | 判定依据 |
| --- | --- |
| 本地 avatar | Animator 是本地玩家 avatar 的主 Animator。 |
| 远端 avatar | Animator 是本地客户端上其他玩家 avatar 的主 Animator。 |
| 道具 | Animator 位于某个 `CVRSpawnable` 下方。 |
| 其他 | 包括世界 Animator 和任意 avatar 的子 Animator。 |

Local Only 选项只对远端 avatar 和道具这两类判定有实际影响。启用后，远端 avatar 的状态行为只在佩戴者客户端执行，道具的状态行为只在生成者客户端执行。对于其他 Animator，包括世界 Animator 和 avatar 的子 Animator，游戏会忽略 Local Only，行为在拥有该 Animator 的每个客户端上执行。

BodyControl 只检查 Animator 是否位于本地玩家对象下方，满足条件才会执行。

## 相关内容 [#related]

其他 avatar 参数写入路径见[参数写入方式](/avatars/parameter-setters)，游戏设为只读的核心参数见 [Animator 参数](/avatars/animator-parameters)。
