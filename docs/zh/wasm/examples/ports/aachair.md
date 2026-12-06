---
title: AAChair 移植版
description: 将 Kamishiro 为 VRChat 编写的 Udon 脚本 AAChair 移植到 CVR WASM，改用 CCK 座椅，并以 avatar 身高代替骨骼位置来调整座位。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair 是 VRChat 中一把能自动适配 avatar 的椅子，根据脚、小腿和大腿的骨骼位置调整座位高度。由于 CVR WASM 没有 Station API，也无法访问远端 avatar 的骨骼，移植版改用 CCK 的 `CVRSeat`，通过该组件的 UnityEvent 连接脚本，并根据 `Player.GetCurrentHeight()` 返回的本地玩家身高，按线性关系计算偏移。

## 原版运行流程 [#what-the-original-does]

1. 玩家点击椅子后，`Interact()` 会触发 `UseAttachedStation()`。
2. 脚本在 `OnStationEntered` 中取得所有权，广播一条禁用碰撞体的消息，并将 `Animator` 中的一个布尔参数设为真。
3. 玩家保持入座时，脚本在每次 `LateUpdate` 中分别取四根小腿骨骼的最小 `y` 值和四根脚部骨骼的最小 `z` 值，以此算出座位的位置偏移，再设置 Station 的入座点。
4. 脚本通过 `[UdonSynced]` 将偏移同步到远端客户端，使观看者看到相同的座位位置。

## 移植方案 [#port-strategy]

| 原版 | 移植版 |
| --- | --- |
| `VRCStation` 和 `UseAttachedStation()` | 使用 CCK 的 `CVRSeat`，将 `onEnterSeat` 和 `onExitSeat` 分别绑定到 `OnSitClicked()` 和 `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`（只返回一个身高值） |
| 根据各骨骼的位置调整 | 根据身高计算线性偏移，公式为 `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` 和 `RequestSerialization` | 通过 `BufferWriter` 和 `BufferReader` 读写消息数据，并用 `Networking.SendMessage(..., Reliable)` 发送 |
| 在 `OnPlayerJoined` 中重新同步 | WASM 沿用同名事件，事件回调写成普通方法即可 |

## 场景配置 [#wiring]

1. 将 `AutoAdjustSeat` 添加到椅子的根对象。
2. 在同一个游戏对象上添加 CCK 的 `CVRSeat`，将 **On Enter Seat** UnityEvent 绑定到 `AutoAdjustSeat.OnSitClicked`，将 **On Exit Seat** 绑定到 `OnStandClicked`。由于 `CVRSeat` 只在入座或起身的玩家客户端上触发这些事件，因此由该客户端计算并广播偏移。
3. 指定 `Animator`，并将用作座椅锚点的子对象的 Transform 赋给 `enterPoint`。
4. 将 `referenceHeight` 设为座位处于基准位置时适合入座的 avatar 身高，并通过 `verticalGain` 控制身高低于基准的 avatar 入座时座位下降的幅度。

## 源码 [#source]

移植版脚本见 [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs)。权威端会在 `OnPlayerJoined` 中重新广播座位的当前状态，使后来加入的玩家也能看到一致的座位位置。由于 `Networking.GetInstanceOwner()` 在当前游戏版本中不会返回有效玩家，各客户端都会从 `Player.GetAllPlayers()` 返回的列表中选取网络 ID 最小的玩家，因此各端选出的权威端相同。
