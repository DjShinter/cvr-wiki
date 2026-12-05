---
title: AAChair の移植
description: Kamishiro の AAChair（VRChat Udon）を CVR WASM に移植し、ステーションとボーンに基づく座面調整を、CCK の座席とアバターの身長に応じた調整に置き換えます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair は、足、すね、太もものボーン位置を調べ、アバターに合わせて座面の高さを自動調整する VRChat 用の椅子です。CVR WASM にはステーション API がなく、リモートプレイヤーのボーンにもアクセスできません。移植版では CCK の `CVRSeat` を UnityEvent で接続し、ローカルプレイヤーの `Player.GetCurrentHeight()` を使って身長との差に比例するオフセットを計算します。

## オリジナルの動作

1. プレイヤーが椅子をクリックすると、`Interact()` が `UseAttachedStation()` を呼び出します。
2. `OnStationEntered` がオーナー権限を取得し、コライダーを無効にする指示を配信して、`Animator` のブール値をオンにします。
3. 着席中は `LateUpdate` のたびに、すねの４本のボーンの `y` 座標の最小値と、足の４本のボーンの `z` 座標の最小値を求めます。その値から座面位置のオフセットを計算し、ステーションの着席位置を設定します。
4. `[UdonSynced]` でオフセットを同期し、ほかのプレイヤーにも同じ座面位置が表示されるようにします。

## 移植方法

| オリジナル | 移植版 |
| --- | --- |
| `VRCStation` と `UseAttachedStation()` | CCK の `CVRSeat` の `onEnterSeat` と `onExitSeat` を、それぞれ `OnSitClicked()` と `OnStandClicked()` に接続 |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`（スカラー値のみ） |
| ボーンごとの位置から調整 | 身長との差に比例して調整（`delta.y = (h − referenceHeight) * verticalGain`） |
| `[UdonSynced]` と `RequestSerialization` | `BufferWriter` と `BufferReader` で詰めたデータを `Networking.SendMessage(..., Reliable)` で送信 |
| `OnPlayerJoined` で再同期 | WASM でも同名のイベントを使用（通常のメソッド） |

## コンポーネントとイベントの設定

1. 椅子のルートに `AutoAdjustSeat` を追加してください。
2. 同じゲームオブジェクトに CCK の `CVRSeat` を追加してください。**On Enter Seat** の UnityEvent を `AutoAdjustSeat.OnSitClicked` に、**On Exit Seat** を `OnStandClicked` に接続してください。`CVRSeat` は、着席または離席したプレイヤーのクライアントでだけこれらを呼び出します。そのクライアントがオフセットを計算して配信します。
3. `Animator` を割り当て、`enterPoint` には座席のアンカーになる子の Transform を指定してください。
4. `referenceHeight` には、座面の基準にしたいアバターの身長を設定してください。`verticalGain` で、背の低いアバターに合わせて座面をどれだけ下げるかを調整できます。

## ソースコード

スクリプトは [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) です。途中参加のプレイヤーにも同じ座面位置が表示されるように、更新権限を持つプレイヤーが `OnPlayerJoined` で現在の座席の状態を再配信します。現行のゲームビルドでは `Networking.GetInstanceOwner()` が実在するプレイヤーを返さないため、各クライアントが `Player.GetAllPlayers()` の一覧からネットワーク ID が最小のプレイヤーを選び、更新権限を持つプレイヤーとします。この選択はどのクライアントでも一致します。
