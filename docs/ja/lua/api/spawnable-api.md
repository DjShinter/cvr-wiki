---
title: "SpawnableAPI"
description: "グローバル変数 SpawnableAPI と Spawnable オブジェクトによるプロップ一覧、識別情報、スポーンしたプレイヤー、プロップ画像の取得。"
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` ではインスタンス内のプロップを一覧で取得できます。各 [Spawnable](#spawnable) から ID、スポーンしたプレイヤー、ルートオブジェクトを参照でき、画像の取得もリクエストできます。この API でプロップをスポーンすることはできませんが、[スポーン可能なアイテムのイベント](./events#spawnable-events)を使うと、スポーン時や削除時に処理を実行できます。

プロップスクリプトから、そのスクリプトが属するプロップを削除できます。`require("CVR.CCK")` で CCK モジュールを読み込み、プロップの `CVRSpawnable` コンポーネントを `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` で取得してから、`Delete()` を呼び出します。プロップをスポーンしたプレイヤーのクライアントで実行すると全員に対してプロップが削除され、それ以外のクライアントでは、そのクライアントのプレイヤーにだけプロップが表示されなくなります。

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | インスタンス内にあるプロップすべて。 |
| `MySpawnables : List<Spawnable>` | ローカルプレイヤーがスポーンしたプロップ。 |
| `OthersSpawnables : List<Spawnable>` | リモートプレイヤーがスポーンしたプロップ。 |

## Spawnable [#spawnable]

`Spawnable` は `SpawnableAPI` か、[Player](./player-api#player) の `Player.Spawnables` から取得できます。

### プロパティ [#properties]

| プロパティ | 説明 |
| --- | --- |
| `SpawnableID : string` | プロップのアセット ID。 |
| `SpawnableInstanceID : string` | スポーンした個々のインスタンスの ID。同じプロップが複数スポーンされていても区別できます。 |
| `IsSpawnedByMe : bool` | ローカルプレイヤーがスポーンしたプロップかどうか。 |
| `Spawner : Player` | スポーンした [Player](./player-api#player)。 |
| `RootGameObject : GameObject` | プロップのルート GameObject。 |
| `RootTransform : Transform` | プロップのルート Transform。 |

ほかのプレイヤーがスポーンしたプロップのルートオブジェクトは外部コンテンツとして扱われるため、読み取りはできますが変更はできません。このルールについては [実行コンテキストと権限](./context-and-permissions)で説明しています。

### プロップの画像 [#spawnable-picture]

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | プロップの画像をリクエストします。`true` を渡すと `Texture` として受け取れます。既定では `Texture2D` です。 |
| `callback(texture, spawnableId)` | テクスチャ（ダウンロードに失敗した場合は `nil`）とプロップの ID を引数として呼び出されます。 |

処理の流れは [プレイヤーのプロフィール画像とアバター画像のサンプル](../examples/player-profile-picture)と同じです。
