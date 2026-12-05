---
title: PlayerPicker の移植
description: Reimajo の PickingAvatarsUp（VRChat Udon）を CVR WASM に移植します。持ち上げられたプレイヤーは、ネットワークメッセージを受け取って自分を移動させ、持ち上げた側についていきます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

オリジナルでは、手から相手のボーンまでの距離を調べ、持ち上げた相手の原点を毎フレームテレポートさせます。CVR WASM では各クライアントが動かせるのは自分のローカルプレイヤーだけなので、移植版では移動処理を持ち上げられる側に任せます。持ち上げる側が相手をつかんだことを配信し、相手のスクリプトが自分のクライアント上で自分を持ち上げた側へ移動させます。これでセキュリティ上の制約を守りながら、相手を持ち上げる動きを再現できます。

## 移植状況

| 機能 | 移植状況 |
| --- | --- |
| 半径内で最も近いプレイヤーを探す | 対応。`Player.GetRemotePlayers()` と `GetViewPoint().GetPointPosition()` を使用 |
| 持ち上げられたプレイヤーを移動させる | 対応。メッセージを受け取った側が `LocalPlayer.CharacterController.SetPosition()` で自分を移動 |
| 許可リスト | 対応。ユーザー ID をカンマ区切りで指定 |
| 手からボーンまでの距離を調べる | リモートプレイヤーのボーンは公開されていないため、視点で代用 |
| 旧式の仮想的な接地処理 | CVR では不要のため省略 |
| ログ出力とイベントの連発 | 移植なし |

## 移植方法

移植版では２種類のネットワークメッセージを使います。

| タグ | ペイロード | 送信方向 | 受信側の処理 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 対象のネットワーク ID | 持ち上げる側 → 対象 | `beingHeld = true` に設定し、自分の移動を開始 |
| `MSG_RELEASE` | 対象のネットワーク ID | 持ち上げる側 → 対象 | `beingHeld = false` に設定し、自分の移動を停止 |

持ち上げられた側のクライアントでは、`LateUpdate` が毎フレーム、自分のプレイヤーを持ち上げた側の Transform の位置へ移動させます。速度をゼロにしてから、`SetPosition` と `SignalDiscontinuity` を呼び出します。移動処理は対象のクライアント内で完結するため、クライアントをまたぐ操作権限は不要です。

## 移動処理を受信側に任せる理由

オリジナルでは持ち上げる側が相手を移動させますが、CVR の `LocalPlayer.CharacterController` が動かせるのは、呼び出し元のクライアントのプレイヤーだけです。ほかのプレイヤーを移動させる仕組みを作るときは、同じように移動処理を受信側に任せてください。メッセージの仕組みは [ネットワーク通信](../../networking.md) で詳しく説明します。

## コンポーネントとイベントの設定

1. つかむ操作を検知するトリガー領域か、手に持つプロップのルートに `PlayerPicker` を追加してください。
2. CCK のボタンかトリガー領域を `OnGrabClicked()` と `OnReleaseClicked()` に接続してください。
3. 受信側に追加の設定は不要です。ワールドスクリプトはすべてのクライアントで動くので、対象側の `PlayerPicker` がメッセージを受け取り、そのクライアントのプレイヤーを移動させます。
4. 全員に許可するなら `whitelist` を空欄にし、対象を絞るならユーザー ID をカンマ区切りで指定してください。許可リストを使うと `GetUserId()` を呼び出しますが、ユーザーが `AccessUserIdentity` ワールド権限を許可していない場合は、すべての桁がゼロの GUID が返ります。起動時に一度だけ権限をリクエストするか（[ワールド権限](../../world-permissions.md)を参照）、許可リストを空欄にしてください。

## ソースコード

スクリプトの全文は [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs) にあります。
