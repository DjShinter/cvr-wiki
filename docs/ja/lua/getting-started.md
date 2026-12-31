---
title: "Lua の初期設定"
description: "VSCode と LuaLS 拡張機能で ChilloutVR の Lua スクリプトを編集できるように CCK プロジェクトを設定し、最初のスクリプトアセットを作成します。"
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

ChilloutVR の Lua スクリプトは Unity の外部で編集するプレーンテキストファイルです。CCK が対応する編集環境は、`sumneko.lua`（LuaLS）拡張機能を入れた VSCode です。両方をインストールしたら、プロジェクトごとに一度、Unity の *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* を実行します。

## 必要なツール [#install-the-tools]

Unity で使用できる CCK プロジェクトと、[Visual Studio Code](https://code.visualstudio.com/)、[sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 拡張機能が必要です。

ゲーム内でスクリプトの動作を確認するには、Steam で public-scripting または public-nightly ブランチを選択する必要があります。既定のブランチではスクリプトが動作しません。

## プロジェクトの設定 [#configure-the-project]

設定はプロジェクトにつき一度だけ行います。

1. VSCode で開いている設定ファイルが上書きされることがあるため、すべての VSCode ウィンドウを閉じます。
2. Unity エディターで *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* を実行します。

このメニュー項目を選択すると、プロジェクトの `.vscode/settings.json` にある `Lua.workspace.library` に CCK の `LuaStubs/Common` フォルダーが追加されます。設定が有効な間はメニューにチェックマークが付き、再度実行すると追加した項目が削除されます。設定が終わると、CCK から拡張機能のページと Lua のドキュメントを開けます。

:::note
CCK 4.0.3 Preview.2 に同梱される `LuaStubs/Common` フォルダーには、`config.json` と空の `library` フォルダーしかありません。LuaLS はフォルダーを参照できますが、API 定義がないため、ゲームの API に関する入力補完は機能しません。実際に利用できる API は [API リファレンス](/lua/api/) と [バインディング一覧](/lua/api/bindings/) で確認します。
:::

## VSCode で開くフォルダー [#open-the-project-not-the-file]

VSCode では個々の `*.lua` ファイルを開く代わりに、`Assets` の親であるプロジェクトフォルダーを開きます。LuaLS はこのフォルダーからワークスペース設定を読み取るため、設定が読み込まれなければ入力補完と静的チェックが機能しません。

## スクリプトの作成 [#create-a-script]

Project ウィンドウでフォルダーを右クリックし、*Create* > *CVR Lua Script* を選択します。CCK のテンプレートから空の `Start()` と `Update()` 関数を含むファイルが作成されます。名前を変更するまでは `NewLuaScript.lua` という名前になります。このファイルを `CVR Lua ClientBehaviour` コンポーネントの Script Asset フィールドにドラッグ＆ドロップします。このフィールドに設定できるのは `.lua` ファイルだけです。

Unity はファイルをインポートする際、スクリプトのテキストをアセットに保存し、アップロードにはそのテキストが使われます。VSCode でスクリプトを編集したあと、ビルド前に Unity に戻り、変更を読み込ませます。コンポーネントの Inspector には現在読み込まれているテキストが表示されるので、反映されたかをすぐ確認できます。

続いて [最初のスクリプト](/lua/hello-world/) に進みます。
