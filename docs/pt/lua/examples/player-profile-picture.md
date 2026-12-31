---
title: "Imagens do perfil e do avatar"
description: "Solicitação da imagem do perfil do jogador local e da imagem do avatar para exibir as duas em planos distintos."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

O script solicita a imagem do perfil do jogador local e a do avatar que ele está usando, depois aplica cada imagem a um plano. O exemplo mostra como lidar com solicitações assíncronas, passando uma função que o jogo chama assim que termina de baixar a imagem.

O script funciona em mundos, props e avatares, desde que os dois planos façam parte do mesmo conteúdo. Cada jogador que executa o script vê as próprias imagens. Em um avatar ou prop com a opção de execução restrita ao usuário ativada, só o jogador que usa o avatar ou colocou o prop na cena executa o script. Os demais jogadores veem os planos com o material original.

## Configuração [#setup]

1. Crie dois planos dentro do conteúdo, um para a imagem do perfil e outro para a do avatar. Atribua aos planos um material cujo shader tenha a textura `_MainTex`, como Standard ou Unlit/Texture do Unity.
2. Adicione um `CVR Lua ClientBehaviour` a qualquer GameObject do mesmo conteúdo.
3. Em Bound Objects, adicione `playerMeshRenderer` e `avatarMeshRenderer`. Arraste cada plano para a entrada correspondente e use o botão C para selecionar o componente Mesh Renderer do plano. Assim, a entrada fica vinculada ao renderizador em vez do GameObject e exibe o ícone do Mesh Renderer. Se optar por vincular os GameObjects, chame `GetComponent("UnityEngine.MeshRenderer")` neles pelo script.
4. Crie um CVR Lua Script com o código abaixo e arraste-o para Script Asset.

## Código [#code]

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- The two Mesh Renderers bound in Bound Objects
    local playerMeshRenderer = BoundObjects.playerMeshRenderer
    local avatarMeshRenderer = BoundObjects.avatarMeshRenderer

    -- We're going to use the local player
    local player = PlayerAPI.LocalPlayer

    -- Request the profile picture image for the player
    print("Requesting the player's profile image for player " .. player.UserID)
    player.RequestProfileImage(function(texture)
        -- Wrap the handler so it also receives the player and the renderer
        OnPlayerProfileImage(texture, player, playerMeshRenderer)
    end, true)

    -- If the player has the avatar loaded, request the current avatar image for the player
    if player.Avatar.IsLoaded then
        print("Requesting the avatar's profile image for avatar " .. player.Avatar.AvatarID)
        -- Wrap the handler so it also receives the avatar and the renderer
        player.Avatar.RequestImage(function(texture)
            OnAvatarImage(texture, player.Avatar, avatarMeshRenderer)
        end, true)
    end
end

function OnPlayerProfileImage(texture, player, playerMeshRenderer)
    print("Received the Player Profile Image for user " .. player.UserID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = playerMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end

function OnAvatarImage(texture, avatar, avatarMeshRenderer)
    print("Received the Avatar Profile Image for avatar " .. avatar.AvatarID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = avatarMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end
```

## Funcionamento [#how-it-works]

`RequestProfileImage` e `RequestImage` retornam imediatamente. Quando o download termina, o jogo chama a função fornecida com a textura no primeiro argumento, ou `nil` se o download falhar. O segundo argumento é o ID do usuário (no caso de `RequestProfileImage`) ou o ID do avatar (no caso de `RequestImage`). As funções anônimas do exemplo encaminham a chamada aos manipuladores, passando também o jogador e o renderizador correspondente.

O segundo argumento, `true`, solicita uma `Texture` em vez de uma `Texture2D`, pois `Material.SetTexture` recebe uma `Texture`. A leitura de `renderer.material` devolve uma cópia do material exclusiva do renderizador, de modo que a alteração da textura afeta apenas aquele plano.

`player.Avatar.IsLoaded` condiciona a solicitação da imagem do avatar ao carregamento do jogador, pois enquanto ele ainda está carregando não há imagem de avatar a buscar.

## Teste [#test-it]

Carregue o conteúdo. Após alguns instantes, o primeiro plano exibe a imagem do perfil do jogador local e o segundo exibe a do avatar em uso. O console Lua no menu principal mostra as linhas "Requesting" e "Received". Se algum plano continuar em branco, procure no console a mensagem "it was nil", que indica falha no download, e confira se o material do plano usa `_MainTex`.
