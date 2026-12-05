---
title: サンプル
description: ログ出力からネットワークでの状態同期までを段階的に学べる６つの WASM サンプルと、アバター、プロップ、ワールドのコンテキスト別サンプル、UdonSharp の移植例を紹介します。
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

単純なログ出力からネットワークでの状態同期まで、CVR WASM スクリプトでよく使う実装を、単体で動く６つのサンプルで紹介します。アバター、プロップ、ワールドのコンテキスト別サンプルと、VRChat から移行するクリエイター向けの [UdonSharp の移植例](/wasm/examples/ports/)もあります。サンプルはすべて CCK 4.0.3-Preview.2-WASM が対象です。

## 使い方

1. `CVR.CCK.Wasm` パッケージを導入した Unity プロジェクトで、コンテンツのルート（ワールドまたはプロップのルート）に `CCKWasmProjectDescriptor` を追加してください。
2. サンプルの `.cs` ファイルをプロジェクトの `Assets/` フォルダーにコピーしてください。
3. コンテンツ内のゲームオブジェクトにコンポーネントを追加するか、ディスクリプターの `includedScripts` リストにスクリプトを登録してください。
4. Inspector で、シリアライズされる参照（TMP テキスト、ボタン、Transform、チェックポイントの配列）を割り当ててください。
5. CCK でビルドしてください。登録したスクリプトがコンテンツごとに１つのモジュールにコンパイルされ、実行時にバインドされます。

## サンプル一覧

各サンプルは前のサンプルで扱った内容を少しずつ発展させています。WASM スクリプトを初めて書くなら、上から順に試してください。

| 番号 | サンプル | コンテキスト | 内容 |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | ワールド、プロップ | `Start`、`Update`、`OnDestroy`、`Debug.Log`、`Time.time`、`[WasmSerialized]` |
| 02 | [クリックカウンター](/wasm/examples/02-click-counter/) | ワールド | `Button.onClick` の参照先の付け替え、`[ExternallyVisible]`、`TextMeshProUGUI` |
| 03 | [時間に合わせて動くアニメーター](/wasm/examples/03-timed-animator/) | ワールド、プロップ | `Update` による Transform のアニメーション、実行中に動きを制御するメソッド、`Self` スコープへの書き込み |
| 04 | [周回レースシステム](/wasm/examples/04-racing-system/) | ワールド | 複数スクリプトの構成、`OnPlayerTriggerEnter`、`LocalPlayer.PlayerObject`、周回の判定、HUD |
| 05 | [ファイルストレージを使ったメモ帳](/wasm/examples/05-file-storage-notepad/) | ワールド | `WorldPermissions.Request`、`FileStorage`、`TMP_InputField`、権限を得られない場合の動作 |
| 06 | [ネットワーク同期カウンター](/wasm/examples/06-networked-counter/) | ワールド | `Networking.SendMessage` と `OnReceiveMessage`、`BufferWriter` と `BufferReader`、ネットワーク ID が最小のプレイヤーへの更新権限の付与、`OnPlayerJoined` と `OnPlayerLeft` による同期と引き継ぎ |

## コンテキスト別サンプル

短めのサンプルを、実行するコンテンツ種別ごとにまとめています。[アバター](/wasm/examples/avatar/)、[プロップ](/wasm/examples/prop/)、[ワールド](/wasm/examples/world/)から選んでください。

## UdonSharp からの移植

VRChat からプロジェクトを移行する場合は、[移植例の一覧](/wasm/examples/ports/)を参照してください。コミュニティ製の５つのパッケージ（AAChair、OpenFlight、HnFClimbing、PlayerPicker、UdonChat）と、[VRChat のドキュメントにある６つのコード例](/wasm/examples/ports/snippets/)を CVR WASM に移植し、そのまま使える部分と変更が必要な部分を説明しています。

## ビルド前の確認

`CVR.CCK.Wasm` パッケージがインポートされていることを確認してください。初回のビルドでビルドツールをダウンロードし、`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` にキャッシュするため、２回目以降のビルドは短時間で済みます。

ワールドとプロップでは、使えるバインディングが異なります。アバターはプロップ用のバインディングを使います。ワールド用には `FileStorage`、`WorldPermissions`、`WorldSettings`、`World` と、ワールド専用の Unity の型（`Graphics`、`ComputeShader`、`Input` など）が加わります。プロップやアバターのモジュールでワールド専用の API を呼び出すと、何もせず既定値を返すスタブに置き換わります。さらに、現行のゲームビルドでは、アバターからアクセスチェックのあるメンバーを呼び出すとすべて例外をスローするため、Unity の呼び出しはほとんど失敗します。詳しくは[アバターコンテキストのサンプル](/wasm/examples/avatar/)を参照してください。

すべてのサンプルは[権限](/wasm/permissions/)の規則に従います。書き込み先は自分のコンテンツ内にある必要があり、呼び出しによっては特定のオーナーコンテキストも必要です。

## 関連ページ

基本の作業手順は [WASM スクリプトの作成](/wasm/authoring/)、ビルド時に検索されるメソッド名は[イベント](/wasm/events/)、各サンプルで使う型の探し方は [API リファレンス](/wasm/api/)を参照してください。
