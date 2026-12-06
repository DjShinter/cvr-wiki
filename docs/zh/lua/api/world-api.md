---
title: "WorldAPI"
description: "使用全局对象 WorldAPI 和 World 对象获取当前世界的 ID 和图片。"
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` 代表本地玩家当前所在的世界。这个 API 提供的信息仅限于该世界的 ID 和图片。

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `CurrentWorld : World` | 当前世界的 [World](#world) 对象。 |

## World [#world]

### 属性 [#properties]

| 属性 | 说明 |
| --- | --- |
| `WorldID : string` | 世界的资源 ID。 |

### 世界图片 [#world-picture]

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求世界图片。将第二个参数设为 `true` 时，回调会收到 `Texture`，否则收到 `Texture2D`。 |
| `callback(texture, worldId)` | 回调会收到纹理（下载失败时为 `nil`）和世界 ID。 |

图片请求的用法与[玩家个人资料图片与 avatar 图片示例](../examples/player-profile-picture)相同。
