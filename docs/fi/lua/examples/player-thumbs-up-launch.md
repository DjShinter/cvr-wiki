---
title: "Pelaajan sinkaisu peukalo ylös -eleellä"
description: "Maailmaskripti sinkauttaa paikallisen pelaajan ylöspäin, kun tämä tekee peukalo ylös -eleen molemmilla käsillä."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Maailmaskripti sinkauttaa paikallisen pelaajan ilmaan, kun pelaaja tekee kummallakin kädellä peukalo ylös -eleen. Esimerkki havainnollistaa, miten pelaajan eleet luetaan ominaisuudesta `Player.Core`, miten toiminto tehdään kerran elettä kohden eikä jokaisella ruudulla ja miten pelaajaa liikutetaan metodilla `LaunchCharacter`.

## Käyttöönotto [#setup]

1. Lisää `CVR Lua ClientBehaviour` mihin tahansa maailman GameObjectiin.
2. Luo alla olevasta koodista CVR Lua Script ja vedä se Script Asset -kenttään.

## Koodi [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Toimintaperiaate [#how-it-works]

`Player.Core` sisältää pelaajan Animator-komponentin ydinparametrien arvot. `GestureLeftIdx` ja `GestureRightIdx` ilmaisevat kummankin käden eleen kokonaisluvuksi pyöristettynä. Arvo `2` tarkoittaa peukalo ylös -elettä, ja muut arvot on lueteltu kohdassa [Eleiden arvot](../api/player-api#gesture-values). Skripti säilyttää edellisen ruudun tilan muuttujassa `wasThumbsUp`, joten yhtäjaksoinen ele sinkauttaa pelaajan vain kerran.

`LaunchCharacter(velocity, overrideVerticalVelocity)` lisää annetun nopeuden pelaajan liikkeeseen. Kun toinen argumentti on `true`, pystysuuntainen nopeus korvataan eikä nopeuksia lasketa yhteen. Hyppy ulottuu siis yhtä korkealle riippumatta siitä, seisooko pelaaja maassa vai putoaako tämä. Peli pitää maassa seisovan pelaajan maakosketuksessa, joten `PauseGroundConstraint()` vapauttaa pelaajan juuri ennen sinkaisua 0,1 sekunniksi. Jokainen peliasiakas suorittaa oman kopionsa maailmaskriptistä ja sinkauttaa vain paikallisen pelaajan.

## Käyttö avatarissa tai propissa [#use-it-outside-a-world]

Maailmaskriptinä esimerkki toimii aina. Avatarissa tai propissa `LaunchCharacter`, `PauseGroundConstraint` ja `AddForce` vaikuttavat vain, jos maailma sallii lentämisen ja pelaajan asetus liikkumisesta ilman omaa syötettä sallii kyseisen sisällön. Muussa tapauksessa niillä ei ole vaikutusta. Ehdot kuvataan kohdassa [Metodien käyttöoikeudet](../api/player-api#who-can-call-what).

## Testaus [#test-it]

Kokoa maailma, liity siihen VR-tilassa ja tee peukalo ylös -ele molemmilla käsillä. Pelaaja lentää kerran ylöspäin. Laske kädet ja toista ele, niin pelaaja sinkoutuu uudelleen ilmaan. Päävalikon Lua-konsoli näyttää viestin joka kerta.
