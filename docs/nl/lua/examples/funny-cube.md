---
title: "Kubus met wisselende draaias"
description: "Een propscript dat de kubus om een willekeurige as laat draaien en elke 10 seconden naar een willekeurige positie in de buurt verplaatst."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Deze prop draait om een willekeurige as. Elke 10 seconden springt de prop naar een willekeurige positie in de buurt van het beginpunt en kiest het script een nieuwe draaias. Het was de eerste testcase van het scriptingteam en laat de basisopbouw van de meeste scripts zien. De initialisatie gebeurt in `Start`, waarna `Update` elk frame de eigen Transform een beetje wijzigt.

## Configuratie [#setup]

1. Maak een kubus en voeg een `CVR Spawnable` toe, zodat de kubus het hoofdobject van de prop is.
2. Voeg een `CVR Lua ClientBehaviour` toe aan dezelfde kubus. Laat "Run only for Prop's Spawner" ingeschakeld.
3. Maak een CVR Lua Script met de naam `funnycube.lua` en de onderstaande code. Sleep het script naar het veld Script Asset.
4. Upload de kubus als prop.

## Code [#code]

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

## Werking [#how-it-works]

De component staat op het hoofdobject van de prop, dus `transform` geldt voor de hele prop. Omdat die tot de eigen content van het script behoort, mag het script de prop verplaatsen. Staat de component op een onderliggend object, dan beweegt alleen dat object.

`transform.position` is een waarde. Bij het uitlezen ontstaat een kopie, zodat `originalPosition` het beginpunt behoudt terwijl de kubus beweegt. Vectoren ondersteunen `+` en `*`, dus de nieuwe positie is het beginpunt plus een willekeurige afwijking binnen een bol van 1 m. De rotatie per frame is de draaias vermenigvuldigd met het aantal graden voor dat frame.

Alles is `local`, behalve de gebeurtenisfuncties, die het spel moet kunnen vinden, en `UnityEngine`. Daardoor kunnen andere scripts de toestand van de kubus niet uitlezen of wijzigen.

Oudere versies van dit voorbeeld riepen elk frame `ForceUpdate()` aan op de `CVRSpawnable` van de prop om synchronisatie af te dwingen. In de huidige build van het spel heeft die aanroep geen effect en bestaat deze alleen nog zodat oude scripts blijven laden. De aanroep is daarom weggelaten.

## Testen [#test-it]

Spawn de prop. De kubus begint te draaien en springt elke 10 seconden naar een andere positie. In de Lua-console van het hoofdmenu verschijnt de melding `print: Funny Cube started` bij `funnycube`.

Alleen de client van de speler die de prop heeft gespawnd voert het script uit, omdat "Run only for Prop's Spawner" aanstaat. Toch ziet iedereen de kubus bewegen. De client van die speler verplaatst het hoofdobject van de prop en de positiesynchronisatie van de prop geeft elke draaiing en sprong door aan de andere spelers. Vraag een vriend om naar de prop te kijken om dit te controleren. Laat de schakelaar bij dit soort scripts ingeschakeld. Als die uitstaat, verplaatst elke client zijn eigen kopie van dezelfde gesynchroniseerde prop op basis van eigen willekeurige waarden, waardoor de kopieën elkaars wijzigingen steeds overschrijven.
