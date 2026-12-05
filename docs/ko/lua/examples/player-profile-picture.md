---
title: "플레이어 프로필 이미지"
description: "로컬 플레이어의 프로필 이미지와 아바타 이미지를 요청해 두 평면에 하나씩 표시합니다."
tags: [lua, example]
sourceHash: "f25565d41e25"
---

이 스크립트는 로컬 플레이어의 프로필 이미지와 현재 착용 중인 아바타의 이미지를 요청한 뒤, 씬에 있는 두 평면에 하나씩 표시합니다.

프로필 이미지용 평면과 아바타 이미지용 평면을 만들고, 각 평면의 Mesh Renderer를 스크립트의 Bound Objects에 각각 `playerMeshRenderer`와 `avatarMeshRenderer`로 등록하세요. GameObject 대신 Mesh Renderer 컴포넌트 자체를 연결하세요. 올바르게 연결하면 Inspector의 해당 항목에 GameObject 아이콘 대신 Mesh Renderer 컴포넌트 아이콘이 표시됩니다. GameObject를 연결했다면 각각에 `GetComponent`를 호출해 Mesh Renderer를 가져오세요.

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
