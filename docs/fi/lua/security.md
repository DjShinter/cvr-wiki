---
title: "Lua-skriptien tietoturva"
description: "ChilloutVR:n Lua-skriptien uhkamalli ja suunnittelusäännöt. Älä luota peliasiakkaaseen. Rajaa näkyvyysalue mahdollisimman suppeaksi ja pidä salaisuudet poissa jaeltavista skripteistä."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Jokainen peliasiakas saa skriptin pelkkänä tekstinä ja suorittaa sen pelaajan hallitsemalla laitteella, joten skripti ei voi pitää tietoja salassa eikä luottaa oman tilansa eheyteen. Ajoympäristö pitää skriptit hiekkalaatikossa. Silti skriptin toteutus voi itsessään paljastaa tietoja.

## Uhkamalli [#threat-model]

CVR suorittaa Lua-skriptit peliasiakkaalla [MoonSharp](https://moonsharp.org)-tulkilla. Skriptin toimintaa rajaa neljän tekijän käyttöoikeusmalli, joka kuvataan sivulla [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/). Jokainen sisällön lataava peliasiakas saa skriptin kaikki tavut, ja koska muuttujat ovat pelaajan hallitsemassa muistissa, pelaaja voi lukea tai muuttaa niitä tai korvata koko skriptin. Pelin nykyisessä buildissa ei ole Luan verkkomoduulia, joten skripteillä ei ole kanavaa, jonka kautta ne voisivat viestiä peliasiakkaalta toiselle.

Tästä seuraa kolme suunnittelusääntöä.

1. Älä koskaan luota peliasiakkaaseen. Oleta, että minkä tahansa peliasiakkaan ilmoittaman tiedon voi väärentää, olipa kyse syötteistä, Animator-parametreista tai tallennustilan sisällöstä. Kohdassa [sääntö 0](#rule-0-never-trust-the-client) on tästä esimerkki.
2. Rajaa näkyvyysalue mahdollisimman suppeaksi. Koska muut skriptit voivat lukea globaaleja muuttujia ja kutsua globaaleja funktioita metodilla `CallGlobalFunction`, käytä avainsanaa `local`. Tarkemmat ohjeet ovat kohdassa [sääntö 1](#rule-1-scope).
3. Valitse tarkistus toiminnon mukaan. Pelkkä ulkoasuun vaikuttava tehoste ei edellytä tarkistusta, mutta jos toiminto antaa pelaajalle jotakin arvokasta, tarkistukseen tarvitaan skriptin ulkopuolinen luotettava tietolähde. Peliasiakkaalla toimivalla Lua-skriptillä ei ole käytettävissään tällaista lähdettä.

## Käyttäjätunniste ja omistajuus [#identity-and-ownership]

Käytä sallittujen käyttäjien luetteloissa ja omistajuustarkistuksissa tunnistetta `Player.UserID`, sillä käyttäjänimi `Player.Username` voi muuttua, ja samankaltaiset käyttäjänimet sekoittuvat helpommin toisiinsa.

Tarkista globaalien muuttujien `IsWornByMe` ja `IsSpawnedByMe` arvot, jos toiminto kuuluu avatarissa tai propissa vain omistajalle. Vain omistajalle sallitut toiminnot, kuten `SetFlight`, `Respawn`, `SwitchAvatar` ja tallennustilaan kirjoittaminen, aiheuttavat jo itsessään poikkeuksen, jos niitä yrittää käyttää muu kuin omistaja. Jokainen peliasiakas tarkistaa omistajuuden paikallisesti, joten muokattu peliasiakas voi ohittaa tarkistukset.

## Pysyvä tallennus [#persistence]

`Storage.Public` on tavallinen JSON-tiedosto, jota käyttäjä voi muokata. Myös salattu `Storage.Private` sijaitsee käyttäjän omalla laitteella. Kumpaankin tallennustilaan voi kirjoittaa vain sisällön omistava paikallinen pelaaja. Katso tarkemmat ehdot sivulta [Tallennus](/lua/api/storage/). Älä käytä kummankaan tallennustilan sisältöä todisteena tietojen paikkansapitävyydestä, sillä pelaaja voi poistaa, kopioida tai palauttaa omia tiedostojaan.

## Skriptistä pois jätettävät tiedot [#what-never-goes-in-a-script]

Jätä avaimet, käyttöoikeustunnisteet ja salasanat aina pois skriptin koodista, sillä kuka tahansa sisältöpaketin purkava voi lukea sinne kirjoitetut salaisuudet. Myöskään koodin hämärtäminen ei suojaa niitä, kuten kohdassa [sääntö 0](#rule-0-never-trust-the-client) osoitetaan.

Jätä skriptistä pois myös tiedot, joiden paljastuminen olisi kiusallista, kuten virheenkorjausliput, piilotetut testitilat tai muita ihmisiä koskevat kommentit.

## Käytännön suojakeinot [#what-does-work]

Tarkista pelaajan syöttämä koodi tiivisteiden avulla. Laske syötteestä tiiviste ja vertaa sitä tallennettuun tiivisteeseen, jolloin itse koodia ei tarvitse sisällyttää skriptiin.

Pidä syötteet pieninä ja niiden rakenne tarkasti rajattuna. Syöte on sitä helpompi tarkistaa, mitä harvempia rakenteita funktio hyväksyy.

Rajoita myös kutsutiheyttä, sillä muut skriptit voivat kutsua mitä tahansa globaalia funktiota. Aseta yläraja sille, kuinka usein raskaita toimintoja saa suorittaa.

## Sääntö 0. Peliasiakkaan epäluotettavuus [#rule-0-never-trust-the-client]

:::caution
Riittävän motivoitunut hyökkääjä pystyy muokkaamaan omaa peliasiakastaan. Oleta aina, että pelaajat voivat sekä lukea että muokata peliasiakkaalla suoritettavia skriptejä.
:::

Tyypillinen esimerkki on ovi, joka avautuu, kun näppäimistöllä syötetään oikea koodi.

### Ovikoodi vakiona [#the-wrong-way]

Seuraavassa toteutuksessa avauskoodi on kirjoitettu suoraan skriptiin vakioksi.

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

Kuka tahansa sisällön purkava voi lukea arvea vakion `KEYCODE` arvon.

### Vakion hämärtäminen laskutoimituksilla [#slightly-less-wrong]

Vakion hämärtäminen saattaa vaikuttaa turvallisemmalta, jos esimerkiksi arvo `1234` muodostetaan pitkällä laskutoimitusten ketjulla. Hämärtäminen ei kuitenkaan suojaa koodia, sillä skriptiä muokkaavan pelaajan tarvitsee lisätä vain yksi rivi hämärretyn lausekkeen perään.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Salaaminenkaan ei ratkaise ongelmaa, koska salausavain täytyy sisällyttää samaan skriptiin.

### Tarkistus tiivisteitä vertaamalla [#better-compare-hashes]

Tallenna avauskoodin kryptografinen tiiviste ja laske syötteen tiiviste ennen vertailua. Koska `require` lataa vain CVR:n omat moduulit, kopioi skriptiin kokonaan Lualla toteutettu tiivistekirjasto, esimerkiksi jokin [plc](https://github.com/philanc/plc/tree/master)-kirjaston tiivistemoduuleista.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Tiiviste kätkee avauskoodin skriptin lukijalta, mutta muokattu peliasiakas voi ohittaa tarkistuksen ja avata oven paikallisesti. Jos toiminto antaa pelaajalle jotakin arvokasta, älä jätä päätöstä pelkästään peliasiakkaan tekemän tarkistuksen varaan.

## Sääntö 1. Näkyvyysalue [#rule-1-scope]

Muut skriptit voivat kutsua globaaleja funktioita ja lukea globaaleja muuttujia sivulla [Lua Behaviour](/lua/api/lua-behaviour/) kuvatulla tavalla. Merkitse avainsanalla `local` kaikki, minkä on tarkoitus pysyä skriptin sisällä.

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

Rajaa kunkin funktion ja muuttujan näkyvyysalue siihen, missä sitä tarvitaan.
