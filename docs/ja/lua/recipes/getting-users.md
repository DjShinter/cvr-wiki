---
title: "インスタンス内のプレイヤーを取得する"
description: "PlayerAPI で、プレイヤーの人数、全プレイヤー、リモートプレイヤー、ローカルプレイヤー、最も近いプレイヤーを取得します。"
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

インスタンス内のプレイヤーを調べるには、グローバル名 `PlayerAPI` を使います。よく使う取得方法を以下に示します。メンバーの一覧は [PlayerAPI](../api/player-api) を参照してください。

## プレイヤーの人数

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 全プレイヤー

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## リモートプレイヤー

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## ローカルプレイヤー

```lua
local me = PlayerAPI.LocalPlayer
```

## 最も近いプレイヤー

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
