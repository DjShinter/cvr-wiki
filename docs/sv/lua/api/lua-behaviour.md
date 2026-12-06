---
title: "Lua Behaviour"
description: "Medlemmar i den globala variabeln Script (CVRLuaClientBehaviour) för att identifiera och stoppa skript, ta bort skriptkomponenter samt läsa eller anropa andra skripts globala variabler och funktioner."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Den globala variabeln `Script` motsvarar själva komponenten `CVRLuaClientBehaviour` som kör skriptet. Via komponenten går det att stoppa skriptet (`Crash`, `Destroy`) och ta reda på var det körs (`GetPath`, `GetOwnerID`, `GetObjectID`). Med en referens till ett annat skripts komponent går det också att läsa det skriptets globala variabler och anropa dess globala funktioner.

## Åtkomst till skriptkomponenter [#getting-a-behaviour]

`Script` avser det egna skriptets komponent. För att komma åt ett annat skript kan dess `CVRLuaClientBehaviour` bindas i `BoundObjects` eller hämtas med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på ett GameObject som det anropande skriptet har åtkomst till. Båda vägarna ger tillgång till samma medlemmar.

De vanliga komponentmedlemmarna finns också tillgängliga, däribland `gameObject`, `transform`, `name`, `tag`, `enabled` (skrivbar bara för skriptkomponenter inom det anropande skriptets eget innehåll), `isActiveAndEnabled`, `CompareTag` och metoderna i familjen `GetComponent*`.

## Egenskaper [#properties]

| Namn | Beskrivning |
| --- | --- |
| `Hash : string` | SHA-512-hashvärdet för skripttexten, kodat i Base64. |
| `HashBytes : byte[]` | Samma hashvärde uttryckt som en följd av byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Skriptresursens namn. |
| `PathArray : string[]` | Sökvägens delar, fram till skriptkomponenten i hierarkin. |
| `IsScriptInitialized : bool` | Om skriptets initialisering är klar. |
| `Globals : Table` | Skriptets tabell med globala variabler och funktioner. |

## Metoder [#methods]

| Metod | Beskrivning |
| --- | --- |
| `Crash(string message) : void` | Loggar `message` som ett fel och visar en felruta. Komponenten inaktiveras och tolken frigörs, medan komponenten sitter kvar på sitt GameObject. |
| `Destroy(string message) : void` | Fungerar som `Crash` och tar därefter bort komponenten. |
| `GetPath() : string` | En inledande `/` följd av delarna i `PathArray`, åtskilda med `/`. |
| `GetOwnerID() : string` | Användar-ID för spelaren som bär avataren eller som spawnade propen. För världar returneras `"SYSTEM"`. |
| `GetObjectID() : string` | Resurs-ID:t för den avatar, prop eller värld där skriptet hör hemma. |
| `CallGlobalFunction(string name, ...) : value` | Anropar den globala funktionen `name` med valfritt antal argument och lämnar tillbaka resultatet. Om namnet avser en händelsefunktion (`Start`, `Update`, `OnTriggerEnter` eller liknande) avvisas anropet med ett fel. |
| `GetGlobalBoolean(string name) : bool?` | Returnerar den globala variabelns booleska värde, eller `nil` om skriptet inte körs. |
| `GetGlobalNumber(string name) : number?` | Returnerar den globala variabelns värde som tal. |
| `GetGlobalString(string name) : string?` | Returnerar den globala variabelns värde som sträng. |
| `GetGlobalTable(string name) : table?` | Returnerar den globala tabellen i skrivskyddad form. |

Åtkomsten är begränsad till globala variabler och funktioner. Det främsta sättet att hålla skriptets interna delar privata är därför att deklarera dem som `local`, så att andra skript saknar åtkomst för läsning och anrop (se [Säkerhet](../security#rule-1-scope)).

## Exempel [#example]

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
