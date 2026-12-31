---
title: "Opslag af spillere i en instans"
description: "Hent antallet af spillere, alle spillere, andre spillere end den lokale, den lokale spiller eller den nærmeste spiller med PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Den globale værdi `PlayerAPI` indeholder alt, hvad et script har brug for til spilleropslag. Kodestykkerne viser de almindelige opslag, og den fulde liste over medlemmer findes under [PlayerAPI](../api/player-api).

## Antal spillere [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle spillere [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andre spillere end den lokale [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Den lokale spiller [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Den nærmeste spiller [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Spillerreferencer til senere brug [#keeping-players-for-later]

Listerne ændrer sig, når spillere kommer ind i eller forlader instansen. For at holde styr på en bestemt spiller skal scriptet gemme spillerens `UserID` i stedet for brugernavnet, som kan ændre sig, og finde spilleren med `PlayerAPI.FindPlayerByUserId`. Ligesom de andre opslag returnerer metoden et tomt spillerobjekt i stedet for `nil`, når ingen spiller matcher. En gemt reference til en spiller, der har forladt instansen, regnes som lig med `nil`. Kontrollér derfor resultatet med `IsValid` i stedet for `~= nil`.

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

Når en spiller forlader instansen og kommer tilbage, får spilleren et nyt spillerobjekt. Slå derfor spilleren op igen ved ankomst. Under [Lytning efter spilhændelser](./listen-game-events) vises hændelserne for spillere, der kommer ind i eller forlader instansen.
