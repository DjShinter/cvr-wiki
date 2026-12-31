---
title: "Impulso com o gesto de polegar para cima"
description: "Um script de mundo lança o jogador local para cima quando ele faz o gesto de polegar para cima com as duas mãos."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

O script de mundo lança o jogador local no ar quando ele faz o gesto de polegar para cima com as duas mãos. O exemplo mostra como consultar os gestos do jogador em `Player.Core`, executar uma ação uma única vez por gesto em vez de a cada quadro e mover o jogador com `LaunchCharacter`.

## Configuração [#setup]

1. Adicione um `CVR Lua ClientBehaviour` a qualquer GameObject do mundo.
2. Crie um CVR Lua Script com o código abaixo e arraste-o para Script Asset.

## Código [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Funcionamento [#how-it-works]

`Player.Core` contém os valores dos parâmetros principais do Animator do jogador. `GestureLeftIdx` e `GestureRightIdx` representam os gestos de cada mão, arredondados para números inteiros. O valor `2` corresponde ao polegar para cima. A lista de [valores dos gestos](../api/player-api#gesture-values) mostra os demais. O script guarda o estado do quadro anterior em `wasThumbsUp` para lançar o jogador uma única vez enquanto ele mantém o gesto.

`LaunchCharacter(velocity, overrideVerticalVelocity)` acrescenta a velocidade ao movimento do jogador. Passar `true` como segundo argumento substitui a velocidade vertical atual em vez de somá-la à velocidade do impulso. Assim, o salto mantém a mesma altura tanto para um jogador parado quanto para um jogador em queda. Como o jogo mantém o jogador em contato com o chão quando ele está sobre o solo, `PauseGroundConstraint()` suspende essa restrição por 0,1 segundo logo antes do impulso. Cada jogador executa uma cópia do script de mundo que só lança o jogador local.

## Uso fora de mundos [#use-it-outside-a-world]

Como script de mundo, o exemplo sempre funciona. Em um avatar ou prop, `LaunchCharacter`, `PauseGroundConstraint` e `AddForce` só têm efeito quando o mundo permite o voo e a configuração do jogador para movimento sem acionamento dos controles autoriza o conteúdo. Caso contrário, as chamadas não têm efeito. Consulte as regras em [Permissões de chamada](../api/player-api#who-can-call-what).

## Teste [#test-it]

Gere a build do mundo, entre em VR e faça o gesto de polegar para cima com as duas mãos. O jogador recebe um único impulso para cima. Abaixe as mãos e repita o gesto para receber outro impulso. O console Lua no menu principal mostra a mensagem a cada impulso.
