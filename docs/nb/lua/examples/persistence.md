---
title: "Varig lagring"
description: "Lagre innstillinger og spillerens framdrift med den globale verdien Storage, og bruk versjonsnumre til å kjenne igjen eldre lagringsdata."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Dette eksemplet viser hvordan et verdensskript i et tenkt rollespill lagrer og laster inn data. Innstillingene ligger i `Storage.Public` og spillerens framdrift i `Storage.Private`. Hvert lager har et versjonsnummer, slik at skriptet kan kjenne igjen data som ble lagret i en eldre versjon. Selve rollespillkoden er utelatt. Alle medlemmene i `Storage` er beskrevet i [API-referansen for Storage](../api/storage).

Dataene ligger på spillerens egen maskin, med egne lagre for hver spiller og verden. Hver spiller har dermed sine egne lagringsdata og kan slette eller redigere dem.

## Oppsett [#setup]

Legg til en `CVR Lua ClientBehaviour` på et valgfritt GameObject i verdenen. Opprett et CVR Lua Script med koden nedenfor, og dra skriptet til Script Asset. Skriptet trenger ingen oppføringer i Bound Objects.

## Lagring og innlasting [#saving-and-loading]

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

## Virkemåte [#how-it-works]

Det finnes ingen egen lagringsfunksjon som skriptet må kalle. `Set*` endrer lageret i minnet, og spillet skriver selv endrede lagre til disk, høyst hvert 30. sekund og når verdenen lastes ut. `SetTable` lagrer en kopi av `PLAYERS`, så kall `SaveGame()` på nytt etter at du har endret tabellen.

Hvis nøkkelen `version` mangler, er det ennå ikke lagret noen data, siden et lager uten tilhørende fil er tomt. Når du endrer hva skriptet lagrer, øk `LATEST_PRIVATE_VERSION` og legg til et trinn som oppgraderer eldre lagringsdata, slik at skriptet ikke forsøker å lese dem etter den nye strukturen.

`SetTable` utelater verdier det ikke kan lagre, for eksempel funksjoner og userdata. Bruk derfor bare tall, strenger, boolske verdier og tabeller i `PLAYERS`.

## Testing [#test-it]

Gå inn i verdenen og sjekk Lua-konsollen i hovedmenyen. Skriptet skriver ut stien og størrelsen til begge lagrene. Ved første besøk oppretter skriptet lagringsdataene. Forlat verdenen, slik at spillet skriver dataene til disk, og gå inn igjen. Nå finner skriptet versjonsnummeret og laster inn `PLAYERS` fra lageret. Åpne `public.json` på stien i utskriften for å se innstillingene i klartekst. Lukk deretter spillet og slett mappen for verdenen på den oppgitte stien for å teste et førstegangsbesøk på nytt.

## Lesing av andre ressursers offentlige lagre [#reading-another-assets-public-bin]

Du kan også lese det offentlige lageret til annet innhold, men du har ikke skrivetilgang til det. Se [Skrivebeskyttet offentlig lager](../api/storage#read-only-public-bin) for detaljer.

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
