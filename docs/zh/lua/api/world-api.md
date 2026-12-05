---
title: "WorldAPI"
description: "通过全局对象 WorldAPI 和 World 对象获取当前世界的 ID 和图片。"
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` 指向你所在的世界。这个 API 只提供世界的 ID 和图片。

## 静态属性

| 名称 | 说明 |
| --- | --- |
| `CurrentWorld : World` | 当前的 [World](#world)。 |

## World

### 属性

| 属性 | 说明 |
| --- | --- |
| `WorldID : string` | 世界资源的 ID。 |

### 世界图片

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求世界图片。传入 `true` 时，收到的是 `Texture`，否则是 `Texture2D`。 |
| `callback(texture, worldId)` | 调用时传入纹理和世界 ID。下载失败时，纹理参数为 `nil`。 |

用法与[玩家个人资料与角色图片示例](../examples/player-profile-picture)相同。
