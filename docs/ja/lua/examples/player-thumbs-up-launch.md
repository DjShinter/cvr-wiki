---
title: "両手のサムズアップによるジャンプ"
description: "両手の親指を立てるジェスチャーを合図に、ローカルプレイヤーを上方へ飛ばします。"
tags: [lua, example]
sourceHash: "51a183292d1f"
---

ローカルプレイヤーが両手でサムズアップ（ジェスチャー `2`）をすると、このスクリプトがプレイヤーを上方に飛ばします。ワールドスクリプトとして使う場合は常に動作します。アバターやプロップに設定した場合、`AddForce` が適用されるのは、ワールドとプレイヤーの移動設定の両方で飛行が許可されているときに限られます。条件の詳細は [PlayerAPI](../api/player-api#who-can-call-what) で確認できます。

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
