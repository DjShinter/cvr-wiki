---
title: "Lua 脚本组件"
description: "通过全局对象 Script 访问 CVRLuaClientBehaviour 的成员，查询脚本标识、终止脚本或销毁组件，以及读取其他脚本的全局变量或调用其全局函数。"
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

全局对象 `Script` 指向运行当前脚本的 `CVRLuaClientBehaviour` 组件，可用它停止脚本（`Crash`、`Destroy`）、查询脚本的运行位置（`GetPath`、`GetOwnerID`、`GetObjectID`）。只要持有其他脚本的组件引用，也可以读取该脚本的全局变量或调用其全局函数。

## 脚本组件的获取方式 [#getting-a-behaviour]

`Script` 指向当前脚本所在的组件。要获取其他脚本的组件，可以将相应的 `CVRLuaClientBehaviour` 绑定到 `BoundObjects`，或在有权访问的 GameObject 上调用 `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` 查找该组件。两种方式取得的组件引用都提供相同的成员。

此外，还可以访问以下常见的组件成员，包括 `gameObject`、`transform`、`name`、`tag`、`enabled`（仅当目标组件位于调用脚本所在的内容中时才可写）、`isActiveAndEnabled`、`CompareTag` 和 `GetComponent*` 系列方法。

## 属性 [#properties]

| 名称 | 说明 |
| --- | --- |
| `Hash : string` | 以 Base64 编码表示的脚本文本 SHA-512 哈希值。 |
| `HashBytes : byte[]` | 同一哈希值的字节表示。 |
| `TypeLabel : string` | 固定为 `"Client Lua"`。 |
| `ScriptName : string` | 脚本资源名。 |
| `PathArray : string[]` | 脚本组件在层级中的路径，按段存放。 |
| `IsScriptInitialized : bool` | 表示脚本是否已完成初始化。 |
| `Globals : Table` | 当前脚本的全局表。 |

## 方法 [#methods]

| 方法 | 说明 |
| --- | --- |
| `Crash(string message) : void` | 以错误级别记录 `message` 并弹出错误提示，随后禁用组件并释放解释器，组件仍挂载在 GameObject 上。 |
| `Destroy(string message) : void` | 完成与 `Crash` 相同的操作后，再销毁组件。 |
| `GetPath() : string` | 返回以 `/` 开头的路径，其余部分由 `PathArray` 的各段用 `/` 拼接而成。 |
| `GetOwnerID() : string` | 返回 avatar 佩戴者或道具生成者的用户 ID。对于世界，返回 `"SYSTEM"`。 |
| `GetObjectID() : string` | 返回脚本所在的 avatar、道具或世界的资源 ID。 |
| `CallGlobalFunction(string name, ...) : value` | 向全局函数 `name` 传入任意数量的实参并返回调用结果。若传入的是事件函数名（如 `Start`、`Update`、`OnTriggerEnter`），调用会报错。 |
| `GetGlobalBoolean(string name) : bool?` | 将全局变量的值作为布尔值返回，脚本未运行时返回 `nil`。 |
| `GetGlobalNumber(string name) : number?` | 将全局变量的值作为数值返回。 |
| `GetGlobalString(string name) : string?` | 将全局变量的值作为字符串返回。 |
| `GetGlobalTable(string name) : table?` | 返回全局变量所指的表，返回的表为只读。 |

这些方法只能访问全局成员。其他脚本无法调用或读取用 `local` 声明的函数和变量，因此这类声明是将实现细节保留在脚本内部的主要方式，详见[安全指南](../security#rule-1-scope)。

## 示例 [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
