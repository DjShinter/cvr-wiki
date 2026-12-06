---
title: "Eigen gebeurtenissen tussen scripts"
description: "Een voorbeeld van hoe CallGlobalFunction een globale functie in een ander Lua-script aanroept."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Een script kan een functie in een ander script aanroepen via de `CVRLuaClientBehaviour` van het ontvangende script. Koppel die component in `BoundObjects` en roep daarop `CallGlobalFunction("Name", ...)` aan. In het ontvangende script volstaat een globale functie met de opgegeven naam.

## Verzendend script [#sending-script]

Voeg in Bound Objects van het verzendende script de component van het ontvangende script toe als `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Ontvangend script [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Opmerkingen [#notes]

Declareer functies die alleen binnen het eigen script beschikbaar mogen zijn als `local`, want andere scripts kunnen op deze manier alleen globale functies aanroepen. Ook namen van gebeurtenisfuncties zoals `Update` of `OnTriggerEnter` worden bij zo’n aanroep geweigerd.

De aanroep blijft op de client waarop beide scripts draaien, zodat andere spelers niets ontvangen. [Lua-scriptinstantie](../api/lua-behaviour) geeft een overzicht van de overige API-elementen die via een referentie naar de scriptinstantie beschikbaar zijn.
