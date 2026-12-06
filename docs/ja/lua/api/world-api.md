---
title: "WorldAPI"
description: "グローバル変数 WorldAPI と World オブジェクトで、滞在中のワールドの ID と画像を取得する方法です。"
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` はローカルプレイヤーがいるワールドを表し、この API で取得できる情報はそのワールドの ID と画像に限られます。

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `CurrentWorld : World` | 現在の [World](#world) です。 |

## World [#world]

### プロパティ [#properties]

| プロパティ | 説明 |
| --- | --- |
| `WorldID : string` | ワールドのアセット ID です。 |

### ワールドの画像 [#world-picture]

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | ワールドの画像をリクエストします。`true` を渡すと `Texture`、既定では `Texture2D` を受け取ります。 |
| `callback(texture, worldId)` | テクスチャとワールドの ID を受け取ります。ダウンロードに失敗した場合、テクスチャの引数は `nil` です。 |

画像をリクエストして受け取る手順は、[プレイヤーのプロフィール画像とアバター画像のサンプル](../examples/player-profile-picture)と同じです。
