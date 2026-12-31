---
title: "StateMachineCallbackSender"
description: "根据相对于 Animator 的路径找到 CVR Interactable 或 Lua 脚本，并向其转发状态进入和退出事件的状态行为。"
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender 使 Animator 状态能够触发 Animator 之外的逻辑。进入或退出状态时，它会通知 Animator 层级下的接收器，即 [CVR Interactable](/cck/components/cvr-interactable) 或 Lua 脚本。通过该行为，可以在动画的特定时机执行交互操作或 Lua 代码，例如门完全打开时或计时状态结束时。

## 字段 [#fields]

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | 在 avatar 的远端副本和非本地玩家生成的道具上跳过回调。参见[同步规则](#sync-rules)。 |
| `receiverPath` | `string` | 空 | 从 Animator 所在 GameObject 到接收器的路径，使用 `Transform.Find` 查找。 |

Inspector 在路径旁设有对象字段。将接收器对象拖入该字段，CCK 就会自动填写相对路径。由于路径是相对的，无论控制器如何在不同对象之间共用，都能正常工作。

## 接收器 [#receivers]

接收器必须是下列两种 CCK 组件之一。内容加载时，自定义的 `MonoBehaviour` 会被移除，脚本版游戏中的 WASM 脚本也不会收到状态机事件。如果需要在世界或道具脚本中响应某个状态，可以在 `Update` 中使用 `Animator.GetCurrentAnimatorStateInfo` 检查状态，也可以让 [Animator Driver](/cck/state-behaviours/animator-driver) 设置参数，再由脚本通过 `GetBool` 或 `GetFloat` 读取该参数。

| 接收器 | 行为 |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | 执行触发条件为 On State Machine Enter 或 On State Machine Exit 的操作。操作的 State Tag 字段按状态标签筛选，留空则响应任意状态。 |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | 调用脚本中的 `OnStateMachineEnter(animator, stateInfo, layerIndex)` 或 `OnStateMachineExit(...)` 事件函数，参见 [Lua 事件](/lua/api/events)。 |

发送行为使用在目标对象上找到的第一个接收器组件。

## 进入与退出状态 [#enter-and-exit]

发送行为只在首次进入或退出状态时查找一次接收器。如果当时 `receiverPath` 指定的位置没有 CVR Interactable 或 CVR Lua Client Behaviour，此后该 Animator 上的发送行为就不会发出通知，也不会再次查找。因此，必须确保在状态首次运行前接收器就已存在（可以处于非激活状态）。之后，每次进入和退出状态都会通知同一个接收器。

## 同步规则 [#sync-rules]

发送行为在各客户端上分别转发调用，本身不会通过网络发送任何消息。客户端是否转发调用取决于 Animator 的类型（参见[状态行为](/cck/state-behaviours/)）和 Local Only 的设置。

| Animator | Local Only 开启（默认） | Local Only 关闭 |
| --- | --- | --- |
| 本地玩家 avatar 的主 Animator | 转发 | 转发 |
| 其他玩家 avatar 的主 Animator | 跳过 | 转发 |
| 道具 Animator，生成者客户端 | 转发 | 转发 |
| 道具 Animator，其他玩家客户端 | 跳过 | 转发 |
| 世界 Animator 和 avatar 子 Animator | 转发 | 转发 |

任何需要传达给其他玩家的结果都必须由接收器通过网络同步。道具上的交互操作始终在本地执行，不会通过网络同步。如果需要让所有人看到道具上的变化，应改为驱动同步值。世界中的可交互对象可以使用 CVR Interactable 页面列出的联网执行类型。

## avatar、道具和世界 [#avatars-props-and-worlds]

| 内容 | 支持情况 |
| --- | --- |
| avatar | 使用 Lua 脚本作为接收器时支持。游戏不允许在 avatar 上使用 CVR Interactable，会移除此组件。 |
| 道具 | 支持，两种接收器均可使用。交互操作在本地执行。 |
| 世界 | 支持，两种接收器均可使用。Local Only 对世界中的 Animator 无效。 |
