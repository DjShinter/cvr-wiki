---
title: OpenFlight の移植
description: Mattshark89 の OpenFlight（VRChat Udon）を CVR WASM に移植し、飛行モードの処理を残して、手の速度を使う羽ばたきの計算を省きます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight では、手の位置の差分から羽ばたきを検知し、手の速さに比例する上向きの力積を加えて揚力を発生させます。CVR WASM は手の Transform をスクリプトに公開していないため、この羽ばたきの仕組みは再現できません。移植版では、誰がいつ飛べるかを決める処理（`FlightMode` のステートマシン、アバターの許可リストによる判定、`CanFly` と `CannotFly` のフック）を残し、`CVRInput` の入力軸で動く `SimpleHoverFlight` を代わりに追加しています。

## 移植できる機能と制約

| 機能 | 移植状況 | 補足 |
| --- | --- | --- |
| `FlightMode` の列挙型とステートマシン | 対応 | オリジナルと同じ |
| `AvatarDetection` の許可リスト | 対応 | VRChat のアバター ID の代わりに `Player.GetWornAvatar().GetContentId()` を使用 |
| `SwitchFlight(bool)` で子のゲームオブジェクトを切り替え | 対応 | 同じように `SetActive(bool)` を使用 |
| `WingFlightPlusGlide` の羽ばたきによる揚力 | 非対応 | 手の速度が必要ですが、スクリプトに公開されていません。 |
| VR 専用の飛行 | 一部対応 | `IsUserInVR()` に相当する API はありませんが、デスクトップでは `LocalPlayer.GetPlaySpaceOffset()` が常に `Vector3.zero` を返します。VR では通常、ゼロ以外のプレイスペースのオフセットが返るので、これを簡易判定に使えます。VR ユーザーがトラッキング範囲の中心にいる場合も、中心から動くまではゼロが返ります。 |
| JSON 形式のアバター許可リストを実行時にダウンロード | 非対応 | ワールド権限に HTTP フラグ（`HttpApiAllowed`）があります。ダウンロード処理は必要に応じて実装してください。 |

## 移植方法

オリジナルには、実行に必要な３つのスクリプト（`OpenFlight.cs`、`AvatarDetection.cs`、`WingFlightPlusGlide.cs`）に加え、UI、連携、ログ出力の補助スクリプトが多数含まれています。移植版も３つのスクリプトで構成されています。`OpenFlight` はステートマシンと各機能の接続を担当し、構成はオリジナルと同じです。`AvatarDetection` はパブリックな呼び出し口の `ReevaluateFlight()` を残し、許可リストは Inspector で設定する固定の `string[]` にしています。`WingFlightPlusGlide` の代わりに使う `SimpleHoverFlight` は、`CVRInput.Movement` と `Jump`、`Sprint` の各ボタンを読み取ります。その入力から求めた速度を `LocalPlayer.CharacterController.SetVelocity()` で適用します。適用する速度は、`LocalPlayer.CharacterController.GetRotation()` で取得した向きに合わせて回転させます。

そのほかの機能（`PoolController`、`PlayerInfoStore`、UI 一式、`CyanPlayerObjectPool` との連携）は省いています。これらは VRChat のプレイヤープールを同期するためのもので、CVR には直接対応する仕組みがありません。

## コンポーネントとイベントの設定

1. 空のルートオブジェクトに `OpenFlight` を追加してください。ワールド空間でのスケールは１にしてください。
2. 子のゲームオブジェクトに `SimpleHoverFlight` を追加し、その子を `OpenFlight.wingedFlight` に割り当ててください。
3. 別のゲームオブジェクトに `AvatarDetection` を追加し、`OpenFlight.avatarDetection` に割り当ててください。`flightWhitelist` にアバターのコンテンツ ID を登録してください。
4. プレイヤーがアバターを変更したときに `avatarDetection.ReevaluateFlight()` を呼び出してください。スクリプトにはアバターの変更イベントが届かないため、ボタン、タイマー、`OnPlayerRespawned` のいずれかから呼び出してください。

## ソースコード

移植版のスクリプトは [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs)、[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs)、[`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs) です。
