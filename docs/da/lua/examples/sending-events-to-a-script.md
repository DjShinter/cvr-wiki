---
title: "Send brugerdefinerede hændelser til et script"
description: "Kald en global funktion i et andet Lua-script med CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Du kan kalde en funktion i et andet script ved at binde dets `CVRLuaClientBehaviour` i `BoundObjects` og kalde `CallGlobalFunction("Name", ...)` på komponenten. Modtagerscriptet skal blot have en global funktion med det navn.

## Afsenderscript

Bind modtagerens Lua-komponent som `OtherScript` i afsenderens Bound Objects.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Modtagerscript

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Bemærkninger

Du kan kun kalde globale funktioner på denne måde. Gør funktioner `local`, hvis de kun skal kunne bruges i dit eget script. Kald til hændelsesfunktioner som `Update` og `OnTriggerEnter` bliver afvist.

Begge scripts kører på samme klient uden at sende noget til andre spillere. Under [Lua-komponenten](../api/lua-behaviour) kan du se, hvilke andre medlemmer du kan bruge via en reference til komponenten.
