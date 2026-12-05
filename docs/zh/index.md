---
title: cvr.wiki
description: 制作 ChilloutVR 内容的非官方参考资料，涵盖 CCK 组件、角色以及 WASM 和 Lua 脚本。
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki 是为 ChilloutVR 创作者编写的非官方参考资料，涵盖角色、道具、世界和脚本。各页内容均根据当前的 CCK（4.0.3）和当前游戏版本核对。你可以按正在制作的内容选择对应栏目。

## 栏目

| 栏目 | 涵盖内容 |
|---------|--------|
| [在 Linux 上使用 ChilloutVR](/linux/) | 使用 Proton 游玩和构建内容时的常见问题，包括视频播放器、yt-dlp 更新后视频无法播放、VR 和 CCK。 |
| [游戏日志](/logs/) | 在哪里找到 `Player.log`、怎么打开以及该看哪些信息，还介绍了 CCK 构建时用到的 Unity 编辑器日志。 |
| [角色](/avatars/) | Animator 参数、手势、覆盖槽位、OSC 面部追踪、参数流以及 Advanced Avatar Settings 同步。 |
| [CCK 组件](/cck/) | 各个 CCK 组件的属性、运行时行为和特殊情况。 |
| [Lua 脚本](/lua/) | MoonSharp Lua 运行时的全局变量、事件、绑定、权限、示例和更新记录。 |
| [WASM 脚本](/wasm/) | 沙盒中的 WASM 运行时，包括 API 参考、示例、UdonSharp 移植示例和验证器。 |

## 资料来源

各页内容均根据正式提供的 CCK 和 WASM CCK 软件包及当前游戏版本核对。需要时，页面会在 `source:` 字段注明所介绍的类，例如 `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`，方便你自行查阅。

本站与 Alpha Blend Interactive 无隶属关系。
