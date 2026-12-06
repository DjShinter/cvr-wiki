---
title: UdonSharp からの移植
description: VRChat コミュニティの UdonSharp パッケージを CVR WASM に移植した 5 つの例を、元の実装を引き継いだ箇所と変更が必要だった箇所の解説とともに紹介します。
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

VRChat コミュニティで公開されている UdonSharp パッケージを CVR WASM に移植した 5 つの例です。各ページにはソースコードを掲載し、元の実装を引き継いだ箇所と、移植にあたって変更が必要だった箇所を説明しています。UdonSharp から移行する場合は、まず [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/)で API の対応を確認し、続いて各ページで実装例を参照します。

## 短いコード例 [#snippets]

短い処理だけを手早く書き換えたい場合は、[UdonSharp のコード例の移植](/wasm/examples/ports/snippets/)が参考になります。立方体の回転、テレポート、プレイヤーの取得、ビヘイビアー間の通信など、VRChat のドキュメントにある 6 つの短いコード例を、対応する CVR WASM 版と並べて確認できます。

## パッケージ一覧 [#the-packages]

| パッケージ | 主な機能 | 移植状況 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | アバターに合わせて自動調整する椅子 | 一部対応。ステーションを省き、ボーンの計算を身長に基づく調整に変更 |
| [OpenFlight](/wasm/examples/ports/openflight/) | 羽ばたきを検知して翼で飛ぶ機能 | 基本機能のみ。羽ばたきによる飛行にはハンドトラッキングが必要 |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 壁をつかんで登る機能 | 一部対応。手の Transform の代わりに視点を使用 |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | ほかのプレイヤーを持ち上げて移動させる機能 | 通信処理を変更。CVR では明示的にメッセージを送受信 |
| [UdonChat](/wasm/examples/ports/udonchat/) | キーボード付きのワールド内チャット | コントローラーのみ。キーボード UI は別途実装が必要 |

## パッケージ共通の移植上の制約 [#what-doesnt-translate-regardless-of-package]

Udon の機能に CVR WASM で直接対応するものがない場合、その機能に依存するパッケージは、API 名の置き換えだけでは移植できません。該当する処理の組み方から見直す必要があります。

| Udon の機能 | CVR WASM での対応 |
| --- | --- |
| VRChat のステーション | WASM にステーション API はありません。CCK の `CVRSeat` コンポーネントと、その UnityEvent の `onEnterSeat` と `onExitSeat` を使ってください。 |
| 手の Transform とトラッキングデータ | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` に対応する API はありません。`Player.GetViewPoint()` で取得した頭の視点で代用するか、`CVRInput` の入力軸で動作を制御してください。 |
| ボーンの位置 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` に対応する API はありません。`Player.GetCurrentHeight()` のスカラー値で代用するか、その機能を省いてください。 |
| `UdonSynced` フィールド | WASM の同期は、すべてスクリプトで明示的に行います。`Networking.SendMessage` と `Networking.OnReceiveMessage` に置き換え、`BufferWriter` と `BufferReader` でデータをバイト列に詰めて読み出してください。 |
| `OnDeserialization` と `RequestSerialization` | 対応する API はありません。状態が変わったときに再配信してください。 |
| VRChat のダウンロード用ヘルパー | CVR のワールド権限には、ユーザーの許可を必要とする HTTP フラグ（`HttpApiAllowed` と `HttpAllowedDomains`）があります。文字列や画像をダウンロードするコンポーネントはありません。 |

API の対応を網羅した一覧は、冒頭の対応表のページで確認できます。

## 移植版の導入手順 [#running-the-ports]

移植版のソースコードは、すべて `/assets/examples/ports/<package>/` にあります。必要な `.cs` ファイルを CVR WASM 用の Unity プロジェクトの `Assets/` フォルダーにコピーし、各パッケージのページに記載されているフィールドにゲームオブジェクトを割り当てます。
