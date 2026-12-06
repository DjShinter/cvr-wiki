---
title: OpenFlight の移植
description: Mattshark89 による VRChat Udon 版 OpenFlight の CVR WASM 移植例です。飛行モードの制御を引き継ぎ、手の速さから羽ばたきによる揚力を求める処理は省いています。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight は手の位置の変化から羽ばたきを検知し、手の速さに比例した上向きの力積を加えて揚力を生みます。CVR WASM ではスクリプトから手の Transform を取得できず、この羽ばたきの仕組みを再現できません。そこで移植版では、誰がいつ飛べるかを決める処理（`FlightMode` のステートマシン、アバターの許可リストによる判定、`CanFly` と `CannotFly` のフック）を引き継ぎ、代替の飛行処理として `CVRInput` の入力軸で動く `SimpleHoverFlight` を追加しています。

## 移植できる機能と制約 [#what-ports-and-what-doesnt]

| 機能 | 移植状況 | 補足 |
| --- | --- | --- |
| `FlightMode` の列挙型とステートマシン | 対応 | オリジナルと同じ |
| `AvatarDetection` の許可リスト | 対応 | VRChat のアバター ID の代わりに `Player.GetWornAvatar().GetContentId()` を使用 |
| `SwitchFlight(bool)` で子のゲームオブジェクトを切り替え | 対応 | 同じように `SetActive(bool)` を使用 |
| `WingFlightPlusGlide` の羽ばたきによる揚力 | 非対応 | 手の速度が必要ですが、スクリプトに公開されていません。 |
| VR 専用の飛行 | 一部対応 | `IsUserInVR()` に相当する API はありませんが、デスクトップでは `LocalPlayer.GetPlaySpaceOffset()` が常に `Vector3.zero` を返します。VR では通常、ゼロ以外のプレイスペースのオフセットが返るので、これを簡易判定に使えます。VR ユーザーがトラッキング範囲の中心にいる場合も、中心から動くまではゼロが返ります。 |
| JSON 形式のアバター許可リストを実行時にダウンロード | 非対応 | ワールド権限に HTTP フラグ（`HttpApiAllowed`）があります。ダウンロード処理は必要に応じて実装してください。 |

## 移植版の実装 [#port-strategy]

オリジナルには、実行に必要な 3 つのスクリプト（`OpenFlight.cs`、`AvatarDetection.cs`、`WingFlightPlusGlide.cs`）に加え、UI、外部機能との連携、ログ出力を補助するスクリプトが多数含まれています。移植版も 3 つのスクリプトで構成され、`OpenFlight` はオリジナルと同じ構成でステートマシンと各機能の接続を担います。`AvatarDetection` は公開メソッドの `ReevaluateFlight()` を引き継ぎ、許可リストには Inspector で設定する固定の `string[]` を使います。`WingFlightPlusGlide` に代わる `SimpleHoverFlight` は、`CVRInput.Movement` の値と `Jump`、`Sprint` の各ボタンの入力を読み取ります。その入力から求めた速度を `LocalPlayer.CharacterController.SetVelocity()` で設定する際に、`LocalPlayer.CharacterController.GetRotation()` で取得したプレイヤーの向きに合わせて速度ベクトルを回転させます。

残りの機能（`PoolController`、`PlayerInfoStore`、UI 一式、`CyanPlayerObjectPool` との連携）は、VRChat のプレイヤープールを同期するためのもので、CVR に直接対応する仕組みがないため移植版には含めていません。

## コンポーネントとイベントの設定 [#wiring]

1. 空のルートオブジェクトに `OpenFlight` を追加します。ワールド空間でのスケールは 1 にする必要があります。
2. 子のゲームオブジェクトに `SimpleHoverFlight` を追加し、そのゲームオブジェクトを `OpenFlight.wingedFlight` に割り当てます。
3. 別のゲームオブジェクトに `AvatarDetection` を追加して `OpenFlight.avatarDetection` に割り当て、`flightWhitelist` にアバターのコンテンツ ID を登録します。
4. プレイヤーがアバターを変更した際に `avatarDetection.ReevaluateFlight()` を呼び出すようにします。アバターの変更イベントはスクリプトに配信されないため、ボタン、タイマー、`OnPlayerRespawned` のいずれかを呼び出し元にします。

## ソースコード [#source]

移植版は、[`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs)、[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs)、[`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs) で構成されています。
