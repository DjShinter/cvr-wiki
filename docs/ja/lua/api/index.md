---
title: "Lua API リファレンス"
description: "ChilloutVR の Lua API のリファレンスです。グローバル名、イベント、ゲーム API、ストレージ、バインディング、権限モデルを扱います。"
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

ChilloutVR の Lua スクリプトから呼び出せる API のリファレンスです。初めて使う場合は、まず [グローバル名](./globals)で `require` なしで使える機能を確認し、[イベント](./events)で ChilloutVR がスクリプトを呼び出す仕組みを確認してください。呼び出しで例外が発生した理由が分からないときは、[実行コンテキストと権限](./context-and-permissions)を参照してください。

## スクリプトの基本

| ページ | 内容 |
| --- | --- |
| [グローバル名](./globals) | あらかじめ登録されるグローバル名、モジュール、ヘルパー関数です。 |
| [イベント](./events) | Unity と ChilloutVR のイベント関数です。 |
| [Lua Behaviour](./lua-behaviour) | グローバル名 `Script` と、別のスクリプトを呼び出す方法です。 |
| [実行コンテキストと権限](./context-and-permissions) | ラップされたすべてのメンバーに適用される、4 つの軸によるアクセスチェックです。 |

## ゲーム API

| ページ | 内容 |
| --- | --- |
| [PlayerAPI](./player-api) | プレイヤー、コアパラメーター、移動、IK の制御です。 |
| [AvatarAPI](./avatar-api) | アバター、ボーン、Animator パラメーター、画像です。 |
| [InstancesAPI](./instances-api) | 現在のインスタンスです。 |
| [SpawnableAPI](./spawnable-api) | プロップです。 |
| [WorldAPI](./world-api) | 現在のワールドです。 |
| [DebugAPI](./debug-api) | ランタイムギズモです。 |
| [Storage](./storage) | ローカルでのデータの永続化です。 |

## バインディング

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](./bindings) | ラッパーの仕組み、`_CVRSpecial`、`System`、`CVR`、`TextMeshPro`、コンポーネントヘルパーです。 |
| [UnityEngine のバインディング](./bindings-unityengine) | `UnityEngine`、`UnityEngine.AI`、`UnityEngine.UI` です。 |
| [CCK と RCC のバインディング](./bindings-cck) | `CVR.CCK` と `RCC` です。 |
