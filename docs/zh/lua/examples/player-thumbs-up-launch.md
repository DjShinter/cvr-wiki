---
title: "双手竖起拇指触发的向上弹射"
description: "本地玩家双手同时做出竖起拇指的手势时，世界脚本将其向上弹射。"
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

本地玩家双手同时竖起拇指时，此世界脚本会将玩家弹向空中。示例展示了如何从 `Player.Core` 读取玩家的手势，使每次做出手势时只触发一次操作，并用 `LaunchCharacter` 移动玩家。

## 配置 [#setup]

1. 在世界中的任意 GameObject 上添加 `CVR Lua ClientBehaviour`。
2. 使用下方代码创建 CVR Lua Script，并将脚本拖入 Script Asset 字段。

## 代码 [#code]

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

## 实现原理 [#how-it-works]

`Player.Core` 中存放玩家的 Animator 核心参数值，`GestureLeftIdx` 和 `GestureRightIdx` 分别是左右手经取整后的手势值。`2` 表示竖起拇指，其余取值见[手势值](../api/player-api#gesture-values)。脚本通过 `wasThumbsUp` 记录上一帧的状态，因此持续保持该手势时只会弹射一次。

`LaunchCharacter(velocity, overrideVerticalVelocity)` 会将给定的速度叠加到玩家的移动速度上。第二个参数传入 `true` 时，给定的垂直速度会直接替换当前垂直速度，因此无论玩家当时站在地面上还是正在下落，起跳高度都相同。玩家站立时受到地面约束，因此在弹射前调用 `PauseGroundConstraint()`，可暂时解除该约束 0.1 秒。每位玩家的客户端都独立运行一份世界脚本，只会弹射本地玩家。

## 世界以外的使用条件 [#use-it-outside-a-world]

作为世界脚本时，此功能始终可用。在 avatar 或道具上，只有世界允许飞行，且玩家的允许无输入移动设置允许该内容移动玩家时，`LaunchCharacter`、`PauseGroundConstraint` 和 `AddForce` 才会生效，否则调用没有效果。具体规则见[各类脚本的调用权限](../api/player-api#who-can-call-what)。

## 测试 [#test-it]

构建世界，以 VR 模式加入并双手竖起拇指。玩家会被向上弹射一次，放下双手再做一次相同的手势即可再次弹射。主菜单中的 Lua 控制台会在每次弹射时输出消息。
