---
title: "SpawnableAPI"
description: "グローバル変数 SpawnableAPI と Spawnable オブジェクトを使って、プロップの一覧、ID、スポーンしたプレイヤー、画像を取得する方法です。"
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` では、インスタンス内のプロップを一覧で取得できます。各 [Spawnable](#spawnable) からは、ID、スポーンしたプレイヤー、ルートオブジェクトを取得したり、画像をリクエストしたりできます。Lua にはプロップをスポーンまたは削除する関数がありません。スポーンや削除に応じて処理を実行するには、[スポーン可能なアイテムのイベント](./events#spawnable-events)を使ってください。

## 静的プロパティ

| 名前 | 説明 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | インスタンス内のすべてのプロップです。 |
| `MySpawnables : List<Spawnable>` | ローカルプレイヤーがスポーンしたプロップです。 |
| `OthersSpawnables : List<Spawnable>` | リモートプレイヤーがスポーンしたプロップです。 |

## Spawnable

`Spawnable` は、`SpawnableAPI` から取得できます。[Player](./player-api#player) がスポーンしたプロップを調べるには、`Player.Spawnables` を使ってください。

### プロパティ

| プロパティ | 説明 |
| --- | --- |
| `SpawnableID : string` | プロップのアセット ID です。 |
| `SpawnableInstanceID : string` | スポーンしたインスタンスの ID です。同じプロップが複数ある場合に、それぞれを区別できます。 |
| `IsSpawnedByMe : bool` | ローカルプレイヤーがそのプロップをスポーンしたかどうかです。 |
| `Spawner : Player` | プロップをスポーンした [Player](./player-api#player) です。 |
| `RootGameObject : GameObject` | プロップのルート GameObject です。 |
| `RootTransform : Transform` | プロップのルート Transform です。 |

ほかのプレイヤーがスポーンしたプロップのルートオブジェクトは、外部コンテンツとして扱われます。読み取り専用です。詳しくは[実行コンテキストと権限](./context-and-permissions)を参照してください。

### プロップの画像

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | プロップの画像をリクエストします。`true` を渡すと `Texture`、既定では `Texture2D` を受け取ります。 |
| `callback(texture, spawnableId)` | テクスチャとプロップの ID を受け取ります。ダウンロードに失敗した場合、テクスチャの引数は `nil` です。 |

使い方は、[プレイヤーのプロフィール画像とアバター画像のサンプル](../examples/player-profile-picture)と同じです。
