---
title: "Player Profile Picture"
description: "Request the local player's profile picture and avatar picture and show them on two planes."
tags: [lua, example]
---

This script requests the local player's profile picture and the picture of their current avatar, then puts each one on a plane. It shows how to work with requests that finish later: you pass a function, and the game calls it once the picture has downloaded.

It works in a world, on a prop or on an avatar, as long as the two planes are part of the same content. Each player who runs it sees their own pictures; on an avatar or prop with the run toggle on, only you run it, so other players see the planes with their original material.

## Setup

1. Create two planes inside your content, one for the profile picture and one for the avatar picture. Give them a material whose shader has a `_MainTex` texture, such as Unity's Standard or Unlit/Texture.
2. Add a `CVR Lua ClientBehaviour` to any GameObject in the same content.
3. Under Bound Objects, add `playerMeshRenderer` and `avatarMeshRenderer`. Drag each plane in, then use the C button to pick its Mesh Renderer component, so the entry is the renderer rather than the GameObject (the entry then shows the Mesh Renderer icon). If you bind the GameObjects instead, call `GetComponent("UnityEngine.MeshRenderer")` on them in the script.
4. Create a CVR Lua Script with the code below and drag it into Script Asset.

## Code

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

## How it works

`RequestProfileImage` and `RequestImage` return straight away and call your function later, once the picture has downloaded, with the texture as the first argument, or `nil` if the download failed, and the user ID (for `RequestProfileImage`) or the avatar ID (for `RequestImage`) as the second. The anonymous functions here wrap the real handlers so they can pass along the player and the renderer they belong to.

The second argument `true` asks for a `Texture` instead of a `Texture2D`, because `Material.SetTexture` takes a `Texture`. Reading `renderer.material` gives you the renderer's own copy of its material, so setting the texture changes only that plane.

`player.Avatar.IsLoaded` guards the avatar request, since a player who is still loading has no avatar picture to fetch.

## Test it

Load the content. After a moment the first plane shows your profile picture and the second your current avatar's picture, and the Lua console in the main menu shows the "Requesting" and "Received" lines. If a plane stays blank, check the console for "it was nil", which means the download failed, and check that the plane's material uses `_MainTex`.
