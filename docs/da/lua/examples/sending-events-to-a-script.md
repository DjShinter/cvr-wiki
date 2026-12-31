---
title: "Brugerdefinerede hændelser mellem scripts"
description: "Kald en global funktion i et andet Lua-script med CallGlobalFunction, og brug dens returværdi."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Et script kan kalde en funktion i et andet script ved at binde det andet scripts `CVR Lua ClientBehaviour` i Bound Objects og kalde `CallGlobalFunction("Name", ...)` på komponenten. På den måde kan en større løsning opdeles i små scripts, f.eks. flere knapper, der giver besked til en fælles controller. Modtagerscriptet skal blot have en global funktion med det angivne navn, defineret på scriptets øverste niveau som `RECEIVE_Touch` nedenfor. Spillet registrerer scriptets globale funktioner én gang, umiddelbart efter at scriptet kører første gang. En funktion, der oprettes senere (f.eks. i `Start`), kan derfor aldrig kaldes på denne måde, og afsenderen får `nil`.

I dette eksempel giver en triggerzone et tællerscript besked om hver collider, der kommer ind i zonen, og tælleren returnerer det samlede antal. Begge scripts skal ligge i samme indhold (avatar, prop eller verden), og eksemplet er lettest at afprøve i en verden.

## Opsætning [#setup]

1. Opret et GameObject med navnet `Counter`, tilføj en `CVR Lua ClientBehaviour`, og giv komponenten modtagerscriptet nedenfor.
2. Opret et GameObject med navnet `Zone` med en `BoxCollider`, hvor Is Trigger er slået til, tilføj en `CVR Lua ClientBehaviour`, og giv komponenten afsenderscriptet nedenfor.
3. Tilføj på komponenten på `Zone` en post i Bound Objects med navnet `OtherScript`, træk `Counter` ind, og vælg dens `CVRLuaClientBehaviour`-komponent med knappen C.

## Modtagerscript [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Afsenderscript [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Funktion [#how-it-works]

`CallGlobalFunction` kører modtagerens funktion med det samme og returnerer resultatet, så `total` indeholder modtagerens tællerværdi. Kun globale funktioner kan kaldes på denne måde. Da `touches` er deklareret som `local`, kan afsenderen hverken læse eller ændre værdien. På den måde kan et scripts interne tilstand holdes privat.

Hvis kaldet ikke kan gennemføres, returnerer det `nil` uden at give en fejlmeddelelse, f.eks. hvis modtageren mangler funktionen eller er stoppet. Hvis modtagerens funktion giver en fejl, stopper modtageren, og afsenderen får `nil` og fortsætter. Modtagerens køretid tæller også med i afsenderens egen tidsgrænse på ét sekund. Hvis modtageren overskrider ét sekund, stopper den først, og afsenderen stopper, så snart den kører næste linje. Hændelsesfunktioner som `Update` og `OnTriggerEnter` kan ikke kaldes på denne måde. Hvis modtageren har defineret den pågældende funktion, stopper kaldet modtageren og skriver f.eks. `Update is a Game Event function, and can't be manually called!` til loggen. Hvis funktionen ikke er defineret, returnerer kaldet blot `nil`.

Begge scripts kører på samme klient, og der sendes ingen data til andre spillere. De øvrige medlemmer, som en reference til Lua-komponenten giver adgang til, er beskrevet under [Lua-komponenten](../api/lua-behaviour).

## Test [#test-it]

Gå ind i zonen. Lua-konsollen i hovedmenuen viser tællerens meddelelse under modtagerscriptets navn og det samlede antal under afsenderscriptets navn. Begge tal stiger for hver collider, der kommer ind i zonen.
