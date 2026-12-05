---
title: "ゲームログ"
description: "ChilloutVR のログの保存先、ゲームからの開き方、ログの見方を案内します。CCK でのビルド時に使う Unity のエディターログも扱います。"
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

アバターがブロックされた状態で表示されたり、ワールドを読み込めなかったり、スクリプトがうまく動かなかったりするときは、たいていゲームログに原因を調べる手がかりがあります。ChilloutVR はログをすべて Unity 標準のプレイヤーログ `Player.log` に書き込みます。誰かに調査を頼むと、まずこのファイルの提示を求められます。

## ログの保存先

ゲームは Unity の永続データの保存先に `Player.log` を書き込みます。ChilloutVR の場合、`AppData\LocalLow` にある `ChilloutVR\ChilloutVR` フォルダーです。

| 環境 | フォルダー |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（Proton） | ゲームをインストールした Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Windows では、`%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` をエクスプローラーのアドレスバーや「ファイル名を指定して実行」（Win+R）にそのまま貼り付けて開けます。

ゲームを起動するたびに新しい `Player.log` が作られ、前回のログは `Player-prev.log` に名前が変わります。再起動する前に必要なログを保存してください。すでに一度再起動している場合は `Player-prev.log` に目的のセッションが残っています。もう一度再起動すると、そのログは失われます。

## ゲームからログを開く

メインメニューを開き、「Settings」の「Support」で「Open Logs Folder」を押してください。Windows では、エクスプローラーが開き、`Player.log` が選択された状態になります。ファイルがまだない場合はフォルダーだけが開きます。Proton 環境では、デスクトップのファイルマネージャーの代わりに Wine のエクスプローラーが起動するので、上の表にあるフォルダーを直接開くほうが早いです。

## ログの見方

冒頭には、ゲームのバージョン、実行中の Steam ブランチとビルド ID、起動時に使われたデータのパスが記録されます。一般公開ブランチと、public-nightly のように自分で参加を選ぶブランチでは動作が異なることが多いため、問題を報告するときはこれらの情報も添えてください。

ゲームのロガーが出力した行には、たとえば `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` のように、日時と出力元のメソッドが記録されます。Unity が直接出力した行には日時がなく、その後にスタックトレースが数行続くことがよくあります。まず確認するのはエラーと例外です。ファイル内で `Exception` や `Error` を検索するとすぐに見つかります。

特定の情報を探すときは、次の文字列で検索できます。

| 検索する文字列 | 確認できる内容 |
| --- | --- |
| `[AssetFilter]` | 読み込み時のコンテンツ検査です。アバター、プロップ、ワールドのフィルタリング開始（`AF0000`）、所要時間（`AF0002`）、削除できなかったコンポーネント（`AF0004`）、古いコンテンツのシェーダーを可能な範囲で復旧する処理（`AF0010`）が記録されます。 |
| `[Lua]` | Lua スクリプトの出力やエラーに続いて、スクリプトが付いているオブジェクトのパスとスクリプト名が記録されます。 |
| `threw` | WASM のホスト関数がスクリプト内で例外を発生させたことを示します。詳しくは[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)を参照してください。 |

WASM スクリプトの `Debug.Log`、`Debug.LogWarning`、`Debug.LogError` も、Lua スクリプトの `print` も、同じファイルに出力されます。WASM の出力には識別用のタグが付かないので、メッセージの先頭に `[Door]` のような検索しやすい文字列を付けてください。

## ログを共有する

ログはプレーンテキストなので、任意のテキストエディターで開けます。バグ報告やサポートへの投稿にもそのまま添付できます。ユーザー名、読み込んだワールドやコンテンツの ID、Windows のユーザーフォルダーのパスが含まれることがあるため、公開の場に投稿する前に中身を確認してください。

## Unity のエディターログ（CCK でのビルド） [#the-unity-editor-log-cck-builds]

CCK でビルドやアップロードをしている最中に起きた問題は、`Player.log` には記録されません。Unity の Console に表示され、エディターログにも書き込まれます。

| 環境 | エディターログ |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

プレイヤーログと同じように、Unity は前回のセッションのログを同じフォルダーに `Editor-prev.log` として残します。エディターがクラッシュしたときは、Console に表示される前に終了した場合でも、エディターログでクラッシュの詳細を確認できます。

## 関連ページ

Linux でよく起きる Proton の問題については、[Linux での ChilloutVR](/linux/)を参照してください。スクリプトの問題については、[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)で WASM のビルドからゲーム内の実行までのエラーを扱っています。Lua については[Lua セクション](/lua/)を参照してください。
