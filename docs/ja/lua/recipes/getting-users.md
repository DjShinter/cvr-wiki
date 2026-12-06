---
title: "インスタンス内のプレイヤーの取得"
description: "PlayerAPI でプレイヤーの人数を調べるほか、全プレイヤー、リモートプレイヤー、ローカルプレイヤー、最も近いプレイヤーを取得します。"
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

インスタンスにいるプレイヤーの検索や取得には、グローバル名 `PlayerAPI` を使います。ここではよく使う取得方法を取り上げます。利用できるメンバーは [PlayerAPI](../api/player-api) にすべて掲載しています。

## プレイヤーの人数 [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 全プレイヤー [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## リモートプレイヤー [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## ローカルプレイヤー [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## 指定位置に最も近いプレイヤー [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
