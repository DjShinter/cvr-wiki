---
title: "Skriptkomponent for Lua"
description: "Medlemmene på den globale verdien Script (CVRLuaClientBehaviour) for å identifisere og stoppe skriptet, lese globale verdier og kalle globale funksjoner i andre skript."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Den globale verdien `Script` er selve `CVR Lua ClientBehaviour`-komponenten som kjører skriptet. Med denne kan du stoppe skriptet (`Crash`, `Destroy`), finne ut hvor det kjører (`GetPath`, `GetOwnerID`, `GetObjectID`) og lese globale verdier eller kalle globale funksjoner i andre skript du har en referanse til. Det er slik skriptene kommuniserer med hverandre, siden Lua ikke har et eget meldingssystem.

## Oppslag av skriptkomponenter [#getting-a-behaviour]

`Script` viser til skriptets egen komponent. For å få tilgang til et annet skript kan du binde `CVR Lua ClientBehaviour`-komponenten i [Bound Objects](./globals#bound-objects) (bruk C-knappen for å velge komponenten i stedet for GameObject-et), eller slå den opp med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på et GameObject. Begge fremgangsmåtene gir tilgang til de samme medlemmene.

I tillegg til medlemmene nedenfor har skriptkomponenten de vanlige komponentmedlemmene `gameObject`, `transform`, `name`, `tag`, `enabled` (som du bare kan endre på skriptkomponenter i ditt eget innhold), `isActiveAndEnabled`, `CompareTag` og metodene i `GetComponent`-familien.

## Egenskaper [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Hash : string` | SHA-512-hashverdien for skriptteksten, kodet i Base64. |
| `HashBytes : byte[]` | Samme hashverdi som byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Navnet på skriptressursen, slik det vises i Lua-konsollen. |
| `PathArray : string[]` | Navnene på GameObject-ene i stien fra objektet rett under scenens øverste objekt ned til GameObject-et med skriptkomponenten. Selve det øverste objektet er utelatt. For en prop begynner stien med proppens rotobjekt (objektet med `CVR Spawnable`). For en avatar begynner stien med spillets egne objekter over avatarens rotobjekt (`[PlayerAvatar]` for andre spillere), etterfulgt av avatarens rotobjekt. Hvis komponenten ligger på et av de øverste objektene, inneholder stien bare navnet på dette GameObject-et. |
| `IsScriptInitialized : bool` | Angir om skriptet er ferdig innlastet. |
| `Globals : Table` | Skriptets tabell over globale verdier. |

## Metoder [#methods]

| Metode | Beskrivelse |
| --- | --- |
| `Crash(string message) : void` | Logger `message` som en feil og stopper skriptet. Komponenten deaktiveres og mottar ingen flere hendelseskall. Den blir stående på GameObject-et. Spillerne får ingen melding om feilen, som vises i loggen og Lua-konsollen. |
| `Destroy(string message) : void` | Gjør det samme som `Crash` og fjerner deretter komponenten. |
| `GetPath() : string` | `/` etterfulgt av leddene i `PathArray` med `/` mellom dem. |
| `GetOwnerID() : string` | Bruker-ID-en til spilleren som bruker avataren eller satte ut proppen. `"SYSTEM"` for verdener. |
| `GetObjectID() : string` | Ressurs-ID-en til avataren, proppen eller verdenen skriptet tilhører. |
| `CallGlobalFunction(string name, ...) : value` | Kaller den globale funksjonen `name` i det aktuelle skriptet med et vilkårlig antall argumenter og returnerer resultatet. Se nedenfor. |
| `GetGlobalBoolean(string name) : bool?` | Den globale verdien som en boolsk verdi, eller `nil` hvis skriptet ikke kjører. |
| `GetGlobalNumber(string name) : number?` | Den globale verdien som et tall, eller `nil` hvis skriptet ikke kjører. |
| `GetGlobalString(string name) : string?` | Den globale verdien som en tekststreng, eller `nil` hvis skriptet ikke kjører. |
| `GetGlobalTable(string name) : table?` | Skrivebeskyttet tilgang til den globale tabellen, eller `nil` hvis skriptet ikke kjører. |

`Crash` og `Destroy` er nyttige når skriptet oppdager at det ikke kan utføre oppgaven sin, for eksempel fordi en oppføring i Bound Objects mangler eller fordi skriptet kjører på feil innholdstype. Uten en melding logger `Crash` teksten `The Lua Script called the Crash(msg) function.`, mens `Destroy` logger `The Lua Script called the $Destroy`. Et stoppet skript forblir stoppet til innholdet lastes inn på nytt.

## Kall til andre skript [#calling-another-script]

`CallGlobalFunction` kjører funksjonen i det andre skriptet med en gang og returnerer funksjonens resultat. Begge skriptene kjører på samme klient, og ingenting sendes til andre spillere. Følgende regler gjelder.

| Situasjon | Hva som skjer |
| --- | --- |
| Det andre skriptet har ingen global funksjon med det navnet | Ingen funksjon kjøres, og du får `nil`. |
| Det andre skriptet har stoppet | Ingen funksjon kjøres, og du får `nil`. |
| Funksjonen gir en feil eller kjører i mer enn ett sekund | Det andre skriptet stopper på samme måte som ved feil i en av dets egne hendelser. Skriptet ditt fortsetter å kjøre og får `nil`. |
| `name` er en av det andre skriptets hendelsesfunksjoner (`Start`, `Update`, `OnTriggerEnter` og lignende) | Kallet avvises, og det andre skriptet stopper med feilen `... is a Game Event function, and can't be manually called!` |

Bare globale verdier og funksjoner er tilgjengelige på denne måten. Andre skript kan verken kalle funksjoner eller lese variabler som er deklarert med `local`. Det er det viktigste virkemiddelet for å holde interne deler av skriptet private. Ethvert skript som får en referanse til skriptkomponenten din, også skript på andre avatarer, propper eller i verdenen, kan kalle de globale funksjonene dine, lese globale verdier via `Globals`, stoppe skriptet med `Crash` og fjerne komponenten med `Destroy`. Alle disse kallene kan gjøres på tvers av innholdsgrensene, så sjekk argumentene du mottar, og lagre tilstand som andre ikke skal kunne lese, i variabler deklarert med `local` (se [Sikkerhet](../security#rule-1-scope)).

## Eksempel [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

Eksempelet [Sending av egendefinerte hendelser til et skript](../examples/sending-events-to-a-script) viser oppsettet trinn for trinn.
