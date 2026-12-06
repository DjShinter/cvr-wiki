---
title: PlayerPicker の CVR WASM 移植例
description: Reimajo の PickingAvatarsUp（VRChat Udon）の移植例です。持ち上げられた側のクライアントがネットワークメッセージを受け取り、ローカルプレイヤーを持ち上げた側に追従させます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

移植元のスクリプトは、手と相手のボーンの距離から持ち上げる相手を判定し、そのプレイヤーの原点を毎フレームテレポートさせます。CVR WASM では各クライアントが動かせるのはローカルプレイヤーに限られるため、移植版では持ち上げられた側が移動を処理します。持ち上げる側が相手をつかんだことを知らせるメッセージを配信すると、受信側のスクリプトがローカルプレイヤーを送信元のプレイヤーに向けて移動させます。この仕組みで、セキュリティ上の制約を守りながら持ち上げる動きを再現できます。

## 移植状況 [#what-ports-and-what-doesnt]

| 機能 | 移植状況 |
| --- | --- |
| 半径内で最も近いプレイヤーを探す | 対応。`Player.GetRemotePlayers()` と `GetViewPoint().GetPointPosition()` を使用 |
| 持ち上げられたプレイヤーを移動させる | 対応。メッセージを受け取った側が `LocalPlayer.CharacterController.SetPosition()` で自分を移動 |
| 許可リスト | 対応。ユーザー ID をカンマ区切りで指定 |
| 手からボーンまでの距離を調べる | リモートプレイヤーのボーンは公開されていないため、視点で代用 |
| 旧式の仮想的な接地処理 | CVR では不要のため省略 |
| ログ出力とイベントの連発 | 移植なし |

## 移植版のメッセージ処理 [#port-strategy]

持ち上げの開始と解除には、次の 2 種類のネットワークメッセージを使います。

| タグ | ペイロード | 送信方向 | 受信側の処理 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 対象のネットワーク ID | 持ち上げる側 → 対象 | `beingHeld = true` に設定し、自分の移動を開始 |
| `MSG_RELEASE` | 対象のネットワーク ID | 持ち上げる側 → 対象 | `beingHeld = false` に設定し、自分の移動を停止 |

持ち上げられた側のクライアントは、毎フレーム `LateUpdate` でローカルプレイヤーの速度をゼロにし、続けて `SetPosition` と `SignalDiscontinuity` を呼び出して、持ち上げた側の Transform の位置へ移動させます。移動を処理するのは対象プレイヤーのクライアントだけなので、別のクライアントのプレイヤーを動かす権限は必要ありません。

## 受信側で移動を処理する理由 [#why-the-inversion-matters]

移植元では持ち上げる側が相手を動かします。CVR の `LocalPlayer.CharacterController` で移動できるのは呼び出し元のクライアントのプレイヤーに限られるため、ほかのプレイヤーを移動させる仕組みでは、同じように受信側で移動を処理する必要があります。メッセージの仕組みは[ネットワーク通信](../../networking.md)で詳しく確認できます。

## コンポーネントとイベントの設定 [#wiring]

1. つかむ操作に使うトリガー領域か、手に持つプロップのルートに `PlayerPicker` を追加します。
2. CCK のボタンかトリガー領域から `OnGrabClicked()` と `OnReleaseClicked()` を呼び出すように設定します。
3. ワールドスクリプトはすべてのクライアントで実行されるため、受信側に追加の設定は必要ありません。対象プレイヤーのクライアントで動く `PlayerPicker` がメッセージを受け取り、ローカルプレイヤーを移動させます。
4. 全員に許可する場合は `whitelist` を空欄にし、対象を絞る場合はユーザー ID をカンマ区切りで入力します。許可リストを使う場合、スクリプトは `GetUserId()` を呼び出します。ユーザーがワールド権限 `AccessUserIdentity` を許可していないと、全桁がゼロの GUID が返ります。起動時に一度だけ権限をリクエストするか（[ワールド権限](../../world-permissions.md)を参照）、許可リストを空欄にします。

## ソースコード [#source]

スクリプトの全文は [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs) で確認できます。
