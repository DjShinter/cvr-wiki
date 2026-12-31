---
title: "Lua API リファレンス"
description: "ChilloutVR の Lua API の索引です。グローバル名、イベント、ゲーム API、ストレージ、バインディング、権限モデルを扱います。"
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

ChilloutVR の Lua スクリプトから呼び出せる機能全体のリファレンスです。初めて使う場合は、[グローバル名](./globals) で各スクリプトが `require` なしで使えるものを確認し、続けて [イベント](./events) でゲームがスクリプト内のどの関数を呼び出すかを確認します。呼び出し時にエラーが発生してスクリプトが停止したときは、多くの場合 [実行コンテキストと権限](./context-and-permissions) で原因を確認できます。

## スクリプトの基本 [#script-basics]

| ページ | 内容 |
| --- | --- |
| [グローバル名](./globals) | 各スクリプトで最初から使えるグローバル名、Bound Objects、モジュール、標準ライブラリ。 |
| [イベント](./events) | Unity とゲームのイベント関数、起動時の実行順序、制限時間、エラー発生時の動作。 |
| [Lua Behaviour](./lua-behaviour) | グローバル名 `Script` と別のスクリプトの呼び出し。 |
| [実行コンテキストと権限](./context-and-permissions) | スクリプトを実行するプレイヤー、変更できる対象、オーナー専用の呼び出し、アクセス時のエラー。 |

## ゲーム API [#game-apis]

| ページ | 内容 |
| --- | --- |
| [PlayerAPI](./player-api) | プレイヤー、コアパラメーター、移動と IK の制御。 |
| [AvatarAPI](./avatar-api) | アバター、ボーン、Animator パラメーター、画像。 |
| [InstancesAPI](./instances-api) | 現在のインスタンス。 |
| [SpawnableAPI](./spawnable-api) | プロップ。 |
| [WorldAPI](./world-api) | 現在のワールド。 |
| [DebugAPI](./debug-api) | 実行時のギズモ。 |
| [Storage](./storage) | ローカルでのデータの永続化。 |

## バインディング [#bindings]

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](./bindings) | Lua 内での Unity の型の動作、ゲーム API オブジェクト、コンポーネントの検索、`System`、`CVR`、`TextMeshPro` モジュール。 |
| [UnityEngine のバインディング](./bindings-unityengine) | `UnityEngine`、`UnityEngine.AI`、`UnityEngine.UI`。 |
| [CCK と RCC のバインディング](./bindings-cck) | `CVR.CCK` と `RCC`。 |
