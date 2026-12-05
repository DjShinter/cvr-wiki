---
title: "Lua Behaviour"
description: "全局对象 Script（CVRLuaClientBehaviour）的成员，可查询脚本标识、终止或销毁脚本，以及读取或调用其他脚本的全局成员。"
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

全局对象 `Script` 就是正在运行的 `CVRLuaClientBehaviour`。你可以通过它停止脚本（`Crash`、`Destroy`），查询脚本在哪个对象上运行（`GetPath`、`GetOwnerID`、`GetObjectID`），也可以用已有的脚本引用读取其他脚本的全局变量或调用其全局函数。

## 获取脚本组件

`Script` 指向当前脚本自己的组件。要访问另一个脚本，可以把它的 `CVRLuaClientBehaviour` 组件绑定到 `BoundObjects`，也可以在有权访问的 GameObject 上调用 `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` 查找该组件。两种方式得到的对象都提供相同的成员。

这个组件还提供常用的组件成员，包括 `gameObject`、`transform`、`name`、`tag`、`enabled`（仅你自己的内容中的脚本组件可写）、`isActiveAndEnabled`、`CompareTag` 和 `GetComponent*` 系列方法。

## 属性

| 名称 | 说明 |
| --- | --- |
| `Hash : string` | 脚本文本的 SHA-512 哈希，采用 Base64 编码。 |
| `HashBytes : byte[]` | 同一个哈希的字节表示。 |
| `TypeLabel : string` | `"Client Lua"`。 |
| `ScriptName : string` | 脚本资源的名称。 |
| `PathArray : string[]` | 组件在层级中的各段路径。 |
| `IsScriptInitialized : bool` | 脚本是否已完成初始化。 |
| `Globals : Table` | 脚本的全局表。 |

## 方法

| 方法 | 说明 |
| --- | --- |
| `Crash(string message) : void` | 将 `message` 写入错误日志，弹出错误提示，禁用组件并释放解释器。组件仍保留在 GameObject 上。 |
| `Destroy(string message) : void` | 执行与 `Crash` 相同的操作，然后销毁组件。 |
| `GetPath() : string` | 以 `/` 开头，后接 `PathArray` 中的各段路径，各段之间用 `/` 分隔。 |
| `GetOwnerID() : string` | 角色佩戴者或道具生成者的用户 ID。世界返回 `"SYSTEM"`。 |
| `GetObjectID() : string` | 脚本所属角色、道具或世界的资源 ID。 |
| `CallGlobalFunction(string name, ...) : value` | 调用全局函数 `name`，可传入任意数量的参数，并返回函数的结果。传入事件函数名（如 `Start`、`Update`、`OnTriggerEnter`）会报错。 |
| `GetGlobalBoolean(string name) : bool?` | 以布尔值返回全局变量的值。脚本未运行时返回 `nil`。 |
| `GetGlobalNumber(string name) : number?` | 以数值返回全局变量的值。 |
| `GetGlobalString(string name) : string?` | 以字符串返回全局变量的值。 |
| `GetGlobalTable(string name) : table?` | 返回全局变量对应的只读表。 |

这种方式只能访问全局成员。用 `local` 声明的函数和变量无法被其他脚本调用或读取。要把实现细节留在脚本内部，主要就靠这种声明方式，参见[安全指南](../security#rule-1-scope)。

## 示例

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
