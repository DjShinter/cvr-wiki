---
title: cvr.wiki
description: 面向 ChilloutVR 创作者的非官方参考资料，涵盖 CCK 组件、avatar 制作以及 WASM 和 Lua 脚本编写。
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki 是面向 ChilloutVR 创作者的非官方参考资料。无论是制作 avatar、道具和世界，还是编写脚本，都可查阅下方对应的栏目。各页内容均已对照当前版本的 CCK（4.0.3）和游戏核对。

## 栏目 [#sections]

| 栏目 | 内容 |
|---------|--------|
| [ChilloutVR 的 Linux 使用指南](/linux/) | 通过 Proton 游玩及在 Linux 上构建内容时的常见问题与解决方法，涉及视频播放器、yt-dlp 更新后的视频播放故障、VR 和 CCK。 |
| [游戏日志](/logs/) | `Player.log` 的位置、打开方式和排查时应查看的信息，以及 CCK 构建相关的 Unity 编辑器日志。 |
| [avatar](/avatars/) | Animator 参数、手势、覆盖槽位、OSC 面部追踪、参数流和 Advanced Avatar Settings 的同步机制。 |
| [CCK 组件](/cck/) | CCK 中每个组件的属性、运行时行为和边界情况。 |
| [Lua 脚本](/lua/) | MoonSharp Lua 运行时的全局名称、事件、绑定与权限，以及代码示例和更新日志。 |
| [WASM 脚本](/wasm/) | 沙盒化 WASM 运行时的 API 参考、代码示例、UdonSharp 移植示例和验证器。 |

## 资料来源 [#sources]

各页以实际发布的 CCK 和 WASM CCK 软件包以及当前游戏版本为核对依据。需要时，页面会在 `source:` 字段注明所介绍的类，例如 `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`，以便查找对应的类。

本站与 ChilloutVR 的开发公司 Disconeering LLC 及 ChilloutVR Team 均无隶属关系。
