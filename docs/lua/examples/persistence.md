---
title: "Persistence"
description: "Store settings and player progress with the Storage global, using version numbers to detect old saves."
tags: [lua, example, persistence]
---

This is the save and load part of a world script for a hypothetical RPG. Settings go in `Storage.Public`, player progress goes in `Storage.Private`, and each bin carries a version number so the script can tell when it is looking at an old save. The RPG code itself is left out, and every `Storage` member is documented in the [Storage API Reference](../api/storage).

The data is stored on each player's own computer, per player and per world, so every player has their own save, and they can delete or edit it.

## Setup

Add a `CVR Lua ClientBehaviour` to any GameObject in the world, create a CVR Lua Script with the code below and drag it into Script Asset. The script needs no Bound Objects.

## Saving and loading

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

## How it works

The script never calls a save function, because there isn't one: `Set*` changes the bin in memory and the game writes changed bins to disk on its own, at most every 30 seconds and when the world unloads. `SetTable` stores a copy of `PLAYERS`, so call `SaveGame()` again after you change the table.

A missing `version` key means there is no save yet, because a bin without a file is simply empty. When you change what you store, raise `LATEST_PRIVATE_VERSION` and add an upgrade step for older saves instead of reading them as if they had the new layout.

`SetTable` drops values it can't store, such as functions and userdata, so keep only numbers, strings, booleans and tables in `PLAYERS`.

## Test it

Join the world and check the Lua console in the main menu: it prints the path and size of both bins. The first visit creates the save. Leave the world, which makes the game write the save, and join again: the script finds the version and loads `PLAYERS` instead of creating it again. Open `public.json` at the printed path to see the settings in plain text, and delete the world's folder there, with the game closed, to test a first visit again.

## Reading another asset's public bin

You can also read the public bin of other content, though you can't write to it. The details are under [Read-only public bin](../api/storage#read-only-public-bin).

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