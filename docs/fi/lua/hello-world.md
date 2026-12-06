---
title: "Ensimmäinen Lua-skripti"
description: "ChilloutVR:n Lua-skriptauksen peruskäsitteet ja ensimmäinen skripti, joka tulostaa propista viestin \"Hello, world!\"."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Esimerkissä propiksi tehty kuutio tulostaa viestin "Hello, world!", kun se tuodaan pelissä maailmaan. Lisää kuutioon `CVRLuaClientBehaviour`-komponentti ja liitä siihen uusi CVR Lua Script, jossa kutsu `print("Hello, world!")` on funktion `Start()` sisällä. Lähetä kuutio sitten peliin propina. Ohjeessa käydään samalla läpi esimerkissä tarvittavat Lua-kielen peruskäsitteet.

## Skriptin suorittava komponentti [#the-component]

`CVRLuaClientBehaviour`-komponentti suorittaa siihen liitetyn skriptin.

1. Valitse Unity-editorissa *GameObject* > *3D Object* > *Cube*, jolloin skeneen ilmestyy kuutio.
2. Valitse luotu kuutio.
3. Napsauta Inspectorin alareunassa *Add Component* -painiketta. Kirjoita hakuun `cvrlua` ja valitse *CVR Lua Client Behaviour*.

## Skriptin luominen ja liittäminen [#the-script]

1. Luo tarvittaessa skripteille oma kansio, esimerkiksi `Lua/Hello World`. Erillinen kansio helpottaa skriptien järjestämistä.
2. Avaa kansion pikavalikko hiiren kakkospainikkeella ja valitse *Create* > *CVR Lua Script*.
3. Nimeä tiedosto `helloworld.lua` ja liitä se komponentin skriptikenttään.
4. Avaa VSCodessa ensin projektikansio, jonka alla `Assets`-kansio on, ja avaa sitten `helloworld.lua`. Jos VSCoden asetukset puuttuvat, seuraa ohjetta [Lua-skriptauksen käyttöönotto](/lua/getting-started/).

## Skriptin mallipohja [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Mallipohja havainnollistaa kahta Lua-kielen perusasiaa, funktioita ja kommentteja.

*Funktion* määrittely alkaa avainsanalla `function`, jota seuraa funktion nimi. Nimessä ei saa olla välilyöntejä, eikä se saa alkaa numerolla. Nimeä seuraavissa sulkeissa luetellaan *argumentit*, jos niitä on. Sulkeiden jälkeen tulevat suoritettavat *lauseet*, ja määrittelyn päättää `end`. Funktio voi ottaa vastaan erityyppisiä argumentteja, kuten *lukuja*, *merkkijonoja* eli tekstiä ja *tauluja*, joita voi käyttää listoina tai avain-arvopareista koostuvina rakenteina. Funktio voi myös *palauttaa* arvon.

Kaksi yhdysmerkkiä (`--`) aloittaa *kommentin*, joka on tarkoitettu koodia lukevalle ihmiselle ja jonka tulkki ohittaa.

Unityn `MonoBehaviour`-komponentin tapaan Lua-komponentti käynnistyy, kun CVR luo instanssin avatarista, propista tai maailman objektista, ja toimii siihen asti, kunnes objekti tuhotaan. CVR kutsuu skriptin käynnistyessä kerran funktiota `Start()` ja sen jälkeen funktiota `Update()` joka ruudulla niin kauan kuin komponentti on aktiivinen. Kaikki funktiot, joita CVR voi kutsua, on lueteltu sivulla [Tapahtumat](/lua/api/events/).

## Viestin tulostaminen [#print-the-message]

Lisää `print`-kutsu funktion `Start()` sisään seuraavan esimerkin mukaisesti.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Lua-kielen sisäänrakennettu `print`-funktio kirjoittaa ChilloutVR:ssä viestin sekä pelin lokiin että pelin sisäiseen skriptin konsoliin.

Luassa sulkeet voi jättää pois, jos ainoana argumenttina on merkkijonoliteraali. Esimerkiksi `print "Hello, world!"` vastaa samaa kutsua sulkeineen. Tällaisia lyhyempiä kirjoitustapoja kutsutaan *syntaksisokeriksi*.

Argumentit kohdistuvat parametreihin *järjestyksensä perusteella*. Kutsun ensimmäinen argumentti antaa arvon ensimmäiselle parametrille, toinen toiselle ja niin edelleen.

## Propin lähettäminen peliin [#upload]

Lisää kuutioon `CVRSpawnable`-komponentti ja lähetä kuutio peliin propina. Tuo prop pelissä maailmaan, jolloin "Hello, world!" ilmestyy sekä pelin lokiin että skriptin konsoliin.
