---
title: "Egna händelser mellan skript"
description: "Anropa en global funktion i ett annat Lua-skript med CallGlobalFunction och använd dess returvärde."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Ett skript kan anropa en funktion i ett annat skript genom att binda mottagarens `CVR Lua ClientBehaviour` under Bound Objects och anropa `CallGlobalFunction("Name", ...)` på komponenten. På så sätt kan en större konstruktion delas upp i mindre skript, till exempel flera knappar som rapporterar till ett gemensamt styrskript. Mottagaren behöver bara definiera en global funktion med det angivna namnet på skriptets toppnivå, som `RECEIVE_Touch` nedan. Spelet registrerar skriptets globala funktioner en gång, direkt efter att skriptet har körts första gången. En funktion som skapas senare (till exempel inuti `Start`) kan därför aldrig anropas på det här sättet och avsändaren får `nil`.

I exemplet rapporterar en utlösarzon varje collider som kommer in i zonen till ett räknarskript, som returnerar antalet registrerade inträden. Båda skripten måste ingå i samma innehåll (avatar, prop eller värld), och exemplet är lättast att testa i en värld.

## Konfiguration [#setup]

1. Skapa ett GameObject med namnet `Counter`, lägg till en `CVR Lua ClientBehaviour` och tilldela mottagarskriptet nedan.
2. Skapa ett GameObject med namnet `Zone` med en `BoxCollider` där Is Trigger är aktiverat, lägg till en `CVR Lua ClientBehaviour` och tilldela avsändarskriptet nedan.
3. Öppna skriptkomponenten för `Zone` och lägg till en post med namnet `OtherScript` under Bound Objects, dra in `Counter` och välj dess `CVRLuaClientBehaviour`-komponent med knappen C.

## Mottagarskriptet [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Avsändarskriptet [#sending-script]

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

## Funktion [#how-it-works]

`CallGlobalFunction` kör mottagarens funktion direkt och returnerar resultatet, så `total` innehåller mottagarens räknarvärde. Bara globala funktioner kan anropas på det här sättet. `touches` är `local`, så avsändaren kan varken läsa eller ändra variabeln. På så sätt hålls skriptets tillstånd privat.

Om anropet inte kan utföras misslyckas det utan felmeddelande. Avsändaren får `nil` om mottagaren saknar funktionen eller har stannat. Om mottagarens funktion orsakar ett fel stannar mottagarskriptet, medan avsändaren får `nil` och fortsätter. Mottagarens körtid räknas även in i avsändarens egen tidsgräns på en sekund. En mottagare som överskrider en sekund stannar därför först och avsändaren stannar så snart nästa kodrad körs. Namn på händelsefunktioner som `Update` eller `OnTriggerEnter` får inte användas i sådana anrop. Om mottagaren definierar den angivna funktionen stoppar anropet mottagarskriptet och loggar exempelvis `Update is a Game Event function, and can't be manually called!`. Om funktionen saknas returneras bara `nil`.

Båda skripten körs på samma klient och inga uppgifter skickas till andra spelare. Sidan [Lua Behaviour](../api/lua-behaviour) listar övriga medlemmar som kan användas via en referens till en skriptkomponent.

## Testning [#test-it]

Gå in i zonen. Lua-konsolen i huvudmenyn visar räknarens meddelande under mottagarskriptets namn och totalsumman under avsändarskriptets namn. Båda värdena ökar för varje collider som kommer in i zonen.
