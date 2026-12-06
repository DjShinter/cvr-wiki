---
title: "Lua-scriptinstantie"
description: "De globale variabele Script (CVRLuaClientBehaviour) biedt methoden om een script te identificeren of te stoppen en om globale variabelen en functies van andere scripts te bereiken."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

De globale variabele `Script` verwijst naar de actieve `CVRLuaClientBehaviour`. Deze scriptinstantie biedt methoden om het script te stoppen (`Crash`, `Destroy`) en om op te vragen waar het draait (`GetPath`, `GetOwnerID`, `GetObjectID`). Met een referentie naar een ander script zijn ook de globale variabelen van dat script uit te lezen en de globale functies ervan aan te roepen.

## Toegang tot een scriptinstantie [#getting-a-behaviour]

`Script` verwijst naar de eigen scriptinstantie. Koppel voor toegang tot een ander script de bijbehorende component `CVRLuaClientBehaviour` in `BoundObjects` of zoek die met `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` op een GameObject waartoe het script toegang heeft. Beide routes bieden dezelfde API-elementen.

De component biedt daarnaast de gebruikelijke API-elementen `gameObject`, `transform`, `name`, `tag`, `enabled` (alleen instelbaar bij componenten binnen de eigen content van het script), `isActiveAndEnabled`, `CompareTag` en de methoden uit de reeks `GetComponent*`.

## Eigenschappen [#properties]

| Naam | Beschrijving |
| --- | --- |
| `Hash : string` | De in Base64 gecodeerde SHA-512-hash van de scripttekst. |
| `HashBytes : byte[]` | Dezelfde hash in de vorm van een reeks bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | De naam van de asset waarin het script staat. |
| `PathArray : string[]` | De afzonderlijke delen van het pad naar de component in de hiërarchie. |
| `IsScriptInitialized : bool` | Of het script de initialisatie heeft voltooid. |
| `Globals : Table` | De tabel waarin het script zijn globale variabelen bewaart. |

## Methoden [#methods]

| Methode | Beschrijving |
| --- | --- |
| `Crash(string message) : void` | Schrijft `message` als fout naar het logbestand en toont een foutvenster. De methode schakelt de component uit en ruimt de interpreter op, terwijl de component op het GameObject blijft staan. |
| `Destroy(string message) : void` | Voert dezelfde stappen uit als `Crash` en vernietigt vervolgens de component. |
| `GetPath() : string` | Een pad dat begint met `/`, met daarna de delen van `PathArray` aan elkaar gekoppeld met `/`. |
| `GetOwnerID() : string` | De gebruikers-ID van de speler die de avatar draagt of de prop heeft gespawnd, of `"SYSTEM"` voor werelden. |
| `GetObjectID() : string` | De asset-ID van de avatar, prop of wereld waartoe het script behoort. |
| `CallGlobalFunction(string name, ...) : value` | Roept de globale functie `name` aan met een willekeurig aantal argumenten en geeft het resultaat terug. Bij een naam van een afhandelingsfunctie voor een gebeurtenis (`Start`, `Update`, `OnTriggerEnter` enzovoort) geeft de methode een fout. |
| `GetGlobalBoolean(string name) : bool?` | Geeft de globale waarde terug als boolean, of `nil` als het script niet draait. |
| `GetGlobalNumber(string name) : number?` | Geeft de globale waarde terug als getal. |
| `GetGlobalString(string name) : string?` | Geeft de globale waarde terug als tekenreeks. |
| `GetGlobalTable(string name) : table?` | Geeft de globale tabel terug, die alleen-lezen is. |

Op deze manier zijn alleen globale functies en variabelen bereikbaar. Andere scripts kunnen functies en variabelen die met `local` zijn gedeclareerd niet aanroepen of uitlezen. Dat is de belangrijkste manier om interne functies en variabelen binnen het script te houden (zie [Beveiliging](../security#rule-1-scope)).

## Voorbeeld [#example]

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
