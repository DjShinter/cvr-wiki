---
title: "Lua スクリプティング"
description: "ChilloutVR は改変した MoonSharp インタープリターを使い、CVRLuaClientBehaviour で割り当てた Lua スクリプトをアバター、プロップ、ワールド上で実行します。"
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR は [Lua](https://lua.org/about.html) の実行に、改変した [MoonSharp](https://moonsharp.org) インタープリターを使います。`CVRLuaClientBehaviour` を使ってアバター、プロップ、ワールドにスクリプトを割り当てると、そのコンテンツを読み込んだすべてのクライアントがスクリプトを実行します。

スクリプトが動作するのは、Steam で public-scripting（安定版のリリースに追従）または public-nightly に切り替えたプレイヤーのクライアントだけです。既定の public ブランチでは Lua も WASM も実行されません。

## スクリプトの機能 [#what-a-script-can-do]

スクリプトでは、`Start`、`Update`、衝突などの Unity 形式のイベントに加え、プレイヤーの参加、アバターの読み込み、インスタンスへの接続状態の変化といった CVR のゲームイベントも受け取れます。グローバル API（`PlayerAPI`、`AvatarAPI`、`InstancesAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`）のほか、データをローカルに保存する `Storage` や、`require(...)` で読み込む Unity と CCK の型のラッパーも利用できます。ラッパーのどのメンバーを使う場合も、[実行コンテキストと権限](/lua/api/context-and-permissions/)で説明する 4 つの軸に沿ってアクセスの可否が判定されます。

スクリプトの実行はクライアント側に限られ、プレイヤーごとに個別のコピーが動作します。現在のゲームビルドには、Lua 用のネットワークモジュールがありません。

名称は、ポルトガル語で「月」を意味する *Lua* と表記します。略称ではありません。

## 入門とリファレンス [#start-here]

| ページ | 内容 |
| --- | --- |
| [Lua のセットアップ](/lua/getting-started/) | CCK プロジェクトで VSCode を使えるように設定します。 |
| [最初のスクリプト](/lua/hello-world/) | 「Hello, world!」と出力するプロップを作成し、アップロードします。 |
| [API リファレンス](/lua/api/) | グローバル名、イベント、バインディング、権限を説明します。 |
| [セキュリティガイド](/lua/security/) | クライアント側のスクリプトで保護できる範囲を説明します。 |
| [AI を使ったスクリプト作成](/lua/ai-assisted-authoring/) | 言語モデルで、実際に使える API に沿ったスクリプトを書きます。 |

## サンプルとレシピ [#examples-and-recipes]

[サンプル](/lua/examples/)には、レイキャストやデータの永続化、実行時のメッシュ生成などを扱う完成したスクリプトを掲載しています。[レシピ](/lua/recipes/)では、よく使う処理を短いコード例で確認できます。ゲームのバージョンごとの API の変更は、[変更履歴](/lua/changelog/)にまとめています。
