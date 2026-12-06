---
title: HnFClimbing の移植
description: HeroesNFools による VRChat Udon 版 HnFClimbing の CVR WASM 移植例です。CVRInput のグリップ軸と頭の視点を使い、壁をつかんで登る動作を実装します。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing は、VR のプレイヤーが壁をつかんで登るためのスクリプトです。コントローラーのグリップ入力を検知し、最初に壁をつかんだ手を基準にプレイヤーを移動させます。CVR WASM ではグリップ軸（`CVRInput.GripLeft`、`CVRInput.GripRight`）を読み取れるものの、手の Transform は取得できないため、移植版では頭の視点（`Player.GetViewPoint()`）を手の代わりに使い、`LocalPlayer.CharacterController` でプレイヤーを移動させます。ほかのプレイヤーをつかむ機能にはリモートプレイヤーのボーンへのアクセスが必要なため、移植版には含めていません。

## 移植できる機能と制約 [#what-ports-and-what-doesnt]

| 機能 | 移植状況 |
| --- | --- |
| グリップ入力の検知 | 対応。`CVRInput.GripLeft` と `GripRight` を使用 |
| 壁のトリガーの検知 | 対応。`OnPlayerTriggerEnter` と `OnPlayerTriggerExit` を使用 |
| 壁をつかんでいる間のプレイヤーの移動 | 一部対応。手の代わりに頭の視点を使い、`LocalPlayer.CharacterController.SetPosition` で移動 |
| スタミナバーとスタミナの回復 | 対応。数値だけで処理 |
| 手に取り付ける HUD | 一部対応。手の Transform は公開されていないため、頭に取り付け |
| プレイヤーのスケールの同期 | 一部対応。CVR にはアバターのスケール変更イベントがありません |
| ボーンを使ってほかのプレイヤーをつかむ機能 | 非対応。リモートプレイヤーのボーンにアクセスできません |
| ジャンプの高さの調整 | `LocalPlayer.CharacterController.SetJumpImpulse` で実装可能。移植版では未実装 |

## 移植版の実装 [#port-strategy]

プレイヤーが壁のトリガーに入ると、壁のビヘイビアーで `OnPlayerTriggerEnter(Player player)` が発火します。スクリプトはローカルプレイヤー（`LocalPlayer.PlayerObject`）のイベントだけを処理し、そのプレイヤーがトリガーの範囲内にいるかどうかを `insideTrigger` に記録します。`Update` では、`insideTrigger` が真で、左右どちらかのグリップ軸の値がしきい値を超えている間、`LocalPlayer.CharacterController.GetPosition()` を基準に頭の視点の相対位置を求めます。その相対位置が変わった分だけ、プレイヤーを逆方向に動かします。プレイヤーの位置を基準にすることで、スクリプトが加えた移動を視点の変化量に含めずに済みます。

壁をつかんでいる間は重力でプレイヤーが落ちないよう、毎フレーム速度を 0 にしてから `LocalPlayer.CharacterController.SetPosition(..., false)` と `SignalDiscontinuity()` を呼び出します。スタミナは壁をつかんでいる間に減り、つかんでいない間は回復します。

HUD（`HnFStaminaBar`）は、`LateUpdate` のたびに `view.GetPointPosition()` に `view.GetPointRotation() * headOffset` を加えた位置へ移動し、頭に追従します。追従先にできる手の Transform がないため、オリジナルの `renderOnLeftHand` オプションは移植版から省いています。

## コンポーネントとイベントの設定 [#wiring]

1. 登れる壁にコライダーを追加して **Is Trigger** をオンにし（`IsTrigger = true`）、同じ壁に `HnFClimbing` を追加します。
2. HUD 用のルートを別に作り、`HnFStaminaBar` を追加します。ワールド空間に置いた `Text` コンポーネントを `currentStaminaOutput` と `maxStaminaOutput` に割り当て、スタミナ表示用の Animator がある場合は `staminaGraphicAnimator` に割り当てます。最後に HUD を `HnFClimbing.staminaBar` にドラッグして割り当てます。
3. `GripThreshold`（初期値の目安は 0.75）、`MaxStamina`（連続して壁をつかめる秒数）、`StaminaRecoveryRate` を調整します。

## ソースコード [#source]

壁を登る処理は [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs)、HUD の処理は [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs) にあります。
