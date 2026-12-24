---
title: "测试与性能工具"
description: "在游戏内测试和优化内容的工具，包括 Shader Performance Viewer、非 SPI 警告、MockHMD、运行时 Gizmo、本地测试内容、离线道具及常用启动选项。"
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR 提供多种工具，可在游戏中检查仅靠 Unity 编辑器难以确认的内容效果。本页说明这些工具的位置、显示的信息以及测试期间其他玩家看到的内容。

大多数渲染工具位于 Quick Menu 的 Toolbox 标签页下的 Developer Tools 分类，包括 Toggle MockHMD、Force Multi-Pass 和 Shader Performance Viewer 页面。

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer 将着色器开销以热图叠加在画面上，支持桌面模式和 VR。打开 Quick Menu，选择 Toolbox，再进入 Developer Tools 下的 Shader Performance Viewer 页面。通过页面顶部的开关启用或关闭。

启用或关闭查看器都会重新加载当前世界，每次按下开关后会锁定 5 秒。每次会话首次开启时，游戏会在加载世界前预热所有着色器，因此首次重载可能明显更慢。日志以 `Shader warmup completed in` 开头的行记录了耗时。

查看器提供四种视图，同一时间只能启用一种，当前视图的按钮会变灰。默认为 Instructions。

| 视图 | 每个像素显示的内容 | 默认热图范围 |
| --- | --- | --- |
| Instruction Visualizer | 对该像素执行的着色器指令总数，由涉及该像素的所有绘制累加得出。 | 8192 |
| Texture Fetch Visualizer | 着色器对该像素执行的纹理采样操作数。 | 256 |
| Overdraw Visualizer | 该像素被写入的次数。 | 128 |
| Surface Instruction Visualizer | 只显示最后一次写入该像素的绘制所执行的指令数，用于查看可见表面着色器自身的开销。 | 2048 |

Heatmap Range 滑动条用于设定热图上限。滑动条按指数计算，范围为 `2^(16 × slider)`，最低设定对应 16，最高对应 65536。滑动条上方显示当前数值，超出范围的像素以青色显示。切换视图时，滑动条会恢复为上表中对应的默认值。

可按以下顺序检查典型的渲染开销。

1. 加载 avatar 或世界，站在通常用于观察内容的位置。
2. 启用查看器并等待世界重新加载。
3. 先用 Surface Instruction 视图找出开销最高的单个材质，再切换到 Instructions 查看多层透明效果的累计开销。
4. 用 Overdraw 检查粒子、发片、毛发壳层和重叠的透明平面，这些通常会导致同一像素被反复写入。
5. 关闭查看器以结束检查，世界会再次重新加载。

## 不支持单通道实例化的内容 [#content-without-single-pass-instanced-support]

游戏在 VR 中采用单通道实例化（SPI）立体渲染。切换到此模式之前构建的旧内容可能在 VR 中显示异常，例如只显示在一只眼中。API 为每次上传保存兼容性版本（`ABI_RC.Core.Networking.API.Responses.CompatibilityVersions` 中的 `NotSpi`、`ShouldBeSpi` 或 `Unity2022`），游戏对标记为 `NotSpi` 的内容发出警告并采用兼容措施。警告依据上传标志，不检查单个着色器。

| 位置或情况 | 行为 |
| --- | --- |
| Avatar 和道具详情页 | 页面会接收上传内容的 `NotSpi` 标记，因此菜单可在佩戴或生成之前发出警告。 |
| 世界详情 | 世界数据携带相同的标记。 |
| 在 `NotSpi` 世界中切换到 VR | 「NonSpi World Detected」对话框会提示游戏将采用较慢的多通道渲染，且在该世界不替换 avatar 或道具的着色器。 |
| VR 中的 `NotSpi` 世界 | 游戏采用手动多通道渲染作为兼容方案。 |
| 在 SPI 世界的 VR 模式使用 `NotSpi` avatar 或道具 | 游戏会尽可能替换其中的着色器。日志用 [游戏日志](/logs/) 中说明的 `AF0010` 资源过滤行标记此处理。 |
| 桌面模式 | 不采用兼容措施。 |

动画切换的材质与对象初始材质采用相同的着色器过滤规则，因此通过动画换入的材质也会被替换。

Developer Tools 中的 Force Multi-Pass 开关可让所有世界都采用手动多通道渲染，如同进入了 `NotSpi` 世界。此功能只在 VR 中生效，会使渲染工作量翻倍，首次开启时游戏会要求确认。可用它对比开启和关闭兼容渲染时的外观。

## MockHMD [#mockhmd]

MockHMD 在桌面模式模拟包含左右眼的 VR 立体渲染，无需佩戴头显即可检查着色器在立体渲染中的表现。在 Developer Tools 中点击 Toggle MockHMD 后，游戏会要求确认。如果当时处于 VR，切换会退出 VR，因此还会再次确认。再次点击该按钮即可返回普通桌面模式。

MockHMD 启用期间，游戏仍将本地玩家视为桌面玩家，操作和菜单均按桌面模式运行。此模式不会执行上一节所述的非 SPI 兼容措施，因此可以看到内容自身着色器在立体渲染中的实际效果，其他制作者的旧内容也可能因此显示异常。

也可以通过启动选项 `--xrloader=mockhmd` 直接进入 MockHMD。WASM 脚本可通过 `CVRCameraRenderingMode.MockHMD` 识别此摄像机渲染模式，详见 [CVR Camera](/wasm/api/cvr-camera)。

## 运行时 Gizmo [#runtime-gizmos]

运行时 Gizmo 可在游戏中绘制多个 CCK 组件的形状和状态，例如触发范围、指针形状、拾取物的抓取范围、交互范围、移动父级、物理影响器和伤害射线。此功能默认关闭，可在 Experimental 设置中开启，各类 Gizmo 也有独立开关。

| 设置 | 默认值 | 用途 |
| --- | --- | --- |
| Gizmos enabled（`ExperimentalGizmosEnabled`） | 关 | 总开关。关闭时不会绘制 Gizmo。 |
| Always on top（`ExperimentalGizmosAlwaysOnTop`） | 关 | 在几何体上方绘制 Gizmo，避免被遮挡。 |
| Show text（`ExperimentalGizmosShowText`） | 开 | 绘制部分 Gizmo 附带的文字标签。 |
| Show Own Gizmos（`ExperimentalGizmosDrawLocalAvatar`） | 开 | 绘制本地玩家 avatar 上的对象的 Gizmo。本地触发器和指针妨碍观察时，可关闭此项。 |

各类型开关默认均为开启。

| Gizmo 类型设置 | 覆盖范围 |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | 指针，即所有接触发送器，详见 [CVR Pointer](/cck/components/cvr-pointer)。 |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | avatar 上的触发器（[CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)）。 |
| `ExperimentalGizmosShowSpawnableTrigger` | 道具上的触发器（[CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)）。 |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster)，以及 [Object Health](/cck/components/object-health) 上的伤害数值。 |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) 和 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller)。 |
| `ExperimentalGizmosShowLUA` | 自行绘制 Gizmo 的 Lua 脚本，见 [DebugAPI](/lua/api/debug-api)。 |

指针和触发器的 Gizmo 由接触系统提供，只绘制距摄像机 15 米以内的接触条目。avatar 和道具上的触发器均可绘制。

Show Own Gizmos 按层判断。关闭时会跳过本地玩家层（本地 avatar 所在的第 8 层）上的 Gizmo。

### 单对象的 Gizmo 隐藏设置 [#hiding-one-objects-gizmo]

在 GameObject 名称的任意位置加入 `[NoGizmo]`，可阻止游戏为该对象上的组件绘制运行时 Gizmo。名称检查区分大小写，只在组件首次启用时执行，运行时重命名没有效果。此方式适用于自行注册运行时 Gizmo 的组件，包括交互组件、拾取物、移动父级、物理影响器、力施加器、伤害射线组件、腿部组件、车轮组件和 Lua 行为。接触系统绘制的指针与触发器 Gizmo 不检查对象名称。

## 本地构建测试 [#testing-local-builds]

CCK 的 Build & Test 按钮会构建内容，并通过 `chilloutvr://test/...` 链接将资源包交给正在运行的游戏，无需上传即可测试。此功能适用于 avatar、世界和道具，HUD 会分别显示「Loading local test avatar」「Loading local test world」或「Loading local test prop」。

加载本地测试世界时，游戏会先断开与当前实例的连接，然后进入只有本地玩家的测试实例。实例详情页只会说明没有可用详情。

### 其他玩家看到的本地测试 Avatar [#local-test-avatars-and-other-players]

在在线实例中加载本地测试 avatar 时，游戏会向服务器报告这是一次本地测试切换，不会发送资源包。其他玩家不会下载测试构建，他们的客户端会显示游戏为无法加载的内容提供的占位 avatar，上面标有「Content Incompatible」。

佩戴本地测试 avatar 时，游戏不会发送高级 Avatar 设置，因此其他玩家收不到相应的参数值。切换 avatar 有频率限制，构建和测试过于频繁时，HUD 会显示「Switching avatar too fast」和「Others still see your previous avatar」。

重新加载本地测试 avatar 时，游戏会再次读取磁盘上的同一个文件。如果该文件已不存在，例如 CCK 生成新测试包时删除了旧文件，游戏不会重新加载，并会写入日志说明。

## 离线道具生成 [#spawning-props-offline]

未连接到实例时，例如处于本地测试世界，也可生成已上传的道具。游戏会从 API 获取道具详情，并仅在本地生成。此时不进行同步，本地玩家被视为生成者，因此仅所有者可执行的逻辑也会运行。

常规检查仍然适用。世界必须允许道具，内容过滤器必须启用道具，世界不能对该玩家隐藏道具，而且离线道具也计入每位玩家的道具上限。

离线道具和实例道具不会同时存在。连接到实例时会销毁离线生成的道具，断开连接时则会销毁在该实例中生成的道具。

## 测试启动选项 [#launch-options-for-testing]

在 Steam 的游戏属性中设置启动选项。视频和 VR 选项见 [Linux 上的 ChilloutVR](/linux)。

| 启动选项 | 用途 |
| --- | --- |
| `--xrloader=mockhmd` | 以 MockHMD 模式启动游戏。 |
| `--safe-mode` | 加载默认 avatar 和默认主世界，并关闭 OSC 服务器设置。自定义 avatar 或主世界导致游戏崩溃时可使用。登录后进入世界时，按住 Left Ctrl、Left Shift 和 S 也可加载默认 avatar 和世界，无需启动选项。 |
| `--profile=<name>` | 将登录信息保存在该预设名称对应的独立文件中，使测试账号与主账号可以同时保持登录。文件名不允许的字符会被移除。 |
| `--videoplayer-debug` | 启用 VLC 视频后端的详细日志，便于排查世界中视频播放器的异常。 |
