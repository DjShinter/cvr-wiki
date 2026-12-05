---
title: "Ensimmäinen Lua-skriptisi"
description: "Kirjoita ensimmäinen ChilloutVR:n Lua-skriptisi ja opi samalla peruskäsitteet. Skripti tulostaa esineestä viestin \"Hello, world!\"."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Tässä ohjeessa teet kuution, joka tulostaa viestin "Hello, world!", kun tuot sen maailmaan. Lisää kuutioon `CVRLuaClientBehaviour`-komponentti ja liitä siihen uusi CVR Lua Script, joka kutsuu funktiota `print("Hello, world!")` funktiossa `Start()`. Lähetä sitten kuutio peliin esineenä. Samalla tutustut muutamaan Lua-kielen peruskäsitteeseen.

## Komponentti

`CVRLuaClientBehaviour`-komponenttiin liität skriptin, ja komponentti ajaa sen.

1. Luo kuutio Unity-editorissa valitsemalla *GameObject* > *3D Object* > *Cube*.
2. Valitse kuutio.
3. Napsauta Inspectorin alareunassa *Add Component*, hae nimellä `cvrlua` ja valitse *CVR Lua Client Behaviour*.

## Skripti

1. Luo halutessasi skripteille oma kansio, esimerkiksi `Lua/Hello World`. Oma kansio helpottaa niiden löytämistä.
2. Napsauta kansiota hiiren kakkospainikkeella ja valitse *Create* > *CVR Lua Script*.
3. Anna skriptille nimeksi `helloworld.lua` ja aseta se komponentin skriptikenttään.
4. Avaa VSCodessa projektikansio (kansio, jonka alla `Assets` on) ja avaa sitten `helloworld.lua`. Jos et ole vielä ottanut VSCodea käyttöön, katso [Lua-skriptauksen aloittaminen](/lua/getting-started/).

## Mallipohjan sisältö

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Mallipohjassa on jo esimerkkejä kahdesta Lua-kielen ominaisuudesta, funktioista ja kommenteista.

*Funktio* alkaa avainsanalla `function`, jota seuraa nimi. Nimessä ei saa olla välilyöntejä, eikä se saa alkaa numerolla. Nimen jälkeen tulevat sulkeet, joiden sisällä voi olla nolla tai useampi *argumentti*. Sitten tulevat suoritettavat *lauseet* ja lopuksi `end`. Funktio voi ottaa vastaan erityyppisiä argumentteja, kuten *lukuja*, *merkkijonoja* (tekstiä) ja *tauluja* (listoja tai avain-arvopareista koostuvia rakenteita). Se voi myös *palauttaa* arvon.

*Kommentti* alkaa kahdella yhdysmerkillä (`--`). Tulkki ohittaa kommentit. Ne on tarkoitettu koodin lukijalle.

Kuten Unityn `MonoBehaviour`, Lua-komponentti käynnistyy, kun CVR luo avatarisi, esineesi tai maailmaobjektisi instanssin. Se lakkaa toimimasta, kun objekti tuhotaan. Skriptin käynnistyessä CVR kutsuu kerran funktiota `Start()`. Sen jälkeen se kutsuu funktiota `Update()` joka ruudulla niin kauan kuin komponentti on aktiivinen. Sivulla [Tapahtumat](/lua/api/events/) on luettelo kaikista funktioista, joita CVR voi kutsua.

## Tulosta viesti

Lisää kutsu `print` funktion `Start()` sisään.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` on sisäänrakennettu funktio. CVR:ssä se kirjoittaa viestin pelin lokiin ja pelissä näkyvään skriptin konsoliin.

Kun ainoa argumentti on merkkijonoliteraali, voit jättää Luassa sulkeet pois. Kutsu `print "Hello, world!"` toimii samalla tavalla. Tällaisia lyhennysmerkintöjä kutsutaan *syntaksisokeriksi*.

Argumentit välitetään *järjestyksessä*. Ensimmäinen antamasi arvo päätyy funktion ensimmäiseen parametriin, toinen toiseen ja niin edelleen.

## Lähetä esine peliin

Lisää kuutioon `CVRSpawnable` ja lähetä se peliin esineenä. Kun tuot sen pelissä maailmaan, viesti "Hello, world!" näkyy pelin lokissa ja skriptin konsolissa.
