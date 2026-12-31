---
title: "内容限制"
description: "当前游戏版本加载 avatar、道具和世界时强制执行的所有固定上限，包括具体数值及超限后的处理方式。"
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

avatar、道具或世界显示之前，游戏会移除不允许使用的组件，并执行若干固定上限。本页按内容类型列出各项上限，便于在制作前了解限制，避免内容只能在编辑器中正常运行。

本页内容均依据公开版（构建版本 27800784，2026 年 12 月 31 日）核对，脚本启动相关条目依据脚本版（public-scripting，构建版本 27800895）核对。各类内容可以使用哪些组件，另见[允许使用的组件](/cck/allowed-components)。

## 上限的执行方式 [#how-limits-are-applied]

游戏按 Unity 的 `GetComponentsInChildren` 返回的顺序（按层级深度优先）检查内容根对象下的所有组件，包括非活动对象上的组件。未通过检查的组件会被移除，同一 GameObject 上通过 `[RequireComponent]` 依赖该组件的所有组件也会被移除。达到数量上限时，按此顺序保留靠前的组件，移除后续组件，因此位于较深层级或靠后子对象上的音源会消失。

每个客户端都会在生成 avatar 或道具副本时执行数量限制，所有玩家看到的副本均遵循相同的上限。游戏移除组件时不会向玩家显示提示。要确认哪些组件被移除，可在 Experimental 设置的 Content Filter 中开启 Enable Verbose Logging，再查看日志，详见[被移除组件的排查](/cck/allowed-components#finding-out-what-was-removed)。

## Avatar 限制 [#avatars]

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 音源 | 每个 avatar 100 个 | 移除第 101 个及之后的 `AudioSource`。 |
| 音频滤镜 | 每个 avatar 100 个 | 六种 Unity 音频滤镜组件与 `SteamAudioSource` 合并计数，超出的组件会被移除。 |
| 活动的指针和触发器 | 本地 avatar 256 个，其他玩家的 avatar 64 个 | 取消注册该 avatar 上最早注册的条目以腾出空间。详见[指针与触发器](#pointers-and-triggers)。 |
| 摄像机 | 必须有 Target Texture | 移除未指定目标纹理的摄像机。Depth 限制在 1 到 99。 |
| `RectTransform` | 不允许 | 过滤器通过销毁整个 GameObject 移除不允许的变换组件，因此子对象也会一并删除。 |
| 层 | 由游戏指定 | 本地 avatar 上的所有对象移到第 8 层（PlayerLocal），其他玩家 avatar 上的所有对象移到第 10 层（PlayerNetwork）。 |
| 标签 | 重置 | 每个 GameObject 都设为 `Untagged`。 |
| 渲染器排序 | 默认排序层，排序顺序最大为 1 | 重置 `sortingLayerID`，将 `sortingOrder` 限制在 1 以内。 |
| 非触发器碰撞体 | 本地 avatar 上位于髋部骨骼下的碰撞体 | 移除。保留的碰撞体如果没有 `Rigidbody`，会添加一个运动学刚体。本地 avatar 的触发器碰撞体不受此规则影响。 |
| 粒子碰撞 | 不会与第 2 层（Ignore Raycast）发生碰撞 | 从 `collidesWith` 中清除该层，并将 `colliderForce` 限制在 1,000,000 以内。 |
| 脚本启动 | 30 秒 | 在脚本版中，avatar 上的 Lua 和 WASM 脚本必须在 30 秒内完成初始化，否则该客户端无法加载 avatar，日志会显示 `Async tasks of ... did not finish in 30 seconds`。观看者此时会看到红色全息影像形式的备用形象，佩戴者的名牌上显示 Failed to load。如果在佩戴者自己的客户端上加载失败，佩戴者也会使用红色备用形象。Lua 脚本在初始化时抛出异常也会导致 avatar 加载失败。WASM 初始化出错时只会记录日志，avatar 仍会加载，但其中的 WASM 脚本会停止运行。 |
| 同步参数 | 3200 位 | 超出同步预算的参数仅在本地生效，且不会出现警告。详见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。 |

仅允许在本地 avatar 上使用的组件（如 [FPR Exclusion](/cck/components/fpr-exclusion) 和 [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)）会从其他玩家看到的副本中移除。

## 道具限制 [#props]

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 音源 | 每个道具 100 个 | 移除超出上限的 `AudioSource` 组件。 |
| 音频滤镜 | 每个道具 100 个 | 与 avatar 的计数方式相同。 |
| 视频播放器 | 每个道具 1 个 | 只保留第一个 [CVR Video Player](/cck/components/cvr-video-player)。 |
| 活动的指针和触发器 | 每个道具 64 个 | 取消注册该道具上最早注册的条目。 |
| 画布 | 仅允许 World Space | 使用 Screen Space Overlay 或 Screen Space Camera 模式的 `Canvas` 会连同所在 GameObject 及其子对象一并删除。 |
| 摄像机 | 必须有 Target Texture | 移除未指定目标纹理的摄像机。Depth 限制在 1 到 99。 |
| 层 | 0、1、2、4、5、6、7、11 和 12 | 其他层一律改为第 0 层（Default）。 |
| 标签 | 重置 | 每个 GameObject 都设为 `Untagged`。 |
| 渲染器排序 | 默认排序层，排序顺序最大为 1 | 与 avatar 相同。 |
| 嵌套内容根对象 | 不允许 | 根对象上的 [CVR Spawnable](/cck/components/cvr-spawnable) 代表道具本身，道具内部额外的 `CVRSpawnable` 或 `CVRAvatar` 会被移除。 |
| [CVR Interactable](/cck/components/cvr-interactable) | 仅允许道具触发器 | 移除允许在道具上使用的触发器列表之外的触发器，将所有操作改为 Local Not Networked，并移除 Spawn Object 操作。 |
| 仅本地运行的 Lua 脚本 | 仅限生成者 | 开启 Local Only 的 [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) 会从除道具生成者以外的所有玩家的副本中移除。 |
| 粒子碰撞 | 与 avatar 相同 | 清除第 2 层，并将 `colliderForce` 限制在 1,000,000 以内。 |
| 脚本启动 | 30 秒 | 与 avatar 遵循同样的规则，每个客户端分别检查。如果在生成者自己的客户端上出错，HUD 会显示 Prop Failed to Load，原因是 Async Error，道具会从所有客户端上删除。如果在其他玩家的客户端上出错，道具只会在该客户端上无法显示，任何玩家都不会收到提示。将 Quick Menu 中的道具列表设为显示所有已知道具（而非仅显示已生成的道具）后，列表会将其标记为 `Prop failed to load`。 |
| 同步值和子对象同步 | 160 字节，每个列表最多 160 项 | 先计算同步值所占的空间，再计算子对象同步条目。从第一个无法纳入预算的条目开始，后续所有条目都不会同步，日志会显示 `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync`（或子对象同步条目对应的消息）。列表超过 160 项时，整个列表都会被舍弃。详见 [CVR Spawnable](/cck/components/cvr-spawnable)。 |

允许使用的层包括 Default (0)、TransparentFX (1)、Ignore Raycast (2)、Water (4)、UI (5)、PassPlayer (6)、BlockPlayer (7)、MirrorReflection (11) 和 CameraOnly (12)。

## 世界限制 [#worlds]

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 音源、音频滤镜、视频播放器 | 无上限 | 世界的规则配置不限制这些组件的数量。 |
| 活动的指针和触发器 | 4096 个名额中的剩余数量 | 世界没有独立的内容上限，与所有 avatar 和道具共用场景总额度。 |
| 保留层 | 9、13、14 和 15 | PlayerClone（9）、两个保留的 CVR 层（13、14）及 UIInternal（15）上的对象会移到第 0 层。`Terrain` 上的树预制件也按相同方式处理。 |
| 标签 | 重置 | 每个 GameObject 都设为 `Untagged`。 |
| 摄像机 | Depth 为 1 到 99 | 限制 Depth 的取值范围。没有 Target Texture 的摄像机会保留，但会被禁用。 |
| `CVRWorld` | 必须恰好有一个 | 场景中没有 [CVR World](/cck/components/cvr-world) 时，世界加载失败，日志会显示 `The world scene has no CVRWorld!`。 |
| [Game Instance Controller](/cck/components/game-instance-controller) | 每个世界 5 个，每个控制器 16 支队伍 | 队伍数超过 16 的控制器会在世界加载时被移除。已注册 5 个控制器后，游戏会忽略其余控制器，并记录 `Ignoring game instance controller <id>, the world already has 5`。 |
| LOD 偏差 | 60 度视野角下为 2 | 每次加载世界时，按 `2 * tan(fov / 2) / tan(30)` 设置，根据活动摄像机的视野角调整。 |
| 下载大小和解压后大小 | 不适用 | 观看者设置的大小限制仅适用于 avatar 和道具。 |

## 单次音效 [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) 和 [Gun Controller](/cck/components/gun-controller) 以单次音效的方式播放音频片段。游戏按内容类型限制所有已加载内容中同时播放的这类音效数量。

| 内容类型 | 同时播放的音效数量 |
|----------|----------------|
| avatar | 10 |
| 道具 | 25 |
| 世界 | 50 |

某类内容的名额用尽时，游戏会检查同类内容中是否有其他 avatar、道具或世界占用的单次音效名额比本次发出请求的内容在新增一个音效后占用的名额还多。如果有，游戏就会停止其中占用名额最多的内容最早播放的音效，并播放新音效，否则直接舍弃新音效。因声速延迟而尚未开始播放的音效也占用名额。音效停止播放时，或从预定播放时间起经过音频片段时长除以音高绝对值（最低按 0.1 计算）再加 1 秒的时间后，名额就会释放，以先满足的条件为准。销毁发起播放的粒子音效组件或枪械也会停止该音效。

这样，单个 avatar 无法长期独占全部名额，但每个客户端仍最多同时播放 10 个 avatar 单次音效，由所有已加载的 avatar 共享。尽量缩短单次音效的音频片段，避免在同一时刻大量触发，否则部分音效会被中途切断或完全听不到。

## 指针与触发器 [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) 和触发器组件已不再使用 Unity 碰撞体。游戏通过自身的接触检测系统管理每个已启用的指针和触发器，该系统的容量固定。

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 场景中的接触条目 | 4096 | 场景容量耗尽后，新启用的指针和触发器将无法注册。 |
| 本地 avatar | 256 | 启用新条目时，取消注册该 avatar 上最早注册的接触条目。 |
| 其他玩家的 avatar | 每个 64 | 按相同方式取消注册。 |
| 每个道具 | 64 | 按相同方式取消注册。 |
| 世界 | 无独立上限 | 仅受 4096 个场景总额度限制。 |
| 游戏为玩家添加的指针 | 不计入单个 avatar 的上限 | 自动添加的 Head、Hand、Finger、Foot、Torso 和 Mouth 指针归属玩家，不占用 avatar 的 256 或 64 个名额，但计入场景的 4096 个名额。 |
| 每个触发器的类型数 | 16 | 只使用触发器允许类型列表中的前 16 项。如果触发器指定了允许指针列表，则改用该列表，同样只取前 16 项。 |
| 粒子指针 | 各占 2 个接触名额 | Particle System 上的指针同时最多使用 2 个粒子与触发器接触。每次粒子系统的 Enter 触发事件最多取 2 个粒子，在各粒子的位置放置一个球体，其大小为粒子大小乘以 Trigger 模块的 Radius Scale，并保持该球体活动 10 帧。 |
| 重叠检测数量 | 每帧 512 对 | 游戏每帧最多检查整个场景中的 512 对指针与触发器的重叠情况。已经处于接触状态的配对保留名额，超出上限的新配对在该帧无法检出。 |

只有已启用的接触条目才计入上限。指针因超限被取消注册后，只有先禁用再重新启用其 GameObject 或组件，才能再次注册。比较标签时统一使用小写，因此 `Hand` 与 `hand` 匹配。

## 渲染和纹理 [#rendering-and-textures]

| 设置 | 值 | 效果 |
|---------|-------|--------|
| 蒙皮权重 | 每个顶点 4 根骨骼 | 游戏自带的两个画质等级 Low PC 和 High PC 均使用四个蒙皮权重，第五个及之后的权重会被舍弃。 |
| Mipmap 流式加载 | 默认开启 | 纹理预算为显卡显存的 80%，单位为 MB。如果计算结果低于 2048 MB，则关闭流式加载。玩家可在实验性设置中关闭此功能。 |
| Mipmap 层级降低 | 最多 2 级 | 游戏的画质设置允许流式加载系统将纹理最多降低两个 mip 层级。 |
| 名牌渲染队列 | 3010 | 名牌文字、指示牌和聊天气泡均按队列 3010 渲染。渲染队列更高的材质会在其后绘制，可能将其遮挡。 |
| 摄像机深度 | 1 到 99 | 适用于所有内容类型中的摄像机。 |

Mipmap 流式加载仅对导入时开启了 Streaming Mipmaps 的纹理生效。蒙皮权重及 mipmap 层级降低幅度由游戏的画质设置决定，脚本不参与设置。

## 玩家缩放和世界边界 [#player-scaling-and-world-bounds]

| 限制项目 | 数值 | 超限时的处理 |
|-------|-------|----------------------|
| 玩家自行设置的 avatar 高度 | 0.2 米到 5 米 | 手势和菜单缩放限制在此范围内。 |
| 其他来源设置的 avatar 高度 | 0.01 米到 10,000 米 | 通过 OSC 及游戏本身设置的高度限制在此范围内。 |
| 与世界原点的距离 | 50,000 米 | 游戏会拒绝终点超出边界的传送或移动，尝试坐在边界外的座位上不会生效，已经处于边界外的玩家则会重生。 |

重生高度属于另一项检查，详见 [CVR World](/cck/components/cvr-world)。

## 观看者设置的限制 [#limits-viewers-set]

某些移除规则取决于观看者的设置。每位玩家的内容过滤设置分别针对好友和其他玩家，决定是否移除 avatar 和道具上的音频、音频滤镜、远距离音频、粒子、摄像机、灯光、碰撞体、动态骨骼、脚本或自定义着色器等类别。各组件所属的类别见[允许使用的组件](/cck/allowed-components)。远距离音频类别不会移除组件，而会将 avatar 和道具的音频标记为近距离音频，详见[内容过滤](/cck/content-filtering#audio)。

每位玩家还可以分别为 avatar 和道具设置两项大小限制：下载大小（默认 200 MB）和解压后大小（默认 500 MB）。下载大小指文件大小，解压后大小指 ChilloutVR 服务器为上传内容报告的数值，2026.6.0 版本发行说明将其称为预计内存占用量。游戏先检查下载大小。未报告解压后大小的上传内容始终通过第二项检查，设为 0 表示不限制大小。曾在旧版单项大小设置（Max Avatar Size 或 Max Prop Size）中选择过上限的玩家会保留该数值作为下载大小上限。其他玩家的下载大小上限初始值为 200 MB，所有玩家的解压后大小上限初始值均为 500 MB。

部分内容会跳过这些限制。玩家自己的 avatar（包括 Build & Test avatar）不会按本人的上限检查。玩家通过个人屏蔽设置强制显示的 avatar 或道具也不受限制。世界完全不受大小限制。

如果 avatar 超出某位观看者的任一上限，该观看者的客户端便不会下载它。如果 avatar 配有 [Lookalike](/avatars/lookalikes)，且观看者设置为显示该玩家的 Lookalike，就会看到此替代形象，否则会看到备用形象。佩戴者的名牌状态显示 Download size 或 Decompressed size。要确认具体触发了哪一项限制，可在观看者的日志中搜索 `Blocked download for <avatar id> - MaxDownloadSize`（或 `MaxDecompressedSize`）。

超出某位观看者上限的道具不会在其客户端上生成。将 Quick Menu 中的道具列表设为显示所有已知道具（而非仅显示已生成的道具）后，列表会将其标记为 `Prop was filtered: Blocked by Download Size`（或 `Blocked by Decompressed Size`）。只要启用了本地道具过滤（`PlayerLocalPropFiltering`，默认开启），玩家生成的道具也会受到本人的大小限制。此时生成请求会附带该玩家的道具大小上限，超出任一上限的道具都会被拒绝生成，HUD 显示 Prop spawn refused，原因是 "Over your max download size" 或 "Over your max decompressed size"。如果仍收到超限的自有道具，游戏会将其移除，HUD 显示 Your prop was removed，原因是 Blocked by Download Size 或 Blocked by Decompressed Size。关闭该设置后，玩家自己的道具不受这两项大小限制。

实验性选项 Advanced Safety（默认关闭，除非玩家主动为好友开启，否则好友不受此选项限制）对 avatar 和道具施加额外上限。默认值如下。

| Advanced Safety 限制项目 | 默认值 |
|-----------------------|---------|
| 变换组件 | 3000 |
| 层级深度 | 50 |
| 音源 | 128 |
| 刚体 | 32 |
| 约束 | 512 |
| 碰撞体 | 256 |
| Animator | 64 |
| 灯光（不含 Not Important 灯光） | 2 |
| 粒子 | 1,000,000 |
| 粒子带 | 10,000 |
| 网格 | 100 |
| 多边形 | 2,000,000 |
| 投影器 | 20 |

开启 Advanced Safety 后，游戏还将粒子爆发数限制为 10,000，粒子碰撞形状数限制为 256，网格粒子的多边形数限制为 100,000，材质数限制为 750，弹簧关节数值限制为 512,000。游戏优先保留活动且层级较浅的对象上的组件，移除其余组件。

## 旧版发行说明中的限制 [#limits-from-older-release-notes]

早期版本公告中的部分限制已不适用于当前版本。例如 2025r181 中每个 avatar 和每个道具最多 1000 个渲染器的限制已取消，当前游戏版本仅通过上述可选的 Advanced Safety 上限限制渲染器。2022r170 中针对道具的 RectMask2D 规则（每个道具最多一个，且其下最多有 250 个渲染器）也已取消，`RectMask2D` 可直接用于道具和世界。2026r181 公布的 avatar 指针上限 256 仅适用于本地 avatar，其他玩家的 avatar 上限为 64。

## 相关内容 [#related]

可保留的组件见[允许使用的组件](/cck/allowed-components)，玩家的过滤设置见[内容过滤](/cck/content-filtering)，脚本预算见 [WASM 限制](/wasm/limits)。
