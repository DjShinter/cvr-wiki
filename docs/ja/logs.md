---
title: "ゲームログ"
description: "ChilloutVR のゲームログの保存先とゲーム内メニューからの開き方、記録される情報の見方、CCK でのビルド時に参照する Unity のエディターログを解説します。"
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

アバターがブロック表示になる、ワールドを読み込めない、スクリプトが意図どおりに動かないといった問題は、多くの場合、ゲームログから原因を調べられます。ChilloutVR はログをすべて Unity 標準のプレイヤーログである `Player.log` に書き込むため、調査を依頼すると、まずこのファイルの共有を求められます。

## ログの保存先 [#where-the-log-is]

ゲームは `Player.log` を Unity の永続データの保存先に書き込みます。ChilloutVR では、`AppData\LocalLow` の下にある `ChilloutVR\ChilloutVR` フォルダーがその保存先です。

| 環境 | フォルダー |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（Proton） | ゲームをインストールした Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Windows では、`%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` をエクスプローラーのアドレスバーか、「ファイル名を指定して実行」（Win+R）の入力欄にそのまま貼り付けると、保存先を開けます。

ゲームは起動するたびに、新しい `Player.log` を作成し、前回のログのファイル名を `Player-prev.log` に変更します。必要なログはゲームを再起動する前に保存します。すでに一度再起動した場合は `Player-prev.log` に該当するセッションの記録が残っていますが、二度目の再起動で失われます。

## ゲーム内メニューからのログの開き方 [#opening-it-from-the-game]

メインメニューの「Settings」を開き、「Support」カテゴリーで「Open Logs Folder」を押します。Windows ではエクスプローラーが開き、`Player.log` が選択された状態になります。ファイルがまだ作成されていない場合は、フォルダーだけが開きます。Proton 環境では Wine のエクスプローラーが起動するため、デスクトップのファイルマネージャーで上の表にあるフォルダーを直接開くほうが手早く確認できます。

## ログの見方 [#what-is-in-it]

ログの冒頭には、ゲームのバージョン、Steam ブランチとビルド ID、ゲームが起動時に使ったデータのパスが記録されます。一般公開ブランチと、public-nightly のように明示的に参加するブランチとでは動作が異なることが多いため、問題を報告する際は、これらの情報も添えます。

ゲーム自身が出力した行には、`2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` のように、日時と出力元のメソッドが記録されます。Unity が直接出力した行には日時が付かず、多くの場合、その後に数行のスタックトレースが続きます。まずエラーと例外を確認するため、ファイル内で `Exception` や `Error` を検索すると、該当する行をすぐに見つけられます。

出力元や処理の種類からログを絞り込むには、次の文字列を検索します。

| 検索する文字列 | 確認できる内容 |
| --- | --- |
| `[AssetFilter]` | 読み込み時のコンテンツ検査です。アバター、プロップ、ワールドのフィルタリング開始（`AF0000`）、所要時間（`AF0002`）、削除できなかったコンポーネント（`AF0004`）、古いコンテンツのシェーダーを可能な範囲で復旧する処理（`AF0010`）が記録されます。 |
| `[Lua]` | Lua スクリプトの出力やエラーに続いて、スクリプトが付いているオブジェクトのパスとスクリプト名が記録されます。 |
| `threw` | WASM のホスト関数がスクリプト内で例外を発生させたことを示します。詳しくは[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)を参照してください。 |

WASM スクリプトの `Debug.Log`、`Debug.LogWarning`、`Debug.LogError` と、Lua スクリプトの `print` は、いずれも同じプレイヤーログに出力されます。WASM の出力には専用のタグが付かないため、メッセージの先頭に `[Door]` のような文字列を付けておくと、あとから検索できます。

## ログの共有 [#sharing-a-log]

ログはプレーンテキストなので、任意のテキストエディターで開けるほか、不具合報告やサポートへの投稿にもそのまま添付できます。ユーザー名、読み込んだワールドやコンテンツの ID、Windows のユーザーフォルダーのパスが含まれることがあるため、誰でも閲覧できる場所に投稿する前に、ログの内容に一通り目を通します。

## Unity のエディターログ（CCK でのビルド） [#the-unity-editor-log-cck-builds]

CCK でのビルドやアップロード中に発生した問題は Unity の Console に表示され、Unity のエディターログにも記録されます。ゲームの `Player.log` には記録されません。

| 環境 | エディターログ |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

プレイヤーログと同様に、Unity は前回のセッションのログを `Editor-prev.log` として同じフォルダーに保存します。Unity エディターがクラッシュした場合は、Console には表示されないクラッシュの詳細もエディターログで確認できます。

## 関連ページ [#related]

Proton でよく起きる問題の対処法は、[Linux での ChilloutVR](/linux/)にまとめています。WASM スクリプトのビルドからゲーム内での実行までに起きるエラーは[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)で扱います。Lua でのスクリプト作成については、[Lua スクリプティング](/lua/)を参照します。
