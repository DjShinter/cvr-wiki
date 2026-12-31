---
title: PlayerPicker の CVR WASM 移植例
description: Reimajo の PickingAvatarsUp（VRChat Udon）の CVR WASM 移植例です。持ち上げた側が相手を直接移動させる代わりに、持ち上げられた側がネットワークメッセージを受信して追従します。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "ab777a346efd"
---

移植元では、手と相手のボーンの距離を調べてプレイヤーをつかみ、そのプレイヤーの原点を毎フレームテレポートさせます。CVR WASM でクライアントが移動させられるのはローカルプレイヤーだけなので、移植版では移動を処理する側を逆にします。持ち上げる側が相手をつかんでいることをメッセージで配信し、持ち上げられた側のスクリプトが、そのクライアントのローカルプレイヤーを持ち上げた側へ移動させます。セキュリティ上の制約を守りながら、相手を持ち上げる動きを再現できます。

## 移植状況 [#what-ports-and-what-doesnt]

| 機能 | 移植状況 |
| --- | --- |
| 指定半径内で最も近いプレイヤーを探す | 対応。`Player.GetRemotePlayers()` と `GetViewPoint().GetPointPosition()` を使用 |
| 持ち上げられたプレイヤーの移動 | 対応。メッセージを受信した側が `LocalPlayer.CharacterController.SetPosition()` でローカルプレイヤーを移動 |
| 許可リスト | 対応。ユーザー ID をカンマ区切りで指定 |
| 手とボーンの距離の判定 | 非対応。リモートプレイヤーのボーンは公開されていないため、視点で近似 |
| 従来の仮想的な接地処理 | CVR では不要のため移植なし |
| 大量のログ出力やイベント発火 | 移植なし |

## 移植版のメッセージ処理 [#port-strategy]

移植版では 2 種類のネットワークメッセージを使います。

| タグ | ペイロード | 送信方向 | 受信側の処理 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 対象のネットワーク ID | 持ち上げる側から対象へ | `beingHeld = true` に設定し、ローカルプレイヤーの移動を開始 |
| `MSG_RELEASE` | 対象のネットワーク ID | 持ち上げる側から対象へ | `beingHeld = false` に設定し、ローカルプレイヤーの移動を停止 |

持ち上げられた側のクライアントでは、毎フレーム `LateUpdate` でローカルプレイヤーを `PlayerPicker` オブジェクトの位置へ移動させます（速度をゼロにしてから `SetPosition` と `SignalDiscontinuity` を呼び出します）。処理するのはこのクライアントだけなので、別のクライアントのプレイヤーを動かす権限は必要ありません。

## 受信側で移動を処理する理由 [#why-the-inversion-matters]

移植元は持ち上げる側から相手を移動させます。CVR の `LocalPlayer.CharacterController` で動かせるのは呼び出し元のクライアントのプレイヤーだけです。ほかのプレイヤーを移動させる機能は、いずれも同様に移動を処理する側を逆にする必要があります。メッセージの仕組みは[ネットワーク通信](../../networking.md)で詳しく確認できます。

## コンポーネントとイベントの設定 [#wiring]

1. `CVR Object Sync` を備えた `CVR Pickup Object` など、持ち上げる側が手に持つワールド内のオブジェクトに `PlayerPicker` を追加します。持ち上げられたプレイヤーは、そのクライアント上で毎フレームこのオブジェクトの位置へ移動するため、全クライアントでオブジェクトが移動する必要があります。Object Sync により、プレイヤーがオブジェクトを持っている間はその移動が同期されます。
2. 同じオブジェクトに `CVR Interactable` を追加します（UI の `Button` でも構いません）。たとえば On Pickup Use Down と On Pickup Use Up のトリガーを使い、一方のアクションの Method Call で `PlayerPicker.OnGrabClicked`、もう一方で `OnReleaseClicked` を呼び出します。持ち上げる側のクライアントだけで実行されるように、Broadcast Type は Local Not Networked にしておきます。
3. 受信側に追加の設定は必要ありません。ワールドスクリプトはすべてのクライアントで実行されるので、対象プレイヤーのクライアント上の `PlayerPicker` がメッセージを受け取り、ローカルプレイヤーを移動させます。
4. 全員に許可する場合は `whitelist` を空欄にし、許可するプレイヤーを限定する場合はユーザー ID をカンマ区切りで指定します。許可リストを使う処理では `GetUserId()` を呼び出しますが、ユーザーがワールド権限 `AccessUserIdentity` を許可していないと全桁がゼロの GUID が返ります。起動時に一度だけ権限をリクエストするか（[ワールド権限](../../world-permissions.md)を参照）、許可リストを空欄にします。

## 動作確認 [#test-it]

ワールドスクリプトであり、2 人のプレイヤーが必要です。ワールドをアップロードし、2 つのクライアントから同じインスタンスに参加します。`PlayerPicker` オブジェクトを相手の頭から `Grab Radius`（既定値は 1 m）以内に近づけ、つかむためのボタンを押します。距離の基準はこのオブジェクトの位置です。相手のクライアントではプレイヤーが毎フレームオブジェクトの位置へ移動するので、オブジェクトを持って移動すると相手も追従します。解除ボタンを押すと追従が止まります。`whitelist` を設定した場合は、リストにないプレイヤーにはほかのプレイヤーを持ち上げられないことも確認します。

## ソースコード [#source]

スクリプトの全文は [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs) で確認できます。
