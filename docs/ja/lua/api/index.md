---
title: "Lua API リファレンス"
description: "ChilloutVR の Lua API を引くための索引です。グローバル名、イベント、ゲーム API、ストレージ、バインディング、権限モデルの各ページを案内します。"
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

ChilloutVR の Lua スクリプトから呼び出せる API をまとめたリファレンスです。初めて使う場合は、まず [グローバル名](./globals)で `require` を使わずに利用できる機能を確認し、次に [イベント](./events)でゲームが呼び出すスクリプトの関数を確認します。API の呼び出しで例外が発生して理由が分からないときは、多くの場合、[実行コンテキストと権限](./context-and-permissions)で原因を確認できます。

## スクリプトの基本 [#script-basics]

| ページ | 内容 |
| --- | --- |
| [グローバル名](./globals) | あらかじめ登録されるグローバル名、モジュール、ヘルパー関数です。 |
| [イベント](./events) | Unity と ChilloutVR のイベント関数です。 |
| [Lua Behaviour](./lua-behaviour) | グローバル名 `Script` と、別のスクリプトを呼び出す方法です。 |
| [実行コンテキストと権限](./context-and-permissions) | ラップされたすべてのメンバーに適用される、4 つの軸によるアクセスチェックです。 |

## ゲーム API [#game-apis]

| ページ | 内容 |
| --- | --- |
| [PlayerAPI](./player-api) | プレイヤー、コアパラメーター、移動、IK の制御です。 |
| [AvatarAPI](./avatar-api) | アバター、ボーン、Animator パラメーター、画像です。 |
| [InstancesAPI](./instances-api) | 現在のインスタンスです。 |
| [SpawnableAPI](./spawnable-api) | プロップです。 |
| [WorldAPI](./world-api) | 現在のワールドです。 |
| [DebugAPI](./debug-api) | ランタイムギズモです。 |
| [Storage](./storage) | ローカルでのデータの永続化です。 |

## バインディング [#bindings]

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](./bindings) | ラッパーの仕組み、`_CVRSpecial`、`System`、`CVR`、`TextMeshPro`、コンポーネントヘルパーです。 |
| [UnityEngine のバインディング](./bindings-unityengine) | `UnityEngine`、`UnityEngine.AI`、`UnityEngine.UI` です。 |
| [CCK と RCC のバインディング](./bindings-cck) | `CVR.CCK` と `RCC` です。 |
