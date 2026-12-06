---
title: サンプル
description: ログ出力からネットワークでの状態共有までを段階的に学ぶ 6 つの WASM サンプルに加え、アバター、プロップ、ワールドのコンテキスト別サンプルと UdonSharp の移植例を収録しています。
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

CVR WASM スクリプトでよく使う実装を、基本的なログ出力からネットワークでの状態共有まで、単体で動く 6 つのサンプルで紹介します。アバター、プロップ、ワールドのコンテキスト別にもサンプルを用意しており、VRChat から移行するクリエイターは [UdonSharp の移植例](/wasm/examples/ports/)も参照できます。いずれも対象は CCK 4.0.3-Preview.2-WASM です。

## サンプルの導入手順 [#how-to-use]

1. `CVR.CCK.Wasm` パッケージを導入済みの Unity プロジェクトで、コンテンツのルート（ワールドまたはプロップのルート）に `CCKWasmProjectDescriptor` を追加します。
2. 使用するサンプルの `.cs` ファイルを、Unity プロジェクトの `Assets/` フォルダーにコピーします。
3. 対象のコンテンツ内にあるゲームオブジェクトにコンポーネントを追加するか、プロジェクトディスクリプターの `includedScripts` リストにスクリプトを登録します。
4. Inspector でシリアライズ対象の参照先を設定し、TMP テキスト、ボタン、Transform、チェックポイントの配列などを割り当てます。
5. CCK からビルドします。対象のスクリプトはすべて、コンテンツごとに 1 つのモジュールにまとめてコンパイルされ、実行時にバインドされます。

## サンプル一覧 [#the-examples]

前のサンプルで扱った内容に少しずつ機能を加えていく構成なので、WASM スクリプトが初めてなら一覧の順に進めると理解しやすくなります。

| 番号 | サンプル | コンテキスト | 内容 |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | ワールド、プロップ | `Start`、`Update`、`OnDestroy`、`Debug.Log`、`Time.time`、`[WasmSerialized]` |
| 02 | [クリックカウンター](/wasm/examples/02-click-counter/) | ワールド | `Button.onClick` の参照先の付け替え、`[ExternallyVisible]`、`TextMeshProUGUI` |
| 03 | [時間に合わせて動くアニメーター](/wasm/examples/03-timed-animator/) | ワールド、プロップ | `Update` による Transform のアニメーション、実行中に動きを制御するメソッド、`Self` スコープへの書き込み |
| 04 | [周回レースシステム](/wasm/examples/04-racing-system/) | ワールド | 複数スクリプトの構成、`OnPlayerTriggerEnter`、`LocalPlayer.PlayerObject`、周回の判定、HUD |
| 05 | [ファイルストレージを使ったメモ帳](/wasm/examples/05-file-storage-notepad/) | ワールド | `WorldPermissions.Request`、`FileStorage`、`TMP_InputField`、権限を得られない場合の動作 |
| 06 | [ネットワーク同期カウンター](/wasm/examples/06-networked-counter/) | ワールド | `Networking.SendMessage` と `OnReceiveMessage`、`BufferWriter` と `BufferReader`、ネットワーク ID が最小のプレイヤーへの更新権限の付与、`OnPlayerJoined` と `OnPlayerLeft` による同期と引き継ぎ |

## コンテキスト別サンプル [#context-packs]

短めのスクリプトを、実行先のコンテンツ種別ごとにまとめています。[アバター](/wasm/examples/avatar/)、[プロップ](/wasm/examples/prop/)、[ワールド](/wasm/examples/world/)から、用途に合うサンプルを参照できます。

## UdonSharp からの移植 [#udonsharp-ports]

VRChat のプロジェクトを移行する際は、[移植例の一覧](/wasm/examples/ports/)で、コミュニティ製のパッケージ 5 つ（AAChair、OpenFlight、HnFClimbing、PlayerPicker、UdonChat）と[VRChat のドキュメントにある 6 つのコード例](/wasm/examples/ports/snippets/)の CVR WASM 版を確認できます。各移植例では、元の実装を引き継げる箇所と、変更が必要な箇所も説明しています。

## ビルド前の確認 [#before-you-build]

ビルドする前に、`CVR.CCK.Wasm` パッケージがインポートされていることを確認します。ビルドツールは初回のビルド時にダウンロードされ、`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` にキャッシュされるため、2 回目以降は短時間でビルドできます。

バインディングはプロップ用とワールド用に分かれ、アバターにはプロップ用が適用されます。ワールド用には `FileStorage`、`WorldPermissions`、`WorldSettings`、`World` に加えて、ワールド専用の Unity の型（`Graphics`、`ComputeShader`、`Input` など）が含まれます。プロップやアバターのモジュールからワールド専用の API を呼び出すと、空のスタブが代わりに呼ばれ、処理を行わずに既定値を返します。さらに、現行のゲームビルドのアバターでは、アクセスチェックを行うメンバーがすべて例外をスローするため、ほとんどの Unity API を呼び出せません。利用できる API の詳細は[アバターコンテキストのサンプル](/wasm/examples/avatar/)で確認できます。

どのサンプルにも[権限](/wasm/permissions/)の規則が適用されます。スクリプトが書き込めるのは、そのスクリプトが属するコンテンツ内に限られ、呼び出しによっては特定のオーナーコンテキストも必要です。

## 関連ページ [#related]

作業全体の流れは [WASM スクリプトの作成](/wasm/authoring/)、ビルド時に検出するメソッド名は[イベント](/wasm/events/)にまとまっています。各サンプルで使用する型の参照先は [API リファレンス](/wasm/api/)で確認できます。
