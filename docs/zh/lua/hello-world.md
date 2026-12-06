---
title: "第一个 Lua 脚本"
description: "编写第一个 ChilloutVR Lua 脚本，让道具输出“Hello, world!”，并在编写过程中了解 Lua 的基本术语。"
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

本例制作一个在生成时输出“Hello, world!”的立方体道具，并介绍编写脚本所需的 Lua 基本术语。先给立方体添加 `CVRLuaClientBehaviour` 组件，再新建 CVR Lua Script 并挂载到组件上，在脚本的 `Start()` 中调用 `print("Hello, world!")`，最后将立方体作为道具上传。

## 脚本组件 [#the-component]

`CVRLuaClientBehaviour` 组件负责挂载并运行 Lua 脚本。

1. 依次选择 Unity 编辑器中的 *GameObject* > *3D Object* > *Cube*，创建立方体。
2. 选择刚创建的立方体。
3. 单击 Inspector 底部的 *Add Component*，搜索 `cvrlua` 并选择 *CVR Lua Client Behaviour*。

## 脚本创建 [#the-script]

1. 创建用于集中存放脚本的文件夹，例如 `Lua/Hello World`。此步骤可省略。
2. 右键单击文件夹，依次选择 *Create* > *CVR Lua Script*。
3. 将脚本命名为 `helloworld.lua`，再把该文件赋给组件的脚本字段。
4. 用 VSCode 打开项目文件夹（`Assets` 的上一级），然后打开 `helloworld.lua`。如果尚未配置 VSCode，参阅 [Lua 开发环境配置](/lua/getting-started/)。

## 模板结构 [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

模板用到了 Lua 的两项基础特性，即函数和注释。

定义*函数*时，用关键字 `function` 引出函数名，名称中不得包含空格，也不能以数字开头。紧接函数名的括号内可列出零个或多个*参数*，括号后写要执行的*语句*，最后以 `end` 结束函数定义。函数可接收不同类型的值，包括*数字*、*字符串*（文本）和*表*（可表示列表或键值结构），也可*返回*一个值。

以两个连字符（`--`）开头的是*注释*，这部分只供阅读代码时参考，解释器会跳过。

Lua 脚本行为与 Unity 的 `MonoBehaviour` 类似，从 CVR 实例化 avatar、道具或世界对象时开始运行，直至相应对象销毁。脚本启动时，CVR 会调用一次 `Start()`，之后只要组件仍处于活动状态，就会每帧调用 `Update()`。CVR 可调用的完整函数列表见[事件](/lua/api/events/)。

## 消息输出 [#print-the-message]

在 `Start()` 中加入 `print` 调用。

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

在 CVR 中，内置函数 `print` 会将消息写入游戏日志，并在游戏内的脚本控制台中显示这条消息。

如果只传入一个字符串字面量，Lua 允许省略调用时的括号，因此 `print "Hello, world!"` 与上例等效。这类简写称为*语法糖*。

实参按*位置*与形参对应，传入的第一个值对应第一个形参，第二个值对应第二个形参，依此类推。

## 道具上传 [#upload]

给立方体添加 `CVRSpawnable`，再将立方体作为道具上传。在游戏中生成该道具时，游戏日志和脚本控制台都会显示“Hello, world!”。
