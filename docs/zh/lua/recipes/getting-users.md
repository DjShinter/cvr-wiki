---
title: "实例中的玩家查询"
description: "通过 PlayerAPI 查询实例中的玩家人数、所有玩家、远端玩家、本地玩家或离指定位置最近的玩家。"
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

查询实例中的玩家时，所需接口均由全局对象 `PlayerAPI` 提供。下方代码片段演示了常见用法，完整的成员列表见 [PlayerAPI](../api/player-api)。

## 玩家人数 [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 所有玩家 [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## 远端玩家 [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## 本地玩家 [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## 离指定位置最近的玩家 [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
