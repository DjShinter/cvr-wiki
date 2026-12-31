---
title: AAChair の移植
description: Kamishiro による VRChat Udon 版 AAChair の CVR WASM 移植例です。ステーションとボーンに基づく座面調整を、CCK の座席とアバターの身長に応じた調整に置き換えます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair は、足、すね、太もものボーン位置を取得してアバターに合わせて座面の高さを調整する VRChat 用の椅子です。CVR WASM にはステーション API がなく、リモートプレイヤーのボーンにもアクセスできません。移植版では CVR Interactable の Sit At Position アクションで着席と離席のイベントからスクリプトを呼び出します。ボーン位置に基づく計算は、ローカルプレイヤーの `Player.GetCurrentHeight()` で取得した身長に応じた線形のオフセットに置き換えています。

## オリジナルの動作 [#what-the-original-does]

1. プレイヤーが椅子をクリックすると、`Interact()` が `UseAttachedStation()` を呼び出します。
2. `OnStationEntered` でオーナー権限を取得し、コライダーを無効にする "disable collider" を配信して、`Animator` の Bool パラメーターをオンにします。
3. 着席中は `LateUpdate` のたびに、 4 つのすねのボーンの `y` の最小値と 4 つの足のボーンの `z` の最小値を求め、それを座面位置のオフセットに変換してステーションの着席位置を設定します。
4. `[UdonSynced]` でオフセットをリモートクライアントに送り、表示する側でも同じ座面位置になるようにします。

## 移植時の置き換え [#port-strategy]

| オリジナル | 移植版 |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CVR Interactable の Sit At Position アクション、On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`（スカラー値のみ） |
| ボーンごとの調整 | 線形の調整：`delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → 再同期 | WASM でも同じイベント名（通常のメソッド） |

## コンポーネントとイベントの設定 [#wiring]

1. 椅子のルートに `AutoAdjustSeat` を追加します。
2. 椅子にコライダーと `CVR Interactable` を追加します。On Interact Down トリガーに Sit At Position アクションを設定し、アクションの Sitting Location に子オブジェクトの `enterPoint` を指定します。On Enter Seat イベントを `AutoAdjustSeat.OnSitClicked` に、On Exit Seat を `OnStandClicked` に接続します。座席は Sitting Location に追従するため、スクリプトが `enterPoint` を移動させると着席中のプレイヤーも一緒に移動します。どちらのイベントも着席または離席したプレイヤーのクライアントだけで実行されるため、そのクライアントがオフセットを計算して配信します。
3. `Animator` と `enterPoint` の Transform（Sitting Location に指定した子オブジェクト）を割り当てます。
4. `referenceHeight` に、着席時の基準とするアバターの身長を設定します。`verticalGain` は身長の低いアバターで座面をどの程度下げるかを調整する値です。

## 動作確認 [#test-it]

椅子のスクリプトはワールド用です。座面位置が全員に送信されるため、ワールドをアップロードして 2 つのクライアントで参加します。

1. 1 つ目のクライアントで椅子に座ります。アバターの身長に合わせて座面が上下し、 2 つ目のクライアントにも同じ座面位置が表示されます。
2. 椅子から立ち上がります。両方のクライアントで座面が元の位置に戻ります。
3. 誰かが着席している間に別のクライアントで参加します。更新権限を持つプレイヤーから現在の座面位置を受信します。

## ソースコード [#source]

スクリプトは [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) です。途中参加したプレイヤーにも同じ状態が見えるように、更新権限を持つプレイヤーが `OnPlayerJoined` で現在の座面の状態を再配信します。現行のゲームビルドでは `Networking.GetInstanceOwner()` で実際のプレイヤーを取得できないため、各クライアントが `Player.GetAllPlayers()` からネットワーク ID が最小のプレイヤーを選びます。どのクライアントでも同じプレイヤーが更新権限を持つことになります。
