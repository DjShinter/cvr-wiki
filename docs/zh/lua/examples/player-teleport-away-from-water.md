---
title: "完全浸没时的传送"
description: "本地玩家完全没入水中时，世界脚本将其传送到指定位置。"
tags: [lua, example]
sourceHash: "4aacf3572580"
---

本地玩家完全没入水中时，此世界脚本立即将其传送到固定位置。例如，可以用它让潜入深水区的玩家自动返回岸边。示例展示了如何逐帧读取本地玩家的状态，并通过 `TeleportPlayerTo` 移动玩家。

## 配置 [#setup]

1. 使用 CCK 的 [Fluid Volume](/cck/components/fluid-volume) 在世界中创建可供玩家游泳的水域。如果没有这种水域，玩家就不会进入浸没状态。
2. 在世界中的任意 GameObject 上添加 `CVR Lua ClientBehaviour`，例如名为 `Scripts` 的空游戏对象。
3. 使用下方代码创建 CVR Lua Script，并将脚本拖入 Script Asset 字段。将 `(0, 10, 0)` 改为世界中的安全位置。

## 代码 [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## 实现原理 [#how-it-works]

`ImmersionDepth` 的取值范围为 `0`（未入水）到 `1`（完全没入水中），且只能读取本地玩家的值。每位玩家的客户端都独立运行一份世界脚本，每份脚本只移动对应的本地玩家，因此传送由各玩家自己的客户端执行。

此处的 `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` 会立即移动玩家（不进行插值），更新玩家在新位置的接地状态，并清除原有速度，避免玩家在传送后继续下沉。

## 世界以外的使用条件 [#use-it-outside-a-world]

建议将此脚本用于世界。世界脚本始终可以移动玩家。avatar 或道具脚本也能调用相同的函数，但只有世界允许飞行，且玩家的允许无输入移动设置允许相应的 avatar 或道具移动玩家（默认允许自己和好友的内容）时，调用才会生效。否则调用没有效果，也不会报错。具体规则见[各类脚本的调用权限](../api/player-api#who-can-call-what)。

## 测试 [#test-it]

构建世界，跳入水中并向下游动，直到完全没入水中。玩家会被传送到目标位置，每次传送时，主菜单中的 Lua 控制台都会输出一条包含 "Teleporting" 的消息。
