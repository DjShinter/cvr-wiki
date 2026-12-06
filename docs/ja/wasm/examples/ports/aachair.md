---
title: AAChair の移植
description: Kamishiro による VRChat Udon 版 AAChair の CVR WASM 移植例です。ステーションとボーンを使った座面調整を、CCK の座席とアバターの身長に基づく調整に置き換えます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair は、足、すね、太もものボーン位置をもとに、アバターに合わせて座面の高さを自動で調整する VRChat 用の椅子です。CVR WASM にはステーション API がなく、リモートプレイヤーのボーンにもアクセスできないため、移植版では CCK の `CVRSeat` の UnityEvent に着席と離席の処理を接続します。座面のオフセットは、ローカルプレイヤーの `Player.GetCurrentHeight()` で取得した身長と基準の身長との差に比例させます。

## オリジナルの動作 [#what-the-original-does]

1. 椅子をクリックすると、`Interact()` から `UseAttachedStation()` が呼び出されます。
2. 着席すると `OnStationEntered` がオーナー権限を取得し、コライダーを無効にする指示を配信して `Animator` のブール値をオンにします。
3. 着席中は `LateUpdate` のたびに、すねのボーン 4 本から `y` 座標の最小値を、足のボーン 4 本から `z` 座標の最小値を求め、その 2 つの値から計算したオフセットでステーションの着席位置を調整します。
4. `[UdonSynced]` でオフセットを同期するため、表示する側のクライアントでも座面は同じ位置になります。

## 移植時の置き換え [#port-strategy]

| オリジナル | 移植版 |
| --- | --- |
| `VRCStation` と `UseAttachedStation()` | CCK の `CVRSeat` の `onEnterSeat` と `onExitSeat` を、それぞれ `OnSitClicked()` と `OnStandClicked()` に接続 |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`（スカラー値のみ） |
| ボーンごとの位置から調整 | 身長との差に比例して調整（`delta.y = (h − referenceHeight) * verticalGain`） |
| `[UdonSynced]` と `RequestSerialization` | `BufferWriter` と `BufferReader` で詰めたデータを `Networking.SendMessage(..., Reliable)` で送信 |
| `OnPlayerJoined` で再同期 | WASM でも同名のイベントを使用（通常のメソッド） |

## コンポーネントとイベントの設定 [#wiring]

1. 椅子のルートオブジェクトに `AutoAdjustSeat` を追加します。
2. 同じゲームオブジェクトに CCK の `CVRSeat` を追加し、**On Enter Seat** の UnityEvent を `AutoAdjustSeat.OnSitClicked`、**On Exit Seat** を `OnStandClicked` に接続します。`CVRSeat` がこれらのイベントを呼び出すのは、着席または離席したプレイヤーのクライアントだけです。そのクライアントがオフセットを計算し、配信します。
3. `Animator` を割り当て、`enterPoint` には座席のアンカーとなる子オブジェクトの Transform を指定します。
4. `referenceHeight` には、基準の座面位置が適切になるアバターの身長を設定します。`verticalGain` で、背の低いアバターに合わせて座面をどれだけ下げるかを調整できます。

## ソースコード [#source]

[`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) では、途中参加したプレイヤーにも同じ座面位置が表示されるよう、更新権限を持つプレイヤーが `OnPlayerJoined` で座席の現在の状態を再配信します。現行のゲームビルドでは `Networking.GetInstanceOwner()` が実在するプレイヤーを返さないため、各クライアントは `Player.GetAllPlayers()` の一覧からネットワーク ID が最小のプレイヤーを選んで、更新権限を持つプレイヤーとします。この方法なら、どのクライアントでも同じプレイヤーが選ばれます。
