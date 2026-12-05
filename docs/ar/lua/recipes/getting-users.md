---
title: "الحصول على اللاعبين في الجلسة"
description: "استخدم PlayerAPI لمعرفة عدد اللاعبين أو الحصول على جميع اللاعبين أو اللاعبين البعيدين أو اللاعب المحلي أو أقرب لاعب."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

يمنحك الاسم العمومي `PlayerAPI` كل ما تحتاج إليه للعثور على اللاعبين. تغطّي هذه المقتطفات الحالات الشائعة، وتجد قائمة الأعضاء الكاملة في صفحة [PlayerAPI](../api/player-api).

## عدد اللاعبين

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## جميع اللاعبين

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## اللاعبون البعيدون

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## اللاعب المحلي

```lua
local me = PlayerAPI.LocalPlayer
```

## أقرب لاعب

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
