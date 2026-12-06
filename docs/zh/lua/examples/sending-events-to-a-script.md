---
title: "脚本间的自定义事件"
description: "通过 CallGlobalFunction 调用另一个 Lua 脚本定义的全局函数。"
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

将接收方的 `CVRLuaClientBehaviour` 绑定到 `BoundObjects` 后，发送方就能通过该组件调用 `CallGlobalFunction("Name", ...)`。接收脚本只需定义一个同名的全局函数即可接收调用。

## 发送方脚本 [#sending-script]

将接收方的组件绑定到发送方的 Bound Objects，并将绑定项命名为 `OtherScript`。

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## 接收方脚本 [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## 调用范围 [#notes]

这种方式只能调用全局函数，因此应将只供当前脚本使用的函数声明为 `local`。运行时会拒绝以这种方式调用 `Update` 或 `OnTriggerEnter` 等事件函数。

发送方和接收方都在同一客户端上运行，调用只在本地发生，不会发给其他玩家。组件引用提供的其他成员见 [Lua 脚本组件](../api/lua-behaviour)。
