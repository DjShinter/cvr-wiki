---
title: "Raycast a partir do ponto de vista"
description: "Um script de avatar lança um raio a partir do ponto de vista de quem usa o avatar para detectar colisões nas camadas da água e dos jogadores remotos."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

O script de avatar lança um raio na direção do olhar de quem usa o avatar e registra no log o que o raio atinge. O exemplo mostra como montar uma máscara de camadas a partir de `CVR.CVRLayers`, como `Physics.Raycast` retorna as informações da colisão e como um script pode verificar em qual contexto está sendo executado e remover a si mesmo caso esteja no contexto errado.

O raio só atinge jogadores remotos e a camada da água. O script só lança o raio enquanto o parâmetro principal `Toggle` tem o valor `1`. Para defini-lo, abra o Quick Menu, acesse Emotes & Toggles e pressione `State 1` em Toggles, o segundo botão (o avatar pode ter outro nome para esse botão, consulte [Slots de alternância](/avatars/override-slots-and-layers#toggle-slots)). `Default` restaura o valor `0`. No modo desktop, também é possível defini-lo pelos atalhos de teclado de alternância.

## Configuração [#setup]

1. Adicione um `CVR Lua ClientBehaviour` a qualquer GameObject do avatar e mantenha a opção "Run only for Avatar's Wearer" ativada.
2. Crie um CVR Lua Script com o código abaixo e arraste-o para Script Asset.
3. Envie o avatar.

## Código [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## Funcionamento [#how-it-works]

`Start` verifica `RunningInAvatar` e `IsWornByMe` e chama `Script.Destroy` com o motivo do encerramento se qualquer um dos dois for falso. Com a opção de execução restrita ativada, somente quem usa o avatar executa o script. As verificações evitam a execução indevida caso alguém copie o script para um prop ou desative a opção. `Script.Destroy` registra a mensagem em `Player.log` como erro e remove o script, que também desaparece do console Lua. Consulte `Player.log` para saber o motivo.

Máscaras de camadas são números com um bit para cada camada. `bit32.lshift(1, layer)` cria a máscara de uma camada e `bit32.bor` combina duas máscaras. `CVR.CVRLayers.PlayerNetwork` é a camada dos jogadores remotos.

Além de um ponto de origem e uma direção, `UnityEngine.Physics.Raycast` recebe a distância, a máscara de camadas e a indicação de que o raio deve ou não atingir gatilhos. A chamada retorna dois valores, `true` ou `false` e as informações da colisão com `point`, `normal` e `distance`. A execução a cada 200 quadros mantém o log legível. Em um script de uso real, lance o raio quando precisar do resultado.

## Saída esperada [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Para testar, use o avatar, pressione `State 1` em Toggles, na página Emotes & Toggles do Quick Menu, e olhe para outro jogador ou para a água. O console Lua no menu principal mostra as linhas acima para o script. O script nunca é iniciado no cliente dos demais jogadores, pois só é executado para quem usa o avatar.
