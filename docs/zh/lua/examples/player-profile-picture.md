---
title: "玩家个人资料图片与 avatar 图片"
description: "获取本地玩家的个人资料图片和 avatar 图片，并在两个平面上各显示一张。"
tags: [lua, example]
sourceHash: "f25565d41e25"
---

脚本会请求本地玩家的个人资料图片和当前 avatar 的图片，并在场景中的两个平面上各显示一张。

创建两个平面，分别用于显示个人资料图片和 avatar 图片，再将两个平面的 Mesh Renderer 组件直接绑定到脚本的 Bound Objects，依次命名为 `playerMeshRenderer` 和 `avatarMeshRenderer`。绑定正确时，Inspector 中的条目会显示 Mesh Renderer 组件的图标。如果条目显示的是 GameObject 图标，说明绑定了游戏对象，此时需要在每个对象上调用 `GetComponent` 来获取 Mesh Renderer。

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
