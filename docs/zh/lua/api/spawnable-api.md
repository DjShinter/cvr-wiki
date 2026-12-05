---
title: "SpawnableAPI"
description: "通过全局对象 SpawnableAPI 和 Spawnable 对象获取道具列表、标识、生成者和图片。"
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` 列出实例中的道具。你可以通过每个 [Spawnable](#spawnable) 对象读取道具的 ID、生成者和根对象，也可以请求道具图片。Lua API 没有生成或删除道具的函数。要在道具生成或删除时执行操作，可以监听[道具事件](./events#spawnable-events)。

## 静态属性

| 名称 | 说明 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | 实例中的所有道具。 |
| `MySpawnables : List<Spawnable>` | 本地玩家生成的道具。 |
| `OthersSpawnables : List<Spawnable>` | 远端玩家生成的道具。 |

## Spawnable

要获取 `Spawnable`，你可以使用 `SpawnableAPI`，也可以读取 [Player](./player-api#player) 对象上的 `Player.Spawnables`。

### 属性

| 属性 | 说明 |
| --- | --- |
| `SpawnableID : string` | 道具资源的 ID。 |
| `SpawnableInstanceID : string` | 此道具实例的 ID，用来区分同一道具生成的多个副本。 |
| `IsSpawnedByMe : bool` | 是否由本地玩家生成。 |
| `Spawner : Player` | 生成此道具的 [Player](./player-api#player)。 |
| `RootGameObject : GameObject` | 道具的根 GameObject。 |
| `RootTransform : Transform` | 道具的根 Transform。 |

其他玩家道具的根对象属于外部内容，所以你只能读取它们。具体规则见[上下文与权限](./context-and-permissions)。

### 道具图片

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求道具图片。传入 `true` 时，收到的是 `Texture`，否则是 `Texture2D`。 |
| `callback(texture, spawnableId)` | 调用时传入纹理和道具 ID。下载失败时，纹理参数为 `nil`。 |

用法与[玩家个人资料与角色图片示例](../examples/player-profile-picture)相同。
