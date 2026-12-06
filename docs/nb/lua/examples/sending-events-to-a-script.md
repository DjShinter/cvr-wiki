---
title: "Egendefinerte hendelser mellom skript"
description: "Kall til globale funksjoner i andre Lua-skript med CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

For å kalle en funksjon i et annet skript binder du mottakerens `CVRLuaClientBehaviour` i `BoundObjects` og bruker `CallGlobalFunction("Name", ...)` på komponenten. I mottakerskriptet holder det å definere en global funksjon med det angitte navnet.

## Avsenderskript [#sending-script]

Bind mottakerens skriptkomponent som `OtherScript` i avsenderens Bound Objects.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Mottakerskript [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Merknader [#notes]

Bare globale funksjoner kan kalles på denne måten. Bruk derfor `local` for funksjoner du vil holde interne i skriptet. Kjøremiljøet avviser kall med navn på hendelsesfunksjoner, som `Update` og `OnTriggerEnter`.

Begge skriptene kjører på samme klient, så kallet sender ingen data til andre spillere. [Skriptkomponent for Lua](../api/lua-behaviour) viser hvilke andre medlemmer som er tilgjengelige via en referanse til skriptkomponenten.
