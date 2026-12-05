---
title: "Lua スクリプティング"
description: "ChilloutVR は改変版の MoonSharp インタープリターを使い、CVRLuaClientBehaviour で設定した Lua スクリプトをアバター、プロップ、ワールドで実行します。"
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR は [Lua](https://lua.org/about.html) を、改変版の [MoonSharp](https://moonsharp.org) インタープリターで実行します。`CVRLuaClientBehaviour` コンポーネントでアバター、プロップ、ワールドにスクリプトを設定すると、そのコンテンツを読み込んだクライアントごとにスクリプトが実行されます。

スクリプトが実行されるのは、Steam で安定版リリースに追随する public-scripting ブランチか、public-nightly ブランチを選んだプレイヤーだけです。既定の public ブランチでは、Lua と WASM のスクリプトは実行されません。

## スクリプトでできること

スクリプトでは、`Start`、`Update`、衝突などの Unity 形式のイベントや、プレイヤーの参加、アバターの読み込み、インスタンスへの接続状態の変化といった CVR のゲームイベントを受け取れます。グローバル API（`PlayerAPI`、`AvatarAPI`、`InstancesAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`）を利用でき、`Storage` でデータをローカルに保存できます。ラップされた Unity と CCK の型は `require(...)` で読み込みます。ラップされたメンバーにはすべて、[実行コンテキストと権限](/lua/api/context-and-permissions/)で説明する 4 つの軸によるアクセスチェックが適用されます。

スクリプトが動くのはクライアント側だけで、プレイヤーごとに同じスクリプトのコピーが実行されます。現在のゲームビルドには Lua 用のネットワークモジュールはありません。

表記は *Lua* です。ポルトガル語で「月」を意味する単語で、略称ではありません。

## はじめに

| ページ | 内容 |
| --- | --- |
| [Lua のセットアップ](/lua/getting-started/) | CCK プロジェクトで VSCode を使えるように設定します。 |
| [最初のスクリプト](/lua/hello-world/) | 「Hello, world!」と出力するプロップを作成し、アップロードします。 |
| [API リファレンス](/lua/api/) | グローバル名、イベント、バインディング、権限を説明します。 |
| [セキュリティガイド](/lua/security/) | クライアント側のスクリプトで保護できる範囲を説明します。 |
| [AI を使ったスクリプト作成](/lua/ai-assisted-authoring/) | 言語モデルで、実際に使える API に沿ったスクリプトを書きます。 |

## サンプルとレシピ

[サンプル](/lua/examples/)では、レイキャスト、データの永続化、実行時のメッシュ生成などのスクリプトを一式掲載しています。[レシピ](/lua/recipes/)には、よく使う処理を短いコード例にまとめています。ゲームのバージョン間で API がどう変わったかは、[変更履歴](/lua/changelog/)を参照してください。
