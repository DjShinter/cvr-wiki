---
title: "Ensimmäinen Lua-skripti"
description: "Ensimmäisen ChilloutVR:n Lua-skriptin kirjoittaminen, lähettäminen ja testaaminen pelissä propilla, joka tulostaa viestin \"Hello, world!\", sekä skriptauksen peruskäsitteet."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

Ensimmäisessä esimerkissä propiksi tehty kuutio tulostaa viestin "Hello, world!", kun se tuodaan maailmaan. Lisää kuutioon `CVR Lua ClientBehaviour` -komponentti ja liitä siihen uusi CVR Lua Script, jossa funktio `Start()` sisältää kutsun `print("Hello, world!")`. Lähetä kuutio peliin propina ja tarkista viesti pelissä. Ohjeessa käydään samalla läpi tarvittavat Lua-kielen peruskäsitteet.

## Kuution käyttöönotto [#set-up-the-cube]

1. Luo Unity-editorissa kuutio valitsemalla *GameObject* > *3D Object* > *Cube*.
2. Valitse kuutio, napsauta *Add Component* -painiketta ja lisää *CVR Spawnable*. Näin kuutiosta tulee prop.
3. Napsauta uudelleen *Add Component* -painiketta, kirjoita hakuun `Lua` ja valitse *CVR Lua ClientBehaviour* (kohdasta *ChilloutVR*). Tämä komponentti sisältää ja suorittaa skriptin.

Komponentissa on kaksi osiota. Lua Script sisältää suoritusvalinnan "Run only for Prop's Spawner", joka on oletuksena käytössä. Tällöin vain propin maailmaan tuonut pelaaja suorittaa skriptin. Osiossa on myös Script Asset -kenttä ja skriptin tekstin esikatselu. Bound Objects -osioon merkitään muut skriptin tarvitsemat objektit. Tässä esimerkissä niitä ei tarvita.

## Skriptin luominen [#create-the-script]

1. Luo skripteille kansio, esimerkiksi `Lua/Hello World`. Erillinen kansio on valinnainen, mutta helpottaa skriptien järjestämistä.
2. Avaa kansion pikavalikko hiiren kakkospainikkeella ja valitse *Create* > *CVR Lua Script*.
3. Nimeä tiedosto `helloworld.lua` ja vedä se komponentin Script Asset -kenttään.
4. Avaa VSCodessa ensin projektikansio, jonka alla `Assets`-kansio sijaitsee, ja avaa sitten `helloworld.lua`. Jos VSCoden asetukset puuttuvat, seuraa ohjetta [Lua-skriptauksen käyttöönotto](/lua/getting-started/).

## Skriptin mallipohja [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Mallipohjassa käytetään jo kahta Lua-kielen peruskäsitettä, funktioita ja kommentteja.

*Funktion* määrittely alkaa avainsanalla `function`, jota seuraa funktion nimi. Nimessä ei saa olla välilyöntejä, eikä se saa alkaa numerolla. Nimen jälkeen sulkeisiin merkitään nolla tai useampi *argumentti*, sitten tulevat suoritettavat *lauseet* ja lopuksi `end`. Funktio voi ottaa vastaan erityyppisiä argumentteja, kuten *lukuja*, *merkkijonoja* (tekstiä) ja *tauluja* (listoja tai avain-arvopareista koostuvia rakenteita). Funktio voi myös *palauttaa* arvon.

Kaksi yhdysmerkkiä (`--`) aloittaa *kommentin*. Tulkki ohittaa kommentit, joten ne on tarkoitettu ainoastaan koodia lukevalle ihmiselle.

`Start` ja `Update` ovat *tapahtumia*, eli erityisnimisiä funktioita, joita peli kutsuu automaattisesti. Unityn `MonoBehaviour`-komponentin tapaan skripti käynnistyy, kun peli lataa avatarin, propin tai maailman objektin, ja toimii kyseisen objektin tuhoamiseen asti. Peli kutsuu skriptin käynnistyessä kerran funktiota `Start()` ja sen jälkeen funktiota `Update()` joka ruudulla niin kauan kuin komponentti on käytössä. Sivulla [Tapahtumat](/lua/api/events/) on lueteltu kaikki funktiot, joita peli voi kutsua.

## Viestin tulostaminen [#print-the-message]

Lisää `print`-kutsu funktion `Start()` sisään ja poista tyhjä `Update()`, sillä tässä skriptissä sitä ei tarvita.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` on sisäänrakennettu funktio. ChilloutVR:ssä se kirjoittaa viestin skriptin lokiin, jota voi lukea pelissä.

Jos ainoa argumentti on merkkijonoliteraali, Lua sallii sulkeiden jättämisen pois. Esimerkiksi `print "Hello, world!"` vastaa samaa kutsua sulkeineen. Tällaisia lyhyempiä kirjoitustapoja kutsutaan *syntaksisokeriksi*.

Argumentit kohdistuvat parametreihin *järjestyksensä perusteella*. Kutsun ensimmäinen argumentti antaa arvon funktion ensimmäiselle parametrille, toinen toiselle ja niin edelleen.

Tallenna tiedosto ja palaa Unityyn. Kun komponentin skriptin esikatselussa näkyy uusi rivi, Unity on lukenut muutoksen.

## Lähetys ja testaus [#upload-and-test]

1. Varmista, että pelissä on käytössä Steamin public-scripting- tai public-nightly-haara. Oletushaarassa skriptejä ei suoriteta.
2. Lähetä kuutio peliin propina CCK:n avulla.
3. Tuo prop pelissä maailmaan.
4. Avaa päävalikko ja tarkista Lua-konsoli. Käynnissä olevat skriptit on lueteltu skriptiresurssin nimen mukaan. Valitse `helloworld`, jonka lokissa näkyy `print: Hello, world!`.

Sama rivi löytyy pelin `Player.log`-tiedostosta. Viestin edellä on `[Lua]`-etuliite sekä kuution polku ja nimi.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Sivulla [Pelin lokit](/logs/) kerrotaan, missä `Player.log` sijaitsee.

Koska "Run only for Prop's Spawner" on käytössä, vain propin maailmaan tuoneen pelaajan peliasiakas suorittaa skriptin. Kuution näkevän ystävän peliasiakas ei suorita skriptiä, eikä hänen lokiinsa tule viestiä. Poista valinta käytöstä, jolloin jokainen pelaaja, jonka sisältösuodatin sallii kyseisen propin skriptit, suorittaa skriptistä oman kopionsa ja tulostaa oman viestinsä. Oletuksena tämä koskee vain propin maailmaan tuoneen pelaajan ystäviä, sillä propien Scripts-suodatin estää muiden kuin ystävien propien skriptit.

## Miksi viestiä ei näy? [#if-nothing-shows-up]

Tarkista, että komponentin Script Asset -kenttä on täytetty, skriptin esikatselussa näkyy oikea koodi ja käytössä on skriptausta tukeva haara. Etsi sitten Lua-konsolista merkintää, joka alkaa tekstillä `Syntax Error:` (`Player.log`-tiedostossa sama teksti tulee etuliitteen `[Lua] ...:` jälkeen). Tällöin skriptin jäsentäminen epäonnistui eikä mitään osaa skriptistä suoritettu. Jos merkintä alkaa tekstillä `Script Runtime Exception (Deferred):`, skriptin jäsentäminen onnistui, mutta esimerkiksi tapahtuma `Start` aiheutti virheen, kuten kutsun väärin kirjoitettuun funktioon `prnt`. Virheilmoituksessa näkyvät skriptin polku ja rivinumero. Skripti pysyy pysäytettynä, kunnes prop tuodaan uudelleen maailmaan. Pelaajan omien propien skriptit läpäisevät sisältösuodattimen, paitsi jos propien Scripts-suodatin on asetettu estämään kaikkien pelaajien skriptit.
