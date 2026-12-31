---
title: "Pagkuha ng mga Manlalaro sa Instance"
description: "Paggamit ng PlayerAPI para makuha ang bilang o buong listahan ng mga manlalaro, ang mga remote na manlalaro, ang lokal na manlalaro o ang pinakamalapit na manlalaro."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Nasa global na `PlayerAPI` ang lahat ng kailangan sa paghahanap ng mga manlalaro. Ipinapakita ng mga snippet na ito ang mga karaniwang gamit nito, at nasa pahina ng [PlayerAPI](../api/player-api) ang kumpletong listahan ng mga member.

## Bilang ng mga manlalaro [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Lahat ng manlalaro [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Mga remote na manlalaro [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokal na manlalaro [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Pinakamalapit na manlalaro [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Pagsubaybay sa mga manlalaro [#keeping-players-for-later]

Nagbabago ang mga listahan habang may mga manlalarong sumasali at umaalis. Upang masubaybayan ang isang manlalaro, itabi ang `UserID` niya sa halip na ang username, dahil maaaring magbago ang username, at hanapin siya gamit ang `PlayerAPI.FindPlayerByUserId`. Gaya ng ibang paraan ng paghahanap, player object na walang laman ang ibinabalik nito sa halip na `nil` kapag walang tumugma. Kapag umalis naman ang manlalarong may nakatabing reference, katumbas ng `nil` ang reference sa paghahambing. Kaya suriin ang resulta sa pamamagitan ng `IsValid` sa halip na `~= nil`.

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

Bagong player object ang manlalarong umalis at bumalik, kaya hanapin siya ulit kapag sumali siya. Makikita sa [Pagtanggap ng mga event sa laro](./listen-game-events) ang mga event sa pagsali at pag-alis.
