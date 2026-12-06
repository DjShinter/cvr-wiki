---
title: "Instanssin pelaajien haku"
description: "PlayerAPI-rajapinnasta saa pelaajamäärän, kaikki pelaajat, muut pelaajat, paikallisen pelaajan tai lähimmän pelaajan."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Globaali `PlayerAPI` sisältää pelaajien hakuun tarvittavat toiminnot, joista tavallisimmat esitellään alla olevissa koodikatkelmissa. Rajapinnan kaikki jäsenet on lueteltu sivulla [PlayerAPI](../api/player-api).

## Pelaajien määrä [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Kaikki pelaajat [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Muut pelaajat [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Paikallinen pelaaja [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Lähin pelaaja [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
