---
title: "Lua 脚本示例"
description: "适用于 ChilloutVR Lua 的完整脚本示例，包含各自适用的内容类型、设置方法和测试步骤。"
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

每个示例都提供用于 `CVR Lua ClientBehaviour` 的完整脚本，并说明所需设置及测试时应观察的现象。各示例均针对特定的内容类型编写，因为脚本可执行的操作取决于它位于 avatar、道具还是世界上（原因见[上下文与权限](/lua/api/context-and-permissions/)）。将示例用于其他内容类型前，先查阅相关说明。

| 示例 | 内容类型 | 用途 |
|---------|---------|--------------|
| [趣味立方体](/lua/examples/funny-cube/) | 道具 | 让道具绕随机选定的轴旋转并移动。 |
| [主世界实例中的 GameObject 禁用示例](/lua/examples/instances-disable-go-in-home/) | 任意 | 在本地玩家的主世界实例中隐藏对象。 |
| [水中传送](/lua/examples/player-teleport-away-from-water/) | 世界 | 玩家完全浸没在水中时将其传送离开。 |
| [双手竖拇指弹射](/lua/examples/player-thumbs-up-launch/) | 世界 | 玩家双手竖起拇指时将其向上弹射。 |
| [视点射线检测](/lua/examples/viewpoint-raycast/) | avatar | 从佩戴者的视点进行射线检测。 |
| [玩家个人资料图片与 avatar 图片](/lua/examples/player-profile-picture/) | 任意 | 在两个平面上分别显示本地玩家的个人资料图片和 avatar 图片。 |
| [持久化存储](/lua/examples/persistence/) | 世界 | 在玩家的电脑上保存和加载设置与进度。 |
| [运行时生成网格（摇晃的立方体）](/lua/examples/runtime-mesh-gen/) | 世界 | 通过代码生成网格并驱动其动画。 |
| [向脚本发送自定义事件](/lua/examples/sending-events-to-a-script/) | 任意 | 调用另一个脚本中的函数。 |

测试任一示例时，先通过 CCK 上传内容，再在 public-scripting 或 public-nightly 分支的游戏中加载。脚本的 `print` 输出及错误会出现在主菜单的 Lua 控制台和 `Player.log` 中。因错误停止的脚本会一直处于停止状态，直到重新生成道具、重新加载 avatar 或重新加入世界。
