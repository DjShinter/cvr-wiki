---
title: "Teletransporte para fora da água"
description: "Um script de mundo teletransporta o jogador local para uma posição fixa assim que ele fica totalmente submerso."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

O script de mundo teletransporta o jogador local para um ponto fixo assim que ele fica totalmente submerso, como em um mundo que devolve o jogador à margem quando ele mergulha na parte mais funda. O exemplo mostra como consultar o estado do jogador local a cada quadro e movê-lo com `TeleportPlayerTo`.

## Configuração [#setup]

1. O mundo precisa ter água em que o jogador possa nadar, criada com um [Fluid Volume](/cck/components/fluid-volume) do CCK. Sem esse componente, o jogador nunca fica submerso.
2. Adicione um `CVR Lua ClientBehaviour` a qualquer GameObject do mundo, como um objeto vazio chamado `Scripts`.
3. Crie um CVR Lua Script com o código abaixo e arraste-o para Script Asset. Substitua `(0, 10, 0)` pelas coordenadas de um ponto seguro do mundo.

## Código [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Funcionamento [#how-it-works]

O valor de `ImmersionDepth` varia de `0` (fora da água) a `1` (totalmente submerso) e só está disponível para o jogador local. Cada jogador executa uma cópia do script de mundo que só move o jogador local daquele cliente. Assim, o teletransporte de cada jogador é realizado pelo próprio cliente.

Neste exemplo, `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` move o jogador instantaneamente, sem interpolação, atualiza o contato com o chão no destino e descarta a velocidade anterior para que o jogador pare de afundar após o teletransporte.

## Uso fora de mundos [#use-it-outside-a-world]

Mantenha o exemplo como script de mundo, pois scripts de mundo sempre podem mover o jogador. Um script de avatar ou prop pode chamar a mesma função, mas o jogo só aplica o movimento se o mundo permitir o voo e se a configuração do jogador para movimento sem acionamento dos controles autorizar o avatar ou prop (por padrão, o conteúdo do próprio jogador e dos amigos). Caso contrário, a chamada não tem efeito nem gera erro. Consulte as regras em [Permissões de chamada](../api/player-api#who-can-call-what).

## Teste [#test-it]

Gere a build do mundo, pule na água e nade para baixo até ficar totalmente submerso. O jogador chega à posição de destino e o console Lua no menu principal mostra a mensagem "Teleporting" uma vez por teletransporte.
