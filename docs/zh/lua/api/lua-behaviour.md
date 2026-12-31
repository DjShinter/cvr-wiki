---
title: "Lua 脚本组件"
description: "全局对象 Script（CVRLuaClientBehaviour）的成员，包括脚本标识、停止脚本，以及读取其他脚本的全局变量或调用其全局函数。"
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

全局对象 `Script` 就是正在运行脚本的 `CVR Lua ClientBehaviour` 组件。通过它可以停止当前脚本（`Crash`、`Destroy`）、查询脚本的运行位置（`GetPath`、`GetOwnerID`、`GetObjectID`），也可以读取持有引用的其他脚本的全局变量或调用其全局函数。Lua 本身没有消息传递功能，脚本之间便通过后一种方式通信。

## 脚本组件的获取方式 [#getting-a-behaviour]

`Script` 指向当前脚本自身的组件。要访问其他脚本，可在 [Bound Objects](./globals#bound-objects) 中绑定其 `CVR Lua ClientBehaviour` 组件（点击 C 按钮选择组件，而非 GameObject 本身），或者在 GameObject 上调用 `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` 查找该组件。两种方式获取的对象均提供相同的成员。

除下文列出的成员外，脚本组件还提供常见的组件成员，包括 `gameObject`、`transform`、`name`、`tag`、`enabled`（只有目标脚本组件位于调用脚本所在的内容中时才可设置）、`isActiveAndEnabled`、`CompareTag` 及 `GetComponent` 系列方法。

## 属性 [#properties]

| 名称 | 说明 |
| --- | --- |
| `Hash : string` | 脚本文本的 SHA-512 哈希值，采用 Base64 编码。 |
| `HashBytes : byte[]` | 同一哈希值的字节形式。 |
| `TypeLabel : string` | `"Client Lua"`。 |
| `ScriptName : string` | 脚本资源名，即 Lua 控制台中显示的名称。 |
| `PathArray : string[]` | 从场景最上层对象的下一层开始，沿层级路径直到脚本组件所在的 GameObject，依次记录各个 GameObject 的名称。最上层对象本身不在其中。道具的路径以道具根对象（挂有 `CVR Spawnable` 的对象）开头。avatar 的路径以游戏在 avatar 根对象上方创建的对象（远端玩家为 `[PlayerAvatar]`）开头，之后是 avatar 根对象。如果脚本组件位于最上层对象上，路径中只有该 GameObject 自身的名称。 |
| `IsScriptInitialized : bool` | 脚本是否已加载完成。 |
| `Globals : Table` | 脚本的全局表。 |

## 方法 [#methods]

| 方法 | 说明 |
| --- | --- |
| `Crash(string message) : void` | 将 `message` 作为错误写入日志，并停止脚本运行。组件会被禁用，之后不再调用其任何事件函数，但组件仍保留在 GameObject 上。玩家不会看到提示，错误可在日志和 Lua 控制台中查看。 |
| `Destroy(string message) : void` | 执行与 `Crash` 相同的操作，随后移除组件。 |
| `GetPath() : string` | 返回以 `/` 开头的路径，其余部分由 `PathArray` 中的各段以 `/` 连接而成。 |
| `GetOwnerID() : string` | 返回 avatar 佩戴者或道具生成者的用户 ID。世界返回 `"SYSTEM"`。 |
| `GetObjectID() : string` | 返回脚本所属的 avatar、道具或世界的资源 ID。 |
| `CallGlobalFunction(string name, ...) : value` | 调用目标脚本中的全局函数 `name`，可传入任意数量的参数，并返回函数的结果。详见下文。 |
| `GetGlobalBoolean(string name) : bool?` | 以布尔值形式返回全局变量的值，脚本未运行时返回 `nil`。 |
| `GetGlobalNumber(string name) : number?` | 以数值形式返回全局变量的值，脚本未运行时返回 `nil`。 |
| `GetGlobalString(string name) : string?` | 以字符串形式返回全局变量的值，脚本未运行时返回 `nil`。 |
| `GetGlobalTable(string name) : table?` | 返回全局变量对应的只读表，脚本未运行时返回 `nil`。 |

当脚本发现无法完成预定工作时，可以使用 `Crash` 和 `Destroy`，例如缺少某个 Bound Object，或脚本运行在不适用的内容类型上。未传入消息时，`Crash` 会记录 `The Lua Script called the Crash(msg) function.`，`Destroy` 会记录 `The Lua Script called the $Destroy`。停止的脚本要等到内容重新加载才会恢复运行。

## 跨脚本调用 [#calling-another-script]

`CallGlobalFunction` 会立即执行目标脚本中的函数，并返回该函数的返回值。两个脚本都在同一个客户端上运行，不会向其他玩家发送任何数据。调用时遵循以下规则。

| 情况 | 结果 |
| --- | --- |
| 目标脚本中没有该名称的全局函数 | 不执行任何操作，返回 `nil`。 |
| 目标脚本已停止运行 | 不执行任何操作，返回 `nil`。 |
| 函数报错或运行超过 1 秒 | 目标脚本会停止运行，效果与其某个事件执行失败时完全相同。调用方脚本继续运行，并收到 `nil`。 |
| `name` 是目标脚本中的事件函数名（如 `Start`、`Update`、`OnTriggerEnter` 等） | 调用被拒绝，目标脚本报错 `... is a Game Event function, and can't be manually called!` 并停止运行。 |

这种方式只能访问全局成员。其他脚本无法调用或读取使用 `local` 声明的函数和变量，因此局部声明是保护脚本内部实现的主要手段。任何获得当前脚本组件引用的脚本，包括其他 avatar、道具或世界上的脚本，均可调用当前脚本的全局函数、通过 `Globals` 读取全局变量、使用 `Crash` 停止脚本，以及使用 `Destroy` 移除组件。这些调用都不受调用方自身内容范围的限制，因此应检查接收到的参数，并将不希望被其他脚本读取的状态保存在 `local` 变量中（参见[安全指南](../security#rule-1-scope)）。

## 示例 [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

[向脚本发送自定义事件](../examples/sending-events-to-a-script)示例逐步介绍了这一配置过程。
