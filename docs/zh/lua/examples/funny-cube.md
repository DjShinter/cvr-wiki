---
title: "趣味立方体"
description: "使立方体绕随机选定的轴旋转，每隔 10 秒将其移到附近随机位置的道具脚本。"
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

此道具绕随机选定的轴旋转，每隔 10 秒跳到初始位置附近的随机位置，并重新选择旋转轴。这是脚本开发团队的第一个测试用例，展示了大多数脚本的基本结构：在 `Start` 中完成初始化，然后在 `Update` 中逐帧微调脚本所在对象的变换。

## 设置 [#setup]

1. 创建一个立方体并添加 `CVR Spawnable`，使立方体成为道具的根对象。
2. 在同一个立方体上添加 `CVR Lua ClientBehaviour`。保持 "Run only for Prop's Spawner" 开启。
3. 创建名为 `funnycube.lua` 的 CVR Lua Script，填入下方代码，并将其拖入 Script Asset 字段。
4. 将立方体作为道具上传。

## 代码 [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## 工作原理 [#how-it-works]

组件位于道具根对象上，因此 `transform` 对应整个道具。由于道具属于脚本所在的内容，脚本可以移动它。如果组件放在子对象上，就只会移动该子对象。

`transform.position` 是值类型，读取时会得到一份副本，因此立方体移动后，`originalPosition` 仍会保留起始位置。向量支持 `+` 和 `*` 运算，因此新位置等于起始位置加上半径为 1 m 的球体内的随机偏移量，每帧的旋转量则为旋转轴乘以该帧应旋转的角度。

脚本中的名称均以 `local` 声明，只有游戏需要查找的事件函数和 `UnityEngine` 除外，从而避免其他脚本读取或修改立方体的状态。

旧版示例每帧调用 `ForceUpdate()`（道具的 `CVRSpawnable` 上的方法）来强制同步。当前游戏版本中，该调用已无效果，仅为保证旧脚本仍能加载而保留，因此新版示例省略了这一调用。

## 测试 [#test-it]

生成道具。立方体会开始旋转，每隔 10 秒跳转一次位置，主菜单中的 Lua 控制台会显示 `print: Funny Cube started`，对应脚本为 `funnycube`。

由于启用了 "Run only for Prop's Spawner"，只有生成者的客户端会运行脚本，但所有玩家都能看到立方体移动。生成者的客户端移动道具根对象，道具的位置同步机制会将每次旋转和位置跳转同步给其他玩家。可以让好友观察道具来验证效果。此类脚本应保持该开关开启。如果关闭，每位玩家的客户端都会根据各自的随机结果移动同一个需要同步的道具，各副本的状态会不断相互覆盖。
