---
title: "Spillere i en instans"
description: "Bruk PlayerAPI til å hente spillerantallet, alle spillere, spillere på andre klienter, den lokale spilleren eller nærmeste spiller."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Den globale verdien `PlayerAPI` inneholder alt du trenger for å finne spillere. Kodeeksemplene dekker de vanligste oppslagene. En fullstendig oversikt over medlemmene finnes på siden om [PlayerAPI](../api/player-api).

## Spillerantall [#player-count]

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

## Spillere på andre klienter [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokal spiller [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Nærmeste spiller [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Lagring av spillerreferanser til senere bruk [#keeping-players-for-later]

Listene endrer seg når spillere blir med i eller forlater instansen. Hvis du vil holde oversikt over en bestemt spiller, lagrer du spillerens `UserID` i stedet for brukernavnet, som kan endres, og finner spilleren med `PlayerAPI.FindPlayerByUserId`. I likhet med de andre oppslagene returnerer metoden et tomt spillerobjekt i stedet for `nil` hvis ingen spiller samsvarer med søket. En lagret spillerreferanse til en spiller som har forlatt instansen, regnes derimot som lik `nil` ved sammenligning. Kontroller derfor resultatet med `IsValid` i stedet for `~= nil`.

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

Når en spiller forlater instansen og kommer tilbake, får spilleren et nytt spillerobjekt. Gjør derfor et nytt oppslag når spilleren blir med igjen. [Lytting etter spillhendelser](./listen-game-events) viser hendelsene som utløses når spillere blir med eller forlater instansen.
