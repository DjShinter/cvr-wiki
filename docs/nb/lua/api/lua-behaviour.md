---
title: "Lua Behaviour"
description: "Medlemmene til den globale verdien Script (CVRLuaClientBehaviour) lar deg identifisere og stoppe skriptet og få tilgang til globale verdier og funksjoner i andre skript."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Den globale verdien `Script` er selve instansen av `CVRLuaClientBehaviour` som kjører skriptet. Gjennom den kan du stoppe skriptet (`Crash`, `Destroy`), finne ut hvor det kjører (`GetPath`, `GetOwnerID`, `GetObjectID`) og lese globale verdier eller kalle globale funksjoner i andre skript du har en referanse til.

## Finne skriptkomponenten

Med `Script` får du din egen skriptkomponent. For å nå et annet skript kan du enten binde komponenten `CVRLuaClientBehaviour` i `BoundObjects` eller slå den opp med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på et GameObject du har tilgang til. Begge metodene gir deg de samme medlemmene.

Skriptkomponenten har også de vanlige komponentmedlemmene `gameObject`, `transform`, `name`, `tag`, `enabled` (du kan bare endre det på skriptkomponenter i ditt eget innhold), `isActiveAndEnabled`, `CompareTag` og metodene i `GetComponent*`-familien.

## Egenskaper

| Navn | Beskrivelse |
| --- | --- |
| `Hash : string` | SHA-512-hashverdien til skriptteksten, kodet med Base64. |
| `HashBytes : byte[]` | Samme hashverdi som en tabell med byteverdier. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Navnet på skriptressursen. |
| `PathArray : string[]` | De enkelte leddene i stien til skriptkomponenten i hierarkiet. |
| `IsScriptInitialized : bool` | Om skriptet er ferdig initialisert. |
| `Globals : Table` | Tabellen med skriptets globale verdier. |

## Metoder

| Metode | Beskrivelse |
| --- | --- |
| `Crash(string message) : void` | Logger `message` som en feil, viser en feilmelding i et popupvindu, deaktiverer komponenten og forkaster tolken. Komponenten blir værende på GameObject-objektet. |
| `Destroy(string message) : void` | Gjør det samme som `Crash` og fjerner deretter komponenten. |
| `GetPath() : string` | `/` etterfulgt av leddene i `PathArray`, satt sammen med `/` mellom hvert ledd. |
| `GetOwnerID() : string` | Bruker-ID-en til spilleren som har på seg avataren eller satte ut rekvisitten. For verdener er verdien `"SYSTEM"`. |
| `GetObjectID() : string` | Ressurs-ID-en til avataren, rekvisitten eller verdenen som skriptet tilhører. |
| `CallGlobalFunction(string name, ...) : value` | Kaller den globale funksjonen `name` med så mange argumenter du trenger, og returnerer resultatet. Bruker du et hendelsesnavn (`Start`, `Update`, `OnTriggerEnter` og lignende), får du en feil. |
| `GetGlobalBoolean(string name) : bool?` | Den globale verdien som en boolsk verdi, eller `nil` hvis skriptet ikke kjører. |
| `GetGlobalNumber(string name) : number?` | Den globale verdien som et tall. |
| `GetGlobalString(string name) : string?` | Den globale verdien som en tekststreng. |
| `GetGlobalTable(string name) : table?` | Den globale tabellen, skrivebeskyttet. |

På denne måten får du bare tilgang til globale verdier. Andre skript kan ikke kalle funksjoner eller lese variabler som er deklarert med `local`. Det er det viktigste grepet du har for å holde interne funksjoner og variabler private (se [Sikkerhet](../security#rule-1-scope)).

## Eksempel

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
