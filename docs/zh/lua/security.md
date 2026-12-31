---
title: "脚本安全指南"
description: "ChilloutVR Lua 脚本的威胁模型与设计原则，包括将客户端视为不可信、缩小作用域，以及避免随脚本发布机密信息。"
tags: [lua, security]
sourceHash: "12e5c9537102"
---

每个客户端都会收到脚本的纯文本源码，并在玩家控制的设备上运行。因此，脚本无法保密，也无法信任自身状态。游戏禁止脚本访问文件和网络，并阻止脚本对其他玩家内容的大部分修改操作。脚本不能设置自身所属内容以外对象的属性，大部分会修改状态的方法也有这一限制。少数操作仍可用于其他内容，例如通过 `AudioSource` 播放音频、对 `Rigidbody` 施力、通过 `renderer.material` 修改材质，以及调用或停止其他脚本（见[规则 1](#rule-1-scope)）。游戏无法防止脚本因自身设计不当而泄露数据，或将不可信的值作为依据。

## 威胁模型 [#threat-model]

脚本随 avatar、道具或世界一同发布。每个加载该内容的客户端都会收到完整的脚本，无论是否运行它。所有变量都保存在玩家可控制的内存中，因此玩家可以读取、修改变量，甚至直接替换脚本。当前游戏版本没有 Lua 网络通信功能，因此无法通过客户端间的通信对各客户端的状态进行交叉验证。

由此可得三条设计原则。首先，始终将客户端视为不可信，客户端提供的输入、Animator 参数和存储内容等均可能被伪造，示例见[规则 0](#rule-0-never-trust-the-client)。其次，将作用域限制在必要范围内，其他脚本可以读取本脚本的全局变量并调用全局函数，因此应使用 `local`（见[规则 1](#rule-1-scope)）。最后，根据操作的后果选择校验方式。纯外观效果无需校验，但任何涉及实际利益的操作都需要以脚本之外的可信来源为依据，而客户端 Lua 并不具备这样的来源。

## 身份与所有权 [#identity-and-ownership]

建立白名单或检查某项操作是否只允许所有者执行时，应使用 `Player.UserID`。相比之下，`Player.Username` 对应的用户名可能会变，也更容易混淆。

如果 avatar 或道具上的脚本逻辑只应由所有者执行，可保持组件的运行开关开启，让脚本只在佩戴者或生成者的客户端上运行。如果关闭了运行开关，则应检查全局变量 `IsWornByMe` 和 `IsSpawnedByMe`。其他玩家调用 `SetFlight`、`Respawn`、`SwitchAvatar` 或存储写入等仅限所有者的操作时，本来就会引发错误（见[上下文与权限](/lua/api/context-and-permissions/)）。这些检查均由各客户端在本地执行，经过修改的客户端可以跳过检查。

## 持久化存储 [#persistence]

`Storage.Public` 使用用户可以编辑的纯文本 JSON 文件。`Storage.Private` 虽然经过加密，但仍保存在用户的设备上。只有本地玩家拥有相关内容时才允许写入存储区（见[存储](/lua/api/storage/)）。玩家可以删除、复制或恢复自己的文件，因此两个存储区中的数据都不能作为可信凭据。

## 脚本中的敏感信息 [#what-never-goes-in-a-script]

切勿在脚本中硬编码密钥、令牌或密码等机密信息，任何能够提取内容资源包的人都可以读到它们。混淆这些信息也无济于事，原因见[规则 0](#rule-0-never-trust-the-client)。

调试标志、隐藏的测试模式、涉及其他人的注释等一旦泄露可能造成困扰的内容，也不应放入脚本。

## 输入校验与调用频率限制 [#what-does-work]

需要验证玩家输入的密码是否正确时，可以比较输入的哈希值与预先保存的哈希值，从而避免在脚本中出现密码原文。

限制输入大小并固定格式。函数接受的数据形式越少，校验就越容易。

还要限制调用频率。任何全局函数都可能被其他脚本调用，因此需要限制高开销操作的执行频率。每次调用脚本也有 1 秒的时间限制，超时会使脚本停止运行。如果函数对调用方传入的数据进行循环处理，调用方就可能借此使脚本停止。

## 规则 0（客户端不可信） [#rule-0-never-trust-the-client]

:::caution
有意绕过限制的攻击者可以修改自己的客户端。应始终假定客户端脚本可以被读取和修改。
:::

以通过数字键盘输入密码开门为例。

### 硬编码密码 [#the-wrong-way]

最直接的实现是把密码作为常量写进脚本。

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

任何能提取该内容的人都可以读到 `KEYCODE`。

### 常量混淆的局限 [#slightly-less-wrong]

对常量进行混淆，例如通过一长串算式得出 `1234`，看似更安全，实际上并没有保护作用。能够修改脚本的玩家只需在混淆表达式后加入一行代码。

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

加密也有同样的问题，因为密钥也必须放在脚本中。

### 哈希值比对 [#better-compare-hashes]

保存密码的密码学哈希值，比较之前先对输入计算哈希值。由于 `require` 只能加载游戏自带的模块，需要将纯 Lua 实现的哈希算法直接粘贴到脚本中。选择为 Lua 5.2 编写并使用 `bit32` 库的实现，因为解释器不支持 Lua 5.3 的按位运算符。

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

这样，直接阅读脚本的人就无法看到密码。但经过修改的客户端仍能跳过校验，在本地打开门，因此涉及实际利益的操作不能只依赖客户端校验。

## 规则 1（作用域） [#rule-1-scope]

任何获取到本脚本所属的 `CVR Lua ClientBehaviour` 组件引用的脚本，都可以调用本脚本的全局函数、读取全局变量、通过 `Globals` 获取全局表本身，还可以用 `Crash` 或 `Destroy` 彻底停止脚本（见 [Lua 脚本组件](/lua/api/lua-behaviour/)）。这些操作都不会检查调用方所属的内容。由于脚本可以在任何能够访问的对象上查找组件，其他玩家的 avatar、道具和世界上的脚本也可以执行这些操作。任何只应在当前脚本内使用的函数或变量都需要用 `local` 声明。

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

养成习惯，为每个函数和变量赋予其所需的最小作用域，并检查全局函数收到的每个实参的类型和取值范围。由于其他脚本可以停止当前脚本，设计时应保证脚本停止后内容仍处于安全状态，例如让门保持关闭。
