---
title: "Lokal lagring mellan körningar"
description: "Spara inställningar och spelarens framsteg med den globala variabeln Storage och använd versionsnummer för att känna igen äldre sparfiler."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Exemplet visar den del av ett världsskript för ett fiktivt rollspel som sparar och läser in data. Inställningarna sparas i `Storage.Public` och spelarens framsteg i `Storage.Private`. Varje lagringsutrymme innehåller ett versionsnummer så att skriptet kan känna igen äldre sparfiler. Själva rollspelskoden ingår inte. Samtliga medlemmar i `Storage` beskrivs i [API-referensen för Storage](../api/storage).

Data sparas på varje spelares egen dator, separat för varje spelare och värld. Varje spelare har därmed en egen sparfil som går att ta bort eller ändra.

## Konfiguration [#setup]

Lägg till en `CVR Lua ClientBehaviour` på valfritt GameObject i världen, skapa en CVR Lua Script-resurs med koden nedan och dra den till Script Asset. Skriptet behöver inga poster under Bound Objects.

## Sparning och inläsning [#saving-and-loading]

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

## Funktion [#how-it-works]

API:et har ingen särskild funktion för att spara till disk. `Set*` ändrar lagringsutrymmet i minnet och spelet skriver självt ändrade lagringsutrymmen till disk, högst en gång var 30:e sekund samt när världen tas ur minnet. `SetTable` lagrar en kopia av `PLAYERS`, så anropa `SaveGame()` igen efter att tabellen har ändrats.

Om nyckeln `version` saknas finns det ingen sparfil ännu, eftersom ett lagringsutrymme utan fil är tomt. Höj `LATEST_PRIVATE_VERSION` när de lagrade uppgifterna ändras och lägg till ett steg som uppgraderar äldre sparfiler så att de inte läses in enligt det nya formatet.

`SetTable` utelämnar värden som inte går att lagra, till exempel funktioner och userdata. Använd därför bara tal, strängar, booleska värden och tabeller i `PLAYERS`.

## Testning [#test-it]

Anslut till världen och kontrollera Lua-konsolen i huvudmenyn. Där skrivs sökvägen och storleken ut för båda lagringsutrymmena. Vid första besöket skapas sparfilen. Lämna världen så att spelet skriver sparfilen till disk och anslut igen. Skriptet hittar då versionen och läser in `PLAYERS` som redan finns. Öppna `public.json` på den angivna sökvägen för att se inställningarna i klartext. Stäng spelet och ta bort världens mapp på den sökvägen för att testa ett första besök på nytt.

## Läsåtkomst till en annan resurs offentliga lagringsutrymme [#reading-another-assets-public-bin]

Det går även att läsa andra innehållsresursers offentliga lagringsutrymmen, som då är skrivskyddade. Mer information finns under [Skrivskyddat offentligt lagringsutrymme](../api/storage#read-only-public-bin).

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
