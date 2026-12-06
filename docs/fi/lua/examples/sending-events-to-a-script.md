---
title: "Omien tapahtumien välitys skriptille"
description: "Lua-skripti voi kutsua toisen skriptin globaalia funktiota CallGlobalFunction-metodilla."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Lua-skripti voi kutsua toisen skriptin funktiota. Sido vastaanottavan skriptin `CVRLuaClientBehaviour`-komponentti `BoundObjects`-tauluun ja kutsu komponentin metodia `CallGlobalFunction("Name", ...)`. Vastaanottavaan skriptiin tarvitaan vain globaali funktio, jonka nimi vastaa kutsussa annettua nimeä.

## Lähettävä skripti [#sending-script]

Lisää vastaanottavan skriptin komponentti lähettävän skriptin Bound Objects -kenttään nimellä `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Vastaanottava skripti [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Kutsujen rajaukset [#notes]

Näin voi kutsua vain globaaleja funktioita, joten merkitse skriptin sisäiseen käyttöön tarkoitetut funktiot avainsanalla `local`. Tapahtumafunktion nimellä, esimerkiksi nimellä `Update` tai `OnTriggerEnter`, tehty kutsu hylätään.

Koska kumpikin skripti suoritetaan samalla peliasiakkaalla, kutsusta ei välity mitään muille pelaajille. Komponenttiviitteen muut käytettävissä olevat jäsenet on lueteltu sivulla [Lua Behaviour](../api/lua-behaviour).
