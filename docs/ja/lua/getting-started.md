---
title: "Lua を始める"
description: "VSCode と LuaLS 拡張機能で ChilloutVR の Lua スクリプトを編集できるように、CCK プロジェクトを設定します。"
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR の Lua スクリプトはプレーンテキストファイルです。CCK が対応しているエディターは、`sumneko.lua`（LuaLS）拡張機能を入れた VSCode です。VSCode と拡張機能をインストールしたら、Unity の *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* をプロジェクトごとに一度実行してください。

## 必要なツールを用意する

1. Unity で動作する CCK プロジェクトを用意してください。
2. [Visual Studio Code](https://code.visualstudio.com/) と拡張機能の [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) をインストールしてください。

## プロジェクトを設定する

次の操作は、プロジェクトごとに一度行えば十分です。

1. VSCode のウィンドウをすべて閉じてください。設定ファイルを開いたままにしておくと、VSCode が上書きすることがあります。
2. Unity Editor で *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* を選択してください。

このメニュー項目を選ぶと、CCK の `LuaStubs/Common` フォルダーが `Lua.workspace.library` に追加されます。この設定はプロジェクトの `.vscode/settings.json` に書き込まれます。設定が有効な間はメニュー項目にチェックマークが表示され、もう一度選ぶと追加した項目が削除されます。設定後、CCK に拡張機能のページと Lua のドキュメントを開くかどうかを尋ねる画面が表示されます。

:::note
CCK 4.0.2 Preview.3 に同梱されている `LuaStubs/Common` フォルダーには、`config.json` と空の `library` フォルダーしかありません。そのため、LuaLS はフォルダーを参照できますが、API の定義はほとんど、またはまったく読み込まれません。使える API は [API リファレンス](/lua/api/)と[バインディング一覧](/lua/api/bindings/)で確認してください。
:::

## プロジェクトフォルダーを開く

VSCode で、`Assets` の親にあたるプロジェクトフォルダーを開いてください。個々の `*.lua` ファイルだけを開くと、LuaLS がワークスペース設定を読み込めず、入力補完や静的チェックが機能しません。

## スクリプトを作成する

Project ウィンドウでフォルダーを右クリックし、*Create* > *CVR Lua Script* を選択してください。CCK のテンプレートから、空の `Start()` と `Update()` が入ったファイルが作成されます。続けて[最初のスクリプト](/lua/hello-world/)に進んでください。
