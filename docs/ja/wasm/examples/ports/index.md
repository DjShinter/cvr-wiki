---
title: UdonSharp からの移植
description: VRChat コミュニティの UdonSharp パッケージを CVR WASM スクリプティングに移植した 5 つの例を、引き継いだ実装と変更が必要だった箇所の解説とともに紹介します。
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

VRChat コミュニティの UdonSharp パッケージを CVR WASM に移植した 5 つの例です。各移植例にはソースコードと、引き継げた部分や変更が必要だった部分の解説があります。UdonSharp から移行する場合は、最初に [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/)で API の対応を確認し、各ページで実際の実装方法を参照します。

## 短いコード例 [#snippets]

パッケージ全体ではなく、短い処理を手早く移植したい場合は、[UdonSharp のコード例の移植](/wasm/examples/ports/snippets/)を参照します。立方体の回転、テレポート、プレイヤーの取得、ビヘイビアー間の通信など、VRChat のドキュメントにある 6 つの短いコード例と、対応する CVR WASM 版を並べて確認できます。

## パッケージ一覧 [#the-packages]

| パッケージ | 主な機能 | 移植状況 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | アバターに合わせて自動調整する椅子 | 一部移植：ステーションを廃止し、ボーンに基づく計算を身長による調整に変更 |
| [OpenFlight](/wasm/examples/ports/openflight/) | 羽ばたきを検出する翼による飛行 | 中核部分のみ：羽ばたきによる飛行には手のトラッキングが必要 |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 壁をつかんで登る | 一部移植：手の Transform を視点で近似 |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | ほかのプレイヤーをつかんで移動させる | 実装を変更：CVR では明示的なメッセージ送信で処理 |
| [UdonChat](/wasm/examples/ports/udonchat/) | キーボード付きのワールド内チャット | コントローラー部分のみ：キーボード UI の実装は応用課題 |

## パッケージ共通の移植上の制約 [#what-doesnt-translate-regardless-of-package]

Udon の機能には CVR WASM に直接対応するものがない場合があります。それらに依存するパッケージを移植するには、単純な文字列の置換ではなく実装そのものを変更する必要があります。

| Udon の機能 | CVR WASM での実装方法 |
| --- | --- |
| VRChat のステーション | WASM にはステーション API がありません。CVR Interactable に Sit At Position アクションを追加し、On Enter Seat と On Exit Seat の各イベントをスクリプトの `[ExternallyVisible]` メソッドに接続します。 |
| 手の Transform とトラッキングデータ | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` に相当する API はありません。`Player.GetViewPoint()` で取得する頭の視点を代用するか、`CVRInput` の軸入力で移動を制御します。 |
| ボーンの位置 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` に相当する API はありません。`Player.GetCurrentHeight()` のスカラー値を使うか、その機能を省きます。 |
| `UdonSynced` フィールド | WASM ではすべての同期を明示的に実装します。`Networking.SendMessage` と `Networking.OnReceiveMessage` に置き換え、`BufferWriter` / `BufferReader` でデータをまとめます。 |
| `OnDeserialization` / `RequestSerialization` | 相当する API はありません。状態が変化するたびに再配信します。 |
| VRChat のダウンロード用 API | 文字列や画像をダウンロードする機能はありません。ワールド権限に HTTPS Requests（`HttpApiAllowed` と `HttpAllowedDomains`）がありますが、現行の CCK モジュールにはスクリプトからリクエストを送る API がありません。 |

対応表の全体は、API の対応表のページで確認できます。

## 移植版の導入手順 [#running-the-ports]

移植版のソースコードはすべて `/assets/examples/ports/<package>/` 以下で公開しています。パッケージのスクリプトを Unity プロジェクトの `Assets/` フォルダーに配置し、各パッケージのページに従ってフィールドを設定します。 5 つともワールド用です。

CCK のビルダーで Build & Test を実行すると、ローカルクライアントにワールドが読み込まれます。OpenFlight と HnFClimbing はこれだけで動作を確認できます。AAChair、PlayerPicker、UdonChat はプレイヤー間でメッセージを送信するため、ワールドをアップロードして同じインスタンスに 2 つ目のクライアント（別のプレイヤーまたは別アカウント）で参加し、確認します。確認する項目は各ページに記載しています。
