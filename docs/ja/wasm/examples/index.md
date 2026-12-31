---
title: サンプル
description: 基本的なログ出力からネットワークでの状態共有までを段階的に学べる 6 つの WASM サンプルと、アバター、プロップ、ワールドのコンテキスト別サンプル、UdonSharp の移植例を紹介します。
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

CVR WASM スクリプトによくある実装を、ログを出力するだけの処理からインスタンス内の全員で状態を共有する処理まで、 6 つの完全なスクリプトで紹介します。アバター、プロップ、ワールドのコンテキスト別サンプルもあり、VRChat から移行するクリエイター向けには [UdonSharp の移植例](/wasm/examples/ports/)を用意しています。すべてのサンプルは CCK 4.0.3-Preview.2-WASM を対象としており、ゲームビルド public-scripting 27800895 で確認済みです。

## サンプルの導入手順 [#how-to-use-an-example]

1. Unity プロジェクトに `CVR.CCK.Wasm` パッケージを含む CCK をインポートします。
2. サンプルのスクリプトをプロジェクトの `Assets/` フォルダーにコピーします。すべてのスクリプトは `/assets/examples/` 以下でも公開しており、各ページのリンクからダウンロードできます。
3. 各ページのシーンの設定に従って、ワールド、プロップまたはアバター内の GameObject にコンポーネントを追加します。
4. Inspector のフィールド（ラベル、ボタン、Transform、チェックポイントの配列）を設定し、ボタンがある場合はスクリプトのメソッドに接続します。
5. CCK でビルドし、各ページの動作確認の節に従ってゲーム内で確認します。

これらのサンプルに `CCK Wasm Project Descriptor` は不要です。ビルド時に CCK がコンテンツ内のすべての `WasmBehaviour` を 1 つのモジュールにコンパイルします。追加のスクリプトファイルをコンパイルする場合、プロジェクトの定義を設定する場合、または Enable Debugging や Enable Reflection を有効にする場合に限り、コンテンツのルートに Descriptor を追加します。

## サンプル一覧 [#the-examples]

前のサンプルに少しずつ機能を加える構成になっているため、WASM スクリプティングを初めて使う場合は順番に進めると理解しやすくなります。

| # | サンプル | コンテンツの種類 | 学べる内容 |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | ワールド、プロップ | `Start`、`Update`、`OnDestroy`、`Debug.Log`、`Time.time`、`[WasmSerialized]` |
| 02 | [クリックカウンター](/wasm/examples/02-click-counter/) | ワールド | UI ボタンからのスクリプトメソッドの呼び出し、`[ExternallyVisible]`、`TextMeshProUGUI` |
| 03 | [時間に応じた往復アニメーション](/wasm/examples/03-timed-animator/) | ワールド、プロップ | `Update` による Transform のアニメーション、ボタンから呼び出せるメソッド、スクリプトが属するコンテンツ内のオブジェクトの書き換え |
| 04 | [周回レースシステム](/wasm/examples/04-racing-system/) | ワールド | 2 つのスクリプトの連携、`OnPlayerTriggerEnter`、`LocalPlayer.PlayerObject`、周回判定、HUD |
| 05 | [ファイルストレージに保存するメモ帳](/wasm/examples/05-file-storage-notepad/) | ワールド | `WorldPermissions.Request`、`FileStorage`、`TMP_InputField`、プレイヤーが許可しなくても処理を継続する方法 |
| 06 | [ネットワーク同期カウンター](/wasm/examples/06-networked-counter/) | ワールド | `Networking.SendMessage` と `OnReceiveMessage`、`BufferWriter` と `BufferReader`、ネットワーク ID が最小のプレイヤーへの更新権限の付与、`OnPlayerJoined` と `OnPlayerLeft` での引き継ぎ |

## コンテキスト別サンプル [#context-packs]

コンテキスト別サンプルは、動作するコンテンツの種類ごとにまとめた短いスクリプトです。[アバター](/wasm/examples/avatar/)、[プロップ](/wasm/examples/prop/)、[ワールド](/wasm/examples/world/)に分かれています。

## UdonSharp からの移植 [#udonsharp-ports]

VRChat からプロジェクトを移行する場合は、[移植例の一覧](/wasm/examples/ports/)を参照します。コミュニティの 5 つのパッケージ（AAChair、OpenFlight、HnFClimbing、PlayerPicker、UdonChat）と [VRChat のドキュメントにある 6 つのコード例](/wasm/examples/ports/snippets/)を CVR WASM に移植し、引き継げる部分と引き継げない部分を説明しています。

## ビルド前の確認 [#before-you-build]

そのマシンでの初回ビルドではビルドツールを `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` にダウンロードするため、時間がかかります。次回以降はそのツールを再利用します。

スクリプトから呼び出せる機能は実行するコンテンツによって異なり、ワールドスクリプトで最も多くの機能を利用できます。`FileStorage`、`WorldPermissions`、`WorldSettings`、`World`、オブジェクトの生成（`Instantiate`、`AddComponent`、`new GameObject()`、`new Material()`）、`Graphics`、`ComputeShader`、`Input` などのワールド専用の Unity の型は、ワールドでしか利用できません。プロップやアバターでもコンパイルは通りますが、何も処理せずに既定値を返すため、バグに気付きにくくなる場合があります。現行のゲームビルドではアバターにさらに厳しい制約があります。詳細は[アバターコンテキストのサンプル](/wasm/examples/avatar/)を参照します。

書き込めるのはスクリプトが属するコンテンツ内のオブジェクトだけです。ワールドスクリプトならワールドのシーン内、プロップスクリプトなら同じプロップの階層内のオブジェクトを変更できます。それ以外のオブジェクトを変更しようとすると、理由を示す例外が発生します。詳細は[権限とアクセス制御](/wasm/permissions/)を参照します。

## 動作確認 [#testing]

CCK のビルダーで Build & Test を実行すると、ワールドやアバターがビルドされ、そのマシンの ChilloutVR で開きます。ゲームが起動していなければ自動で起動します。ほとんどのサンプルはこの方法で手早く確認できます。ただし、現行のゲームビルドでは Build & Test でプロップをスポーンできません（ChilloutVR に "Loading local test prop" と表示されるものの何も出現しません）。プロップをアップロードしてスポーンします。ネットワーク通信のサンプルには同じインスタンスにいる 2 つ目のクライアント（別のプレイヤーまたは別アカウント）が必要なので、アップロードして両方のクライアントで同じインスタンスに参加します。プロップの場合、 2 人目のプレイヤーがスポーンしたプレイヤーのフレンドであるか、プロップの Scripts フィルターを Show に設定していないと、 2 つ目のクライアントでスクリプトが実行されません。`Debug.Log` の出力とスクリプトの例外はゲームログに記録されます。ログの場所は[ゲームログ](/logs/)で確認できます。

## 関連ページ [#related]

[WASM スクリプトの作成](/wasm/authoring/)では作成の流れを、[イベント](/wasm/events/)ではスクリプトで定義できるメソッド名を、[API リファレンス](/wasm/api/)では各サンプルで使う型の参照先を確認できます。
