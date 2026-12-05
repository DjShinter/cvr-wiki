---
title: "قذف اللاعب بإيماءة الإبهام إلى أعلى"
description: "اقذف اللاعب المحلي إلى أعلى عندما يرفع إبهامي يديه."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

يقذف هذا النص البرمجي اللاعب المحلي إلى أعلى عندما يؤدّي إيماءة الإبهام إلى أعلى بكلتا يديه (الإيماءة `2`). يعمل دائمًا عند استخدامه كنص برمجي للعالم. أمّا على شخصية افتراضية أو عنصر قابل للاستدعاء، فلا تؤثّر `AddForce` إلا إذا سمح العالم بالطيران وسمحت إعدادات الحركة لدى اللاعب بذلك، كما توضّح صفحة [PlayerAPI](../api/player-api#who-can-call-what).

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