---
title: "Lua の初期設定"
description: "VSCode と LuaLS 拡張機能で ChilloutVR の Lua スクリプトを編集するための CCK プロジェクトの設定です。"
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR の Lua スクリプトはプレーンテキストで記述します。CCK が対応する編集環境は、`sumneko.lua`（LuaLS）拡張機能を組み込んだ VSCode です。VSCode と拡張機能をインストールしたら、Unity の *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* をプロジェクトごとに一度実行します。

## 必要なツール [#install-the-tools]

1. Unity で動作する CCK プロジェクトを用意します。
2. [Visual Studio Code](https://code.visualstudio.com/) と [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 拡張機能をインストールします。

## プロジェクトの設定 [#configure-the-project]

この設定は、プロジェクトにつき一度だけ行います。

1. VSCode で開いている設定ファイルが上書きされることがあるため、すべての VSCode ウィンドウを閉じます。
2. Unity エディターで *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* を選択します。

この項目を選ぶと、CCK の `LuaStubs/Common` フォルダーが `Lua.workspace.library` の参照先として、プロジェクトの `.vscode/settings.json` に追加されます。設定が有効な間はメニュー項目にチェックマークが付き、もう一度選ぶと追加した参照先が削除されます。設定後、拡張機能のページと Lua のドキュメントを開くかどうか、CCK が確認します。

:::note
CCK 4.0.2 Preview.3 に同梱されている `LuaStubs/Common` の中身は、`config.json` と空の `library` フォルダーだけです。LuaLS から参照できるフォルダーが追加されても、API 定義はほとんど読み込まれず、まったく読み込まれない場合もあります。実際に使える API は [API リファレンス](/lua/api/)と[バインディング一覧](/lua/api/bindings/)で確認できます。
:::

## VSCode で開くフォルダー [#open-the-project-not-the-file]

VSCode では、`Assets` の親にあたるプロジェクトフォルダーを開きます。LuaLS はこのフォルダーからワークスペース設定を読み込むため、個々の `*.lua` ファイルだけを開くと、入力補完や静的チェックが機能しません。

## スクリプトの作成 [#create-a-script]

Project ウィンドウでフォルダーを右クリックし、*Create* > *CVR Lua Script* を選択します。CCK のテンプレートから、空の `Start()` と `Update()` が入ったファイルが作成されます。ファイルを作成したら、[最初のスクリプト](/lua/hello-world/)の手順に進みます。
