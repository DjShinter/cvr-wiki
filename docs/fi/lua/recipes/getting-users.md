---
title: "Pelaajien hakeminen instanssista"
description: "Hae PlayerAPI-rajapinnalla pelaajamäärä, kaikki pelaajat, muut pelaajat, paikallinen pelaaja tai lähin pelaaja."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Löydät pelaajat globaalin `PlayerAPI`-rajapinnan kautta. Alla on koodikatkelmia tavallisimpiin hakuihin. Kaikki jäsenet löydät sivulta [PlayerAPI](../api/player-api).

## Pelaajamäärä

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Kaikki pelaajat

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Muut pelaajat

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Paikallinen pelaaja

```lua
local me = PlayerAPI.LocalPlayer
```

## Lähin pelaaja

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
