---
title: OpenFlight の移植
description: Mattshark89 による VRChat Udon 版 OpenFlight の CVR WASM 移植例です。飛行モードの制御を引き継ぎ、手の速度に基づく羽ばたきの仕組みは省いています。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

OpenFlight では手の位置の変化量から羽ばたきを検出し、手の速さに比例した上向きの力積を加えて揚力を生み出します。CVR WASM ではスクリプトから手の Transform を取得できないため、この羽ばたきの仕組みを再現できません。移植版では誰がいつ飛べるかを決める処理（`FlightMode` のステートマシン、アバターの許可リストによる判定、`CanFly` / `CannotFly` のフック）を引き継ぎ、代わりの飛行機能として `CVRInput` の軸入力で操作する `SimpleHoverFlight` を追加しています。

## 移植できる機能と制約 [#what-ports-and-what-doesnt]

| 機能 | 移植の可否 | 備考 |
| --- | --- | --- |
| `FlightMode` 列挙型とステートマシン | 可能 | 同一の実装 |
| `AvatarDetection` の許可リスト | 可能 | VRChat のアバター ID の代わりに `Player.GetWornAvatar().GetContentId()` を使用 |
| `SwitchFlight(bool)` による子 GameObject の切り替え | 可能 | 同じ `SetActive(bool)` による実装 |
| `WingFlightPlusGlide` の羽ばたきによる揚力 | 不可 | 手の速度が必要だが API で公開されていない |
| VR 限定の飛行 | 一部可能 | 直接判定できる `IsUserInVR()` はありませんが、デスクトップでは `LocalPlayer.GetPlaySpaceOffset()` が常に `Vector3.zero` を返すため（VR ではゼロ以外のプレイスペースのオフセットを返す）、これを判定の目安にします。ただし、VR でもトラッキング空間の中心に正確にいる場合は移動するまでゼロになります。 |
| 実行時にダウンロードする JSON 形式のアバター許可リスト | 不可 | ワールド権限に HTTPS Requests がありますが、現行の CCK モジュールにはスクリプトからリクエストを送る API がありません。 |

## 移植版の実装 [#port-strategy]

オリジナルには実行時に必要な 3 つのスクリプト（`OpenFlight.cs`、`AvatarDetection.cs`、`WingFlightPlusGlide.cs`）に加え、UI、連携機能、ログ出力用の補助スクリプトが多数含まれています。移植版にも 3 つのスクリプトがあります。`OpenFlight` はステートマシンと各機能の接続を担当し、構成は元のままです。`AvatarDetection` は公開メソッドの `ReevaluateFlight()` を引き継ぎ、許可リストを Inspector の固定の `string[]` として設定します。`SimpleHoverFlight` は `WingFlightPlusGlide` の代替です。`CVRInput.Movement` と `Jump` / `Sprint` ボタンを読み取り、`LocalPlayer.CharacterController.SetVelocity()` で設定する速度の向きは `LocalPlayer.CharacterController.GetRotation()` で取得した回転に合わせます。

それ以外の機能（`PoolController`、`PlayerInfoStore`、UI 一式、`CyanPlayerObjectPool` との連携）は省いています。これらは VRChat のプレイヤープールを同期するためのスクリプトで、CVR に直接対応する機能がありません。

## コンポーネントとイベントの設定 [#wiring]

1. 空のルートオブジェクトに `OpenFlight` を追加します（ワールドスケールは 1 である必要があります）。
2. 子の GameObject に `SimpleHoverFlight` を追加し、その子を `OpenFlight.wingedFlight` に割り当てます。
3. 別の GameObject に `AvatarDetection` を追加して `OpenFlight.avatarDetection` に接続し、`flightWhitelist` にアバターのコンテンツ ID を設定します。`AvatarDetection` の Open Flight フィールドに `OpenFlight` のオブジェクトをドラッグします。このフィールドが空の間は `ReevaluateFlight` が何も処理しません。
4. プレイヤーがアバターを切り替えたら `avatarDetection.ReevaluateFlight()` を呼び出します。スクリプトにはアバター変更イベントが届かないため、ボタン、タイマー、または `OnPlayerRespawned` から呼び出します。

## 動作確認 [#test-it]

OpenFlight はワールド用のスクリプトで、飛行できるのは VR の場合だけです。起動時にプレイスペースのオフセットがゼロだとデスクトップと判定して Off に切り替わり、その後 `ReevaluateFlight` を呼んでも何も変わりません。デスクトップで Build & Test を行う場合は、先に `OpenFlight` の Ignore VR Check にチェックを入れます。`flightWhitelist` にコンテンツ ID が登録されているアバターを装着し、`ReevaluateFlight` を呼び出します（例えばボタンから呼び出します）。飛行が有効になり、ジャンプとダッシュで上下に移動し、移動キーで進行方向を操作できます。許可リストにないアバターに切り替えて再度 `ReevaluateFlight` を呼び出すと、飛行が無効になります。

## ソースコード [#source]

移植版のスクリプトは [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs)、[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs)、[`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs) です。
