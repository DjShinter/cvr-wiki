---
title: "Pysyvä tallennus"
description: "Asetusten ja pelaajan etenemistietojen tallentaminen globaalin Storage-muuttujan avulla sekä vanhojen tallennusten tunnistaminen versionumeroista."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Esimerkki on kuvitteellisen roolipelin maailmaskriptin osa, joka tallentaa ja lataa tietoja. Asetukset tallennetaan tilaan `Storage.Public` ja pelaajan etenemistiedot tilaan `Storage.Private`. Kummassakin tallennustilassa on versionumero, josta skripti tunnistaa vanhan tallennuksen. Varsinaisen roolipelin koodi on jätetty esimerkistä pois. Kaikki `Storage`-rajapinnan jäsenet kuvataan sivulla [Storage-rajapintaviite](../api/storage).

Tiedot tallentuvat kunkin pelaajan omalle tietokoneelle pelaaja- ja maailmakohtaisesti. Jokaisella pelaajalla on siis oma tallennuksensa, jota pelaaja voi muokata tai jonka voi poistaa.

## Käyttöönotto [#setup]

Lisää `CVR Lua ClientBehaviour` mihin tahansa maailman GameObjectiin, luo alla olevasta koodista CVR Lua Script ja vedä se Script Asset -kenttään. Skripti ei tarvitse sidontoja Bound Objects -kenttään.

## Tallennus ja lataus [#saving-and-loading]

```lua
-- A world script. Persistence also works on avatars and props, but only the
-- owner (wearer or spawner) can write, and avatar and prop bins are limited to 100 KiB.

-- Player data, keyed by user ID.
PLAYERS = {}

-- Version numbers for our save layout, so old saves can be detected and upgraded.
LATEST_PUBLIC_VERSION = 5
LATEST_PRIVATE_VERSION = 13

-- Settings with defaults.
DIFFICULTY = 2
KRAMPUS_ENABLED = false

local function SaveGame()
    local private = Storage.Private
    private.SetNumber("version", LATEST_PRIVATE_VERSION)
    -- Functions, coroutines and userdata inside the table are silently dropped.
    private.SetTable("players", PLAYERS)
    -- No Save() call: the game writes the file by itself.
end

function Start()
    print("HYPOTHETICAL-RPG V1.0")

    print("[Public Storage]")
    print("Path..........: " .. Storage.Public.Path)
    print("Bytes Allowed.: " .. tostring(Storage.Public.SizeAllowed))
    print("Bytes In Use..: " .. tostring(Storage.Public.CurrentSize))
    print("[Private Storage]")
    print("Path..........: " .. Storage.Private.Path)
    print("Bytes Allowed.: " .. tostring(Storage.Private.SizeAllowed))
    print("Bytes In Use..: " .. tostring(Storage.Private.CurrentSize))

    -- Public settings. If no file exists yet the bin is simply empty,
    -- so a missing "version" key means a new save.
    local public = Storage.Public
    local publicVersion = public.GetNumber("version")
    if publicVersion == nil then
        public.SetNumber("version", LATEST_PUBLIC_VERSION)
        public.SetBoolean("krampus_enabled", KRAMPUS_ENABLED)
        public.SetNumber("difficulty", DIFFICULTY)
    elseif publicVersion < LATEST_PUBLIC_VERSION then
        -- Reset or upgrade older layouts here.
        print("ERROR: Public data is out of date! FIXME!")
    end

    DIFFICULTY = public.GetNumber("difficulty")
    KRAMPUS_ENABLED = public.GetBoolean("krampus_enabled")

    -- Private game state: stats, progress, inventory.
    local private = Storage.Private
    local privateVersion = private.GetNumber("version")
    if privateVersion == nil then
        local me = PlayerAPI.LocalPlayer
        PLAYERS[me.UserID] = {
            level = 0,
            hp = 0,
            mana = 0,
            inventory = { "sword", "rat flail" },
            gold = 10,
        }
        SaveGame()
    elseif privateVersion < LATEST_PRIVATE_VERSION then
        -- Upgrade older saves here.
        print("ERROR: Private data is out of date! FIXME!")
    end

    PLAYERS = private.GetTable("players") or {}
end
```

## Toimintaperiaate [#how-it-works]

Erillistä tallennusfunktiota ei ole. `Set*` muuttaa tallennustilan sisältöä muistissa, ja peli kirjoittaa muuttuneet tallennustilat automaattisesti levylle enintään kerran 30 sekunnissa sekä maailman latauksen purkamisen yhteydessä. `SetTable` tallentaa kopion taulusta `PLAYERS`, joten kutsu funktiota `SaveGame()` uudelleen taulun muokkaamisen jälkeen.

Jos avain `version` puuttuu, tallennusta ei vielä ole, sillä tallennustila on tyhjä ilman tiedostoa. Kun tallennettavien tietojen rakenne muuttuu, suurenna versionumeroa `LATEST_PRIVATE_VERSION` ja lisää vaihe vanhojen tallennusten päivittämiseen uuteen muotoon, jotta niitä ei lueta uuden rakenteen mukaisina.

`SetTable` jättää pois arvot, joita se ei voi tallentaa, kuten funktiot ja userdata-arvot. Säilytä siis taulussa `PLAYERS` vain lukuja, merkkijonoja, totuusarvoja ja tauluja.

## Testaus [#test-it]

Liity maailmaan ja tarkista päävalikon Lua-konsoli, johon skripti tulostaa molempien tallennustilojen polut ja koot. Ensimmäisellä käynnillä syntyy uusi tallennus. Poistu maailmasta, jolloin peli kirjoittaa tallennuksen levylle, ja liity uudelleen. Skripti löytää versionumeron ja lataa taulun `PLAYERS` luomatta sitä uudelleen. Avaa tulostetussa polussa oleva `public.json`, niin asetukset näkyvät tavallisena tekstinä. Sulje peli ja poista kyseisestä sijainnista maailman kansio, jos haluat testata ensimmäistä käyntiä uudelleen.

## Toisen resurssin julkisen tallennustilan lukeminen [#reading-another-assets-public-bin]

Skripti voi lukea myös muun sisällön julkista tallennustilaa, mutta siihen ei voi kirjoittaa. Tarkemmat tiedot ovat kohdassa [Vain luettavissa oleva julkinen tallennustila](../api/storage#read-only-public-bin).

```lua
CVR = require("CVR")

NUMBER_FIELD = "num"
ASSET_TYPE = CVR.CVRContentType.Spawnable
ASSET_GUID = "f566d0c9-155a-4280-9eb6-7792f66b5597"

function Start()
    local publicBin = Storage.GetPublicStorage(ASSET_TYPE, ASSET_GUID)
    -- Checks if that content has a bin file and it contains data
    if not publicBin.HasData then
        print("Failed to find a public bin for the asset ", ASSET_TYPE, " and guid ", ASSET_GUID)
        return
    end
    if not publicBin.HasValue(NUMBER_FIELD) then
        print("The public bin has no value for the key: ", NUMBER_FIELD, " on asset ", ASSET_TYPE, " and guid ", ASSET_GUID)
    else
        local value = publicBin.GetNumber(NUMBER_FIELD)
        print("Current Number: ", value)
    end
end
```
