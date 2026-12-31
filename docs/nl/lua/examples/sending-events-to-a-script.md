---
title: "Eigen gebeurtenissen tussen scripts"
description: "Een globale functie in een ander Lua-script aanroepen met CallGlobalFunction en de retourwaarde gebruiken."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Een script kan een functie in een ander script aanroepen door de `CVR Lua ClientBehaviour` van het andere script onder Bound Objects te koppelen en daarop `CallGlobalFunction("Name", ...)` aan te roepen. Zo is een grotere opstelling in kleine scripts op te delen, bijvoorbeeld met verschillende knoppen die gegevens doorgeven aan één besturingsscript. Het ontvangende script hoeft alleen een globale functie met die naam te bevatten, die op het hoogste niveau van het script is gedefinieerd, zoals `RECEIVE_Touch` hieronder. Het spel registreert de globale functies eenmaal, direct na de eerste uitvoering van het script. Een functie die pas later wordt aangemaakt (bijvoorbeeld binnen `Start`) is dus niet op deze manier aan te roepen. De aanroeper krijgt dan `nil` terug.

In dit voorbeeld meldt een triggergebied elke collider die het gebied betreedt bij een tellerscript. De teller geeft het aantal geregistreerde colliders terug. Beide scripts moeten tot dezelfde content behoren (avatar, prop of wereld). Het voorbeeld is het gemakkelijkst te testen in een wereld.

## Configuratie [#setup]

1. Maak een GameObject met de naam `Counter` aan, voeg een `CVR Lua ClientBehaviour` toe en wijs het onderstaande ontvangende script toe.
2. Maak een GameObject `Zone` aan met een `BoxCollider` waarvan Is Trigger aanstaat. Voeg een `CVR Lua ClientBehaviour` toe en wijs het onderstaande verzendende script toe.
3. Voeg aan de component op `Zone` een Bound Object met de naam `OtherScript` toe. Sleep `Counter` naar de koppeling en selecteer met de knop C de component `CVRLuaClientBehaviour`.

## Ontvangend script [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Verzendend script [#sending-script]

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

## Werking [#how-it-works]

`CallGlobalFunction` voert de functie van het ontvangende script direct uit en geeft het resultaat terug. `total` bevat dus de tellerstand van dat script. Alleen globale functies zijn op deze manier aanroepbaar. Omdat `touches` als `local` is gedeclareerd, kan het verzendende script die variabele niet lezen of wijzigen. Zo blijft de toestand van een script privé.

Als de aanroep niet kan worden uitgevoerd, blijft een foutmelding uit. Als de functie ontbreekt of het ontvangende script is gestopt, krijgt de aanroeper `nil` terug. Leidt de aangeroepen functie tot een fout, dan stopt het ontvangende script en gaat het verzendende script verder met `nil` als retourwaarde. De uitvoeringstijd van de ontvanger telt ook mee voor de eigen tijdslimiet van één seconde van de verzender. Overschrijdt de ontvanger die seconde, dan stopt eerst de ontvanger en vervolgens de verzender zodra die de volgende regel uitvoert. Namen van gebeurtenisfuncties zoals `Update` of `OnTriggerEnter` zijn op deze manier niet aanroepbaar. Als de ontvanger de betreffende functie bevat, stopt die door de aanroep en verschijnt bijvoorbeeld de melding `Update is a Game Event function, and can't be manually called!`. Als de functie ontbreekt, krijgt de aanroeper alleen `nil` terug.

Beide scripts draaien op dezelfde client en er gaan geen gegevens naar andere spelers. [Lua-scriptinstantie](../api/lua-behaviour) beschrijft de overige API-elementen die via een referentie naar de scriptinstantie beschikbaar zijn.

## Testen [#test-it]

Loop het triggergebied binnen. De Lua-console in het hoofdmenu toont de melding van de teller onder de naam van het ontvangende script en het totaal onder de naam van het verzendende script. Beide waarden lopen op bij elke collider die het gebied betreedt.
