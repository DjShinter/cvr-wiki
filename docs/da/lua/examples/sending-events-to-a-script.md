---
title: "Brugerdefinerede hændelser mellem scripts"
description: "Kald til en global funktion i et andet Lua-script via CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Et script kan kalde en funktion i et andet script via modtagerens `CVRLuaClientBehaviour`. Bind komponenten i `BoundObjects`, og brug `CallGlobalFunction("Name", ...)` på den. Modtagerscriptet skal blot definere en global funktion med det angivne navn.

## Afsenderscript [#sending-script]

Tilføj modtagerscriptets Lua-komponent som `OtherScript` i afsenderens Bound Objects.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Modtagerscript [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Funktioner og rækkevidde [#notes]

Kun globale funktioner kan kaldes på denne måde, så deklarér en funktion som `local`, hvis den skal være utilgængelig for andre scripts. Kald med navne på hændelsesfunktioner som `Update` og `OnTriggerEnter` afvises.

Begge scripts kører på samme klient, så der sendes ingen data til andre spillere. De øvrige medlemmer, som en reference til komponenten giver adgang til, er beskrevet under [Lua-komponenten](../api/lua-behaviour).
