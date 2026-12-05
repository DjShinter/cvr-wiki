---
title: "向脚本发送自定义事件"
description: "使用 CallGlobalFunction 调用另一个 Lua 脚本中的全局函数。"
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

要从一个脚本调用另一个脚本中的函数，先把接收方的 `CVRLuaClientBehaviour` 绑定到 `BoundObjects` 中，再对它调用 `CallGlobalFunction("Name", ...)`。接收方只需定义一个同名的全局函数。

## 发送脚本

在发送方的 Bound Objects 中绑定接收方的组件，将其命名为 `OtherScript`。

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## 接收脚本

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## 注意事项

这种方式只能调用全局函数。如果某个函数仅供当前脚本使用，请用 `local` 声明它。调用 `Update` 或 `OnTriggerEnter` 等事件函数时，运行时会拒绝该调用。

两个脚本在同一个客户端上运行，调用不会发送给其他玩家。组件引用还可以访问哪些成员，见 [Lua Behaviour](../api/lua-behaviour)。
