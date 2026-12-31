---
title: "Instanssin pelaajien haku"
description: "PlayerAPI-rajapinnasta saa pelaajamäärän, kaikki pelaajat, muut pelaajat, paikallisen pelaajan tai lähimmän pelaajan."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Globaali `PlayerAPI` sisältää kaikki pelaajien hakuun tarvittavat toiminnot. Alla olevat koodikatkelmat kattavat tavallisimmat käyttötapaukset. Kaikki rajapinnan jäsenet on lueteltu sivulla [PlayerAPI](../api/player-api).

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
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Pelaajien viitteiden säilyttäminen [#keeping-players-for-later]

Pelaajaluettelot muuttuvat sitä mukaa, kun pelaajia liittyy instanssiin tai poistuu sieltä. Jos tiettyä pelaajaa tarvitaan myöhemmin, tallenna pelaajan `UserID` käyttäjänimen sijaan, sillä käyttäjänimet voivat muuttua, ja hae pelaaja metodilla `PlayerAPI.FindPlayerByUserId`. Muiden hakujen tapaan metodi palauttaa tyhjän pelaajaobjektin arvon `nil` sijaan, jos tunnisteella ei löydy pelaajaa. Jos pelaaja poistuu instanssista, tallennettu pelaajaviite puolestaan vertautuu arvoon `nil`. Tarkista siksi tulos funktiolla `IsValid` vertailun `~= nil` sijaan.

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

Instanssista poistunutta ja sinne palaavaa pelaajaa vastaa uusi pelaajaobjekti, joten hae pelaaja uudelleen hänen liittyessään instanssiin. Sivulla [Pelitapahtumien kuuntelu](./listen-game-events) esitellään liittymis- ja poistumistapahtumat.
