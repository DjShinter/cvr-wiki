---
title: "Hassu kuutio"
description: "Propin skripti pyörittää kuutiota satunnaisen akselin ympäri ja siirtää sen 10 sekunnin välein satunnaiseen paikkaan lähistöllä."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Tämä prop pyörii satunnaisen akselin ympäri ja hyppää 10 sekunnin välein satunnaiseen paikkaan lähelle lähtöpistettä. Samalla vaihtuu pyörimisakseli. Kyseessä oli skriptaustiimin ensimmäinen testitapaus, ja se havainnollistaa useimpien skriptien perusrakennetta. Alustukset tehdään funktiossa `Start`, ja funktiossa `Update` muutetaan oman objektin Transformia hieman jokaisella ruudunpäivityksellä.

## Käyttöönotto [#setup]

1. Luo kuutio ja lisää siihen `CVR Spawnable`, jotta kuutio on propin juuriobjekti.
2. Lisää samaan kuutioon `CVR Lua ClientBehaviour`. Jätä Run only for Prop's Spawner käyttöön.
3. Luo alla olevalla koodilla CVR Lua Script nimeltä `funnycube.lua` ja vedä se Script Asset -kenttään.
4. Lähetä kuutio peliin propina.

## Koodi [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Toimintaperiaate [#how-it-works]

Komponentti on propin juuriobjektissa, joten `transform` viittaa koko propiin. Skripti saa siirtää sitä, koska kyseessä on skriptin oma sisältö. Jos komponentti sijoitetaan lapsiobjektiin, vain kyseinen lapsiobjekti liikkuu.

`transform.position` on arvo, josta lukeminen antaa kopion. Siksi `originalPosition` säilyttää lähtöpisteen kuution liikkuessa. Vektorit tukevat operaattoreita `+` ja `*`, joten uusi sijainti muodostuu lähtöpisteestä ja satunnaisesta siirtymästä säteeltään yhden metrin pallon sisällä. Yhden ruudun aikana tapahtuva kierto puolestaan saadaan kertomalla akseli kyseisen ruudun kiertokulmalla asteina.

Kaikki määritellään avainsanalla `local` lukuun ottamatta tapahtumafunktioita, jotka pelin on löydettävä, sekä muuttujaa `UnityEngine`. Näin muut skriptit eivät pääse lukemaan tai muuttamaan kuution tilaa.

Esimerkin aiemmissa versioissa kutsuttiin metodia `ForceUpdate()` propin `CVRSpawnable`-komponentissa jokaisella ruudunpäivityksellä synkronoinnin pakottamiseksi. Nykyisessä peliversiossa kutsu ei tee mitään, ja se on säilytetty vain vanhojen skriptien lataamisen mahdollistamiseksi. Siksi esimerkissä ei enää käytetä sitä.

## Testaaminen [#test-it]

Tuo prop maailmaan. Se alkaa pyöriä ja hyppää 10 sekunnin välein. Päävalikon Lua-konsolissa näkyy viesti `print: Funny Cube started` skriptille `funnycube`.

Vain propin maailmaan tuoneen pelaajan peliasiakas suorittaa skriptin, koska Run only for Prop's Spawner on käytössä. Kaikki näkevät silti kuution liikkeen, sillä paikallinen peliasiakas liikuttaa propin juuriobjektia ja propin sijainnin synkronointi välittää jokaisen kierron ja hypyn muille pelaajille. Varmista tämä pyytämällä kaveria katsomaan propia. Pidä suoritusvalinta käytössä tällaisessa skriptissä. Jos valinta poistetaan käytöstä, jokaisen pelaajan kopio liikuttaa samaa synkronoitua propia omien satunnaisten valintojensa mukaan ja kopiot kumoavat jatkuvasti toistensa muutokset.
