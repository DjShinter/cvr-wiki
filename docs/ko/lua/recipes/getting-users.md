---
title: "인스턴스의 플레이어 가져오기"
description: "PlayerAPI로 플레이어 수, 전체 플레이어, 원격 플레이어, 로컬 플레이어 또는 가장 가까운 플레이어를 가져옵니다."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

플레이어를 찾을 때는 전역 항목 `PlayerAPI`를 사용하세요. 아래 코드는 자주 쓰는 조회 방법을 보여 줍니다. 전체 멤버 목록은 [PlayerAPI](../api/player-api) 페이지에서 확인할 수 있습니다.

## 플레이어 수

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 전체 플레이어

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## 원격 플레이어

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## 로컬 플레이어

```lua
local me = PlayerAPI.LocalPlayer
```

## 가장 가까운 플레이어

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
