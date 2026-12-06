---
title: "Egna händelser mellan skript"
description: "Ett exempel på hur CallGlobalFunction anropar en global funktion i ett annat Lua-skript."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Ett skript kan anropa en funktion i ett annat skript genom att binda mottagarens `CVRLuaClientBehaviour` i `BoundObjects` och anropa `CallGlobalFunction("Name", ...)` på den komponenten. Det räcker att mottagaren definierar en global funktion med det angivna namnet.

## Avsändarskriptet [#sending-script]

Ge den mottagande skriptkomponenten namnet `OtherScript` under Bound Objects på avsändarens skriptkomponent.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Mottagarskriptet [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Villkor för anrop [#notes]

Bara globala funktioner går att anropa på det här sättet, så deklarera funktioner med `local` om de bara ska kunna anropas inom skriptet. Anrop som anger namnet på en händelsefunktion, till exempel `Update` eller `OnTriggerEnter`, nekas.

Anropet stannar på klienten där båda skripten körs och skickas aldrig vidare till andra spelare. Sidan [Lua Behaviour](../api/lua-behaviour) listar övriga medlemmar som går att använda via en referens till en skriptkomponent.
