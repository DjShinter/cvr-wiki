---
title: "Vedvarende lagring"
description: "Gem indstillinger og spillerfremskridt med den globale værdi Storage, og brug versionsnumre til at genkende data fra ældre versioner."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Eksemplet omfatter den del af et verdensscript til et tænkt rollespil, der gemmer og indlæser data. Indstillingerne ligger i `Storage.Public`, spillerens fremskridt ligger i `Storage.Private`, og hvert lager har et versionsnummer, så scriptet kan genkende data fra en ældre version. Selve rollespilskoden er udeladt. Alle medlemmer af `Storage` er beskrevet i [API-referencen for lager](../api/storage).

Dataene gemmes på den enkelte spillers computer for hver spiller og verden, så alle spillere har deres egne gemte data og selv kan slette eller redigere dem.

## Opsætning [#setup]

Tilføj en `CVR Lua ClientBehaviour` til et valgfrit GameObject i verdenen, opret et CVR Lua Script med koden nedenfor, og træk det ind i Script Asset. Scriptet behøver ingen poster i Bound Objects.

## Lagring og indlæsning [#saving-and-loading]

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

Der findes ingen særskilt funktion til at gemme på disk. `Set*` ændrer lageret i hukommelsen, og spillet skriver automatisk ændrede lagre til disk, højst én gang hvert 30. sekund samt når spillet fjerner verdenen fra hukommelsen. `SetTable` gemmer en kopi af `PLAYERS`, så kald `SaveGame()` igen, når tabellen er ændret.

Hvis nøglen `version` mangler, er der endnu ingen gemte data, da et lager uden en fil er tomt. Når du ændrer datastrukturen, skal du øge `LATEST_PRIVATE_VERSION` og tilføje et trin, der konverterer ældre data til det nye format, så scriptet kan læse dem korrekt.

`SetTable` udelader værdier, som metoden ikke kan gemme, f.eks. funktioner og userdata. Brug derfor kun tal, strenge, booleske værdier og tabeller i `PLAYERS`.

## Test [#test-it]

Gå ind i verdenen, og kontrollér Lua-konsollen i hovedmenuen. Den viser stien og størrelsen for begge lagre. Første gang du besøger verdenen, opretter scriptet de data, der skal gemmes. Forlad verdenen, så spillet skriver dataene til disk, og gå ind igen. Scriptet finder nu versionen og indlæser `PLAYERS` uden at genoprette tabellen. Åbn `public.json` på den viste sti for at se indstillingerne i almindelig tekst. Luk spillet, og slet verdenens mappe på samme sti, hvis du vil teste et førstegangsbesøg igen.

## Læseadgang til et andet assets offentlige lager [#reading-another-assets-public-bin]

Scriptet kan også læse andre indholdsobjekters offentlige lagre, som i den sammenhæng er skrivebeskyttede. Se [Skrivebeskyttet offentligt lager](../api/storage#read-only-public-bin) for de nærmere regler.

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
