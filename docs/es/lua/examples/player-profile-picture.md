---
title: "Perfil de jugador e imagen de avatar"
description: "Solicitud de la imagen de perfil del jugador local y la de su avatar para mostrarlas en dos planos."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Este script solicita la imagen de perfil del jugador local y la imagen de su avatar actual, y muestra cada una en un plano. Sirve de ejemplo para trabajar con solicitudes asíncronas, a las que se pasa una función que el juego llama una vez descargada la imagen.

Funciona en mundos, props y avatares, siempre que ambos planos formen parte del mismo contenido. Cada jugador que ejecuta el script ve sus propias imágenes. Si se activa la casilla de ejecución exclusiva del propietario en un avatar o prop, solo lo ejecuta quien lleva el avatar o quien generó el prop, por lo que los demás jugadores ven los planos con su material original.

## Configuración [#setup]

1. Crear dos planos dentro del contenido, uno para la imagen de perfil y otro para la imagen del avatar. Asignarles un material cuyo shader tenga una textura `_MainTex`, como Standard o Unlit/Texture de Unity.
2. Añadir un `CVR Lua ClientBehaviour` a cualquier GameObject del mismo contenido.
3. Añadir `playerMeshRenderer` y `avatarMeshRenderer` en Bound Objects. Arrastrar cada plano a su entrada y usar el botón C para seleccionar su componente Mesh Renderer. Así se vincula el renderizador y la entrada muestra el icono de Mesh Renderer. Si se vinculan los GameObjects, el script debe llamar a `GetComponent("UnityEngine.MeshRenderer")` en cada uno.
4. Crear un CVR Lua Script con el código siguiente y arrastrarlo a Script Asset.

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

## Funcionamiento [#how-it-works]

`RequestProfileImage` y `RequestImage` retornan de inmediato y llaman más tarde a la función indicada, una vez descargada la imagen. El primer argumento es la textura, o `nil` si falla la descarga, y el segundo es el ID del usuario (para `RequestProfileImage`) o el ID del avatar (para `RequestImage`). Las funciones anónimas de este ejemplo envuelven los manejadores para que estos también reciban el jugador y el renderizador correspondiente.

El segundo argumento, `true`, solicita una `Texture` en lugar de una `Texture2D`, ya que `Material.SetTexture` recibe una `Texture`. La lectura de `renderer.material` proporciona una copia del material propia del renderizador, por lo que al modificar la textura solo cambia ese plano.

`player.Avatar.IsLoaded` permite comprobar si se puede solicitar la imagen del avatar, ya que todavía no hay una imagen que obtener mientras se está cargando el avatar del jugador.

## Prueba [#test-it]

Al cargar el contenido, el primer plano muestra al cabo de un momento la imagen de perfil del jugador local y el segundo muestra la de su avatar actual. En la consola de Lua del menú principal aparecen las líneas «Requesting» y «Received». Si algún plano queda en blanco, conviene buscar en la consola «it was nil», que indica un fallo en la descarga, y comprobar que el material del plano utiliza `_MainTex`.
