---
title: "Egendefinerte hendelser mellom skript"
description: "Kall en global funksjon i et annet Lua-skript med CallGlobalFunction, og bruk returverdien."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Et skript kan kalle en funksjon i et annet skript ved å binde det andre skriptets `CVR Lua ClientBehaviour` i sine Bound Objects og kalle `CallGlobalFunction("Name", ...)` på komponenten. På denne måten kan du dele opp et større prosjekt i små skript, for eksempel med flere knapper som rapporterer til én kontroller. Mottakerskriptet trenger bare en global funksjon med det aktuelle navnet, definert på øverste nivå i skriptet slik som `RECEIVE_Touch` nedenfor. Spillet registrerer de globale funksjonene én gang, rett etter at skriptet er kjørt første gang. En funksjon som opprettes senere (for eksempel i `Start`), blir derfor aldri kalt, og avsenderen får `nil` tilbake.

I dette eksemplet rapporterer en utløsersone hver collider som kommer inn i sonen, til et telleskript som returnerer antallet registrerte collidere. Begge skriptene må ligge i samme innhold (avatar, prop eller verden), og det er enklest å prøve eksemplet i en verden.

## Oppsett [#setup]

1. Opprett et GameObject med navnet `Counter`, legg til en `CVR Lua ClientBehaviour` og knytt mottakerskriptet nedenfor til komponenten.
2. Opprett et GameObject med navnet `Zone` med en `BoxCollider` der Is Trigger er aktivert. Legg til en `CVR Lua ClientBehaviour` og knytt avsenderskriptet nedenfor til komponenten.
3. Legg til en oppføring i Bound Objects på skriptkomponenten til `Zone` med navnet `OtherScript`, dra inn `Counter` og bruk C-knappen til å velge komponenten `CVRLuaClientBehaviour`.

## Mottakerskript [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Avsenderskript [#sending-script]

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

## Virkemåte [#how-it-works]

`CallGlobalFunction` kjører mottakerens funksjon med en gang og returnerer resultatet, slik at `total` inneholder telleren fra mottakeren. Bare globale funksjoner kan kalles på denne måten. Siden `touches` er `local`, kan avsenderen verken lese eller endre variabelen. Slik holder du tilstanden til skriptet privat.

Kallet mislykkes uten feilmelding hvis det ikke kan kjøres. Avsenderen får `nil` hvis mottakeren mangler funksjonen eller har stoppet. Hvis funksjonen hos mottakeren gir en feil, stopper mottakerskriptet, mens avsenderen får `nil` og fortsetter. Tiden mottakeren bruker, teller også med i avsenderens egen tidsgrense på ett sekund. Hvis mottakeren overskrider ett sekund, stopper den først, og avsenderen stopper så snart den kjører neste linje. Hendelsesfunksjoner som `Update` eller `OnTriggerEnter` kan ikke kalles på denne måten. Hvis mottakeren definerer funksjonen, stopper kallet mottakeren og logger for eksempel `Update is a Game Event function, and can't be manually called!`. Hvis funksjonen ikke er definert, får avsenderen bare `nil`.

Begge skriptene kjører på samme klient, og ingen data sendes til andre spillere. Andre medlemmer som er tilgjengelige via en referanse til skriptkomponenten, er oppført under [Skriptkomponent for Lua](../api/lua-behaviour).

## Testing [#test-it]

Gå inn i sonen. Lua-konsollen i hovedmenyen viser meldingen fra telleren under mottakerskriptets navn og totalantallet under avsenderskriptets navn. Begge tallene øker hver gang en collider kommer inn i sonen.
