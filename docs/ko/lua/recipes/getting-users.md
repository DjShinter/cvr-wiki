---
title: "인스턴스 내 플레이어 조회"
description: "PlayerAPI로 플레이어 수, 전체 플레이어, 원격 플레이어, 로컬 플레이어 또는 가장 가까운 플레이어를 조회합니다."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

플레이어를 찾는 데 필요한 기능은 모두 전역 항목인 `PlayerAPI`에서 제공합니다. 다음 예제에는 자주 사용하는 조회 방법을 담았으며, 전체 멤버 목록은 [PlayerAPI](../api/player-api) 문서에 나와 있습니다.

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
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## 나중에 사용할 플레이어 정보 보관 [#keeping-players-for-later]

플레이어가 참가하거나 나갈 때마다 목록이 달라집니다. 특정 플레이어를 계속 추적하려면 변경될 수 있는 사용자 이름 대신 `UserID`를 보관하고 `PlayerAPI.FindPlayerByUserId`로 다시 찾습니다. 다른 조회 메서드와 마찬가지로 일치하는 플레이어가 없으면 `nil` 대신 빈 플레이어 객체가 반환되며, 참조를 보관한 플레이어가 나가면 비교 시 `nil`과 같은 것으로 처리됩니다. 따라서 조회 결과는 `~= nil` 대신 `IsValid`로 확인합니다.

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

나갔다가 다시 참가한 플레이어는 새로운 플레이어 객체로 처리되므로 참가할 때 다시 조회합니다. 참가와 퇴장 이벤트는 [게임 이벤트 수신](./listen-game-events)에서 다룹니다.
