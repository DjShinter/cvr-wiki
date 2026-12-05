---
title: "Lua Behaviour"
description: "De leden van de globale variabele Script (CVRLuaClientBehaviour) waarmee je een script identificeert of stopt en globale variabelen en functies in andere scripts gebruikt."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

De globale variabele `Script` is de actieve `CVRLuaClientBehaviour` zelf. Via dit object kun je het script stoppen (`Crash`, `Destroy`) en opvragen waar het draait (`GetPath`, `GetOwnerID`, `GetObjectID`). Heb je een referentie naar een ander script, dan kun je ook de globale variabelen ervan lezen en de globale functies aanroepen.

## Een scriptcomponent opvragen

`Script` verwijst naar je eigen scriptcomponent. Om bij een ander script te komen, koppel je de bijbehorende `CVRLuaClientBehaviour` in `BoundObjects` of zoek je die met `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` op een GameObject waar je toegang toe hebt. In beide gevallen krijg je dezelfde leden.

De scriptcomponent heeft daarnaast de gebruikelijke componentleden `gameObject`, `transform`, `name`, `tag`, `enabled` (alleen schrijfbaar voor scriptcomponenten binnen je eigen content), `isActiveAndEnabled`, `CompareTag` en de methoden uit de reeks `GetComponent*`.

## Eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `Hash : string` | De SHA-512-hash van de scripttekst, gecodeerd in Base64. |
| `HashBytes : byte[]` | Dezelfde hash als reeks bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | De naam van de scriptasset. |
| `PathArray : string[]` | De delen van het pad naar de scriptcomponent in de hiërarchie. |
| `IsScriptInitialized : bool` | Geeft aan of het script klaar is met initialiseren. |
| `Globals : Table` | De tabel met globale variabelen van het script. |

## Methoden

| Methode | Beschrijving |
| --- | --- |
| `Crash(string message) : void` | Schrijft `message` als fout naar het logbestand, toont een foutvenster, schakelt de component uit en ruimt de interpreter op. De component blijft op het GameObject staan. |
| `Destroy(string message) : void` | Doet hetzelfde als `Crash` en vernietigt daarna de component. |
| `GetPath() : string` | `/` gevolgd door de delen van `PathArray`, gescheiden door `/`. |
| `GetOwnerID() : string` | Gebruikers-ID van de speler die de avatar draagt of de prop heeft gespawnd. Voor werelden is dit `"SYSTEM"`. |
| `GetObjectID() : string` | Asset-ID van de avatar, prop of wereld waar het script bij hoort. |
| `CallGlobalFunction(string name, ...) : value` | Roept de globale functie `name` aan met zoveel argumenten als je meegeeft en geeft het resultaat terug. Als je de naam van een gebeurtenisfunctie opgeeft (`Start`, `Update`, `OnTriggerEnter` enzovoort), krijg je een foutmelding. |
| `GetGlobalBoolean(string name) : bool?` | De waarde van de globale variabele als boolean, of `nil` als het script niet draait. |
| `GetGlobalNumber(string name) : number?` | De waarde van de globale variabele als getal. |
| `GetGlobalString(string name) : string?` | De waarde van de globale variabele als tekenreeks. |
| `GetGlobalTable(string name) : table?` | De tabel in de globale variabele, alleen-lezen. |

Via deze weg zijn alleen globale variabelen en functies bereikbaar. Met `local` houd je functies en variabelen binnen je script en voorkom je dat andere scripts ze kunnen aanroepen of uitlezen. Zie [Beveiliging](../security#rule-1-scope).

## Voorbeeld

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
