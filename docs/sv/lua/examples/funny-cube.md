---
title: "Kub med slumpmässig rörelse"
description: "Ett propskript som roterar en kub kring en slumpmässig axel och flyttar den till en slumpmässig plats i närheten var tionde sekund."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Propen roterar kring en slumpmässigt vald axel. Var tionde sekund hoppar den till en slumpmässig plats nära utgångsläget och väljer en ny rotationsaxel. Det här var skriptteamets första testfall och visar hur de flesta skript byggs upp. Utgångsläget ställs in i `Start` och objektets egen Transform ändras lite för varje bildruta i `Update`.

## Konfiguration [#setup]

1. Skapa en kub och lägg till en `CVR Spawnable` på den så att kuben blir propens rotobjekt.
2. Lägg till en `CVR Lua ClientBehaviour` på samma kub. Låt "Run only for Prop's Spawner" vara aktiverat.
3. Skapa ett CVR Lua Script med namnet `funnycube.lua` och koden nedan. Dra det till fältet Script Asset.
4. Ladda upp kuben som en prop.

## Kod [#code]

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

## Funktion [#how-it-works]

Komponenten sitter på propens rotobjekt, så `transform` avser hela propen. Eftersom den ingår i skriptets eget innehåll får skriptet flytta den. Om komponenten i stället placeras på ett underordnat objekt flyttas bara det objektet.

`transform.position` är ett värde som kopieras vid läsning. Därför behåller `originalPosition` utgångsläget medan kuben rör sig. Vektorer stöder `+` och `*`, så den nya positionen utgörs av startpositionen plus en slumpmässig förskjutning inom en sfär med radien 1 m. Rotationen per bildruta är axeln multiplicerad med antalet grader för den aktuella bildrutan.

Allt är `local` utom händelsefunktionerna, som spelet måste kunna hitta, och `UnityEngine`. Det hindrar andra skript från att läsa eller ändra kubens tillstånd.

Äldre versioner av exemplet anropade `ForceUpdate()` på propens `CVRSpawnable` vid varje bildruta för att synkronisera propen. I den aktuella spelbuilden har anropet ingen effekt och finns kvar enbart för att äldre skript fortfarande ska kunna läsas in. Det har därför utelämnats.

## Testning [#test-it]

Spawna propen. Den börjar rotera och hoppar var tionde sekund. I huvudmenyns Lua-konsol visas `print: Funny Cube started` för `funnycube`.

Bara klienten som spawnade propen kör skriptet eftersom "Run only for Prop's Spawner" är aktiverat, men alla ser kubens rörelser. Ägarens klient flyttar propens rotobjekt och propens positionssynkronisering förmedlar varje rotation och hopp till övriga spelare. Be en vän titta på propen för att kontrollera detta. Låt kryssrutan vara markerad för skript av det här slaget. Om den avmarkeras flyttar varje spelares skriptkopia samma synkroniserade prop utifrån egna slumpmässiga val, så att kopiorna hela tiden skriver över varandra.
