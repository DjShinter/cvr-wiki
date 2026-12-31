---
title: "Persistencia"
description: "Guardado de ajustes y progreso del jugador con la variable global Storage, mediante números de versión para detectar archivos de guardado antiguos."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Este ejemplo contiene la parte dedicada al guardado y la carga de datos de un script de mundo para un juego de rol hipotético. Los ajustes se guardan en `Storage.Public` y el progreso del jugador en `Storage.Private`. Cada almacén incluye un número de versión que permite al script reconocer una partida guardada antigua. Se omite el código del propio juego de rol. Todos los miembros de `Storage` se describen en la [referencia de la API de Storage](../api/storage).

Los datos se guardan en el equipo de cada jugador y se organizan por jugador y por mundo. Así, cada jugador dispone de su propia partida guardada y puede eliminarla o modificarla.

## Configuración [#setup]

Se añade un `CVR Lua ClientBehaviour` a cualquier GameObject del mundo, se crea un CVR Lua Script con el código siguiente y se arrastra al campo Script Asset. El script no requiere ningún objeto en Bound Objects.

## Guardado y carga [#saving-and-loading]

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

## Funcionamiento [#how-it-works]

No existe una función de guardado que el script deba llamar. `Set*` modifica el almacén en memoria y el juego escribe los almacenes modificados en disco automáticamente, como máximo una vez cada 30 segundos y también al descargar el mundo. `SetTable` guarda una copia de `PLAYERS`, por lo que es necesario volver a llamar a `SaveGame()` cada vez que se modifica la tabla.

Si falta la clave `version`, todavía no hay datos guardados, ya que un almacén sin archivo está vacío. Cuando cambia la estructura de los datos almacenados, es necesario incrementar `LATEST_PRIVATE_VERSION` y añadir un paso que actualice las partidas antiguas al nuevo formato antes de leerlas.

`SetTable` descarta los valores que no puede almacenar, como las funciones y los valores userdata, de modo que `PLAYERS` solo debe contener números, cadenas, booleanos y tablas.

## Prueba [#test-it]

Al entrar al mundo, la consola de Lua del menú principal muestra la ruta y el tamaño de ambos almacenes. La primera visita crea la partida guardada. Al salir del mundo, el juego escribe los datos en disco. Al volver a entrar, el script encuentra la versión y carga `PLAYERS` sin volver a crearlo. Se puede abrir `public.json` en la ruta indicada para consultar los ajustes en texto plano. Para repetir la prueba de la primera visita, se elimina la carpeta del mundo en esa misma ubicación con el juego cerrado.

## Lectura del almacén público de otro recurso [#reading-another-assets-public-bin]

También se puede leer el almacén público de otro contenido, aunque el acceso es de solo lectura. Las condiciones se detallan en [Almacén público de solo lectura](../api/storage#read-only-public-bin).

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