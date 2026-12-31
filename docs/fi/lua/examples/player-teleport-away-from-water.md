---
title: "Pelaajan teleporttaus vedestä"
description: "Maailmaskripti teleporttaa paikallisen pelaajan ennalta määrättyyn paikkaan, kun pelaaja on kokonaan veden alla."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Maailmaskripti teleporttaa paikallisen pelaajan ennalta määrättyyn paikkaan heti, kun pelaaja on kokonaan veden alla. Näin maailma voi esimerkiksi palauttaa pelaajan rannalle, kun tämä sukeltaa syvään veteen. Esimerkissä luetaan paikallisen pelaajan tila jokaisella ruudulla ja siirretään pelaajaa metodilla `TeleportPlayerTo`.

## Käyttöönotto [#setup]

1. Lisää maailmaan vettä, jossa pelaaja voi uida, CCK:n [Fluid Volume](/cck/components/fluid-volume) -komponentilla. Ilman sitä pelaajan tila ei koskaan ilmaise veteen uppoamista.
2. Lisää `CVR Lua ClientBehaviour` mihin tahansa maailman GameObjectiin, esimerkiksi tyhjään objektiin nimeltä `Scripts`.
3. Luo alla olevasta koodista CVR Lua Script ja vedä se Script Asset -kenttään. Korvaa `(0, 10, 0)` turvallisen paikan koordinaateilla maailmassa.

## Koodi [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Toimintaperiaate [#how-it-works]

`ImmersionDepth` saa arvoja väliltä `0` (ei vedessä) ja `1` (kokonaan veden alla), ja ominaisuus on käytettävissä vain paikalliselle pelaajalle. Jokainen peliasiakas suorittaa oman kopionsa maailmaskriptistä, ja kukin kopio siirtää vain paikallista pelaajaa. Kaikki pelaajat siis teleportataan omalla peliasiakkaallaan.

Tässä `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` siirtää pelaajan välittömästi (ilman interpolointia), päivittää maakosketuksen uudessa sijainnissa ja nollaa nopeuden, joten pelaaja ei jatka uppoamista teleporttauksen jälkeen.

## Käyttö avatarissa tai propissa [#use-it-outside-a-world]

Käytä esimerkkiä maailmaskriptinä. Maailmaskriptit voivat aina siirtää pelaajaa. Myös avatarin tai propin skripti voi kutsua samaa funktiota, mutta peli siirtää pelaajaa vain, jos maailma sallii lentämisen ja pelaajan asetus liikkumisesta ilman omaa syötettä sallii kyseisen avatarin tai propin (oletuksena pelaajan oman ja ystävien sisällön). Muuten kutsulla ei ole vaikutusta eikä se anna virheilmoitusta. Ehdot kuvataan kohdassa [Metodien käyttöoikeudet](../api/player-api#who-can-call-what).

## Testaus [#test-it]

Kokoa maailma, hyppää veteen ja sukella kokonaan veden alle. Pelaaja päätyy kohdesijaintiin, ja päävalikon Lua-konsoliin tulee viesti "Teleporting" kerran jokaisesta teleporttauksesta.
