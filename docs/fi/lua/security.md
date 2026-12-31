---
title: "Lua-skriptien tietoturva"
description: "ChilloutVR:n Lua-skriptien uhkamalli ja suunnittelusäännöt. Älä koskaan luota peliasiakkaaseen. Rajaa näkyvyysalue ja pidä salaisuudet poissa jaeltavista skripteistä."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Jokainen peliasiakas saa skriptin pelkkänä tekstinä ja suorittaa sen pelaajan hallitsemalla laitteella. Skripti ei siis voi pitää tietoja salassa eikä luottaa oman tilansa eheyteen. Peli estää skripteiltä pääsyn tiedostoihin ja verkkoon sekä useimmat muutokset muiden pelaajien sisältöön. Skripti ei voi asettaa oman sisältönsä ulkopuolisten objektien ominaisuuksia, ja sama rajoitus koskee useimpia tilaa muuttavia metodeja. Muutamat toiminnot ovat mahdollisia myös muussa sisällössä, kuten äänen toistaminen `AudioSource`-komponentilla, voiman kohdistaminen `Rigidbody`-komponenttiin, materiaalin muuttaminen ominaisuuden `renderer.material` kautta sekä toisen skriptin kutsuminen tai pysäyttäminen (katso [sääntö 1](#rule-1-scope)). Skriptin toteutus voi silti vuotaa tietoja tai luottaa arvoon, johon ei pitäisi luottaa.

## Uhkamalli [#threat-model]

Skripti jaellaan avatarin, propin tai maailman mukana, joten jokainen sisällön lataava peliasiakas saa skriptin kaikki tavut riippumatta siitä, suoritetaanko skripti kyseisellä peliasiakkaalla. Kaikki muuttujat sijaitsevat pelaajan hallitsemassa muistissa, joten pelaaja voi lukea ja muuttaa niitä tai korvata koko skriptin. Pelin nykyisessä buildissa ei ole Luan verkkoliikenteen tukea, joten peliasiakkaiden välillä ei ole kanavaa, jonka kautta yhden peliasiakkaan tietoja voisi tarkistaa toisella.

Tästä seuraa kolme sääntöä. Älä koskaan luota peliasiakkaaseen. Oleta, että kaikki peliasiakkaan ilmoittamat tiedot (syötteet, Animator-parametrit, tallennustilan sisältö) ovat väärennettävissä, kuten kohdassa [sääntö 0](#rule-0-never-trust-the-client) osoitetaan. Rajaa näkyvyysalue mahdollisimman suppeaksi. Muut skriptit voivat lukea globaaleja muuttujia ja kutsua globaaleja funktioita, joten käytä avainsanaa `local` (katso [sääntö 1](#rule-1-scope)). Valitse tarkistus toiminnon mukaan. Pelkkä ulkoasuun vaikuttava tehoste ei edellytä tarkistusta, mutta kaikkeen, mikä antaa jotakin arvokasta, tarvitaan skriptin ulkopuolinen luotettava tietolähde. Peliasiakkaalla toimivalla Lua-skriptillä ei ole käytettävissään tällaista lähdettä.

## Käyttäjätunniste ja omistajuus [#identity-and-ownership]

Käytä sallittujen käyttäjien luetteloissa ja omistajuuteen perustuvissa käyttöoikeustarkistuksissa tunnistetta `Player.UserID` käyttäjänimen `Player.Username` sijaan. Käyttäjänimet voivat muuttua, ja ne sekoittuvat helpommin toisiinsa.

Jos avatarin tai propin toiminto kuuluu vain omistajalle, pidä komponentin suoritusvalinta käytössä, jolloin skripti suoritetaan vain avatarin käyttäjällä tai propin maailmaan tuoneella pelaajalla. Jos valinta on poissa käytöstä, tarkista globaalien muuttujien `IsWornByMe` ja `IsSpawnedByMe` arvot. Vain omistajalle sallitut kutsut, kuten `SetFlight`, `Respawn`, `SwitchAvatar` sekä tallennustilaan kirjoittaminen, aiheuttavat jo itsessään virheen, jos niitä yrittää käyttää muu kuin omistaja (katso [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/)). Kukin peliasiakas tekee nämä tarkistukset paikallisesti, joten muokattu peliasiakas voi ohittaa ne.

## Pysyvä tallennus [#persistence]

`Storage.Public` on tavallinen JSON-tiedosto, jota käyttäjä voi muokata. `Storage.Private` on salattu, mutta sijaitsee silti käyttäjän omalla tietokoneella. Tallennustiloihin voi kirjoittaa vain silloin, kun paikallinen pelaaja omistaa sisällön (katso [Tallennus](/lua/api/storage/)). Älä pidä kummankaan tallennustilan sisältöä todisteena tietojen paikkansapitävyydestä, sillä pelaaja voi poistaa, kopioida tai palauttaa omia tiedostojaan.

## Skriptistä pois jätettävät tiedot [#what-never-goes-in-a-script]

Älä koskaan kirjoita salaisuuksia (avaimia, käyttöoikeustunnisteita tai salasanoja) suoraan skriptiin, sillä kuka tahansa sisältöpaketin purkava voi lukea ne. Myöskään niiden hämärtäminen koodissa ei auta, kuten kohdassa [sääntö 0](#rule-0-never-trust-the-client) osoitetaan.

Jätä pois myös tiedot, joiden paljastuminen olisi kiusallista, kuten virheenkorjausliput, piilotetut testitilat tai muita ihmisiä koskevat kommentit.

## Käytännön suojakeinot [#what-does-work]

Tarkista pelaajan syöttämä koodi tiivisteiden avulla. Vertaa syötteestä laskettua tiivistettä tallennettuun tiivisteeseen, jolloin itse avauskoodia ei esiinny skriptissä lainkaan.

Pidä syötteet pieninä ja niiden rakenne tarkasti rajattuna. Syöte on sitä helpompi tarkistaa, mitä harvempia tietorakenteita funktio hyväksyy.

Rajoita myös kutsutiheyttä. Toinen skripti voi kutsua mitä tahansa globaalia funktiota, joten aseta yläraja sille, kuinka usein raskaita toimintoja saa suorittaa. Lisäksi jokaisella skriptiin kohdistuvalla kutsulla on yhden sekunnin aikaraja, jonka ylittyessä skripti pysähtyy. Jos funktio käy silmukassa läpi kutsujan antamaa syötettä, funktiota voi käyttää skriptin pysäyttämiseen.

## Sääntö 0. Peliasiakkaan epäluotettavuus [#rule-0-never-trust-the-client]

:::caution
Riittävän motivoitunut hyökkääjä pystyy muokkaamaan peliasiakastaan. Oleta aina, että ihmiset voivat lukea ja muokata peliasiakkaalla suoritettavia skriptejä.
:::

Tyypillinen esimerkki on ovi, joka avautuu, kun numeronäppäimistöllä syötetään oikea koodi.

### Ovikoodi vakiona [#the-wrong-way]

Yksinkertaisessa toteutuksessa avauskoodi on kirjoitettu suoraan skriptiin vakioksi.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

Kuka tahansa sisällön purkava voi lukea vakion `KEYCODE` arvon.

### Vakion hämärtäminen laskutoimituksilla [#slightly-less-wrong]

Vakion hämärtäminen, esimerkiksi arvon `1234` muodostaminen pitkällä laskutoimitusten ketjulla, saattaa vaikuttaa turvallisemmalta. Se ei kuitenkaan paranna tietoturvaa, sillä skriptiä muokkaavan pelaajan tarvitsee lisätä vain yksi rivi hämärretyn lausekkeen jälkeen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Salaamiseen liittyy sama ongelma, koska myös salausavain on sisällytettävä skriptiin.

### Tarkistus tiivisteitä vertaamalla [#better-compare-hashes]

Tallenna avauskoodin kryptografinen tiiviste ja laske syötteen tiiviste ennen vertailua. Koska `require` lataa vain pelin omat moduulit, kopioi skriptiin kokonaan Lualla toteutettu tiivistealgoritmi. Valitse Lua 5.2:lle kirjoitettu toteutus, joka käyttää `bit32`-kirjastoa, sillä tulkki ei tue Lua 5.3:n bittikohtaisia operaattoreita.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Tiiviste kätkee avauskoodin skriptin lukijalta. Muokattu peliasiakas voi silti ohittaa tarkistuksen ja avata oven paikallisesti, joten mitään arvokasta ei pidä jättää yksinomaan peliasiakkaan tekemän tarkistuksen varaan.

## Sääntö 1. Näkyvyysalue [#rule-1-scope]

Jokainen skripti, joka saa viitteen toisen skriptin `CVR Lua ClientBehaviour` -komponenttiin, voi kutsua sen globaaleja funktioita, lukea sen globaaleja muuttujia, saada viitteen itse globaaliin tauluun jäsenen `Globals` kautta ja pysäyttää skriptin lopullisesti kutsulla `Crash` tai `Destroy` (katso [Lua Behaviour](/lua/api/lua-behaviour/)). Näissä toiminnoissa ei tarkisteta, kenen sisältöön kutsuva skripti kuuluu, joten myös muiden pelaajien avatarien, propien ja maailmojen skriptit voivat käyttää niitä. Komponenttien hakumetodit toimivat kaikissa objekteissa, joihin skripti pääsee käsiksi. Merkitse avainsanalla `local` kaikki, minkä on tarkoitus pysyä skriptin sisällä.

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

Rajaa aina kunkin funktion ja muuttujan näkyvyysalue siihen, missä sitä tarvitaan. Tarkista myös globaalin funktion jokaisen argumentin tyyppi ja arvoalue. Koska toinen skripti voi pysäyttää skriptin, suunnittele toiminta siten, että skriptin pysähtyessä kaikki jää turvalliseen tilaan, esimerkiksi ovi pysyy suljettuna.
