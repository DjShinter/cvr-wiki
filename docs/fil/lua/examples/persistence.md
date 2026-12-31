---
title: "Pagpapanatili ng data sa pagitan ng mga session"
description: "Pag-save ng mga setting at progreso ng manlalaro gamit ang global na Storage at mga numero ng bersiyon para matukoy ang mga lumang save file."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Ito ang bahagi ng world script para sa pag-save at pag-load ng data ng isang halimbawang RPG. Sa `Storage.Public` inilalagay ang mga setting at sa `Storage.Private` naman ang progreso ng manlalaro. May numero ng bersiyon ang bawat bin upang matukoy ng script kung luma na ang save file. Hindi kasama rito ang mismong code ng RPG. Nakadokumento sa [Reperensiya ng Storage API](../api/storage) ang bawat member ng `Storage`.

Sa sariling computer ng bawat manlalaro naka-save ang data, nang hiwalay para sa bawat manlalaro at world. May sariling save file ang bawat manlalaro at puwede niya itong burahin o baguhin.

## Pag-set up [#setup]

Magdagdag ng `CVR Lua ClientBehaviour` sa anumang GameObject sa world, gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset. Walang kailangang Bound Objects ang script.

## Pag-save at pag-load [#saving-and-loading]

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

## Pag-andar ng script [#how-it-works]

Walang tinatawag na function para mag-save ang script dahil walang ganoong function. Binabago ng `Set*` ang bin sa memory, at awtomatikong isinusulat ng laro sa disk ang mga bin na nagbago, hanggang isang beses kada 30 segundo at kapag inaalis sa memory ang world. Kopya ng `PLAYERS` ang sine-save ng `SetTable`, kaya tawagin muli ang `SaveGame()` matapos baguhin ang table.

Kung walang key na `version`, wala pang save file, dahil walang laman ang bin kapag wala itong file. Kapag binago ang laman na sine-save, taasan ang `LATEST_PRIVATE_VERSION` at magdagdag ng hakbang para i-update ang format ng mga lumang save file sa halip na basahin ang mga ito na para bang nasa bagong format na.

Tinatanggal ng `SetTable` ang mga value na hindi nito kayang i-save, gaya ng mga function at userdata, kaya mga number, string, boolean at table lamang ang ilagay sa `PLAYERS`.

## Pagsubok [#test-it]

Sumali sa world at suriin ang Lua console sa Main Menu. Ipinapakita rito ang path at laki ng dalawang bin. Gumagawa ng save file sa unang pagbisita. Umalis sa world upang maisulat ng laro ang save file, at sumali muli. Makikita ng script ang bersiyon at ilo-load nito ang `PLAYERS` sa halip na gumawa muli nito. Buksan ang `public.json` sa path na ipinakita upang makita ang mga setting sa plain text. Para masubukan muli ang unang pagbisita, isara ang laro at burahin ang folder ng world sa path na iyon.

## Pagbasa sa public bin ng ibang asset [#reading-another-assets-public-bin]

Puwede ring basahin ang public bin ng ibang content, pero hindi puwedeng magsulat dito. Nasa [Read-only na public bin](../api/storage#read-only-public-bin) ang mga detalye.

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
