---
title: "内容限制"
description: "当前游戏版本在加载 avatar、道具和世界时强制执行的各项上限、具体数值以及超限后的处理方式。"
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

avatar、道具或世界显示之前，游戏会通过内容过滤器移除不允许的组件，并执行若干固定上限。制作各类内容时，可按本页的限制检查配置，避免出现只在编辑器中正常工作的情况。

本页内容依据稳定版 2026.4.0（public，构建版本 27217636）和对应的脚本版（public-scripting，构建版本 27217775）核对。各类内容可使用的组件见[允许使用的组件](/cck/allowed-components)。

## 过滤器执行上限的方式 [#how-the-filter-applies-limits]

过滤器（`ABI_RC.Core.Util.ContentFiltering.ContentFilter`）按 Unity 的 `GetComponentsInChildren` 顺序遍历内容根节点下的所有组件，包括非活动对象上的组件。未通过检查的组件会被销毁，同一 GameObject 上通过 `[RequireComponent]` 依赖它的组件也会被销毁。达到数量上限时，按遍历顺序保留靠前的组件，移除后续组件，因此位于较深层级或靠后子对象上的音源更容易被移除。

avatar 和道具会接受两次过滤，第一次在准备资源包中的预制体时，第二次在生成每个副本时。世界则在场景加载时一次完成两轮过滤。副本处理工作（材质实例化和数量检查）分摊到多帧，当时加载的所有内容共享每帧 3 毫秒的预算。在实验性设置中开启内容过滤详细日志后，游戏会记录每个被销毁的组件及其原因，可用来尽快查明组件为何在游戏中消失。

## Avatar 限制 [#avatars]

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 音源 | 每个 avatar 100 个 | 移除第 101 个及之后的 `AudioSource`。 |
| 音频滤镜 | 每个 avatar 100 个 | 六种 Unity 音频滤镜组件和 `SteamAudioSource` 合并计数，移除超出的组件。 |
| 活动的指针和触发器 | 本地玩家自己的 avatar 为 256 个，其他玩家的 avatar 为 64 个 | 取消注册该 avatar 上最早注册的条目以腾出空间。详见[指针与触发器](#pointers-and-triggers)。 |
| 摄像机 | 必须有 Target Texture | 移除未指定目标纹理的摄像机，深度限制在 1 到 99。 |
| `RectTransform` | 不允许 | 过滤器通过销毁整个 GameObject 移除不允许的变换组件，因此子对象也会被删除。 |
| 层 | 由游戏指定 | 本地玩家 avatar 的所有对象移到第 8 层（PlayerLocal），其他玩家 avatar 的对象移到第 10 层（PlayerNetwork）。 |
| 标签 | 重置 | 每个 GameObject 均设为 `Untagged`。 |
| 渲染器排序 | 默认排序层，顺序最大为 1 | 重置 `sortingLayerID`，将 `sortingOrder` 限制在 1 以内。 |
| 非触发碰撞体 | 本地玩家自己的 avatar 上位于髋部骨骼下的碰撞体 | 移除。保留的碰撞体如果没有 `Rigidbody`，会获得一个运动学刚体。本地玩家自己 avatar 上的触发碰撞体不受此规则影响。 |
| 粒子碰撞 | 不会命中第 2 层（Ignore Raycast） | 从 `collidesWith` 中清除该层，并将 `colliderForce` 限制在 1,000,000 以内。 |
| 脚本启动 | 30 秒 | 在脚本版中，avatar 上的 Lua 脚本必须在 `ContentLoadMeta.TaskTimeoutSeconds` 内完成启动，否则 avatar 会以「Async Error」加载失败。 |

仅允许用于本地 avatar 的组件，例如 [FPR Exclusion](/cck/components/fpr-exclusion) 和 [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)，会从其他玩家看到的副本中移除。

## 道具限制 [#props]

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 音源 | 每个道具 100 个 | 移除之后的 `AudioSource` 组件。 |
| 音频滤镜 | 每个道具 100 个 | 与 avatar 上的计数方式相同。 |
| 视频播放器 | 每个道具 1 个 | 只保留第一个 [CVR Video Player](/cck/components/cvr-video-player)。 |
| 活动的指针和触发器 | 每个道具 64 个 | 取消注册该道具上最早注册的条目。 |
| 画布 | 仅允许 World Space | 采用 Screen Space Overlay 或 Screen Space Camera 模式的 `Canvas` 会连同其 GameObject 和子对象一并删除。 |
| 摄像机 | 必须有 Target Texture | 移除未指定目标纹理的摄像机，深度限制在 1 到 99。 |
| 层 | 0、1、2、4、5、6、7、11 和 12 | 其他层均改为第 0 层（Default）。 |
| 标签 | 重置 | 每个 GameObject 均设为 `Untagged`。 |
| 渲染器排序 | 默认排序层，顺序最大为 1 | 与 avatar 相同。 |
| 嵌套内容根组件 | 不允许 | 根部的 [CVR Spawnable](/cck/components/cvr-spawnable) 代表道具本身，内部额外的 `CVRSpawnable` 或 `CVRAvatar` 会被移除。 |
| [CVR Interactable](/cck/components/cvr-interactable) | 仅允许道具触发器 | 移除道具列表之外的触发器，将所有操作改为 Local Not Networked，并移除 Spawn Object 操作。 |
| 仅本地运行的 Lua 脚本 | 仅生成者 | 启用了 Local Only 的 `CVRLuaClientBehaviour` 会从除道具生成者外的所有客户端上移除。 |
| 粒子碰撞 | 与 avatar 相同 | 清除第 2 层，并将 `colliderForce` 限制在 1,000,000 以内。 |
| 脚本启动 | 30 秒 | 与 avatar 相同，道具会以「Async Error」加载失败。 |

允许使用的层为 Default（0）、TransparentFX（1）、Ignore Raycast（2）、Water（4）、UI（5）、PassPlayer（6）、BlockPlayer（7）、MirrorReflection（11）和 CameraOnly（12）。

## 世界限制 [#worlds]

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 音源、音频滤镜、视频播放器 | 无上限 | 世界的规则配置没有设置数量上限。 |
| 活动的指针和触发器 | 4096 个场景名额中的剩余数量 | 世界没有独立上限，与所有 avatar 和道具共用场景总额度。 |
| 保留层 | 9、13、14 和 15 | PlayerClone（9）、两个保留的 CVR 层（13、14）和 UIInternal（15）上的对象会移到第 0 层。`Terrain` 上的树预制体也按相同方式处理。 |
| 标签 | 重置 | 每个 GameObject 均设为 `Untagged`。 |
| 摄像机 | 深度为 1 到 99 | 限制深度。未指定 Target Texture 的摄像机会保留，但会被禁用。 |
| `CVRWorld` | 必须恰好有一个 | 场景没有 [CVR World](/cck/components/cvr-world) 时，加载失败。 |
| LOD 偏差 | 60 度视野下为 2 | 每次加载世界时，根据活动摄像机的视野角按 `2 * tan(fov / 2) / tan(30)` 设置。 |

## 指针与触发器 [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) 和触发器组件已不再使用 Unity 碰撞体。每个组件在 `NAK.Contacts.ContactManager` 中转换为接触发送器或接收器，其固定容量由 `NAK.Contacts.ContactLimits` 定义。

| 限制项目 | 数值或条件 | 超限时的处理 |
|-------|-------|----------------------|
| 场景中的接触发送器和接收器 | 4096 | 场景容量耗尽后，新启用的指针和触发器无法注册。 |
| 本地玩家自己的 avatar | 256 | 新条目启用时，取消注册该 avatar 上最早注册的接触条目。 |
| 其他玩家的 avatar | 每个 64 | 按相同方式取消注册。 |
| 每个道具 | 64 | 按相同方式取消注册。 |
| 世界 | 无独立上限 | 仅受 4096 个场景总额度限制。 |
| 游戏为玩家添加的指针 | 不计入单个 avatar 上限 | 自动生成的 Head、Hand、Finger、Foot、Torso 和 Mouth 指针归属玩家，因此不占用 avatar 的 256 或 64 个名额，但计入场景的 4096 个。 |
| 每个触发器的类型数 | 16 | 只使用允许类型列表中的前 16 项。如果触发器指定了允许指针列表，则改用该列表，同样只取前 16 项。 |
| 粒子指针 | 各占 2 个接触名额 | Particle System 上的指针使用两个球形发送器。每次触发事件最多接收 2 个进入的粒子，每个发送器保持活动 10 帧。 |
| 新碰撞配对 | 每帧 512 对 | 超出 512 对的配对不会在该帧收集。 |

只有已启用的接触条目计入上限。被取消注册的指针，需停用后重新启用其 GameObject 或组件才会再次注册。标签转换成小写后比较，因此 `Hand` 与 `hand` 匹配。

## 渲染和纹理 [#rendering-and-textures]

| 设置 | 值 | 效果 |
|---------|-------|--------|
| 蒙皮权重 | 每个顶点 4 根骨骼 | 游戏提供的两个画质等级 Low PC 和 High PC 均使用四个蒙皮权重，超出第四个的权重会丢弃。 |
| Mipmap 流式加载 | 默认开启 | 纹理预算为显卡显存的 80%，单位为 MB。若低于 2048 MB，则关闭流式加载。玩家也可在实验性设置中关闭此项。 |
| Mipmap 层级降低 | 最多 2 级 | 游戏的画质设置允许流式加载系统最多将纹理降低两个 mip 层级。 |
| 名牌渲染队列 | 3010 | 名牌文字、指示牌和聊天气泡按队列 3010 渲染。较高队列的材质稍后绘制，可能遮挡它们。 |
| 摄像机深度 | 1 到 99 | 适用于所有内容类型的摄像机。 |

Mipmap 流式加载只影响导入时启用了 Streaming Mipmaps 的纹理。蒙皮权重和 Mipmap 层级降低由游戏的画质设置决定，无需脚本设置。

## 玩家缩放和世界边界 [#player-scaling-and-world-bounds]

| 限制项目 | 数值 | 超限时的处理 |
|-------|-------|----------------------|
| 玩家自行设置的 avatar 高度 | 0.2 米到 5 米 | 手势和菜单缩放的范围由 `UniversalScaling.UserMinHeight` 和 `UserMaxHeight` 限制。 |
| 其他来源设置的 avatar 高度 | 0.01 米到 10,000 米 | 由 `AbsoluteMinHeight` 和 `AbsoluteMaxHeight` 限制，适用于通过 OSC 和游戏本身设置的高度。 |
| 与世界原点的距离 | 50,000 米 | 由 `CVRTools.MaxWorldBounds` 限制。游戏会拒绝目标位置超出边界的传送或移动。坐上边界外的座位，或玩家最终处于边界外时，玩家会重生。 |

重生高度是另一项检查，详见 [CVR World](/cck/components/cvr-world)。

## 观看者设置的限制 [#limits-viewers-set]

部分移除操作取决于观看者的设置。每位玩家可在内容过滤器中分别为好友和其他玩家设置是否移除 avatar 和道具中的音频、音频滤镜、远距离音频、粒子、摄像机、灯光、碰撞体、动态骨骼、脚本或自定义着色器等类别。各组件的类别见[允许使用的组件](/cck/allowed-components)。远距离音频指 Spatial Blend 小于 1 的音源。

玩家也可以设置最大下载大小。该限制仅适用于其他玩家的 avatar，默认关闭（0）。超出大小的 avatar 会显示为「Blocked by Max Size」。

实验性 Advanced Safety 选项会额外限制 avatar 和道具，默认关闭。启用后默认跳过好友，除非玩家也启用了对好友的限制。默认上限如下。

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

开启 Advanced Safety 后，游戏还将粒子爆发数限制为 10,000、粒子碰撞形状数限制为 256、网格粒子多边形数限制为 100,000、材质数限制为 750，弹簧关节数值限制为 512,000。游戏优先保留活动对象及层级较浅对象上的组件，并移除其余超限组件。

## 旧版发行说明中的限制 [#limits-from-older-release-notes]

早期发布的部分限制在当前版本已不存在。2025r181 中单个 avatar 和单个道具 1000 个渲染器的上限已取消，加载和过滤代码不再统计渲染器数量。2022r170 对道具的 RectMask2D 限制也已取消，原限制为每个道具一个且下方最多 250 个渲染器。现在道具和世界均可使用 `RectMask2D`。2026r181 公布的 256 个指针上限仅适用于本地玩家自己的 avatar，其他玩家的 avatar 上限为 64 个。

## 相关内容 [#related]

相关实现位于 `Assembly-CSharp.dll`，包括 `ABI_RC.Core.Util.ContentFiltering.ContentFilter`、`ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`、`ABI_RC.Core.Util.ContentFiltering.ContentProfiles`、`ABI_RC.Core.Util.ContentFiltering.ContentPermissions`、`ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`、`ABI_RC.Systems.ContentLoading.ContentLoadMeta`、`NAK.Contacts.ContactManager`、`NAK.Contacts.ContactLimits`、`ABI_RC.Systems.AvatarScaling.UniversalScaling` 和 `ABI_RC.Core.CVRTools`。可保留的组件见[允许使用的组件](/cck/allowed-components)，脚本预算见 [WASM 限制](/wasm/limits)。
