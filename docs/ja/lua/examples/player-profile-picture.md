---
title: "プロフィール画像とアバター画像の表示"
description: "ローカルプレイヤーのプロフィール画像とアバター画像を取得し、2 枚の平面に表示します。"
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

このスクリプトはローカルプレイヤーのプロフィール画像と使用中のアバターの画像を取得し、それぞれを平面に表示します。画像のように取得に時間がかかるデータを扱うときは、関数を引数に渡しておくとダウンロードが完了した時点でゲームがその関数を呼び出します。

2 枚の平面が同じコンテンツ内にあれば、ワールド、プロップ、アバターのいずれでも動作します。スクリプトを実行する各プレイヤーには、そのプレイヤー本人の画像が表示されます。アバターやプロップで実行対象のトグルを有効にした場合は、アバターを使用しているプレイヤーかプロップをスポーンしたプレイヤーだけが実行するため、ほかのプレイヤーには元のマテリアルのまま表示されます。

## 設定手順 [#setup]

1. コンテンツ内にプロフィール画像用とアバター画像用の平面を 1 枚ずつ作成します。各平面には、Unity の Standard や Unlit/Texture など、`_MainTex` テクスチャを持つシェーダーのマテリアルを設定します。
2. 同じコンテンツ内の任意のゲームオブジェクトに `CVR Lua ClientBehaviour` を追加します。
3. Bound Objects に `playerMeshRenderer` と `avatarMeshRenderer` を追加します。各平面を対応する項目にドラッグ＆ドロップし、C ボタンで Mesh Renderer コンポーネントを選択します。コンポーネント自体が登録されていれば、項目に Mesh Renderer のアイコンが表示されます。ゲームオブジェクトを登録する場合は、スクリプト内で各オブジェクトの `GetComponent("UnityEngine.MeshRenderer")` を呼び出します。
4. 以下のコードで CVR Lua Script を作成し、Script Asset にドラッグ＆ドロップします。

## コード [#code]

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

## 仕組み [#how-it-works]

`RequestProfileImage` と `RequestImage` は呼び出すとすぐに戻ります。画像のダウンロードが完了すると、渡した関数が呼び出されます。第 1 引数にはテクスチャ（ダウンロードに失敗した場合は `nil`）、第 2 引数にはユーザー ID（`RequestProfileImage` の場合）またはアバター ID（`RequestImage` の場合）が渡されます。このサンプルでは匿名関数を介して各ハンドラーを呼び出し、対応するプレイヤーとレンダラーも渡しています。

第 2 引数に `true` を指定すると、`Texture2D` の代わりに `Texture` を取得できます。`Material.SetTexture` が受け取る型は `Texture` です。`renderer.material` で取得するマテリアルはそのレンダラー専用のコピーなので、テクスチャを変更しても他方の平面には影響しません。

アバターを読み込み中のプレイヤーには取得できるアバター画像がないため、リクエストの前に `player.Avatar.IsLoaded` を確認しています。

## 動作確認 [#test-it]

コンテンツを読み込みます。少し待つと、1 枚目の平面にローカルプレイヤーのプロフィール画像、2 枚目に使用中のアバターの画像が表示されます。メインメニューの Lua コンソールには「Requesting」と「Received」の行が出力されます。平面に画像が表示されない場合は、ダウンロードの失敗を示す「it was nil」がコンソールに出ていないか、また平面のマテリアルが `_MainTex` を使用しているかを確認します。
