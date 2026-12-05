---
title: "Omien tapahtumien lähettäminen skriptille"
description: "Kutsu toisen Lua-skriptin globaalia funktiota CallGlobalFunction-metodilla."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Kun haluat kutsua toisen skriptin funktiota, sido sen `CVRLuaClientBehaviour`-komponentti `BoundObjects`-tauluun ja kutsu komponentin metodia `CallGlobalFunction("Name", ...)`. Riittää, että vastaanottavassa skriptissä on samanniminen globaali funktio.

## Lähettävä skripti

Sido vastaanottavan skriptin komponentti lähettäjän Bound Objects -kentässä nimellä `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Vastaanottava skripti

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Huomioitavaa

Näin voit kutsua vain globaaleja funktioita. Määritä avainsanalla `local` funktiot, jotka haluat pitää skriptin sisäisinä. Tapahtumafunktioiden nimet, kuten `Update` ja `OnTriggerEnter`, aiheuttavat virheen.

Molemmat skriptit toimivat samalla peliasiakkaalla, joten muille pelaajille ei lähetetä mitään. Sivulta [Lua Behaviour](../api/lua-behaviour) löydät komponenttiviitteen muut käytettävissä olevat jäsenet.
