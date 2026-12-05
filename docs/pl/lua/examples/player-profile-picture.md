---
title: "Zdjęcie profilowe gracza i obraz awatara"
description: "Pobierz zdjęcie profilowe lokalnego gracza i obraz jego awatara, a potem wyświetl je na dwóch płaszczyznach."
tags: [lua, example]
sourceHash: "f25565d41e25"
---

Ten skrypt pobiera zdjęcie profilowe lokalnego gracza i obraz jego aktualnego awatara. Każdy z tych obrazów wyświetla na osobnej płaszczyźnie w scenie.

Utwórz dwie płaszczyzny, jedną na zdjęcie profilowe, drugą na obraz awatara. Dodaj ich komponenty Mesh Renderer do pola Bound Objects skryptu pod nazwami `playerMeshRenderer` i `avatarMeshRenderer`. Powiąż bezpośrednio komponenty Mesh Renderer. Po poprawnym powiązaniu w panelu Inspector zobaczysz ikonę komponentu Mesh Renderer w miejscu ikony obiektu GameObject. Jeśli powiążesz obiekty GameObject, wywołaj na każdym z nich `GetComponent`, żeby pobrać jego Mesh Renderer.

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- Get the references to the mesh rendereres
    local playerMeshRenderer = BoundObjects.playerMeshRenderer
    local avatarMeshRenderer = BoundObjects.avatarMeshRenderer

    -- We're going to use the local player
    local player = PlayerAPI.LocalPlayer

    -- Request the profile picture image for the player
    print("Requesting the player's profile image for player " .. player.UserID)
    player.RequestProfileImage(function(texture)
        -- Call the GetProfileImage while wrapping the function in a local create function
        -- so we can send some additional context (the player's reference, and the mesh renderer)
        OnPlayerProfileImage(texture, player, playerMeshRenderer)
    end, true)

    -- If the player has the avatar loaded, request the current avatar image for the player
    if player.Avatar.IsLoaded then
        print("Requesting the avatar's profile image for avatar " .. player.Avatar.AvatarID)
        -- Call the GetProfileImage while wrapping the function in a local create function
        -- so we can send some additional context (the player's avatar reference, and the mesh renderer)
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
    -- The material SetTexture requires a Texture instance, and not Texture2D
    -- which is why we called GetProfileImage with the second arg true, so the
    -- texture is returned as a Texture instead of Texture2D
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
    -- The material SetTexture requires a Texture instance, and not Texture2D
    -- which is why we called GetProfileImage with the second arg true, so the
    -- texture is returned as a Texture instead of Texture2D
    local materialInstance = avatarMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end
```
