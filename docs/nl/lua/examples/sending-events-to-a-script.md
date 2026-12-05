---
title: "Eigen gebeurtenissen naar een script sturen"
description: "Roep met CallGlobalFunction een globale functie in een ander Lua-script aan."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Een script kan een functie in een ander script aanroepen. Koppel daarvoor de `CVRLuaClientBehaviour` van dat andere script in `BoundObjects` en roep daarop `CallGlobalFunction("Name", ...)` aan. In het ontvangende script volstaat een globale functie met die naam.

## Verzendend script

Koppel de ontvangende scriptcomponent in Bound Objects van het verzendende script onder de naam `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Ontvangend script

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Opmerkingen

Je kunt op deze manier alleen globale functies aanroepen. Declareer functies die andere scripts niet mogen aanroepen daarom als `local`. Namen van gebeurtenisfuncties zoals `Update` en `OnTriggerEnter` worden geweigerd.

Beide scripts draaien op dezelfde client. Andere spelers ontvangen niets. In [Lua Behaviour](../api/lua-behaviour) vind je de overige leden die je via een referentie naar de scriptcomponent kunt gebruiken.
