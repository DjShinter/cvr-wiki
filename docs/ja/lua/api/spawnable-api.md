---
title: "SpawnableAPI"
description: "グローバル変数 SpawnableAPI と Spawnable オブジェクトで、プロップの一覧、ID、スポーンしたプレイヤー、画像を調べる方法です。"
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` でインスタンス内のプロップを一覧で取得できます。各 [Spawnable](#spawnable) からは、プロップを識別する ID や、スポーンしたプレイヤー、ルートオブジェクトを取得できるほか、画像の取得もリクエストできます。Lua API にはプロップをスポーンまたは削除する関数はありませんが、[スポーン可能なアイテムのイベント](./events#spawnable-events)を使えば、プロップがスポーンまたは削除されたときに処理を実行できます。

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | インスタンス内のすべてのプロップです。 |
| `MySpawnables : List<Spawnable>` | ローカルプレイヤーがスポーンしたプロップです。 |
| `OthersSpawnables : List<Spawnable>` | リモートプレイヤーがスポーンしたプロップです。 |

## Spawnable [#spawnable]

`Spawnable` は `SpawnableAPI` から取得できるほか、特定の [Player](./player-api#player) がスポーンしたプロップであれば `Player.Spawnables` からも取得できます。

### プロパティ [#properties]

| プロパティ | 説明 |
| --- | --- |
| `SpawnableID : string` | プロップのアセット ID です。 |
| `SpawnableInstanceID : string` | スポーンしたインスタンスの ID です。同じプロップが複数ある場合に、それぞれを区別できます。 |
| `IsSpawnedByMe : bool` | ローカルプレイヤーがそのプロップをスポーンしたかどうかです。 |
| `Spawner : Player` | プロップをスポーンした [Player](./player-api#player) です。 |
| `RootGameObject : GameObject` | プロップのルート GameObject です。 |
| `RootTransform : Transform` | プロップのルート Transform です。 |

ほかのプレイヤーがスポーンしたプロップのルートオブジェクトは外部コンテンツに当たるため、読み取り専用です。この制限の詳細は、[実行コンテキストと権限](./context-and-permissions)で確認できます。

### プロップの画像 [#spawnable-picture]

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | プロップの画像をリクエストします。`true` を渡すと `Texture`、既定では `Texture2D` を受け取ります。 |
| `callback(texture, spawnableId)` | テクスチャとプロップの ID を受け取ります。ダウンロードに失敗した場合、テクスチャの引数は `nil` です。 |

画像をリクエストして受け取る手順は、[プレイヤーのプロフィール画像とアバター画像のサンプル](../examples/player-profile-picture)と同じです。
