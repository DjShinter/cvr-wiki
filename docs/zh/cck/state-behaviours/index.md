---
title: "状态行为"
description: "CCK 为 Animator 状态提供的 StateMachineBehaviours，包括 Animator Driver、BodyControl 和 StateMachineCallbackSender，以及三者共用的规则。"
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

状态行为是一种附加到 Animator Controller 中的状态或子状态机上的脚本，无需附加到 GameObject。Animator 进入或退出相应状态时，脚本就会运行，适合实现每次状态过渡只需执行一次的逻辑。

在 Unity 的 Animator 窗口中打开控制器，选中一个状态，再在 Inspector 中点击 Add Behaviour，即可添加状态行为。添加到子状态机上的行为会作用于其中的所有状态。

## CCK 中的状态行为 [#behaviours-in-the-cck]

CCK 自带三种状态行为。

| 状态行为 | 作用 | avatar | 道具 | 世界 |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | 在进入或退出状态时设置、复制、随机生成或计算 Animator 参数。 | 支持 | 支持 | 支持 |
| [BodyControl](/cck/state-behaviours/body-control) | 为本地玩家启用或禁用头部、骨盆、手臂、腿部和移动步态的 IK。 | 仅佩戴者 | 不支持 | 不支持 |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | 向 CVR Interactable 或 Lua 脚本转发状态的进入和退出事件。 | Lua 接收器 | 支持 | 支持 |

Animator Driver 状态行为和 [CVR Animator Driver](/cck/components/cvr-animator-driver) 组件是两项不同的功能。后者附加在 GameObject 上，每帧把 16 个由动画驱动的浮点槽位复制到其他 Animator 中。前者附加在 Animator 状态上，在进入和退出状态时各执行一次对应的参数任务列表。

## 进入与退出状态 [#enter-and-exit]

Unity 进入和退出状态时会运行这些行为。进入行为在向该状态过渡的开始时执行，退出行为在离开该状态的过渡结束时执行。因此，在过渡期间，新状态的进入行为已经触发，旧状态的退出行为却尚未触发。当两个状态都写入同一个参数时，需要留意这个顺序。

## Animator 类型判定 [#which-animator-is-running]

Animator Driver 和 StateMachineCallbackSender 首次触发时，都会按以下顺序判断其所在 Animator 属于哪一类。

| 类型 | 对应的 Animator |
| --- | --- |
| 本地 avatar | 本地玩家 avatar 的主 Animator。 |
| 远端 avatar | 当前客户端上其他玩家 avatar 的主 Animator。 |
| 道具 | 位于 `CVRSpawnable` 层级下任意位置的 Animator。 |
| 其他 | 其余 Animator，包括世界中的 Animator 和任意 avatar 上的子 Animator。 |

两种行为的 Local Only 选项只对远端 avatar 和道具这两类有影响。启用后，avatar 上的行为仅在佩戴者的客户端运行，道具上的行为则仅在生成者的客户端运行。对于其他所有 Animator，包括世界中的 Animator 和 avatar 的子 Animator，Local Only 均不起作用，所有加载了该 Animator 的客户端都会执行该行为。

BodyControl 的判断更简单，只有 Animator 位于本地玩家的层级下时才会执行操作。

## 相关内容 [#related]

其余写入 avatar 参数的途径见[参数写入方式](/avatars/parameter-setters)，游戏设为只读的核心参数见 [Animator 参数](/avatars/animator-parameters)。
