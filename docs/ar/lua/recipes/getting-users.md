---
title: "البحث عن اللاعبين في الجلسة"
description: "استخدام PlayerAPI لمعرفة عدد اللاعبين والوصول إلى جميع اللاعبين أو اللاعبين البعيدين أو اللاعب المحلي أو اللاعب الأقرب."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

يتيح الاسم العمومي `PlayerAPI` جميع عمليات البحث عن اللاعبين، وتبيّن هذه المقتطفات كيفية استخدامه في الحالات الشائعة. أما القائمة الكاملة لأعضائه فترد في صفحة [PlayerAPI](../api/player-api).

## عدد اللاعبين [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## جميع اللاعبين [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## اللاعبون البعيدون [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## اللاعب المحلي [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## اللاعب الأقرب [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
