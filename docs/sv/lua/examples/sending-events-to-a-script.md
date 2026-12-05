---
title: "Skicka egna händelser till ett skript"
description: "Anropa en global funktion i ett annat Lua-skript med CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Ett skript kan anropa en funktion i ett annat skript. Bind det andra skriptets `CVRLuaClientBehaviour` i `BoundObjects` och anropa `CallGlobalFunction("Name", ...)` på den. Det mottagande skriptet behöver bara ha en global funktion med det namnet.

## Sändande skript

Bind den mottagande skriptkomponenten som `OtherScript` under Bound Objects på det sändande skriptet.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Mottagande skript

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Att tänka på

Bara globala funktioner kan anropas på det här sättet. Använd `local` för funktioner som ska stanna i skriptet. Anrop med namn på händelsefunktioner som `Update` eller `OnTriggerEnter` nekas.

Båda skripten körs på samma klient. Inget skickas till andra spelare. I [Lua Behaviour](../api/lua-behaviour) finns övriga medlemmar som du kan använda via en referens till en skriptkomponent.
