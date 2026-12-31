---
title: "Spelare i en instans"
description: "Spelarantal, alla spelare, andra spelare, den lokala spelaren och närmaste spelare via PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Alla uppgifter som behövs för att hitta spelare finns via den globala variabeln `PlayerAPI`. Kodexemplen täcker de vanligaste fallen. Den fullständiga listan över medlemmar finns på sidan [PlayerAPI](../api/player-api).

## Antal spelare [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alla spelare [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andra spelare [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Den lokala spelaren [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Närmaste spelare [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Spelarreferenser för senare användning [#keeping-players-for-later]

Listorna ändras när spelare ansluter och lämnar instansen. Spara spelarens `UserID` för att kunna hitta samma spelare senare, eftersom användarnamnet kan ändras. Spelaren kan sedan sökas upp med `PlayerAPI.FindPlayerByUserId`. Precis som de andra sökmetoderna returnerar den ett tomt spelarobjekt i stället för `nil` när ingen spelare matchar. En sparad spelarreferens till en spelare som lämnat instansen jämförs som lika med `nil`. Kontrollera därför resultatet med `IsValid` i stället för `~= nil`:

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

En spelare som lämnar instansen och återvänder får ett nytt spelarobjekt, så en ny sökning behövs vid anslutningen. Sidan [Loggning av spelhändelser](./listen-game-events) visar händelserna vid anslutning och frånkoppling.
