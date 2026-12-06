---
title: "인스턴스 내 플레이어 조회"
description: "PlayerAPI로 플레이어 수와 전체 또는 원격 플레이어 목록을 조회하고, 로컬 플레이어나 가장 가까운 플레이어를 찾는 방법입니다."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

플레이어 조회에 필요한 기능은 모두 전역 항목 `PlayerAPI`에서 사용할 수 있습니다. 아래 예제에서는 자주 쓰는 조회 방법을 다루며, 전체 멤버 목록은 [PlayerAPI](../api/player-api)에 나와 있습니다.

## 플레이어 수 [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 전체 플레이어 목록 [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## 원격 플레이어 목록 [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## 로컬 플레이어 [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## 가장 가까운 플레이어 [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
