---
title: "Roterende kube"
description: "Et propskript som roterer en kube rundt en tilfeldig akse og flytter den til et tilfeldig punkt i nærheten hvert tiende sekund."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Denne proppen roterer rundt en tilfeldig akse. Hvert tiende sekund hopper kuben til et tilfeldig punkt nær startposisjonen og velger en ny akse. Dette var skriptteamets første testeksempel og viser den grunnleggende oppbygningen i de fleste skript. Oppsettet skjer i `Start`, og skriptet endrer posisjonen eller rotasjonen til sitt eget objekt litt for hvert bilde i `Update`.

## Oppsett [#setup]

1. Opprett en kube og legg til en `CVR Spawnable`, slik at kuben blir proppens rotobjekt.
2. Legg til en `CVR Lua ClientBehaviour` på samme kube. La "Run only for Prop's Spawner" være slått på.
3. Opprett et CVR Lua Script med navnet `funnycube.lua` og koden nedenfor, og dra det inn i feltet Script Asset.
4. Last opp kuben som en prop.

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

## Virkemåte [#how-it-works]

Komponenten ligger på proppens rotobjekt, så `transform` gjelder hele proppen. Siden den tilhører ditt eget innhold, kan skriptet flytte den. Hvis du plasserer komponenten på et underordnet objekt, flyttes bare det objektet.

`transform.position` er en verditype. Når skriptet leser den, får det en kopi, slik at `originalPosition` beholder startposisjonen mens kuben flytter seg. Vektorer støtter `+` og `*`, så den nye posisjonen er startposisjonen pluss en tilfeldig forskyvning innenfor en kule med radius på 1 m. Rotasjonen per bilde er aksen multiplisert med antall grader for dette bildet.

Alt er `local` unntatt hendelsesfunksjonene, som spillet må finne, og `UnityEngine`. Det hindrer andre skript i å lese eller endre kubens tilstand.

Eldre utgaver av eksemplet kalte `ForceUpdate()` på proppens `CVRSpawnable` for hvert bilde for å synkronisere proppen. I gjeldende spillbuild har kallet ingen virkning og finnes bare for at gamle skript fortsatt skal kunne lastes inn. Derfor er det utelatt.

## Testing [#test-it]

Sett ut proppen. Kuben begynner å rotere og hopper hvert tiende sekund. Lua-konsollen i hovedmenyen viser `print: Funny Cube started` for `funnycube`.

Bare din klient kjører skriptet fordi "Run only for Prop's Spawner" er slått på, men alle ser kuben bevege seg. Klienten din flytter proppens rotobjekt, og posisjonssynkroniseringen for proppen overfører hver rotasjon og hvert hopp til de andre spillerne. Be en venn følge med på proppen for å kontrollere dette. La innstillingen være på for et slikt skript. Hvis du slår den av, flytter hver spillers kopi den samme synkroniserte proppen ut fra egne tilfeldige valg, slik at kopiene stadig overskriver hverandres endringer.
