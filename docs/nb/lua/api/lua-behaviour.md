---
title: "Skriptkomponent for Lua"
description: "Medlemmene på den globale verdien Script (CVRLuaClientBehaviour) gir opplysninger om skriptet, lar det avbryte kjøringen eller fjerne komponenten og gir tilgang til globale verdier og funksjoner i andre skript."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Den globale verdien `Script` viser til instansen av `CVRLuaClientBehaviour` som kjører skriptet. Via komponenten kan du stoppe skriptet med `Crash` eller `Destroy` og bruke `GetPath`, `GetOwnerID` og `GetObjectID` til å finne ut hvor det kjører. Har du en referanse til et annet skript, kan du lese de globale verdiene og kalle de globale funksjonene der.

## Oppslag av skriptkomponenter [#getting-a-behaviour]

`Script` viser til skriptets egen komponent. For å få tilgang til et annet skript kan du binde `CVRLuaClientBehaviour`-komponenten i `BoundObjects` eller slå den opp med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på et GameObject du har tilgang til. Begge fremgangsmåtene gir tilgang til de samme medlemmene.

Skriptkomponenten har dessuten de vanlige komponentmedlemmene `gameObject`, `transform`, `name`, `tag`, `enabled` (skrivbar bare på skriptkomponenter i det samme innholdet), `isActiveAndEnabled` og `CompareTag`, samt metodene i `GetComponent*`-familien.

## Egenskaper [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Hash : string` | SHA-512-hashverdi for skriptteksten, kodet i Base64. |
| `HashBytes : byte[]` | Den samme hashverdien representert som byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Navnet på skriptressursen. |
| `PathArray : string[]` | De enkelte leddene i skriptkomponentens sti gjennom hierarkiet. |
| `IsScriptInitialized : bool` | Angir om skriptet er ferdig initialisert. |
| `Globals : Table` | Skriptets tabell over globale verdier. |

## Metoder [#methods]

| Metode | Beskrivelse |
| --- | --- |
| `Crash(string message) : void` | Logger `message` som en feil og viser en feilmelding i et eget vindu. Metoden deaktiverer komponenten og forkaster tolken, mens komponenten blir stående på GameObject-et. |
| `Destroy(string message) : void` | Fjerner komponenten etter å ha gjort det samme som `Crash`. |
| `GetPath() : string` | Returnerer en sti som begynner med `/`, fulgt av leddene i `PathArray` med `/` mellom dem. |
| `GetOwnerID() : string` | Returnerer bruker-ID-en til spilleren som bruker avataren eller satte ut proppen, eller `"SYSTEM"` for verdener. |
| `GetObjectID() : string` | Returnerer ressurs-ID-en til avataren, proppen eller verdenen skriptet tilhører. |
| `CallGlobalFunction(string name, ...) : value` | Kaller den globale funksjonen som `name` angir, med et vilkårlig antall argumenter, og returnerer resultatet. Kall til hendelsesfunksjoner som `Start`, `Update` og `OnTriggerEnter` gir en feil. |
| `GetGlobalBoolean(string name) : bool?` | Leser den globale verdien som en boolsk verdi. Hvis skriptet ikke kjører, returnerer metoden `nil`. |
| `GetGlobalNumber(string name) : number?` | Leser den globale verdien som tall. |
| `GetGlobalString(string name) : string?` | Leser den globale verdien som tekststreng. |
| `GetGlobalTable(string name) : table?` | Gir skrivebeskyttet tilgang til den globale tabellen. |

Tilgangen gjelder bare globale verdier og funksjoner, så andre skript kan ikke lese variabler eller kalle funksjoner som er deklarert med `local`. Det er den viktigste måten å holde interne variabler og funksjoner private på (se [Sikkerhet](../security#rule-1-scope)).

## Eksempel [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
