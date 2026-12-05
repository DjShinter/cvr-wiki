---
title: "Send egendefinerte hendelser til et skript"
description: "Kall en global funksjon i et annet Lua-skript med CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Et skript kan kalle en funksjon i et annet skript. Bind det andre skriptets `CVRLuaClientBehaviour` i `BoundObjects`, og kall `CallGlobalFunction("Name", ...)` på komponenten. Det mottakende skriptet trenger bare en global funksjon med det navnet.

## Skriptet som sender

Bind den mottakende skriptkomponenten som `OtherScript` i avsenderens Bound Objects.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Skriptet som mottar

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Merknader

Du kan bare kalle globale funksjoner på denne måten. Bruk `local` for funksjoner du vil holde inne i skriptet. Kall til hendelsesfunksjoner som `Update` og `OnTriggerEnter` avvises.

Begge skriptene kjører på samme klient, og ingenting sendes til andre spillere. De andre medlemmene du kan bruke via en referanse til skriptkomponenten, finner du i [Lua Behaviour](../api/lua-behaviour).
