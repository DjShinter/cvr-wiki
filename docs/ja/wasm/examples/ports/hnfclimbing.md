---
title: HnFClimbing の移植
description: HeroesNFools による VRChat Udon 版 HnFClimbing の CVR WASM 移植例です。CVRInput のグリップ軸と頭の視点を使い、壁をつかんで登る動作を実装します。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing を使うと、VR のプレイヤーは壁を手でつかんで登れます。コントローラーのグリップ入力を検出し、壁をつかんだ手を基準にプレイヤーを移動させます。CVR WASM ではグリップ軸（`CVRInput.GripLeft`、`CVRInput.GripRight`）を利用できますが、手の Transform は取得できません。移植版では頭の視点（`Player.GetViewPoint()`）を手の代わりに使い、`LocalPlayer.CharacterController` でプレイヤーを移動させます。ほかのプレイヤーをつかむ機能は、リモートプレイヤーのボーンへのアクセスが必要なため省いています。

## 移植できる機能と制約 [#what-ports-and-what-doesnt]

| 機能 | 移植の可否 |
| --- | --- |
| グリップ入力の検出 | 可能：`CVRInput.GripLeft` / `GripRight` |
| 壁のトリガーの検出 | 可能：`OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| 壁をつかんでいる間のプレイヤーの移動 | 一部可能：手の代わりに頭の視点を使い、`LocalPlayer.CharacterController.SetPosition` で移動 |
| スタミナバーと回復 | 可能：数値の計算のみ |
| 手に付ける HUD | 一部可能：手の Transform は公開されていないため、頭に取り付け |
| プレイヤーのスケールの同期 | 一部可能：CVR にはアバターのスケール変更イベントがない |
| ボーンを指定してほかのプレイヤーをつかむ | 不可：リモートプレイヤーのボーンにアクセスできない |
| ジャンプの高さの調整 | 可能：`LocalPlayer.CharacterController.SetJumpImpulse`（移植版には未実装） |

## 移植版の実装 [#port-strategy]

プレイヤーが壁のトリガーに入ると、壁のコンポーネントで `OnPlayerTriggerEnter(Player player)` が発火します。スクリプトはローカルプレイヤー（`LocalPlayer.PlayerObject`）だけを対象とし、トリガー内にいるかどうかを `insideTrigger` で管理します。`Update` では `insideTrigger` がセットされていて、グリップ軸の値がしきい値を超えている間、`LocalPlayer.CharacterController.GetPosition()` に対する頭の視点の相対位置を取得し、そのオフセットの変化量と逆向きにプレイヤーを移動させます。プレイヤーからの相対位置を計測するため、スクリプト自身が移動させた分は変化量に含まれません。

壁をつかんでいる間は毎フレーム、重力でプレイヤーが落ちないように速度をゼロにしてから、`LocalPlayer.CharacterController.SetPosition(..., false)` と `SignalDiscontinuity()` を呼び出します。スタミナはつかんでいる間は減少し、それ以外の間は回復します。

HUD（`HnFStaminaBar`）は `LateUpdate` のたびに `view.GetPointPosition()` + `view.GetPointRotation() * headOffset` の位置に配置され、頭に追従します。取り付け先となる手の Transform が取得できないため、オリジナルの `renderOnLeftHand` オプションは省いています。

## コンポーネントとイベントの設定 [#wiring]

1. 登れる壁に `IsTrigger = true` のコライダーを配置し、`HnFClimbing` を追加します。
2. HUD のルートを別に作成し、`HnFStaminaBar` を追加します。`currentStaminaOutput` と `maxStaminaOutput` にワールド空間の `Text` コンポーネントを割り当て、`staminaGraphicAnimator` がある場合はそれも割り当てます。作成した HUD を `HnFClimbing.staminaBar` にドラッグします。
3. `GripThreshold`（初期値の目安は 0.75）、`MaxStamina`（連続してつかんでいられる秒数）、`StaminaRecoveryRate` を調整します。

## 動作確認 [#test-it]

このクライミングスクリプトはワールド用です。CCK のビルダーで Build & Test を使い、VR で確認します。壁のトリガーに入ってしきい値を超えるまでグリップを握り、頭を下げると壁を登れます。つかんでいる間はスタミナバーが減り、手を離すと回復します。スタミナが尽きると落下します。

## ソースコード [#source]

移植版のスクリプトは [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) と [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs) です。
