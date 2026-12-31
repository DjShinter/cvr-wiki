---
title: "第一个 Lua 脚本"
description: "编写第一个 ChilloutVR Lua 脚本，让道具输出“Hello, world!”，上传后在游戏中查看输出，并了解 Lua 的基本术语。"
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

本例制作一个在生成时输出“Hello, world!”的立方体道具。给立方体添加 `CVR Lua ClientBehaviour` 组件，新建 CVR Lua Script 并挂载到组件上，在脚本的 `Start()` 中调用 `print("Hello, world!")`，然后将立方体作为道具上传，在游戏中查看消息。本页还会介绍编写脚本所需的 Lua 基本术语。

## 立方体设置 [#set-up-the-cube]

1. 在 Unity 编辑器中依次选择 *GameObject* > *3D Object* > *Cube*，创建立方体。
2. 选中立方体，单击 *Add Component* 并添加 *CVR Spawnable*，将立方体设为道具。
3. 再次单击 *Add Component*，搜索 `Lua` 并选择 *ChilloutVR* 分类下的 *CVR Lua ClientBehaviour*。该组件负责挂载和运行脚本。

组件中有两个区域。Lua Script 区域包含 Run only for Prop's Spawner 开关、Script Asset 字段和脚本文本预览。此开关默认开启，只有生成道具的玩家才会运行脚本。Bound Objects 区域用于列出脚本需要访问的其他对象，本例无需绑定对象。

## 脚本创建 [#create-the-script]

1. 创建存放脚本的文件夹，例如 `Lua/Hello World`。此步骤可省略，单独存放便于管理脚本。
2. 右键单击文件夹，依次选择 *Create* > *CVR Lua Script*。
3. 将文件命名为 `helloworld.lua`，拖入组件的 Script Asset 字段。
4. 在 VSCode 中打开项目文件夹（`Assets` 的上一级），然后打开 `helloworld.lua`。如果尚未配置 VSCode，参阅 [Lua 开发环境配置](/lua/getting-started/)。

## 模板结构 [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

模板中已经用到了 Lua 的两项基础特性：函数和注释。

定义*函数*时，先写关键字 `function` 和函数名（名称不能包含空格，也不能以数字开头），在接下来的括号中列出零个或多个*参数*，然后编写要执行的*语句*，最后以 `end` 结束。函数可以接收多种类型的参数，例如*数字*、*字符串*（文本）和*表*（列表或键值结构），也可以*返回*一个值。

*注释*以两个连字符（`--`）开头。解释器会忽略注释，注释只供阅读代码时参考。

`Start` 和 `Update` 都是*事件*，游戏会自动调用这些具有特定名称的函数。与 Unity 的 `MonoBehaviour` 类似，脚本在游戏加载 avatar、道具或世界对象时启动，并一直存在到该对象被销毁。脚本启动时，游戏会调用一次 `Start()`，随后只要组件处于启用状态，就会每帧调用 `Update()`。游戏可调用的完整函数列表见[事件](/lua/api/events/)。

## 消息输出 [#print-the-message]

在 `Start()` 中加入对 `print` 的调用，并删除空的 `Update()`，因为本例不需要逐帧更新。

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` 是内置函数。在 ChilloutVR 中，该函数会将消息写入脚本日志，可在游戏中查看。

如果唯一的实参是字符串字面量，Lua 允许省略调用时的括号，因此 `print "Hello, world!"` 与上述调用等效。这种简写称为*语法糖*。

实参按*位置*传递，第一个值对应函数的第一个形参，第二个值对应第二个形参，依此类推。

保存文件并切回 Unity。组件的脚本预览会显示新加入的代码行，表明 Unity 已识别修改。

## 上传与测试 [#upload-and-test]

1. 确认游戏已切换到 Steam 的 public-scripting 或 public-nightly 分支，默认分支不运行脚本。
2. 使用 CCK 将立方体作为道具上传。
3. 在游戏中生成该道具。
4. 打开主菜单，查看 Lua 控制台。运行中的脚本按脚本资源名称列出，选择 `helloworld` 即可在日志中看到 `print: Hello, world!`。

游戏的 `Player.log` 中也有这条消息，前面带有 `[Lua]` 前缀以及立方体的路径和名称。

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

`Player.log` 的位置见[游戏日志](/logs/)。

由于 Run only for Prop's Spawner 已开启，只有生成该道具的客户端会运行脚本。即使好友看到了立方体，其客户端也不会运行脚本，日志中不会出现消息。关闭开关后，所有通过内容过滤设置允许该玩家道具脚本运行的客户端都会各自运行脚本副本，并输出消息。默认情况下，其他玩家中只有生成者的好友会运行这份脚本，因为道具的 Scripts 过滤设置会阻止非好友生成的道具上的脚本。

## 为什么没有任何输出？ [#if-nothing-shows-up]

检查组件的 Script Asset 字段是否已设置、预览是否显示所编写的代码，以及游戏是否处于支持脚本的分支。然后在 Lua 控制台中查找是否有以 `Syntax Error:` 开头的条目（在 `Player.log` 中，同样的文本位于 `[Lua] ...:` 前缀之后）。这表示脚本解析失败，任何代码都未执行。以 `Script Runtime Exception (Deferred):` 开头的条目表示脚本已成功解析，但 `Start` 等事件执行时发生了错误，例如调用了拼写错误的函数 `prnt`。消息会指出脚本的路径和行号，脚本会保持停止状态，直到再次生成道具。自己生成的道具上的脚本可以通过内容过滤检查，除非已将道具的 Scripts 过滤设置设为屏蔽所有人。
