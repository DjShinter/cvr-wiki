---
title: "البحث عن اللاعبين في الجلسة"
description: "استخدام PlayerAPI لمعرفة عدد اللاعبين والوصول إلى جميع اللاعبين أو اللاعبين البعيدين أو اللاعب المحلي أو اللاعب الأقرب."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

يتيح الاسم العمومي `PlayerAPI` جميع عمليات البحث اللازمة للوصول إلى اللاعبين. وتبيّن المقتطفات الآتية كيفية استخدامه في الحالات الشائعة، وترد القائمة الكاملة لأعضائه في صفحة [PlayerAPI](../api/player-api).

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
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## الاحتفاظ بمراجع اللاعبين لاستخدامها لاحقًا [#keeping-players-for-later]

تتغيّر القوائم مع انضمام اللاعبين ومغادرتهم. ولتتبّع لاعب معيّن يُحفظ معرّفه `UserID` لأن اسم المستخدم قد يتغيّر، ثم يُبحث عنه باستخدام `PlayerAPI.FindPlayerByUserId`. ومثل باقي دوال البحث، تعيد هذه الدالة مرجع لاعب فارغًا بدلًا من `nil` عند عدم العثور على لاعب مطابق. وإذا غادر لاعب سبق الاحتفاظ بمرجع إليه، فإن المرجع يساوي `nil` عند المقارنة. لذا تُستخدم `IsValid` للتحقّق من النتيجة بدلًا من `~= nil`.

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

إذا غادر لاعب ثم عاد، فسيكون له كائن لاعب جديد، لذا يلزم البحث عنه مجددًا عند انضمامه. وتوضّح صفحة [الاستماع إلى الأحداث](./listen-game-events) أحداث الانضمام والمغادرة.
