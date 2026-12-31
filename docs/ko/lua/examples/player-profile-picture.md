---
title: "플레이어 프로필 이미지"
description: "로컬 플레이어의 프로필 이미지와 아바타 이미지를 요청해 두 평면에 표시합니다."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

이 스크립트는 로컬 플레이어의 프로필 이미지와 현재 아바타의 이미지를 요청해 각각 평면에 표시합니다. 이미지 다운로드가 끝나면 게임이 미리 전달한 함수를 호출하는 방식으로, 시간이 걸리는 요청을 처리하는 방법을 보여 줍니다.

두 평면이 모두 같은 콘텐츠 안에 있으면 월드, 프롭, 아바타에서 사용할 수 있습니다. 스크립트를 실행하는 플레이어마다 자신의 이미지가 표시됩니다. 아바타나 프롭에서 착용자 또는 소환자만 실행하도록 설정하면 해당 플레이어에게만 이미지가 표시되고, 다른 플레이어에게는 평면의 기존 머티리얼이 보입니다.

## 설정 [#setup]

1. 콘텐츠 안에 프로필 이미지용 평면과 아바타 이미지용 평면을 하나씩 만듭니다. Unity의 Standard나 Unlit/Texture처럼 `_MainTex` 텍스처가 있는 셰이더를 사용하는 머티리얼을 지정합니다.
2. 동일한 콘텐츠의 게임 오브젝트에 `CVR Lua ClientBehaviour`를 추가합니다.
3. Bound Objects에 `playerMeshRenderer`와 `avatarMeshRenderer`를 추가합니다. 각 평면을 끌어다 놓은 뒤 C 버튼으로 Mesh Renderer 컴포넌트를 선택하면 게임 오브젝트 대신 렌더러가 등록되고, 항목에 Mesh Renderer 아이콘이 표시됩니다. 게임 오브젝트를 등록했다면 스크립트에서 해당 오브젝트의 `GetComponent("UnityEngine.MeshRenderer")`를 호출합니다.
4. 아래 코드로 CVR Lua Script를 만든 뒤 Script Asset에 끌어다 놓습니다.

## 코드 [#code]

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

## 동작 원리 [#how-it-works]

`RequestProfileImage`와 `RequestImage`는 호출 즉시 반환되며, 이미지 다운로드가 끝나면 전달한 함수를 호출합니다. 첫 번째 인수는 텍스처이며 다운로드에 실패하면 `nil`이 전달됩니다. 두 번째 인수는 사용자 ID(`RequestProfileImage`) 또는 아바타 ID(`RequestImage`)입니다. 예제에서는 익명 함수로 실제 핸들러를 감싸 해당 플레이어와 렌더러도 함께 전달합니다.

`Material.SetTexture`는 `Texture`를 받으므로 두 번째 인수로 `true`를 전달해 `Texture2D` 대신 `Texture`를 요청합니다. `renderer.material`을 읽으면 해당 렌더러 전용 머티리얼 복사본을 얻으므로 텍스처를 설정해도 해당 평면만 바뀝니다.

아직 로딩 중인 플레이어에게서는 아바타 이미지를 가져올 수 없으므로 `player.Avatar.IsLoaded`로 확인한 뒤 요청합니다.

## 테스트 [#test-it]

콘텐츠를 로드하면 잠시 후 첫 번째 평면에 로컬 플레이어의 프로필 이미지가, 두 번째 평면에 현재 아바타의 이미지가 표시됩니다. 메인 메뉴의 Lua 콘솔에는 "Requesting"과 "Received"가 포함된 로그 줄이 나타납니다. 평면에 이미지가 표시되지 않으면 다운로드 실패를 나타내는 "it was nil" 문구가 콘솔에 있는지, 평면의 머티리얼이 `_MainTex`를 사용하는지 확인합니다.
