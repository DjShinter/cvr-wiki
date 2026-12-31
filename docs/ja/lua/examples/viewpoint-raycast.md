---
title: "視点からのレイキャスト"
description: "水とリモートプレイヤーのレイヤーを対象に、アバターを使用しているプレイヤーの視点からレイを飛ばします。"
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

このアバタースクリプトは、アバターを使用しているプレイヤーの視線方向にレイを飛ばし、何に当たったかを出力します。`CVR.CVRLayers` からレイヤーマスクを作成する方法、`Physics.Raycast` が返すヒット情報の扱い方、スクリプトが実行されるコンテキストを確認し、適切な場所で実行されていなければ自らを破棄する方法を示します。

レイはリモートプレイヤーと水のレイヤーにだけ当たり、コアパラメーター `Toggle` が `1` の間だけ飛ばします。この値を設定するには、Quick Menu の Emotes & Toggles を開き、Toggles の 2 番目のボタンである `State 1` を押します（アバターによって名前が変更されていることがあります。[トグルスロット](/avatars/override-slots-and-layers#toggle-slots) を参照します）。`Default` で `0` に戻せます。デスクトップモードではトグル用のキー割り当てでも設定できます。

## 設定手順 [#setup]

1. アバター内の任意のゲームオブジェクトに `CVR Lua ClientBehaviour` を追加し、「Run only for Avatar's Wearer」を有効にしておきます。
2. 以下のコードで CVR Lua Script を作成し、Script Asset にドラッグ＆ドロップします。
3. アバターをアップロードします。

## コード [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## 仕組み [#how-it-works]

`Start` で `RunningInAvatar` と `IsWornByMe` を確認し、どちらかが false なら理由を引数として `Script.Destroy` を呼び出します。実行対象のトグルが有効なら、アバターを使用しているプレイヤーだけが実行します。ここで条件を確認しておくと、スクリプトがプロップにコピーされた場合やトグルが無効になった場合も安全に停止できます。`Script.Destroy` はメッセージをエラーとして `Player.log` に書き込み、スクリプトを削除します。Lua コンソールにも表示されなくなるので、停止理由は `Player.log` で確認します。

レイヤーマスクは 1 レイヤーにつき 1 ビットを割り当てた数値です。`bit32.lshift(1, layer)` で 1 つのレイヤーのマスクを作成し、`bit32.bor` で 2 つを組み合わせます。`CVR.CVRLayers.PlayerNetwork` はリモートプレイヤーが属するレイヤーです。

`UnityEngine.Physics.Raycast` には始点と方向に加えて、距離、レイヤーマスク、トリガーを判定対象に含めるかどうかを渡します。戻り値は 2 つあり、`true` または `false` と、`point`、`normal`、`distance` を含むヒット情報が返ります。ログが埋まらないよう、このサンプルでは 200 フレームごとに実行しています。実際のスクリプトでは判定結果が必要になるタイミングでレイキャストします。

## 実行時の出力例 [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

動作確認ではアバターを装着し、Quick Menu の Emotes & Toggles ページにある Toggles の `State 1` を押して、ほかのプレイヤーや水に視線を向けます。メインメニューの Lua コンソールでは、そのスクリプトの出力として上記の行を確認できます。アバターを使用しているプレイヤーに限定して実行されるため、ほかのプレイヤーのクライアントではスクリプト自体が開始されません。
