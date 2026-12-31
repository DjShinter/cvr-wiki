---
title: "Deaktivering av GameObject i hjemmeinstansen"
description: "Skjul et GameObject i innholdet ditt mens den lokale spilleren er i en frakoblet hjemmeinstans, ved hjelp av InstancesAPI.IsHomeInstance og et Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Skriptet skjuler ett GameObject mens du er i en frakoblet hjemmeinstans, for eksempel et skilt med teksten «besøk verdenen min», som er overflødig hjemme. Eksemplet viser hvordan du får tilgang til et annet objekt via Bound Object, hvordan du sjekker at bindingen fungerer, og hvordan du leser instansens tilstand fra `InstancesAPI`.

Skriptet fungerer på en avatar, en prop eller en verden så lenge objektet du vil skjule, ligger i samme innholdselement. `SetActive` fungerer nemlig bare på objekter i skriptets eget innhold.

## Oppsett [#setup]

1. Legg til en `CVR Lua ClientBehaviour` på et valgfritt GameObject i innholdet ditt.
2. Trykk på Add Bound Object under Bound Objects, skriv inn `TargetGameObject` som navn og dra objektet du vil skjule, inn i verdifeltet.
3. Opprett et CVR Lua Script med koden nedenfor og dra det inn i Script Asset.

## Kode [#code]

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

## Virkemåte [#how-it-works]

`BoundObjects.TargetGameObject` er `nil` når oppføringen er tom eller peker på noe utenfor innholdet ditt. Skriptet sjekker derfor dette først og skriver en melding i stedet for å feile. Uten kontrollen ville et kall til `SetActive` på `nil` gitt en feil og stoppet skriptet.

`InstancesAPI.IsHomeInstance` er bare `true` i en frakoblet hjemmeinstans. Dette er kopien av hjemmeverdenen din som spillet laster inn uten å koble til en tjener, for eksempel når Home Instance Privacy (Settings, General) er satt til Offline eller når spillet ikke får opprettet en tilkoblet instans for deg. Med alle andre tilgangsnivåer oppretter spillet en tilkoblet instans av hjemmeverdenen når du starter spillet eller går hjem. Der er verdien `false`, som i alle andre instanser. Skriptet leser verdien én gang, i `Start`, slik at resultatet gjenspeiler hvor innholdet ble lastet inn.

Endringen skjer bare på klientene som kjører skriptet. I en verden kjører alle spillere skriptet og sjekker om de selv er hjemme. På en avatar eller prop der innstillingen for å kjøre skriptet bare for eieren er slått på, kjører bare du skriptet, så objektet skjules bare på din skjerm.

## Testing [#test-it]

Velg en verden med objektet som hjemmeverden, eller ta avataren eller proppen med dit. Sett Home Instance Privacy til Offline og gå hjem. Objektet skjules, og Lua-konsollen viser meldingen med "Disabling". I alle tilkoblede instanser, også den som opprettes når du går hjem med et annet tilgangsnivå, forblir objektet synlig, og konsollen viser den andre meldingen. Hvis du ser "Target GameObject not bound", sjekk oppføringen under Bound Objects og skriptloggen for å finne årsaken.
