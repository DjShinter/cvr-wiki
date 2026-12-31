---
title: "玩家个人资料图片与 avatar 图片"
description: "获取本地玩家的个人资料图片和 avatar 图片，并在两个平面上各显示一张。"
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

此脚本请求本地玩家的个人资料图片和当前 avatar 的图片，再将两张图片分别显示在两个平面上。示例展示了如何处理异步请求：传入一个函数，图片下载完成后，游戏就会调用该函数。

只要两个平面与脚本属于同一内容，脚本即可在世界、道具或 avatar 上运行。每位运行脚本的玩家看到的都是自己的图片。如果 avatar 或道具启用了仅限所有者运行开关，脚本只会在所有者的客户端上运行，其他玩家看到的平面仍使用原有材质。

## 配置 [#setup]

1. 在内容中创建两个平面，分别用于显示个人资料图片和 avatar 图片。为平面设置使用带有 `_MainTex` 纹理的着色器的材质，例如 Unity 的 Standard 或 Unlit/Texture。
2. 在同一内容中的任意 GameObject 上添加 `CVR Lua ClientBehaviour`。
3. 在 Bound Objects 中添加 `playerMeshRenderer` 和 `avatarMeshRenderer` 两个条目。分别拖入对应的平面，再通过 C 按钮选择其 Mesh Renderer 组件，使条目绑定到渲染器本身，而非 GameObject（此时条目显示 Mesh Renderer 图标）。如果绑定的是 GameObject，则在脚本中对它们调用 `GetComponent("UnityEngine.MeshRenderer")`。
4. 使用下方代码创建 CVR Lua Script，并将脚本拖入 Script Asset 字段。

## 代码 [#code]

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

## 实现原理 [#how-it-works]

`RequestProfileImage` 和 `RequestImage` 会立即返回，在图片下载完成后再调用传入的函数。第一个参数是纹理，下载失败时为 `nil`，第二个参数则是用户 ID（`RequestProfileImage`）或 avatar ID（`RequestImage`）。此处用匿名函数封装了实际的处理函数，以便将对应的玩家和渲染器一并传入。

将第二个参数设为 `true` 会请求 `Texture` 类型的纹理，而非 `Texture2D`，因为 `Material.SetTexture` 接收的是 `Texture`。读取 `renderer.material` 可以取得该渲染器独立的材质副本，因此设置纹理只会改变对应的平面。

`player.Avatar.IsLoaded` 用于判断是否可以请求 avatar 图片。玩家的 avatar 尚未加载完成时，没有可获取的 avatar 图片。

## 测试 [#test-it]

加载内容并稍作等待，第一个平面会显示本地玩家的个人资料图片，第二个平面会显示当前 avatar 的图片，主菜单中的 Lua 控制台也会输出 "Requesting" 和 "Received" 开头的日志。如果某个平面始终没有显示图片，检查控制台是否输出了 "it was nil"（表示下载失败），并确认该平面的材质使用了 `_MainTex`。
