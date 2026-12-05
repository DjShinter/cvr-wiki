---
title: "水中からのテレポート"
description: "ローカルプレイヤーの全身が水に浸かったら、指定した位置にテレポートさせます。"
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

このスクリプトは、ローカルプレイヤーの全身が水に浸かり、`ImmersionDepth` が `1` になると、決めておいた位置にテレポートさせます。ワールドスクリプトとして使ってください。アバターやプロップのスクリプトでプレイヤーを移動できるのは、ワールドとプレイヤー自身の移動設定の両方で飛行が許可されている場合だけです。詳しくは [PlayerAPI](../api/player-api#who-can-call-what) を参照してください。

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth == 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer:TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```