---
title: "Persistência de dados"
description: "Salve configurações e progresso dos jogadores com a variável global Storage, usando números de versão para identificar arquivos de salvamento antigos."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

Este exemplo mostra a parte de um script de mundo responsável por salvar e carregar dados em um RPG fictício. As configurações ficam em `Storage.Public` e o progresso dos jogadores, em `Storage.Private`. Cada compartimento contém um número de versão que permite ao script identificar um salvamento antigo. A lógica do RPG fica fora do exemplo. Todos os membros de `Storage` estão documentados na [referência da API de armazenamento](../api/storage).

Os dados ficam no computador de cada jogador, separados por jogador e por mundo. Assim, cada jogador tem o próprio arquivo de salvamento e pode excluí-lo ou editá-lo.

## Configuração [#setup]

Adicione um `CVR Lua ClientBehaviour` a qualquer GameObject do mundo, crie um CVR Lua Script com o código abaixo e arraste o script para Script Asset. O script não precisa de entradas em Bound Objects.

## Salvamento e carregamento de dados [#saving-and-loading]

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

## Funcionamento [#how-it-works]

O script nunca chama uma função de salvamento, pois ela não existe. As funções `Set*` alteram o compartimento em memória e o próprio jogo grava no disco os compartimentos alterados, no máximo uma vez a cada 30 segundos e também quando o mundo é descarregado. Como `SetTable` armazena uma cópia de `PLAYERS`, chame `SaveGame()` novamente após alterar a tabela.

A ausência da chave `version` indica que ainda não há dados salvos, pois um compartimento sem arquivo fica vazio. Ao alterar o formato dos dados armazenados, aumente o valor de `LATEST_PRIVATE_VERSION` e inclua uma etapa de atualização dos salvamentos antigos para evitar que o script tente lê-los como se já estivessem no formato novo.

`SetTable` descarta os valores que não consegue armazenar, como funções e userdata. Por isso, mantenha em `PLAYERS` apenas números, strings, booleanos e tabelas.

## Teste [#test-it]

Entre no mundo e consulte o console Lua no menu principal, que mostra o caminho e o tamanho dos dois compartimentos. O arquivo de salvamento é criado na primeira visita. Saia do mundo para que o jogo grave os dados e entre novamente. Dessa vez, o script encontra a versão e carrega `PLAYERS` sem recriar a tabela. Abra `public.json` no caminho indicado para ver as configurações em texto simples. Para repetir o teste da primeira visita, feche o jogo e exclua a pasta do mundo nesse local.

## Leitura do compartimento público de outro recurso [#reading-another-assets-public-bin]

Também é possível ler o compartimento público de outro conteúdo, mas sem permissão para gravar nele. Os detalhes estão na seção [Compartimento público de somente leitura](../api/storage#read-only-public-bin).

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
