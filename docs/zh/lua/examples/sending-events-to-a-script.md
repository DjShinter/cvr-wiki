---
title: "脚本间的自定义事件"
description: "通过 CallGlobalFunction 调用另一个 Lua 脚本的全局函数，并使用其返回值。"
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

将另一个脚本的 `CVR Lua ClientBehaviour` 绑定到当前脚本的 Bound Objects 后，即可对该组件调用 `CallGlobalFunction("Name", ...)`，执行另一个脚本中的函数。这种方式适合将较复杂的功能拆分成多个小脚本，例如让多个按钮向同一个控制器报告事件。接收脚本只需在顶层定义一个同名的全局函数，例如下文的 `RECEIVE_Touch`。游戏只会在脚本首次执行完毕后记录一次全局函数，因此之后才创建的函数（例如在 `Start` 内创建的函数）无法通过此方式调用，发送方会得到 `nil`。

本示例中的触发区域会向计数脚本报告每个进入区域的碰撞体，计数脚本则返回累计次数。两个脚本必须属于同一内容（avatar、道具或世界），在世界中最容易测试。

## 配置 [#setup]

1. 创建名为 `Counter` 的 GameObject，添加 `CVR Lua ClientBehaviour`，并为其设置下方的接收方脚本。
2. 创建名为 `Zone` 的 GameObject，添加 `BoxCollider` 并勾选 Is Trigger，再添加 `CVR Lua ClientBehaviour`，为其设置下方的发送方脚本。
3. 在 `Zone` 的脚本组件中添加名为 `OtherScript` 的 Bound Object，拖入 `Counter`，再通过 C 按钮选择其 `CVRLuaClientBehaviour` 组件。

## 接收方脚本 [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## 发送方脚本 [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## 实现原理 [#how-it-works]

`CallGlobalFunction` 会立即执行接收方的函数并返回结果，因此 `total` 中保存的是接收方的计数值。这种方式只能调用全局函数。`touches` 声明为 `local`，发送方无法读取或修改它，因此可以通过这种声明方式将状态保留在脚本内部。

调用无法执行时不会报错。如果接收方没有对应的函数，或接收方脚本已停止运行，调用会返回 `nil`。如果接收方的函数发生错误，接收方会停止运行，发送方则收到 `nil` 并继续执行。接收方耗费的时间也计入发送方自身的 1 秒执行时间限制，因此接收方执行超过 1 秒时会先停止，发送方在执行下一行代码时也会停止。不能通过这种方式调用 `Update` 或 `OnTriggerEnter` 等事件函数。如果接收方定义了对应的事件函数，调用会导致接收方停止运行，并记录类似 `Update is a Game Event function, and can't be manually called!` 的日志。如果未定义该函数，则只会返回 `nil`。

两个脚本都在同一客户端上运行，调用不会向其他玩家发送数据。脚本组件引用提供的其他成员见 [Lua 脚本组件](../api/lua-behaviour)。

## 测试 [#test-it]

走入触发区域。主菜单中的 Lua 控制台会在接收方脚本的名称下显示计数脚本输出的消息，在发送方脚本的名称下显示累计次数。每有一个碰撞体进入区域，两处显示的计数都会增加。
