---
title: "StateMachineCallbackSender"
description: "按相对于 Animator 的路径查找 CVR Interactable 或 Lua 脚本，并向其转发状态进入和退出回调的状态行为。"
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender 允许 Animator 状态触发 Animator 之外的逻辑。进入或退出状态时，它会在 Animator 下方的接收器对象上调用 `OnStateMachineEnter` 或 `OnStateMachineExit`。可用它在动画的特定时机执行交互操作或 Lua 代码，例如门完全打开时或计时状态结束时。

## 字段 [#fields]

| 名称 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | 跳过 avatar 远端副本，以及并非由本地玩家生成的道具上的回调。详见[同步规则](#sync-rules)。 |
| `receiverPath` | `string` | 空 | 从 Animator 所在 GameObject 到接收器的路径，通过 `Transform.Find` 查找。 |

Inspector 在路径旁提供对象字段。将接收器对象拖入该字段，CCK 就会填入相对路径。由于使用相对路径，控制器在多个对象间共用时仍可查找各自的接收器。

## 接收器 [#receivers]

接收器是实现 `ABI.CCK.Components.IStateMachineCallbackReceiver` 的组件。

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

以下两种组件实现了该接口。

| 接收器 | 行为 |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | 执行使用 On State Machine Enter 或 On State Machine Exit 触发条件的操作。操作的 State Tag 用于匹配状态标签，留空时响应任意状态。 |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | 调用脚本的事件函数 `OnStateMachineEnter(animator, stateInfo, layerIndex)` 或 `OnStateMachineExit(...)`，详见 [Lua 事件](/lua/api/events)。 |

发送器使用目标对象上找到的第一个接收器组件。

## 进入与退出状态 [#enter-and-exit]

首次进入或退出状态时，发送器仅查找一次接收器。如果此时 `receiverPath` 指向的对象上没有实现该接口的组件，发送器此后不会在该 Animator 上发送回调或重新查找。应确保接收器在状态首次运行前已存在，接收器可以处于非活动状态。查找成功后，每次进入调用 `OnStateMachineEnter`，每次退出调用 `OnStateMachineExit`，两者使用同一个接收器。

## 同步规则 [#sync-rules]

发送器在各客户端上分别转发调用，本身不通过网络发送数据。客户端是否转发取决于 Animator 类型（见[状态行为](/cck/state-behaviours/)）及 Local Only 设置。

| Animator | Local Only 开启（默认） | Local Only 关闭 |
| --- | --- | --- |
| 本地玩家 avatar 的主 Animator | 转发 | 转发 |
| 其他玩家 avatar 的主 Animator | 跳过 | 转发 |
| 道具 Animator，生成者客户端 | 转发 | 转发 |
| 道具 Animator，其他客户端 | 跳过 | 转发 |
| 世界 Animator 和 avatar 子 Animator | 转发 | 转发 |

需要让其他玩家收到的结果必须由接收器同步。道具上的交互操作始终在本地执行，因此需要向所有玩家显示结果时，应改为驱动同步值。世界中的 CVR Interactable 可以使用该组件页面列出的网络执行类型。

## Avatar、道具和世界 [#avatars-props-and-worlds]

| 内容 | 支持情况 |
| --- | --- |
| Avatar | 可使用 Lua 脚本作为接收器。avatar 不允许使用 CVR Interactable，游戏会移除该组件。 |
| 道具 | 支持两种接收器。交互操作在本地执行。 |
| 世界 | 支持两种接收器。Local Only 对世界 Animator 无效。 |
