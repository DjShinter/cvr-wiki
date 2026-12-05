---
title: "両手のサムズアップでジャンプ"
description: "両手の親指を立てると、ローカルプレイヤーを上に飛ばします。"
tags: [lua, example]
sourceHash: "51a183292d1f"
---

このスクリプトは、ローカルプレイヤーが両手でサムズアップ（ジェスチャー `2`）をすると、プレイヤーを上に飛ばします。ワールドスクリプトでは飛行の許可に関係なく動作します。アバターやプロップでは、ワールドとプレイヤー自身の移動設定の両方で飛行が許可されている場合に限り、`AddForce` が効きます。詳しくは [PlayerAPI](../api/player-api#who-can-call-what) を参照してください。

```lua

UnityEngine = require("UnityEngine")

-- Function to check if both hands of a player are doing a thumbs up gesture
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerDoubleThumbsUp(localPlayer) then
        local upwardForce = UnityEngine.NewVector3(0, 1000, 0) -- Create an upward force vector
        localPlayer:AddForce(upwardForce, UnityEngine.ForceMode.Impulse)
        print("Dual thumbs up detected! Launching local player upward.")
    end
end

```