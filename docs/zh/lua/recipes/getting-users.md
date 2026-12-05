---
title: "获取实例中的玩家"
description: "通过 PlayerAPI 获取玩家人数、所有玩家、远端玩家、本地玩家或距离最近的玩家。"
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

你可以通过全局对象 `PlayerAPI` 查找玩家。下面的代码片段涵盖常见用法，完整的成员列表见 [PlayerAPI](../api/player-api)。

## 玩家人数

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 所有玩家

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## 远端玩家

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## 本地玩家

```lua
local me = PlayerAPI.LocalPlayer
```

## 距离最近的玩家

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
