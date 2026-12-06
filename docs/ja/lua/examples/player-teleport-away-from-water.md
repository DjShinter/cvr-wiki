---
title: "水中からのテレポート"
description: "ローカルプレイヤーの全身が水に浸かると、そのプレイヤーを指定した位置へテレポートさせます。"
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

ローカルプレイヤーの全身が水に浸かって `ImmersionDepth` が `1` に達すると、スクリプトがプレイヤーをあらかじめ指定した位置にテレポートさせます。このサンプルはワールドスクリプトとして使います。アバタースクリプトやプロップスクリプトからプレイヤーを移動できるのは、ワールド側で飛行が許可され、プレイヤーの移動設定でも飛行が有効な場合に限られます。条件の詳細は [PlayerAPI](../api/player-api#who-can-call-what) で確認できます。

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
