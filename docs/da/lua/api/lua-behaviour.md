---
title: "Lua-komponenten"
description: "Medlemmer på den globale værdi Script (CVRLuaClientBehaviour). Find scriptets identitet, stop det, og læs globale værdier eller kald globale funktioner i andre scripts."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Den globale værdi `Script` er selve den kørende `CVRLuaClientBehaviour`-komponent. Via den kan du stoppe scriptet (`Crash`, `Destroy`) og se, hvor det kører (`GetPath`, `GetOwnerID`, `GetObjectID`). Har du en reference til et andet script, kan du læse dets globale værdier og kalde dets globale funktioner.

## Sådan får du fat i en komponent

`Script` er dit scripts egen komponent. Du kan få fat i et andet script ved at binde dets `CVRLuaClientBehaviour`-komponent i `BoundObjects` eller slå den op med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på et GameObject, du har adgang til. Begge veje giver adgang til de samme medlemmer.

Komponenten har også de almindelige komponentmedlemmer, herunder `gameObject`, `transform`, `name`, `tag`, `enabled` (kan kun ændres for komponenter i dit eget indhold), `isActiveAndEnabled`, `CompareTag` og metoderne i `GetComponent*`-familien.

## Egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `Hash : string` | Scripttekstens SHA-512-hashværdi, kodet i Base64. |
| `HashBytes : byte[]` | Samme hashværdi som bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Navnet på scriptassetet. |
| `PathArray : string[]` | De enkelte led i komponentens sti i hierarkiet. |
| `IsScriptInitialized : bool` | Om scriptet er færdigt med at initialisere. |
| `Globals : Table` | Tabellen med scriptets globale værdier. |

## Metoder

| Metode | Beskrivelse |
| --- | --- |
| `Crash(string message) : void` | Logger `message` som en fejl, viser en fejlmeddelelse i et pop op-vindue, slår komponenten fra og lukker fortolkeren. Komponenten bliver på sit GameObject. |
| `Destroy(string message) : void` | Gør det samme som `Crash` og fjerner derefter komponenten. |
| `GetPath() : string` | `/` efterfulgt af leddene i `PathArray` adskilt med `/`. |
| `GetOwnerID() : string` | Bruger-id for spilleren, der bærer avataren, eller spilleren, der spawnede proppen. For verdener er værdien `"SYSTEM"`. |
| `GetObjectID() : string` | Asset-id for den avatar, prop eller verden, som scriptet hører til. |
| `CallGlobalFunction(string name, ...) : value` | Kalder den globale funktion `name` med et vilkårligt antal argumenter og returnerer resultatet. Du får en fejl, hvis du angiver navnet på en hændelsesfunktion som `Start`, `Update` eller `OnTriggerEnter`. |
| `GetGlobalBoolean(string name) : bool?` | Den globale værdi som en boolesk værdi, eller `nil` hvis scriptet ikke kører. |
| `GetGlobalNumber(string name) : number?` | Den globale værdi som tal. |
| `GetGlobalString(string name) : string?` | Den globale værdi som tekststreng. |
| `GetGlobalTable(string name) : table?` | Den globale værdi som skrivebeskyttet tabel. |

På denne måde kan du kun tilgå globale værdier og funktioner. Brug `local` til funktioner og variabler, som skal være private, så andre scripts ikke kan kalde eller læse dem (se [Sikkerhed](../security#rule-1-scope)).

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
