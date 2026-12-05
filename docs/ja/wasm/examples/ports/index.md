---
title: UdonSharp からの移植
description: VRChat コミュニティの UdonSharp パッケージ５つを CVR WASM に移植し、そのまま使えた部分と変更が必要だった部分を説明します。
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

VRChat コミュニティの UdonSharp パッケージ５つを CVR WASM に移植したサンプルです。それぞれのソースコードと、そのまま移植できた部分や変更が必要だった部分を紹介します。UdonSharp から移行するなら、先に [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/)で API の対応を確認し、実際の組み方を各ページで確認してください。

## 短いコード例

パッケージ全体を移植する前に、短い処理の書き換え方を確認するなら、[UdonSharp のコード例の移植](/wasm/examples/ports/snippets/)を参照してください。立方体の回転、テレポート、プレイヤーの取得、ビヘイビアー間の通信など、VRChat のドキュメントにある６つのコード例と CVR WASM 版を見比べられます。

## パッケージ一覧

| パッケージ | 主な機能 | 移植状況 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | アバターに合わせて自動調整する椅子 | 一部対応。ステーションを省き、ボーンの計算を身長に基づく調整に変更 |
| [OpenFlight](/wasm/examples/ports/openflight/) | 羽ばたきを検知して翼で飛ぶ機能 | 基本機能のみ。羽ばたきによる飛行にはハンドトラッキングが必要 |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 壁をつかんで登る機能 | 一部対応。手の Transform の代わりに視点を使用 |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | ほかのプレイヤーを持ち上げて移動させる機能 | 通信処理を変更。CVR では明示的にメッセージを送受信 |
| [UdonChat](/wasm/examples/ports/udonchat/) | キーボード付きのワールド内チャット | コントローラーのみ。キーボード UI は別途実装が必要 |

## パッケージによらず置き換えが必要な機能

Udon の機能には、CVR WASM に直接対応するものがない場合があります。こうした機能に依存するパッケージでは、API 名の置き換えにとどまらず、処理の組み方から変える必要があります。

| Udon の機能 | CVR WASM での対応 |
| --- | --- |
| VRChat のステーション | WASM にステーション API はありません。CCK の `CVRSeat` コンポーネントと、その UnityEvent の `onEnterSeat` と `onExitSeat` を使ってください。 |
| 手の Transform とトラッキングデータ | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` に対応する API はありません。`Player.GetViewPoint()` で取得した頭の視点で代用するか、`CVRInput` の入力軸で動作を制御してください。 |
| ボーンの位置 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` に対応する API はありません。`Player.GetCurrentHeight()` のスカラー値で代用するか、その機能を省いてください。 |
| `UdonSynced` フィールド | WASM の同期は、すべてスクリプトで明示的に行います。`Networking.SendMessage` と `Networking.OnReceiveMessage` に置き換え、`BufferWriter` と `BufferReader` でデータをバイト列に詰めて読み出してください。 |
| `OnDeserialization` と `RequestSerialization` | 対応する API はありません。状態が変わったときに再配信してください。 |
| VRChat のダウンロード用ヘルパー | CVR のワールド権限には、ユーザーの許可を必要とする HTTP フラグ（`HttpApiAllowed` と `HttpAllowedDomains`）があります。文字列や画像をダウンロードするコンポーネントはありません。 |

対応の全体像は、上記の対応表を参照してください。

## 移植版の使い方

移植版のソースコードはすべて `/assets/examples/ports/<package>/` にあります。必要な `.cs` ファイルを CVR WASM 用の Unity プロジェクトの `Assets/` フォルダーに入れ、各パッケージのページに従ってゲームオブジェクトをフィールドに割り当ててください。
