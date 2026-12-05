---
title: HnFClimbing の移植
description: HeroesNFools の HnFClimbing（VRChat Udon）を CVR WASM に移植し、CVRInput のグリップ軸と頭の視点を使って壁をつかんで登れるようにします。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing は、VR プレイヤーが壁をつかんで登れるようにするスクリプトです。コントローラーのグリップ入力を検知し、つかみ始めた手を基準にプレイヤーを動かします。CVR WASM ではグリップ軸（`CVRInput.GripLeft`、`CVRInput.GripRight`）を読み取れますが、手の Transform は取得できません。移植版は手の代わりに頭の視点（`Player.GetViewPoint()`）を使い、`LocalPlayer.CharacterController` でプレイヤーを移動させます。ほかのプレイヤーをつかむ機能は、リモートプレイヤーのボーンへのアクセスが必要なため、移植版から省いています。

## 移植できる機能と制約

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

## 移植方法

プレイヤーが壁のトリガーに入ると、壁のビヘイビアーで `OnPlayerTriggerEnter(Player player)` が発火します。スクリプトはローカルプレイヤー（`LocalPlayer.PlayerObject`）に絞って、トリガー内にいるかどうかを `insideTrigger` に記録します。`Update` では、`insideTrigger` が真で、いずれかのグリップ軸がしきい値を超えている間、`LocalPlayer.CharacterController.GetPosition()` を基準に頭の視点の相対位置を計測し、その差分の分だけ逆方向にプレイヤーを移動させます。プレイヤーを基準に測ることで、スクリプト自身が加えた移動が差分に含まれません。

つかんでいる間は毎フレーム、重力でプレイヤーが落ちないように速度をゼロにしてから、`LocalPlayer.CharacterController.SetPosition(..., false)` と `SignalDiscontinuity()` を呼び出します。スタミナはつかんでいる間に減り、手を離すと回復します。

HUD（`HnFStaminaBar`）は、`LateUpdate` のたびに `view.GetPointPosition()` に `view.GetPointRotation() * headOffset` を足した位置に移動し、頭に追従します。手の Transform に固定できないため、オリジナルにあった `renderOnLeftHand` オプションは省いています。

## コンポーネントとイベントの設定

1. 登れる壁に `IsTrigger = true` にしたコライダーを配置し、`HnFClimbing` を追加してください。
2. HUD 用のルートを別に作り、`HnFStaminaBar` を追加してください。ワールド空間に配置した `Text` コンポーネントを `currentStaminaOutput` と `maxStaminaOutput` に割り当て、スタミナ表示用の Animator があれば `staminaGraphicAnimator` に割り当ててください。続いて HUD を `HnFClimbing.staminaBar` にドラッグしてください。
3. `GripThreshold`（まずは 0.75 を目安にしてください）、`MaxStamina`（連続でつかめる秒数）、`StaminaRecoveryRate` を調整してください。

## ソースコード

移植版のスクリプトは [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) と [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs) です。
