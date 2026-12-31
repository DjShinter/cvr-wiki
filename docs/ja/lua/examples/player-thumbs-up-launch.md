---
title: "両手のサムズアップによるジャンプ"
description: "両手でサムズアップのジェスチャーをすると、ローカルプレイヤーを上方へ飛ばすワールドスクリプトです。"
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

このワールドスクリプトは、ローカルプレイヤーが両手の親指を立てると、空中に飛び上がらせます。`Player.Core` からジェスチャーを読み取り、毎フレームではなくジェスチャーごとに 1 回だけ処理を実行し、`LaunchCharacter` でプレイヤーを移動させる例です。

## 設定手順 [#setup]

1. ワールド内の任意のゲームオブジェクトに `CVR Lua ClientBehaviour` を追加します。
2. 以下のコードで CVR Lua Script を作成し、Script Asset にドラッグ＆ドロップします。

## コード [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## 仕組み [#how-it-works]

`Player.Core` にはプレイヤーのコア Animator パラメーターの値が格納されています。`GestureLeftIdx` と `GestureRightIdx` はそれぞれの手のジェスチャーを整数に丸めた値です。`2` はサムズアップを表し、ほかの値は [ハンドジェスチャーの値](../api/player-api#gesture-values) に掲載しています。`wasThumbsUp` に前のフレームの状態を記録しているので、ジェスチャーを続けてもジャンプは 1 回だけです。

`LaunchCharacter(velocity, overrideVerticalVelocity)` はプレイヤーの移動に速度を加えます。第 2 引数を `true` にすると、現在の垂直方向の速度に加算せず、指定した速度で置き換えます。これにより、地面に立っていても落下中でも同じ高さまでジャンプできます。接地中のプレイヤーは地面に拘束されるため、飛び上がる直前に `PauseGroundConstraint()` でその拘束を 0.1 秒間解除します。各プレイヤーのクライアントがワールドスクリプトのコピーを実行し、そのクライアントのローカルプレイヤーだけを飛び上がらせます。

## ワールド以外での利用 [#use-it-outside-a-world]

ワールドスクリプトとしては常に動作します。アバターやプロップでは、ワールド側で飛行が許可され、プレイヤー側の「ユーザー入力なしの移動」に関する設定でもそのコンテンツが許可されている場合に限り、`LaunchCharacter`、`PauseGroundConstraint`、`AddForce` が有効になります。それ以外の場合は何も起きません。詳細は [呼び出し条件](../api/player-api#who-can-call-what) を参照します。

## 動作確認 [#test-it]

ワールドをビルドし、VR で入室して両手の親指を立てます。1 回だけ飛び上がります。手を下ろしてから同じジェスチャーをすると、再び飛び上がります。メインメニューの Lua コンソールには毎回メッセージが出力されます。
