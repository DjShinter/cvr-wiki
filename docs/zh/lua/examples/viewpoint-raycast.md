---
title: "基于视点的射线检测"
description: "avatar 脚本从佩戴者的视点发射射线，检测水层和远端玩家层。"
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

此 avatar 脚本沿佩戴者注视的方向发射射线，并输出命中结果。示例展示了如何根据 `CVR.CVRLayers` 构造层遮罩，如何从 `Physics.Raycast` 获取命中信息，以及如何检查脚本的运行环境并在环境不符时移除自身。

射线只检测远端玩家和水层，且仅在佩戴者的核心参数 `Toggle` 为 `1` 时发射。要设置该参数，打开 Quick Menu，进入 Emotes & Toggles，按下 Toggles 下的第二个按钮 `State 1`（avatar 可能为该按钮设置了其他名称，见[切换槽位](/avatars/override-slots-and-layers#toggle-slots)）。`Default` 可将参数重置为 `0`。桌面模式下也可通过切换状态的快捷键设置该参数。

## 配置 [#setup]

1. 在 avatar 内部的任意 GameObject 上添加 `CVR Lua ClientBehaviour`，保持 "Run only for Avatar's Wearer" 启用。
2. 使用下方代码创建 CVR Lua Script，并将脚本拖入 Script Asset 字段。
3. 上传 avatar。

## 代码 [#code]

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

## 实现原理 [#how-it-works]

`Start` 会检查 `RunningInAvatar` 和 `IsWornByMe`，其中任意一个为 false 时，就会调用 `Script.Destroy` 并传入原因。启用运行开关后，本来就只有佩戴者会运行脚本。即使有人将脚本复制到道具上或关闭开关，这两项检查也能避免脚本在不适用的环境中运行。`Script.Destroy` 会将消息作为错误写入 `Player.log`，同时移除脚本，因此脚本也会从 Lua 控制台中消失。可在 `Player.log` 中查看移除原因。

层遮罩是用每个二进制位分别表示一个层的数值。`bit32.lshift(1, layer)` 生成单个层的遮罩，`bit32.bor` 将两个遮罩合并。`CVR.CVRLayers.PlayerNetwork` 是远端玩家所在的层。

`UnityEngine.Physics.Raycast` 接收起点、方向、距离、层遮罩以及是否检测触发器的设置，并返回两个值：`true` 或 `false`，以及包含 `point`、`normal` 和 `distance` 的命中信息。每隔 200 帧执行一次检测可以避免日志过多，实际使用时可在需要检测结果时才发射射线。

## 预期输出 [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

测试时，佩戴该 avatar，在 Quick Menu 的 Emotes & Toggles 页面中按下 Toggles 下的 `State 1`，再看向另一位玩家或水面。主菜单中的 Lua 控制台会在该脚本下显示上述日志。由于脚本仅限佩戴者运行，其他玩家的客户端不会启动此脚本。
