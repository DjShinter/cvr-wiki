---
title: "Omien tapahtumien välitys skriptille"
description: "Toisen Lua-skriptin globaalin funktion kutsuminen CallGlobalFunction-metodilla ja paluuarvon käyttäminen."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Skripti voi kutsua toisen skriptin funktiota, kun toisen skriptin `CVR Lua ClientBehaviour` on sidottu sen Bound Objects -kenttään ja se kutsuu komponentin metodia `CallGlobalFunction("Name", ...)`. Näin laajemman kokonaisuuden voi jakaa pieniin skripteihin, esimerkiksi useaan painikkeeseen, jotka ilmoittavat tapahtumista samalle ohjausskriptille. Vastaanottavaan skriptiin riittää vastaavalla nimellä skriptin ylimmällä tasolla määritelty globaali funktio, kuten alla oleva `RECEIVE_Touch`. Peli kerää skriptin globaalit funktiot talteen kerran heti skriptin ensimmäisen suorituksen jälkeen. Jos funktio luodaan myöhemmin (esimerkiksi funktion `Start` sisällä), peli ei kutsu sitä ja lähettäjä saa arvon `nil`.

Tässä laukaisualue välittää laskuriskriptille tiedon jokaisesta alueelle saapuvasta törmäyttimestä, ja laskuri palauttaa tähänastisten saapumiskertojen määrän. Molempien skriptien on kuuluttava samaan sisältöön (avatariin, propiin tai maailmaan), ja esimerkkiä on helpointa kokeilla maailmassa.

## Käyttöönotto [#setup]

1. Luo GameObject nimeltä `Counter`, lisää siihen `CVR Lua ClientBehaviour` ja liitä komponenttiin alla oleva vastaanottava skripti.
2. Luo GameObject nimeltä `Zone` ja lisää siihen `BoxCollider`, jonka Is Trigger -valinta on käytössä. Lisää `CVR Lua ClientBehaviour` ja liitä siihen alla oleva lähettävä skripti.
3. Lisää objektin `Zone` Lua-komponentin Bound Objects -kenttään sidonta nimeltä `OtherScript`, vedä siihen `Counter` ja valitse C-painikkeella sen `CVRLuaClientBehaviour`-komponentti.

## Vastaanottava skripti [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Lähettävä skripti [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Toimintaperiaate [#how-it-works]

`CallGlobalFunction` suorittaa vastaanottajan funktion heti ja palauttaa sen tuloksen, joten muuttujaan `total` tulee vastaanottajan laskema määrä. Tällä tavalla voi kutsua vain globaaleja funktioita. Muuttuja `touches` on määritelty avainsanalla `local`, joten lähettäjä ei voi lukea eikä muuttaa sitä. Näin skriptin oma tila pysyy yksityisenä.

Jos kutsua ei voi suorittaa, se epäonnistuu ilman virheilmoitusta. Paluuarvo on `nil`, jos vastaanottajalla ei ole kyseistä funktiota tai jos vastaanottaja on pysähtynyt. Jos vastaanottajan funktio aiheuttaa virheen, vastaanottaja pysähtyy ja lähettäjä saa arvon `nil` ja jatkaa suoritusta. Vastaanottajan suoritusaika lasketaan myös lähettäjän yhden sekunnin aikarajaan. Jos vastaanottajan suoritus ylittää sekunnin, vastaanottaja pysähtyy ensin ja lähettäjä heti seuraavalla koodirivillään. Näin ei voi kutsua tapahtumafunktioita, kuten `Update` tai `OnTriggerEnter`. Jos vastaanottajassa on määritelty kyseinen funktio, kutsu pysäyttää vastaanottajan ja kirjoittaa lokiin esimerkiksi viestin `Update is a Game Event function, and can't be manually called!`. Jos funktiota ei ole määritelty, paluuarvo on vain `nil`.

Molemmat skriptit suoritetaan samalla peliasiakkaalla, eikä muille pelaajille lähetetä mitään. Komponenttiviitteen muut käytettävissä olevat jäsenet on lueteltu sivulla [Lua Behaviour](../api/lua-behaviour).

## Testaus [#test-it]

Kävele alueelle. Päävalikon Lua-konsolissa näkyy laskurin viesti vastaanottavan skriptin nimen alla ja kokonaismäärä lähettävän skriptin nimen alla. Molemmat luvut kasvavat jokaisen alueelle saapuvan törmäyttimen myötä.
