---
title: "Inactief GameObject in de thuisinstantie"
description: "Een GameObject in de content verbergen zolang de lokale speler zich in een offline thuisinstantie bevindt, met InstancesAPI.IsHomeInstance en een Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Dit script verbergt één GameObject zolang de speler zich in een offline thuisinstantie bevindt, bijvoorbeeld een bord met een uitnodiging om de wereld te bezoeken dat in de thuisinstantie overbodig is. Het voorbeeld laat zien hoe een script via een Bound Object een ander object benadert, controleert of de koppeling is gelukt en via `InstancesAPI` de toestand van de instantie uitleest.

Het script werkt op een avatar, een prop of een wereld, zolang het te verbergen object binnen dezelfde content staat. `SetActive` werkt namelijk alleen op objecten binnen de eigen content van het script.

## Configuratie [#setup]

1. Voeg een `CVR Lua ClientBehaviour` toe aan een willekeurig GameObject in de content.
2. Klik onder Bound Objects op Add Bound Object, voer `TargetGameObject` in als naam en sleep het te verbergen object naar het waardeveld.
3. Maak een CVR Lua Script met de onderstaande code en sleep dit naar Script Asset.

## Code

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Werking [#how-it-works]

`BoundObjects.TargetGameObject` is `nil` als het veld leeg is of naar een object buiten de eigen content verwijst. Daarom controleert het script de waarde eerst en schrijft het zo nodig een melding. Zonder die controle zou een aanroep van `SetActive` op `nil` tot een fout leiden en het script stoppen.

`InstancesAPI.IsHomeInstance` is alleen `true` in een offline thuisinstantie. Dat is de kopie van de thuiswereld die het spel laadt zonder verbinding met een server, bijvoorbeeld als Home Instance Privacy (Settings, General) op Offline staat of als het spel geen online instantie voor de speler kan maken. Bij elke andere privacyinstelling maakt het spel bij het starten of terugkeren naar de thuiswereld een online instantie van die wereld aan. De waarde is daar `false`, net als in elke andere instantie. Het script leest de waarde eenmaal uit, in `Start`, zodat het resultaat overeenkomt met de instantie waarin de content is geladen.

De wijziging vindt alleen plaats op de clients die het script uitvoeren. In een wereld voert elke speler het script uit en controleert het script de eigen toestand van de thuisinstantie. Op een avatar of prop met de schakelaar voor uitvoering alleen door de eigenaar ingeschakeld, voert alleen de client van de eigenaar het script uit. Het object is dan alleen op het scherm van die speler verborgen.

## Testen [#test-it]

Stel een wereld die het object bevat in als thuiswereld of neem de avatar of prop mee naar de thuiswereld. Stel Home Instance Privacy in op Offline en ga naar de thuiswereld. Het object wordt verborgen en de Lua-console toont de melding "Disabling". In elke online instantie, inclusief de instantie die bij het terugkeren naar de thuiswereld met een andere privacyinstelling wordt aangemaakt, blijft het object zichtbaar en toont de console de andere melding. Controleer bij de melding "Target GameObject not bound" de vermelding onder Bound Objects en het logbestand van het script om de oorzaak te achterhalen.
