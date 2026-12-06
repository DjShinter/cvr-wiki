---
title: "脚本安全指南"
description: "ChilloutVR Lua 脚本的威胁模型与设计原则，包括将客户端视为不可信、缩小作用域，以及避免随脚本发布机密信息。"
tags: [lua, security]
sourceHash: "597a856c13e2"
---

每个客户端都会收到脚本的明文源码，并在玩家控制的设备上执行。因此，脚本无法保密，连自身状态也不能作为可信依据。运行时可以阻止脚本越出沙箱，但无法防止脚本因自身的设计而泄露数据。

## 威胁模型 [#threat-model]

CVR 使用 [MoonSharp](https://moonsharp.org) 在客户端运行 Lua，并根据[上下文与权限](/lua/api/context-and-permissions/)所述的四个维度检查访问权限。任何加载内容的客户端都会收到完整的脚本源码，而脚本变量全部保存在玩家可控制的内存中，因此玩家可以读取或修改变量，甚至直接替换整个脚本。当前游戏版本也未提供 Lua 网络模块，因此无法改用客户端之间的脚本通信来弥补这一限制。

设计脚本时，遵循以下原则。

1. 将客户端视为不可信。客户端上报的输入、Animator 参数和存储内容等数据都可能被伪造。[规则 0](#rule-0-never-trust-the-client)通过示例说明这一点。
2. 将作用域限制在必要范围内。其他脚本既能读取本脚本的全局变量，也能通过 `CallGlobalFunction` 调用本脚本的全局函数，因此应使用 `local` 缩小作用域。具体做法见[规则 1](#rule-1-scope)。
3. 根据操作后果选择校验方式。纯外观效果无需校验，但会让玩家获得实际利益的操作必须以脚本之外的可信来源为依据，而客户端 Lua 无法提供这样的来源。

## 身份与所有权 [#identity-and-ownership]

建立白名单或判断某项操作是否只允许所有者执行时，应使用 `Player.UserID`。`Player.Username` 对应的用户名会变，也更容易混淆。

如果某段 avatar 或道具逻辑只应为所有者执行，先检查对应的全局标志 `IsWornByMe` 或 `IsSpawnedByMe`。`SetFlight`、`Respawn`、`SwitchAvatar` 和存储写入等仅限所有者的操作已内置检查，非所有者调用时会抛出异常。由于这些检查由各客户端在本地执行，经过修改的客户端可以跳过检查。

## 持久化存储 [#persistence]

`Storage.Public` 以明文 JSON 文件保存，用户可以直接编辑。`Storage.Private` 虽有加密，文件也仍然保存在用户的设备上。两个存储区都只允许拥有相关内容的本地玩家写入，详见[存储](/lua/api/storage/)。玩家可以删除、复制或恢复本地文件，因此这两个存储区中的数据均不能作为可信凭据。

## 脚本中的敏感信息 [#what-never-goes-in-a-script]

切勿在脚本中硬编码密钥、令牌或密码等机密信息，因为任何能够提取内容包的人都能读到它们。即使做了混淆也无法保密，原因见[规则 0](#rule-0-never-trust-the-client)。

调试标志、隐藏的测试模式或涉及他人的注释等内容，一旦公开可能造成困扰，也应从脚本中省去。

## 输入校验与限流 [#what-does-work]

需要检查玩家输入的密码是否正确时，可将输入的哈希值与预先保存的哈希值比较，这样就无需在脚本中包含密码原文。

限制输入大小并固定输入格式。函数接受的数据形式越少，校验就越容易。

同时限制高开销操作的执行频率，因为任何全局函数都可能被其他脚本调用。

## 规则 0（客户端不可信） [#rule-0-never-trust-the-client]

:::caution
有意绕过限制的攻击者可以修改自己的客户端。应始终假定客户端脚本可以被读取和修改。
:::

以通过数字键盘输入密码开门为例。

### 硬编码密码 [#the-wrong-way]

最直接的实现是将密码作为常量写入脚本。

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

任何能够提取内容的人都能读到 `KEYCODE`。

### 常量混淆的局限 [#slightly-less-wrong]

用一连串算式得出 `1234` 等混淆手法看似能保护密码，但只要玩家能够修改脚本，在混淆表达式后加一行就能读出实际值。

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

加密也有同样的局限，因为脚本中仍需包含解密密钥。

### 哈希值比对 [#better-compare-hashes]

保存密码的密码学哈希值，校验时先对输入计算哈希，再比对两者。由于 `require` 只能加载 CVR 模块，需要将纯 Lua 实现的哈希库直接粘贴到脚本中，例如 [plc](https://github.com/philanc/plc/tree/master) 提供的哈希模块。

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

这样，直接阅读脚本的人看不到密码，但经过修改的客户端仍可跳过检查，在本地打开门。因此，涉及实际利益的操作不能单靠客户端检查来决定是否执行。

## 规则 1（作用域） [#rule-1-scope]

其他脚本可以调用本脚本的全局函数并读取其中的全局变量，详见 [Lua 脚本组件](/lua/api/lua-behaviour/)。只应在当前脚本内使用的函数和变量，都要用 `local` 声明。

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

声明函数和变量时，只赋予各自所需的最小作用域。
