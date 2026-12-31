---
title: "Larawan sa profile ng manlalaro"
description: "Paghingi ng larawan sa profile at larawan ng avatar ng lokal na manlalaro upang ipakita sa dalawang plane."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Humihingi ang script ng larawan sa profile ng lokal na manlalaro at ng larawan ng kasalukuyang avatar nito, saka inilalagay ang bawat larawan sa isang plane. Ipinapakita rito kung paano gamitin ang mga kahilingang hindi agad natatapos. Magpasa ng function na tatawagin ng laro pagkatapos ma-download ang larawan.

Gumagana ito sa world, prop o avatar, basta bahagi ng iisang content ang dalawang plane. Sariling mga larawan ang makikita ng bawat manlalarong nagpapatakbo ng script. Sa avatar o prop na naka-on ang toggle para sa pagpapatakbo ng script, ang gumagamit ng avatar o nag-spawn ng prop lamang ang nagpapatakbo nito, kaya orihinal na material ng mga plane ang makikita ng ibang manlalaro.

## Pag-set up [#setup]

1. Gumawa ng dalawang plane sa loob ng content, isa para sa larawan sa profile at isa para sa larawan ng avatar. Lagyan ang mga ito ng material na may shader na gumagamit ng texture na `_MainTex`, gaya ng Standard o Unlit/Texture ng Unity.
2. Magdagdag ng `CVR Lua ClientBehaviour` sa anumang GameObject sa parehong content.
3. Sa Bound Objects, idagdag ang `playerMeshRenderer` at `avatarMeshRenderer`. I-drag ang bawat plane, saka gamitin ang C button upang piliin ang Mesh Renderer component nito, para ang renderer mismo ang nasa entry at hindi ang GameObject (icon ng Mesh Renderer ang ipapakita sa entry). Kung mga GameObject ang naka-bind, tawagin ang `GetComponent("UnityEngine.MeshRenderer")` sa mga ito sa script.
4. Gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset.

## Code [#code]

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

## Pag-andar ng script [#how-it-works]

Agad na bumabalik ang `RequestProfileImage` at `RequestImage`. Tatawagin ang ipinasa na function kapag na-download na ang larawan. Ang unang argument ay ang texture, o `nil` kung nabigo ang pag-download, at ang pangalawa ay ang user ID (para sa `RequestProfileImage`) o avatar ID (para sa `RequestImage`). Binabalot ng mga anonymous na function dito ang mismong mga handler upang maipasa rin sa mga ito ang kaukulang manlalaro at renderer.

Humihingi ang pangalawang argument na `true` ng `Texture` sa halip na `Texture2D` dahil `Texture` ang tinatanggap ng `Material.SetTexture`. Sariling kopya ng material ng renderer ang nakukuha sa pagbasa ng `renderer.material`, kaya ang plane na iyon lamang ang nagbabago kapag itinatakda ang texture.

Sinusuri muna ang `player.Avatar.IsLoaded` bago humingi ng larawan ng avatar, dahil wala pang larawang makukuha kung naglo-load pa ang manlalaro.

## Pagsubok [#test-it]

I-load ang content. Pagkaraan ng ilang sandali, makikita sa unang plane ang larawan sa profile ng lokal na manlalaro at sa pangalawa ang larawan ng kasalukuyang avatar nito. Ipapakita rin sa Lua console sa Main Menu ang mga linyang may "Requesting" at "Received". Kung walang lumabas na larawan sa isang plane, hanapin sa console ang "it was nil", na nangangahulugang nabigo ang pag-download, at suriin kung gumagamit ng `_MainTex` ang material ng plane.
