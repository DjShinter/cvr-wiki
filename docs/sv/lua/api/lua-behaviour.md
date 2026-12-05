---
title: "Lua Behaviour"
description: "Medlemmarna i den globala variabeln Script (CVRLuaClientBehaviour) för att identifiera och stoppa skript samt läsa globala variabler och anropa globala funktioner i andra skript."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Den globala variabeln `Script` är den `CVRLuaClientBehaviour`-komponent som kör skriptet. Med den kan du stoppa skriptet (`Crash`, `Destroy`) och ta reda på var det körs (`GetPath`, `GetOwnerID`, `GetObjectID`). Du kan också läsa globala variabler och anropa globala funktioner i andra skript som du har en referens till.

## Hämta en skriptkomponent

`Script` är ditt skripts egen komponent. Du kommer åt ett annat skript genom att binda dess `CVRLuaClientBehaviour` i `BoundObjects` eller genom att anropa `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på ett GameObject du har åtkomst till. Båda sätten ger dig samma medlemmar.

Komponenten har också de vanliga komponentmedlemmarna `gameObject`, `transform`, `name`, `tag`, `enabled` (som du bara kan ändra på skriptkomponenter i ditt eget innehåll), `isActiveAndEnabled`, `CompareTag` och metoderna i familjen `GetComponent*`.

## Egenskaper

| Namn | Beskrivning |
| --- | --- |
| `Hash : string` | Skripttextens SHA-512-hashvärde, Base64-kodat. |
| `HashBytes : byte[]` | Samma hashvärde som en följd av byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Skriptresursens namn. |
| `PathArray : string[]` | Delarna i sökvägen till komponenten i hierarkin. |
| `IsScriptInitialized : bool` | Om skriptet har initialiserats färdigt. |
| `Globals : Table` | Skriptets tabell med globala variabler och funktioner. |

## Metoder

| Metod | Beskrivning |
| --- | --- |
| `Crash(string message) : void` | Loggar `message` som ett fel, visar en felruta, inaktiverar komponenten och frigör tolken. Komponenten sitter kvar på sitt GameObject. |
| `Destroy(string message) : void` | Gör samma sak som `Crash` och tar sedan bort komponenten. |
| `GetPath() : string` | `/` följt av delarna i `PathArray` med `/` mellan varje del. |
| `GetOwnerID() : string` | Användar-ID för den som bär avataren eller spelaren som spawnade propen. `"SYSTEM"` för världar. |
| `GetObjectID() : string` | Resurs-ID för avataren, propen eller världen som skriptet tillhör. |
| `CallGlobalFunction(string name, ...) : value` | Anropar den globala funktionen `name` med valfritt antal argument och returnerar resultatet. Namn på händelsefunktioner (`Start`, `Update`, `OnTriggerEnter` och liknande) ger ett fel. |
| `GetGlobalBoolean(string name) : bool?` | Den globala variabelns värde som ett booleskt värde, eller `nil` om skriptet inte körs. |
| `GetGlobalNumber(string name) : number?` | Den globala variabelns värde som ett tal. |
| `GetGlobalString(string name) : string?` | Den globala variabelns värde som en sträng. |
| `GetGlobalTable(string name) : table?` | Den globala variabelns tabell, skrivskyddad. |

Du kommer bara åt globala variabler och funktioner på det här sättet. Deklarera interna funktioner och variabler som `local` så att andra skript varken kan läsa eller anropa dem. Läs mer under [Säkerhet](../security#rule-1-scope).

## Exempel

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
