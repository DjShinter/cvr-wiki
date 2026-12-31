---
title: "Permanente lokale opslag"
description: "Instellingen en spelersvoortgang opslaan via de globale variabele Storage, met versienummers om oudere opslagbestanden te herkennen."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Dit voorbeeld bevat de opslag- en laadfuncties van een wereldscript voor een denkbeeldige RPG. Instellingen worden opgeslagen in `Storage.Public` en spelersvoortgang in `Storage.Private`. Beide opslagobjecten bevatten een versienummer waarmee het script oudere opslagbestanden kan herkennen. De RPG-code zelf is weggelaten. De [API-naslag voor opslag](../api/storage) beschrijft alle API-elementen van `Storage`.

De gegevens staan op de eigen computer van elke speler, gescheiden per speler en per wereld. Elke speler heeft dus een eigen opslagbestand en kan dat wijzigen of verwijderen.

## Configuratie [#setup]

Voeg een `CVR Lua ClientBehaviour` toe aan een GameObject in de wereld. Maak een CVR Lua Script aan met de onderstaande code en sleep het naar Script Asset. Het script heeft geen Bound Objects nodig.

## Opslag en laden van spelgegevens [#saving-and-loading]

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

## Werking [#how-it-works]

Het script hoeft geen aparte opslagfunctie van de API aan te roepen, want die bestaat niet. Met `Set*` verandert de inhoud van het opslagobject in het geheugen. Het spel schrijft gewijzigde opslagobjecten zelf naar schijf, hoogstens eenmaal per 30 seconden en bij het verlaten van de wereld. `SetTable` bewaart een kopie van `PLAYERS`. Roep na een wijziging van de tabel daarom opnieuw `SaveGame()` aan.

Als de sleutel `version` ontbreekt, bestaat er nog geen opslagbestand. Een opslagobject zonder bijbehorend bestand is leeg. Verhoog bij wijzigingen in de opgeslagen gegevens `LATEST_PRIVATE_VERSION` en voeg een conversiestap voor oudere opslagbestanden toe, zodat het script de oude indeling niet als de nieuwe interpreteert.

`SetTable` laat waarden die niet kunnen worden opgeslagen weg, zoals functies en userdata. Bewaar daarom in `PLAYERS` uitsluitend getallen, tekenreeksen, booleaanse waarden en tabellen.

## Testen [#test-it]

Betreed de wereld en bekijk de Lua-console in het hoofdmenu. Daar staan het pad en de grootte van beide opslagobjecten. Bij het eerste bezoek maakt het script het opslagbestand aan. Verlaat de wereld, zodat het spel het bestand wegschrijft, en betreed de wereld opnieuw. Het script vindt het versienummer en laadt `PLAYERS` zonder de tabel opnieuw aan te maken. Open `public.json` op het weergegeven pad om de instellingen als leesbare tekst te bekijken. Sluit het spel en verwijder daar de map van de wereld om opnieuw een eerste bezoek te testen.

## Leestoegang tot de openbare opslag van een andere asset [#reading-another-assets-public-bin]

De openbare opslag van andere content is ook te lezen. Schrijftoegang is hierbij niet beschikbaar. Zie [Alleen-lezen openbare opslag](../api/storage#read-only-public-bin) voor de details.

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
