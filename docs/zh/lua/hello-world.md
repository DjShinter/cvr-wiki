---
title: "你的第一个 Lua 脚本"
description: "编写第一个 ChilloutVR Lua 脚本，让道具输出 \"Hello, world!\"，顺便了解一些 Lua 基础术语。"
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

你要做一个生成时会输出“Hello, world!”的立方体道具。给立方体添加 `CVRLuaClientBehaviour` 组件，创建一个 CVR Lua Script，在 `Start()` 中调用 `print("Hello, world!")`，最后把立方体作为道具上传。过程中你会用到几个 Lua 基本概念。

## 添加组件

`CVRLuaClientBehaviour` 组件用来挂载并运行脚本。

1. 在 Unity 编辑器中依次选择 *GameObject* > *3D Object* > *Cube*，创建一个立方体。
2. 选中立方体。
3. 点击 Inspector 底部的 *Add Component*，搜索 `cvrlua`，然后选择 *CVR Lua Client Behaviour*。

## 创建脚本

1. 创建一个用来放脚本的文件夹，例如 `Lua/Hello World`。这一步可选，单独存放脚本会更好找。
2. 右键单击文件夹，然后依次选择 *Create* > *CVR Lua Script*。
3. 将脚本命名为 `helloworld.lua`，并将它赋给组件中用来指定脚本的字段。
4. 在 VSCode 中打开项目文件夹（`Assets` 的上一级），再打开 `helloworld.lua`。如果你还没配置 VSCode，请参阅 [Lua 入门](/lua/getting-started/)。

## 模板里有什么

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

模板已经用到了 Lua 的两个基本概念，函数和注释。

定义*函数*时，先写关键字 `function`，再写函数名。函数名不能包含空格，也不能以数字开头。函数名后面的括号里可以列出零个或多个*参数*，接着写要执行的*语句*，最后用 `end` 结束。函数可以接收多种类型的值，例如*数字*、*字符串*（文本）和*表*（用于表示列表或键值结构），也可以*返回*一个值。

两个连字符（`--`）表示*注释*的开头。解释器会跳过注释，它们是给读代码的人看的。

和 Unity 的 `MonoBehaviour` 类似，Lua 行为会在 CVR 实例化你的角色、道具或世界对象时启动，直到该对象被销毁。脚本启动时，CVR 会调用一次 `Start()`。只要组件处于活动状态，CVR 就会每帧调用 `Update()`。[事件](/lua/api/events/)列出了 CVR 可以调用的所有函数。

## 输出消息

在 `Start()` 中调用 `print`。

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` 是内置函数。在 CVR 中，它会把消息写入游戏日志，也会显示在游戏内的脚本控制台中。

只有一个参数且它是字符串字面量时，Lua 允许省略括号，所以 `print "Hello, world!"` 的效果一样。这类简写叫作*语法糖*。

调用时传入的值按*位置*与形参一一对应。第一个值传给第一个形参，第二个值传给第二个形参，以此类推。

## 上传

给立方体添加 `CVRSpawnable`，然后将它作为道具上传。你在游戏里生成这个道具时，游戏日志和脚本控制台都会显示“Hello, world!”。
