---
title: AAChair 移植版
description: 将 Kamishiro 的 VRChat Udon 脚本 AAChair 移植到 CVR WASM，改用 CCK 座椅，并根据角色身高调整座位。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair 是 VRChat 中一把能自动调节座位高度的椅子。它读取角色的脚、小腿和大腿骨骼位置，让座位适配角色。CVR WASM 没有 VRChat 的 Station API，也无法读取远端角色的骨骼，所以移植版改用 CCK 的 `CVRSeat`，通过它的 UnityEvent 接入脚本，并用本地玩家的 `Player.GetCurrentHeight()` 计算线性偏移量。

## 原版如何工作

1. 玩家点击椅子，`Interact()` 触发 `UseAttachedStation()`。
2. `OnStationEntered` 取得所有权，广播禁用碰撞体的消息，并将 `Animator` 的一个布尔参数设为真。
3. 玩家坐着时，每次执行 `LateUpdate` 都会取四根小腿骨骼的最小 `y` 值和四根脚部骨骼的最小 `z` 值，据此算出座位的位置偏移量，并设置 Station 的入座点。
4. `[UdonSynced]` 把偏移量同步给远端观看者，让他们看到相同的座位位置。

## 移植方案

| 原版 | 移植版 |
| --- | --- |
| `VRCStation` 和 `UseAttachedStation()` | 使用 CCK 的 `CVRSeat`，把 `onEnterSeat` 和 `onExitSeat` 分别接到 `OnSitClicked()` 和 `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`（只返回标量） |
| 按骨骼位置调节 | 按身高线性调节，公式为 `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` 和 `RequestSerialization` | 用 `BufferWriter` 和 `BufferReader` 读写数据，通过 `Networking.SendMessage(..., Reliable)` 发送 |
| 在 `OnPlayerJoined` 时重新同步 | WASM 中沿用同名事件，写成普通方法即可 |

## 配置方法

1. 把 `AutoAdjustSeat` 挂到椅子的根对象上。
2. 给同一个 GameObject 加上 CCK 的 `CVRSeat`，将 **On Enter Seat** UnityEvent 接到 `AutoAdjustSeat.OnSitClicked`，将 **On Exit Seat** 接到 `OnStandClicked`。`CVRSeat` 只在坐下或起身的玩家客户端上触发这些事件，因此由该客户端计算并广播偏移量。
3. 设置 `Animator` 引用，并把用作座位锚点的子对象的 Transform 赋给 `enterPoint`。
4. 将 `referenceHeight` 设为坐下时最适合这个座位的角色身高。`verticalGain` 控制较矮的角色入座时座位降低多少。

## 源码

脚本在 [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs)。权威端在 `OnPlayerJoined` 中重新广播座位的当前状态，让后来加入的玩家也能看到正确的位置。当前游戏版本中，`Networking.GetInstanceOwner()` 不会返回有效玩家，所以各客户端从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家担任权威端。所有客户端都会选到同一个人。
