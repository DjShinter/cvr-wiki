---
title: "Tietoturvaohjeet skriptien tekijöille"
description: "ChilloutVR:n Lua-skriptien uhkamalli ja suunnittelusäännöt. Pidä muuttujien ja funktioiden näkyvyysalue suppeana ja salaisuudet poissa skripteistä. Oleta, että peliasiakasta voidaan muokata."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Jokainen peliasiakas saa skriptisi pelkkänä tekstinä ja ajaa sen pelaajan hallitsemalla laitteella. Skripti ei siis voi pitää tietoja salassa eikä luottaa oman tilansa eheyteen. Ajoympäristö estää skriptejä pääsemästä hiekkalaatikon ulkopuolelle. Vastuu siitä, mitä tietoja skriptisi paljastaa, on sinulla.

## Uhkamalli

CVR ajaa Luaa peliasiakkaalla [MoonSharp](https://moonsharp.org)-tulkilla. Käyttöoikeus tarkistetaan neljän tekijän perusteella, jotka on kuvattu sivulla [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/). Skriptisi jokainen tavu päätyy jokaiseen peliasiakkaaseen, joka lataa sisältösi. Muuttujat ovat pelaajan hallitsemassa muistissa. Pelaaja voi lukea ja muuttaa niitä tai korvata koko skriptin. Nykyisessä pelin koontiversiossa ei myöskään ole Luan verkkomoduulia, joten eri peliasiakkailla toimivat skriptit eivät voi viestiä keskenään.

Noudata siksi näitä sääntöjä.

1. Älä luota peliasiakkaaseen. Oleta, että kaiken sen ilmoittaman tiedon voi väärentää, myös syötteet, Animator-parametrit ja tallennustilan sisällön. Katso esimerkki kohdasta [Sääntö 0](#rule-0-never-trust-the-client).
2. Rajaa näkyvyysalue mahdollisimman pieneksi. Muut skriptit voivat lukea globaaleja muuttujiasi ja kutsua globaaleja funktioitasi metodilla `CallGlobalFunction`. Käytä siksi avainsanaa `local`. Katso [sääntö 1](#rule-1-scope).
3. Valitse tarkistus sen mukaan, mitä toiminto tekee. Pelkkä visuaalinen tehoste toimii ilman tarkistusta. Jos toiminto antaa pelaajalle jotakin arvokasta, tarvitset skriptin ulkopuolisen luotettavan tietolähteen. Sellaista ei ole peliasiakkaan Lua-skripteissä.

## Käyttäjän tunnistaminen ja omistajuus

Käytä sallittujen käyttäjien luetteloissa ja omistajuustarkistuksissa tunnistetta `Player.UserID` arvon `Player.Username` sijaan. Käyttäjänimi voi muuttua ja sekoittuu helpommin toiseen nimeen.

Kun avatarin tai esineen toiminto kuuluu vain omistajalle, tarkista globaalit arvot `IsWornByMe` ja `IsSpawnedByMe`. Omistajalle rajatut kutsut, kuten `SetFlight`, `Respawn` ja `SwitchAvatar`, sekä tallennustilaan kirjoittaminen aiheuttavat poikkeuksen muille. Jokainen peliasiakas tekee tarkistukset paikallisesti, joten muokattu peliasiakas voi ohittaa ne.

## Pysyvä tallennus [#persistence]

`Storage.Public` on tavallinen JSON-tiedosto, jota käyttäjä voi muokata. `Storage.Private` on salattu ja sijaitsee sekin käyttäjän koneella. Vain sisällön omistava paikallinen pelaaja voi kirjoittaa tallennustiloihin. Katso [Tallennus](/lua/api/storage/). Tallennustilan sisältö ei kelpaa todisteeksi esimerkiksi pelin tilasta, sillä pelaaja voi poistaa, kopioida tai palauttaa omia tiedostojaan.

## Mitä skriptiin ei saa laittaa

Jätä avaimet, tunnukset ja salasanat pois skriptistä. Kuka tahansa sisältöpaketin purkava voi lukea koodiin kirjoitetut salaisuudet. Niiden hämärtäminen ei auta. Katso [sääntö 0](#rule-0-never-trust-the-client).

Jätä pois myös kaikki, minkä vuotamisesta voisi olla haittaa, kuten virheenkorjauksen liput, piilotetut testitilat tai kommentit muista ihmisistä.

## Toimivia käytäntöjä

Kun haluat tarkistaa, syöttikö pelaaja oikean koodin, käytä tiivisteitä. Laske syötteen tiiviste ja vertaa sitä tallennettuun tiivisteeseen. Näin itse koodia ei tarvitse kirjoittaa skriptiin.

Pidä syötteet pieninä ja määrittele niiden rakenne tarkasti. Mitä harvempaa tietomuotoa funktio hyväksyy, sitä helpompi syöte on tarkistaa.

Rajoita myös kutsutiheyttä. Toinen skripti voi kutsua mitä tahansa globaalia funktiota, joten aseta yläraja sille, kuinka usein raskas toiminto voi käynnistyä.

## Sääntö 0. Älä luota peliasiakkaaseen [#rule-0-never-trust-the-client]

:::caution
Riittävän päättäväinen hyökkääjä voi muokata peliasiakastaan. Oleta aina, että pelaajat voivat lukea ja muokata peliasiakkaalla ajettavia skriptejä.
:::

Tyypillinen esimerkki on ovi, joka avataan näppäilemällä koodi.

### Koodi suoraan skriptissä

Yksinkertaisimmassa toteutuksessa koodi on skriptissä vakiona.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Kuka tahansa sisällön purkava voi lukea arvon `KEYCODE`.

### Vakion hämärtäminen

Vakion hämärtäminen voi näyttää turvallisemmalta. Voit esimerkiksi laskea arvon `1234` pitkällä laskutoimitusten ketjulla. Skriptiä muokkaavalle pelaajalle riittää kuitenkin yksi lisärivi hämärretyn lausekkeen jälkeen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Salaamisessa on sama ongelma, sillä salausavainkin on oltava skriptissä.

### Tiivisteiden vertailu

Tallenna koodista kryptografinen tiiviste ja laske syötteen tiiviste ennen vertailua. Koska `require` lataa vain CVR:n moduuleja, kopioi skriptiisi pelkällä Lualla toteutettu tiivistekirjasto, esimerkiksi jokin [plc:n](https://github.com/philanc/plc/tree/master) tiivistemoduuleista.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Skriptin lukija ei näe suoraan itse koodia. Muokattu peliasiakas voi silti ohittaa tarkistuksen ja avata oven paikallisesti. Jos toiminto antaa pelaajalle jotakin arvokasta, älä perusta sitä pelkästään peliasiakkaalla tehtävään tarkistukseen.

## Sääntö 1. Näkyvyysalue [#rule-1-scope]

Muut skriptit voivat kutsua globaaleja funktioitasi ja lukea globaaleja muuttujiasi sivulla [Lua Behaviour](/lua/api/lua-behaviour/) kuvatulla tavalla. Määritä avainsanalla `local` kaikki, minkä haluat pitää skriptin sisällä.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Anna jokaiselle funktiolle ja muuttujalle vain sen tarvitsema näkyvyysalue.
