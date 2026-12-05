---
title: "脚本安全指南"
description: "ChilloutVR Lua 脚本的威胁模型和设计原则。始终将客户端视为不可信，尽量缩小作用域，切勿在发布的脚本中包含机密信息。"
tags: [lua, security]
sourceHash: "597a856c13e2"
---

每个客户端都会收到你的脚本源码，并在玩家自己控制的设备上运行。因此，脚本既无法保守秘密，也不能信任自身状态。运行时能阻止脚本越出沙箱，但无法阻止你的设计泄露数据。

## 威胁模型

CVR 在客户端上用 [MoonSharp](https://moonsharp.org) 运行 Lua，并按[上下文与权限](/lua/api/context-and-permissions/)中介绍的四个维度检查访问权限。每个加载你的内容的客户端都会收到完整脚本。所有变量都保存在玩家自己控制的内存中，玩家可以读取变量、修改变量，甚至替换整个脚本。当前游戏版本也没有 Lua 网络模块，因此你无法通过脚本在客户端之间直接通信。

据此，编写脚本时可以遵循以下几条原则。

1. 永远不要信任客户端。客户端报告的任何数据，包括输入、Animator 参数和存储内容，都可能被伪造。[规则 0](#rule-0-never-trust-the-client)用一个例子说明了这一点。
2. 尽量缩小作用域。其他脚本可以读取你的全局变量，也可以通过 `CallGlobalFunction` 调用你的全局函数，因此应尽量使用 `local`。详见[规则 1](#rule-1-scope)。
3. 根据操作的后果决定如何校验。纯视觉效果无需校验，但凡是会给玩家发放有价值的东西，都需要以脚本外部的可信数据为准。客户端 Lua 无法提供这样的数据。

## 身份与所有权

制定白名单或检查某个操作是否仅限所有者时，用 `Player.UserID` 来判断身份。`Player.Username` 可能会变，而且用户名更容易混淆。

要让角色或道具上的某段逻辑只为所有者执行，请检查全局变量 `IsWornByMe` 和 `IsSpawnedByMe`。`SetFlight`、`Respawn`、`SwitchAvatar` 和存储写入等操作已经会在非所有者调用时抛出异常。每个客户端都在本地执行这些检查，修改过的客户端可以跳过它们。

## 持久化存储

`Storage.Public` 是用户可以编辑的纯文本 JSON 文件。`Storage.Private` 虽然经过加密，仍保存在用户自己的电脑上。只有本地玩家拥有该内容时，才允许写入，详见 [Storage](/lua/api/storage/)。玩家可以删除、复制或恢复自己的文件，因此两个存储区里的内容都不能当作凭据。

## 脚本中不能包含什么

切勿在脚本中硬编码密钥、令牌或密码等机密信息。任何能从内容包中提取脚本的人都能读到它们。混淆也无济于事，[规则 0](#rule-0-never-trust-the-client)说明了原因。

调试标志、隐藏的测试模式、对他人的评论等内容，如果泄露后会给你带来麻烦，也别写进脚本。

## 可以采用的做法

如果需要检查玩家输入的密码是否正确，可以使用哈希。对输入计算哈希，再与预存的哈希比较，这样脚本中就无需包含密码本身。

限制输入的大小，并固定输入的格式。函数接受的数据形式越少，就越容易校验。

同时限制调用频率。其他脚本可以调用任意全局函数，因此要限制高开销操作的执行频率。

## 规则 0：永远不要信任客户端 [#rule-0-never-trust-the-client]

:::caution
有心绕过限制的人可以修改自己的客户端。始终假定别人能读取和修改客户端脚本。
:::

用数字键盘输入密码开门，就是一个典型例子。

### 直接把密码写进脚本

最简单的写法是把密码作为常量写进脚本。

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

只要提取出内容，就能读到 `KEYCODE`。

### 混淆常量也挡不住读取

你可以用一长串算式算出 `1234`，让常量看起来更难读。能修改脚本的玩家只需在混淆后的表达式后面加上一行。

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

加密也有同样的问题，因为解密用的密钥也得放在脚本里。

### 改用哈希比较

保存密码的密码学哈希值，比较前先对输入计算哈希。`require` 只能加载 CVR 模块，因此你需要把用纯 Lua 编写的哈希库粘贴进脚本，例如 [plc](https://github.com/philanc/plc/tree/master) 中的哈希模块。

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

这样一来，直接读脚本就看不到密码。不过，修改过的客户端仍可以跳过检查，在本地打开门。因此，涉及有价值的东西时，不能只依赖客户端检查。

## 规则 1：作用域 [#rule-1-scope]

其他脚本可以调用你的全局函数，也可以读取你的全局变量，详见 [Lua Behaviour](/lua/api/lua-behaviour/)。如果变量或函数只在当前脚本中使用，请用 `local` 声明。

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

声明函数和变量时，养成使用最小必要作用域的习惯。
