---
title: "ゲームログ"
description: "ChilloutVR のログファイル（Player.log）の保存先、ゲーム内からの開き方、記録される内容と、CCK でのビルド時に確認する Unity のエディターログを解説します。"
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

ゲーム内でアバターがブロックされたり、ワールドを読み込めなかったり、スクリプトが意図した動作をしなかったりする場合、たいていはログが原因究明の手がかりになります。ChilloutVR はすべてのログを Unity 標準のプレイヤーログである `Player.log` に記録します。問題の解決を相談するときも、まずこのファイルを求められます。

## ログの保存先 [#where-the-log-is]

ゲームは Unity の永続データの保存先に `Player.log` を書き込みます。ChilloutVR の場合、保存先は `ChilloutVR\ChilloutVR` フォルダーで、`AppData\LocalLow` の下にあります。

| 環境 | フォルダー |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（Proton） | ゲームが入っている Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Windows では、エクスプローラーのアドレスバー、または「ファイル名を指定して実行」（Win+R）に `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` を直接貼り付けると、ログの保存先を開けます。

ゲームを起動するたびに新しい `Player.log` が作られ、前回のログは `Player-prev.log` にリネームされます。ゲームを再起動する前にログを確保します。一度再起動してしまった場合は `Player-prev.log` に目的のセッションのログが残っていますが、もう一度再起動すると失われます。

## ゲーム内からの開き方 [#opening-it-from-the-game]

メインメニューを開き、Settings の Support カテゴリーにある「Open Logs Folder」を押します。Windows ではエクスプローラーが開き、`Player.log` が選択された状態になります（まだファイルがない場合はフォルダーだけが開きます）。Proton ではこのボタンを押すと Wine のエクスプローラーが起動するので、上の表にあるフォルダーをデスクトップのファイルマネージャーから開くほうが早く確認できます。

## ログの記録内容 [#what-is-in-it]

冒頭にはゲームのバージョン、実行中の Steam ブランチとビルド ID、起動時のデータのパスが記録されています。一般公開ブランチと public-nightly などの任意参加のブランチでは挙動が異なることが多いため、不具合を報告するときはこれらの情報も添えます。

ゲーム独自のログ出力には、`2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` のように、日時と出力元のメソッドが記録されます。Unity から直接出力された行には日時がなく、数行のスタックトレースが続くことがよくあります。まず調べるべきなのはエラーと例外です。ファイル内で `Exception` や `Error` を検索すると、すぐに該当する行を探せます。

特定の処理について調べるときは、次の文字列が役立ちます。

| 検索する文字列 | 記録内容 |
| --- | --- |
| `[AssetFilter]` | コンテンツの読み込み時の検査です。アバター、プロップ、ワールドのフィルタリング開始（`AF0000`）、所要時間（`AF0002`）、除去できなかったコンポーネント（`AF0004`）が記録されます。 |
| `[Lua]` | Lua スクリプトの出力やエラーと、それに続くスクリプトの配置先オブジェクトのパス、スクリプト名です。 |
| `threw` | WASM のホスト関数がスクリプト内で例外を発生させたことを示します。詳しい見方は[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)で確認できます。 |

WASM スクリプトの `Debug.Log`、`Debug.LogWarning`、`Debug.LogError` と Lua スクリプトの `print` は、いずれも同じファイルに出力されます。WASM の出力には専用のタグが付かないので、`[Door]` など、検索の目印になる文字列をメッセージの先頭に付けておきます。

## ログの共有 [#sharing-a-log]

ログはプレーンテキストなので、どのテキストエディターでも開けます。不具合報告やサポートへの投稿にもそのまま添付できます。ユーザー名、読み込んだワールドやコンテンツの ID、Windows のユーザーフォルダーのパスが含まれる場合があるので、公開の場に投稿する前に内容をざっと確認します。

## Unity のエディターログ（CCK でのビルド） [#the-unity-editor-log-cck-builds]

CCK でビルドやアップロードをする際の問題は `Player.log` には記録されません。Unity の Console に表示されるほか、エディターログにも記録されます。

| 環境 | エディターログ |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

プレイヤーログと同じく、Unity は直前のセッションのログを同じ場所に `Editor-prev.log` として残します。エディターがクラッシュしたときに Console では確認できなかった詳細も、エディターログに記録されます。

## 関連ページ [#related]

Linux でよく起きる Proton の問題は [Linux での ChilloutVR](/linux/) で対処法を確認できます。スクリプトに関する問題は、[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)で WASM のビルド時からゲーム内での実行時までのエラーを解説しています。Lua によるスクリプト作成については [Lua スクリプティング](/lua/) を参照します。
