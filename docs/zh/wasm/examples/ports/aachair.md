---
title: AAChair 移植版
description: "Kamishiro 的 AAChair（VRChat Udon）移植至 CVR WASM，CCK 座位和 avatar 高度缩放取代 Station、骨骼适配。"
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair 是 VRChat 中一把能自动调整座位高度以适应 avatar 的椅子，调整依据是脚、小腿和大腿的骨骼位置。CVR WASM 没有 Station API，也无法访问远端骨骼，因此移植版改用 CVR Interactable 的 Sit At Position 操作，通过座位事件调用脚本，并根据本地玩家的 `Player.GetCurrentHeight()` 返回值计算线性偏移，代替原来的骨骼位置计算。

## 原版运行流程 [#what-the-original-does]

1. 点击椅子，`Interact()` 会触发 `UseAttachedStation()`。
2. 入座时，`OnStationEntered` 会取得所有权，广播禁用碰撞体的消息，并将 `Animator` 中的一个布尔参数设为真。
3. 保持入座期间，脚本在每次 `LateUpdate` 中分别取得四根小腿骨骼的最小 `y` 值和四根脚部骨骼的最小 `z` 值，据此计算座位的位置偏移并设置 Station 的入座点。
4. 通过 `[UdonSynced]` 将偏移同步给远端观看者，使他们看到相同的座位位置。

## 移植方案 [#port-strategy]

| 原版 | 移植版 |
| --- | --- |
| `VRCStation` 和 `UseAttachedStation()` | CVR Interactable 的 Sit At Position 操作，将 On Enter Seat 和 On Exit Seat 分别绑定到 `OnSitClicked()` 和 `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`（只返回一个标量值） |
| 根据各骨骼位置调整 | 线性调整：`delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` 和 `RequestSerialization` | 使用 `BufferWriter`、`BufferReader` 和 `Networking.SendMessage(..., Reliable)` |
| 在 `OnPlayerJoined` 中重新同步 | WASM 中也有同名事件，写成普通方法即可 |

## 场景配置 [#wiring]

1. 将 `AutoAdjustSeat` 添加到椅子的根对象上。
2. 为椅子添加碰撞体和 `CVR Interactable`。添加 On Interact Down 触发器及对应的 Sit At Position 操作，将操作的 Sitting Location 设为子对象 `enterPoint`，然后将 On Enter Seat 事件绑定到 `AutoAdjustSeat.OnSitClicked`，将 On Exit Seat 事件绑定到 `OnStandClicked`。座位会跟随 Sitting Location，因此脚本移动 `enterPoint` 时，坐在椅子上的玩家也会随之移动。这两个事件仅在入座或起身的玩家客户端上触发，因此由该客户端计算偏移并广播。
3. 指定 `Animator` 和 `enterPoint` 的 Transform，即上一步设为 Sitting Location 的子对象。
4. 将 `referenceHeight` 设为适合座椅基准高度的 avatar 身高。`verticalGain` 控制较矮 avatar 入座时座位降低的幅度。

## 测试 [#test-it]

椅子使用世界脚本。由于座位位置会发送给所有玩家，需要上传世界，并用两个客户端加入世界测试。

1. 在第一个客户端上坐到椅子上。座位会随所用 avatar 的身高升高或降低，第二个客户端也会看到相同的座位位置。
2. 从椅子上起身。两个客户端上的座位都会恢复到初始位置。
3. 在有玩家入座时，让另一个客户端加入实例。该客户端会从权威端收到当前座位位置。

## 源码 [#source]

脚本见 [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs)。权威端会在 `OnPlayerJoined` 中重新广播当前座位状态，使后加入的玩家也能看到一致的状态。当前游戏版本中的 `Networking.GetInstanceOwner()` 不会返回有效玩家，因此各客户端自行选取权威端，从 `Player.GetAllPlayers()` 返回的玩家中选出网络 ID 最小的玩家。各端选出的玩家都相同。
