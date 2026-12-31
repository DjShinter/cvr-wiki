---
title: "Trwały zapis danych"
description: "Przechowywanie ustawień i postępów gracza za pomocą globalnego obiektu Storage oraz rozpoznawanie starszych zapisów po numerze wersji."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Przykład przedstawia część skryptu świata odpowiedzialną za zapis i wczytywanie danych w hipotetycznej grze RPG. Ustawienia trafiają do `Storage.Public`, a postępy gracza do `Storage.Private`. Każdy magazyn danych zawiera numer wersji, dzięki któremu skrypt rozpoznaje starsze zapisy. Kod samej gry RPG pominięto, a wszystkie składowe `Storage` opisano w [dokumentacji API Storage](../api/storage).

Dane są przechowywane na komputerze gracza, osobno dla każdego gracza i świata. Każdy gracz ma więc własny zapis i może go usunąć lub zmodyfikować.

## Konfiguracja [#setup]

Dodaj komponent `CVR Lua ClientBehaviour` do dowolnego obiektu GameObject w świecie, utwórz zasób CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset. Skrypt nie wymaga żadnych wpisów na liście Bound Objects.

## Zapis i wczytywanie danych [#saving-and-loading]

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

## Działanie skryptu [#how-it-works]

Skrypt nie wywołuje funkcji zapisu, ponieważ taka funkcja nie istnieje. Metody `Set*` zmieniają zawartość magazynu w pamięci, a gra samodzielnie zapisuje zmienione magazyny na dysku, nie częściej niż co 30 sekund oraz przy zwalnianiu świata z pamięci. Metoda `SetTable` przechowuje kopię tablicy `PLAYERS`, więc po każdej zmianie tablicy ponownie wywołaj `SaveGame()`.

Brak klucza `version` oznacza, że zapis jeszcze nie istnieje, ponieważ magazyn bez pliku jest pusty. Przy zmianie formatu przechowywanych danych zwiększ wartość `LATEST_PRIVATE_VERSION` i dodaj etap konwersji starszych zapisów, aby skrypt nie próbował odczytywać ich w nowym formacie.

Metoda `SetTable` pomija wartości, których nie może przechować, takie jak funkcje i wartości typu userdata. W tablicy `PLAYERS` przechowuj więc wyłącznie liczby, ciągi znaków, wartości logiczne i tablice Lua.

## Testowanie [#test-it]

Dołącz do świata i sprawdź konsolę Lua w menu głównym. Skrypt wypisuje w niej ścieżki i rozmiary obu magazynów. Przy pierwszej wizycie tworzy zapis. Opuść świat, aby gra zapisała dane na dysku, a następnie dołącz ponownie. Skrypt znajdzie numer wersji i wczyta tablicę `PLAYERS` bez ponownego jej tworzenia. Otwórz plik `public.json` pod wskazaną ścieżką, aby zobaczyć ustawienia w postaci zwykłego tekstu. Aby ponownie przetestować pierwszą wizytę, zamknij grę i usuń znajdujący się tam folder świata.

## Odczyt publicznego magazynu danych innego zasobu [#reading-another-assets-public-bin]

Skrypt może także odczytać publiczny magazyn danych innej zawartości, lecz nie może w nim zapisywać danych. Szczegóły opisuje sekcja [Publiczny magazyn danych tylko do odczytu](../api/storage#read-only-public-bin).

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
