---
title: "SpawnableAPI"
description: "全局对象 SpawnableAPI 与 Spawnable 对象，用于查询道具列表、道具标识、生成者和道具图片。"
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` 可列出实例中的道具。通过各个 [Spawnable](#spawnable) 对象，可以获取道具的各项 ID、生成者和根对象，并请求道具图片。此 API 无法生成道具，但可通过[道具事件](./events#spawnable-events)响应道具的生成和删除。

道具脚本可以移除自身所在的道具。通过 `require("CVR.CCK")` 加载 CCK 模块，查找道具的 `CVRSpawnable` 组件时调用 `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")`，然后在该组件上调用 `Delete()`。生成者的客户端执行此操作时，该道具会从所有玩家的客户端中删除。在其他客户端执行时，道具只对该客户端的玩家隐藏。

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | 实例中的所有道具。 |
| `MySpawnables : List<Spawnable>` | 本地玩家生成的道具。 |
| `OthersSpawnables : List<Spawnable>` | 远端玩家生成的道具。 |

## Spawnable [#spawnable]

获取 `Spawnable` 的两种途径分别是 `SpawnableAPI` 和 `Player.Spawnables`，后者是 [Player](./player-api#player) 对象上的属性。

### 属性 [#properties]

| 属性 | 说明 |
| --- | --- |
| `SpawnableID : string` | 道具的资源 ID。 |
| `SpawnableInstanceID : string` | 此次生成的道具实例 ID，用于区分同一道具的多个副本。 |
| `IsSpawnedByMe : bool` | 道具是否由本地玩家生成。 |
| `Spawner : Player` | 生成道具的 [Player](./player-api#player) 对象。 |
| `RootGameObject : GameObject` | 道具的根 GameObject。 |
| `RootTransform : Transform` | 道具的根 Transform。 |

其他玩家的道具根对象属于外部内容，脚本只能读取这些对象，无法修改。相关规则见[上下文与权限](./context-and-permissions)。

### 道具图片 [#spawnable-picture]

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求道具图片。传入 `true` 时收到的是 `Texture` 而非 `Texture2D`。 |
| `callback(texture, spawnableId)` | 回调收到纹理（下载失败时为 `nil`）及道具 ID。 |

请求方式与[玩家个人资料图片与 avatar 图片示例](../examples/player-profile-picture)相同。
