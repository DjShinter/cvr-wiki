---
title: "SpawnableAPI"
description: "使用全局对象 SpawnableAPI 列出实例中的道具，并通过 Spawnable 对象获取道具 ID、生成者和图片。"
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` 提供当前实例的道具列表。通过列表中的 [Spawnable](#spawnable) 对象，可以读取道具的各项 ID、生成者和根对象，也可以请求道具图片。Lua API 未提供生成或删除道具的函数，如需在道具生成或删除时执行逻辑，可监听[道具事件](./events#spawnable-events)。

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | 当前实例中的完整道具列表。 |
| `MySpawnables : List<Spawnable>` | 由本地玩家生成的道具。 |
| `OthersSpawnables : List<Spawnable>` | 由远端玩家生成的道具。 |

## Spawnable [#spawnable]

`Spawnable` 可从全局对象 `SpawnableAPI` 取得，也可通过 [Player](./player-api#player) 对象的 `Player.Spawnables` 属性取得。

### 属性 [#properties]

| 属性 | 说明 |
| --- | --- |
| `SpawnableID : string` | 道具的资源 ID。 |
| `SpawnableInstanceID : string` | 已生成道具的实例 ID，用于区分同一道具的多个副本。 |
| `IsSpawnedByMe : bool` | 该道具是否由本地玩家生成。 |
| `Spawner : Player` | 道具生成者的 [Player](./player-api#player) 对象。 |
| `RootGameObject : GameObject` | 该道具的根 GameObject。 |
| `RootTransform : Transform` | 该道具的根 Transform。 |

其他玩家的道具根对象属于外部内容，脚本只能读取，无法修改。具体规则见[上下文与权限](./context-and-permissions)。

### 道具图片 [#spawnable-picture]

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求道具图片。将第二个参数设为 `true` 时，回调会收到 `Texture`，否则收到 `Texture2D`。 |
| `callback(texture, spawnableId)` | 回调会收到纹理（下载失败时为 `nil`）和道具 ID。 |

图片请求的用法与[玩家个人资料图片与 avatar 图片示例](../examples/player-profile-picture)相同。
