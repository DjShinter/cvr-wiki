---
title: "Lua-komponenten"
description: "Medlemmerne i Script (CVRLuaClientBehaviour), der identificerer eller stopper scriptet og gør det muligt at læse globale værdier og kalde globale funktioner i andre scripts."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Den globale værdi `Script` henviser til selve den `CVRLuaClientBehaviour`-komponent, der kører scriptet. Den giver adgang til at stoppe scriptet (`Crash`, `Destroy`) og slå op, hvor det kører (`GetPath`, `GetOwnerID`, `GetObjectID`). En tilsvarende reference til et andet script giver adgang til at læse dets globale værdier og kalde dets globale funktioner.

## Referencer til Lua-komponenter [#getting-a-behaviour]

`Script` henviser til scriptets egen komponent. For at få en reference til et andet script kan du enten binde dets `CVRLuaClientBehaviour`-komponent i `BoundObjects` eller finde den med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på et GameObject, som scriptet har adgang til. Referencen giver adgang til de samme medlemmer i begge tilfælde.

Komponenten stiller også de sædvanlige medlemmer til rådighed, herunder `gameObject`, `transform`, `name`, `tag` og `enabled` (som scriptet kun kan ændre for komponenter i sit eget indhold) samt `isActiveAndEnabled`, `CompareTag` og metoderne i `GetComponent*`-familien.

## Egenskaber [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Hash : string` | SHA-512-hashværdien af scriptteksten, kodet i Base64. |
| `HashBytes : byte[]` | Den samme hashværdi som bytearray. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Scriptassetets navn. |
| `PathArray : string[]` | Leddene i stien til komponenten i hierarkiet. |
| `IsScriptInitialized : bool` | Angiver, om scriptet er færdigt med at initialisere. |
| `Globals : Table` | Scriptets tabel med globale værdier og funktioner. |

## Metoder [#methods]

| Metode | Beskrivelse |
| --- | --- |
| `Crash(string message) : void` | Skriver `message` til loggen som en fejl, viser et pop op-vindue med fejlmeddelelsen, slår komponenten fra og lukker fortolkeren. Komponenten bliver siddende på sit GameObject. |
| `Destroy(string message) : void` | Udfører de samme trin som `Crash`, før den fjerner komponenten. |
| `GetPath() : string` | Returnerer stien med `/` først og med leddene i `PathArray` adskilt af `/`. |
| `GetOwnerID() : string` | Returnerer bruger-id'et for spilleren, der bruger avataren eller spawnede proppen. For verdener returneres `"SYSTEM"`. |
| `GetObjectID() : string` | Returnerer asset-id'et for den avatar, prop eller verden, scriptet hører til. |
| `CallGlobalFunction(string name, ...) : value` | Kalder den globale funktion `name` med et vilkårligt antal argumenter og returnerer resultatet. Navne på hændelsesfunktioner som `Start`, `Update` og `OnTriggerEnter` udløser en fejl. |
| `GetGlobalBoolean(string name) : bool?` | Returnerer den globale værdi som en boolesk værdi eller `nil`, hvis scriptet ikke kører. |
| `GetGlobalNumber(string name) : number?` | Returnerer den globale værdi som et tal. |
| `GetGlobalString(string name) : string?` | Returnerer den globale værdi som en streng. |
| `GetGlobalTable(string name) : table?` | Returnerer tabellen for den globale værdi i skrivebeskyttet form. |

Disse metoder giver kun adgang til globale værdier og funktioner. Når du bruger `local` til at deklarere en funktion eller variabel, kan andre scripts hverken kalde funktionen eller læse variablen. Det er den vigtigste måde at holde et scripts interne funktioner og data private på (se [Sikkerhed](../security#rule-1-scope)).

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
