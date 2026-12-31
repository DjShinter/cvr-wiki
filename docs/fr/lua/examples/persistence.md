---
title: "Stockage persistant"
description: "Enregistrement des paramètres et de la progression du joueur avec la variable globale Storage, avec des numéros de version pour détecter les anciennes sauvegardes."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Cet exemple illustre la sauvegarde et le chargement des données d’un jeu de rôle fictif dans un script de monde. Les paramètres sont conservés dans `Storage.Public` et la progression du joueur dans `Storage.Private`. Chaque espace de stockage contient un numéro de version qui permet au script de reconnaître une ancienne sauvegarde. Le code du jeu de rôle est omis. La [référence de l’API de stockage](../api/storage) décrit tous les membres de `Storage`.

Les données sont stockées sur l’ordinateur de chaque joueur, séparément pour chaque joueur et chaque monde. Chacun dispose donc de sa propre sauvegarde et peut la supprimer ou la modifier.

## Configuration [#setup]

Ajoutez un composant `CVR Lua ClientBehaviour` à un GameObject quelconque du monde, créez un CVR Lua Script contenant le code ci-dessous, puis glissez-le dans le champ Script Asset. Le script n’a besoin d’aucune entrée dans Bound Objects.

## Enregistrement et chargement [#saving-and-loading]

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

## Fonctionnement [#how-it-works]

L’enregistrement sur disque est automatique. Les méthodes `Set*` modifient l’espace de stockage en mémoire et le jeu écrit les espaces modifiés sur le disque au plus une fois toutes les 30 secondes, ainsi qu’au déchargement du monde. Il n’existe pas de fonction de sauvegarde dédiée. Comme `SetTable` enregistre une copie de `PLAYERS`, rappelez `SaveGame()` après chaque modification de la table.

L’absence de la clé `version` indique qu’il n’existe encore aucune sauvegarde, car un espace de stockage sans fichier est vide. Lorsque la structure des données change, augmentez `LATEST_PRIVATE_VERSION` et ajoutez une étape de migration pour les anciennes sauvegardes avant de les lire selon la nouvelle structure.

`SetTable` écarte les valeurs qu’elle ne peut pas stocker, comme les fonctions et les userdata. Conservez donc uniquement des nombres, des chaînes de caractères, des booléens et des tables dans `PLAYERS`.

## Essai en jeu [#test-it]

Rejoignez le monde et ouvrez la console Lua dans le menu principal pour consulter le chemin et la taille des deux espaces de stockage. La première visite crée la sauvegarde. Quittez le monde pour que le jeu l’écrive sur disque, puis revenez. Le script retrouve le numéro de version et charge `PLAYERS` depuis la sauvegarde existante. Ouvrez `public.json` au chemin affiché pour consulter les paramètres en texte clair. Pour simuler une première visite, fermez le jeu et supprimez le dossier du monde à cet emplacement.

## Lecture de l’espace de stockage public d’une autre ressource [#reading-another-assets-public-bin]

L’espace de stockage public d’un autre contenu est aussi accessible en lecture seule. La section [Espace de stockage public en lecture seule](../api/storage#read-only-public-bin) détaille les conditions d’accès.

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
