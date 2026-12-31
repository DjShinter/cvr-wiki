---
title: "Dauerhafte Speicherung"
description: "Einstellungen und Spielfortschritt mit der globalen Variable Storage speichern und ältere Spielstände anhand von Versionsnummern erkennen."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Dieses Beispiel zeigt, wie ein Weltskript für ein fiktives Rollenspiel Daten speichert und wieder lädt. Einstellungen werden in `Storage.Public` abgelegt, der Spielfortschritt in `Storage.Private`. Jeder Speicherbereich enthält eine Versionsnummer, anhand derer das Skript ältere Spielstände erkennen kann. Der eigentliche Rollenspielcode ist ausgelassen. Die [API-Referenz zum Speicher](../api/storage) beschreibt sämtliche API-Elemente von `Storage`.

Die Daten liegen auf dem Rechner des jeweiligen Spielers und werden getrennt nach Spieler und Welt gespeichert. Jeder Spieler hat somit einen eigenen Spielstand, den er löschen oder bearbeiten kann.

## Einrichtung [#setup]

In der Welt wird ein `CVR Lua ClientBehaviour` zu einem beliebigen GameObject hinzugefügt. Anschließend wird ein CVR Lua Script mit dem folgenden Code erstellt und in das Feld Script Asset gezogen. Das Skript benötigt keine Bound Objects.

## Speichern und Laden von Daten [#saving-and-loading]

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

## Funktionsweise [#how-it-works]

Für das Speichern auf dem Datenträger ist kein eigener Funktionsaufruf erforderlich. Mit `Set*` wird der Speicherbereich im Arbeitsspeicher geändert. Das Spiel schreibt geänderte Speicherbereiche selbstständig auf den Datenträger, höchstens alle 30 Sekunden sowie beim Entladen der Welt. Da `SetTable` eine Kopie von `PLAYERS` speichert, muss `SaveGame()` nach einer Änderung der Tabelle erneut aufgerufen werden.

Fehlt der Schlüssel `version`, existiert noch kein Spielstand, denn ein Speicherbereich ohne zugehörige Datei ist leer. Wenn sich die Struktur der gespeicherten Daten ändert, sollte `LATEST_PRIVATE_VERSION` erhöht und ein Schritt zur Aktualisierung älterer Spielstände ergänzt werden, damit diese gemäß ihrer jeweiligen Struktur verarbeitet werden.

`SetTable` verwirft Werte, die sich nicht speichern lassen, etwa Funktionen und Userdata. Deshalb sollte `PLAYERS` ausschließlich Zahlen, Zeichenketten, boolesche Werte und Tabellen enthalten.

## Überprüfung im Spiel [#test-it]

Beim Betreten der Welt gibt die Lua-Konsole im Main Menu den Pfad und die Größe beider Speicherbereiche aus. Beim ersten Besuch wird der Spielstand angelegt. Sobald die Welt verlassen wird, schreibt das Spiel den Spielstand. Beim erneuten Betreten erkennt das Skript die Versionsnummer und lädt `PLAYERS`, ohne die Tabelle erneut anzulegen. Die Datei `public.json` unter dem ausgegebenen Pfad enthält die Einstellungen im Klartext. Um einen weiteren Erstbesuch zu testen, lässt sich bei geschlossenem Spiel der dortige Ordner der Welt löschen.

## Öffentlicher Speicher eines anderen Assets [#reading-another-assets-public-bin]

Auch der öffentliche Speicher anderer Inhalte lässt sich auslesen, ist bei diesem Zugriff jedoch schreibgeschützt. Die Einzelheiten stehen unter [Schreibgeschützter öffentlicher Speicher](../api/storage#read-only-public-bin).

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