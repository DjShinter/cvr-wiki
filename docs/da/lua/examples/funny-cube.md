---
title: "Terning med tilfældig bevægelse"
description: "Et propscript, der drejer sin terning om en tilfældig akse og hvert tiende sekund flytter den til et tilfældigt sted i nærheden."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Denne prop drejer om en tilfældig akse. Hvert tiende sekund hopper den til en tilfældig position nær udgangspunktet og vælger en ny akse. Det var scriptudviklingsteamets første testeksempel og viser grundformen for de fleste scripts, hvor opsætningen sker i `Start`, og objektets egen transform ændres lidt for hvert billede i `Update`.

## Opsætning [#setup]

1. Opret en terning, og tilføj en `CVR Spawnable`-komponent, så terningen bliver proppens rodobjekt.
2. Tilføj en `CVR Lua ClientBehaviour`-komponent til samme terning. Lad "Run only for Prop's Spawner" være slået til.
3. Opret et CVR Lua Script med navnet `funnycube.lua` og koden nedenfor, og træk det ind i feltet Script Asset.
4. Upload terningen som en prop.

## Kode [#code]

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

## Virkemåde [#how-it-works]

Komponenten sidder på proppens rodobjekt, så `transform` repræsenterer hele proppen. Scriptet må flytte den, fordi den er en del af dit eget indhold. Hvis komponenten sidder på et underobjekt, flytter scriptet kun det pågældende underobjekt.

`transform.position` er en værdi. Når scriptet læser den, får det en kopi. Derfor beholder `originalPosition` udgangspunktet, mens terningen flytter sig. Vektorer understøtter `+` og `*`, så den nye position er udgangspunktet plus en tilfældig forskydning inden for en kugle med radius 1 m, og rotationen pr. billede er aksen ganget med antallet af grader for det aktuelle billede.

Alle variabler er `local`, bortset fra hændelsesfunktionerne, som spillet skal kunne finde, og `UnityEngine`. Det forhindrer andre scripts i at læse eller ændre terningens tilstand.

Ældre versioner af eksemplet kaldte `ForceUpdate()` på proppens `CVRSpawnable` for hvert billede for at synkronisere den. I det aktuelle spilbuild har kaldet ingen virkning og findes kun, for at ældre scripts stadig kan indlæses. Derfor er det udeladt.

## Test [#test-it]

Spawn proppen. Den begynder at dreje og hopper hvert tiende sekund. Lua-konsollen i hovedmenuen viser `print: Funny Cube started` for `funnycube`.

Kun din klient kører scriptet, fordi "Run only for Prop's Spawner" er slået til, men alle spillere ser terningen bevæge sig. Din klient flytter proppens rodobjekt, og proppens positionssynkronisering overfører hver drejning og hvert hop til de andre spillere. Bed en ven om at holde øje med proppen for at kontrollere det. Lad indstillingen være slået til for et script som dette. Hvis den er slået fra, flytter hver spillers kopi den samme synkroniserede prop ud fra sine egne tilfældige valg, så kopierne hele tiden overskriver hinandens ændringer.
