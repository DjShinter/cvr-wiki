---
title: "Consulta de jogadores em uma instância"
description: "Consulta do número de jogadores, de todos os jogadores, dos jogadores remotos, do jogador local ou do jogador mais próximo com PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

A variável global `PlayerAPI` oferece todos os recursos para localizar jogadores. Os trechos de código abaixo ilustram os casos mais comuns, e a página [PlayerAPI](../api/player-api) lista todos os membros.

## Número de jogadores [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Todos os jogadores [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Jogadores remotos [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Jogador local [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Jogador mais próximo [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Referências a jogadores para uso posterior [#keeping-players-for-later]

As listas mudam à medida que jogadores entram e saem. Para acompanhar um jogador específico, guarde o `UserID` em vez do nome de usuário, que pode mudar, e localize o jogador com `PlayerAPI.FindPlayerByUserId`. Assim como as outras buscas, esse método retorna um objeto de jogador vazio em vez de `nil` quando não encontra uma correspondência. Além disso, uma referência guardada ao jogador que saiu é considerada igual a `nil` em uma comparação. Verifique o resultado com `IsValid` em vez de `~= nil`.

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

Quando um jogador sai e volta, o jogo cria outro objeto de jogador. Faça uma nova busca quando ele entrar. A página [Escuta de eventos do jogo](./listen-game-events) mostra os eventos de entrada e saída.
