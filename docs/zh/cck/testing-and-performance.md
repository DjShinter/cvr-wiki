---
title: "测试与性能工具"
description: "用于在游戏内测试和优化内容的工具，包括 Shader Performance Viewer、非 SPI 兼容渲染、MockHMD、运行时辅助标记、日志、本地测试内容、Lookalike 预览、离线道具和常用启动选项。"
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR 提供了一些工具，可以在 Unity 编辑器之外直接在游戏内检查内容。本页介绍各工具的位置、显示的信息、用于了解内容处理情况的日志，以及测试期间其他玩家看到的效果。

主要的渲染工具集中在 Quick Menu 的 Toolbox 标签页下的 Developer Tools 分类中，包括 Toggle MockHMD、Force Multi-Pass 和 Shader Performance Viewer 页面。

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer 可以在桌面模式和 VR 中以热图的形式将着色器开销直接叠加到画面上。打开 Quick Menu，选择 Toolbox，在 Developer Tools 中打开 Shader Performance Viewer 页面。页面顶部的大开关用于开启或关闭查看器。

每次开启或关闭查看器都会重新加载当前世界，开关在按下后会锁定 5 秒。每次会话中首次开启时，游戏会在加载世界前预热所有着色器，因此第一次重新加载可能明显更慢。日志中以 `Shader warmup completed in` 开头的行会记录预热耗时。

查看器有四种视图，每次只能使用其中一种，当前视图对应的按钮会变灰。默认视图为 Instructions。

| 视图 | 每个像素显示的内容 | 默认热图范围 |
| --- | --- | --- |
| Instruction Visualizer | 所有涉及该像素的绘制操作中执行的着色器指令总数。 | 8192 |
| Texture Fetch Visualizer | 着色器在该像素上执行的纹理采样次数。 | 256 |
| Overdraw Visualizer | 该像素被写入的次数。 | 128 |
| Surface Instruction Visualizer | 最后一次写入该像素的绘制操作的指令数，用于单独查看可见表面的着色器开销，无需计入其后方所有表面的开销。 | 2048 |

Heatmap Range 滑动条设置热图最高颜色对应的数值。滑动条按指数变化，范围为 `2^(16 × slider)`，最低设定为 16，最高为 65536，当前数值显示在滑动条上方。超出范围的区域以青色绘制。选择视图时，滑动条会恢复到上表中相应视图的默认值。

可按以下顺序使用查看器。

1. 加载待测的 avatar 或世界，站在平时观察该内容的位置。
2. 开启查看器，等待世界重新加载。
3. 先使用 Surface Instruction 视图定位开销最高的单个材质，再切换到 Instructions 观察多层透明效果的累计开销。
4. 使用 Overdraw 检查粒子、发片、毛发壳层以及叠在一起的透明平面，这些都是像素被多次写入的常见原因。
5. 检查完毕后关闭查看器，游戏会再次重新加载世界。

## 不支持单通道实例化的内容 [#content-without-single-pass-instanced-support]

游戏在 VR 中采用单通道实例化（SPI）立体渲染。在切换到这种渲染方式前构建的旧内容可能在 VR 中显示异常，例如仅在一只眼中可见。API 仍可将上传内容标记为非 SPI，但游戏已不再针对这类内容发出警告或替换其着色器。2026.6.0 版本的更新说明指出，ChilloutVR 服务器现在会修补这些内容，使其能够在 SPI 下正常渲染（参见[内容过滤](/cck/content-filtering#shaders-without-single-pass-instanced-support)）。标记来自上传记录，游戏不会检查内容中的着色器。

| 位置或情况 | 行为 |
| --- | --- |
| VR 中的非 SPI 世界 | 游戏采用手动多通道渲染作为兼容方案。在该世界切换到 VR 时已不再要求确认。 |
| 桌面模式 | 不采取兼容措施。 |

Developer Tools 中的 Force Multi-Pass 开关可使所有世界都采用手动多通道兼容渲染，如同处于非 SPI 世界中。该功能仅在 VR 中生效，会使渲染工作量翻倍，首次开启时游戏会要求确认。可用此功能比较采用兼容方案前后的内容外观。

## MockHMD [#mockhmd]

MockHMD 在桌面模式中模拟左右眼的 VR 立体渲染，无需戴上头显就能检查着色器是否支持立体渲染。在 Developer Tools 分类中按下 Toggle MockHMD，游戏会要求确认。如果当时处于 VR，由于切换时会退出 VR，游戏会再次要求确认。再次按下此按钮即可恢复普通桌面模式。

MockHMD 启用期间，游戏仍将本地玩家视为桌面玩家，操作方式和菜单行为与桌面模式相同。上一节所述的非 SPI 兼容措施在此模式下不会运行，因此可以直接看到内容自身的着色器在立体渲染中的实际效果。这正是该工具的用途，不过其他创作者的旧内容也可能在此期间显示异常。

还可以使用启动选项 `--xrloader=mockhmd`，让游戏直接以 MockHMD 模式启动。CCK 在 Unity 中提供的 `CVRCameraRenderingMode` 类型及其 `MockHMD` 值并不存在于 WASM 脚本构建时使用的 API 中，因此使用该类型的脚本无法构建（参见 [CVR Camera](/wasm/api/cvr-camera)）。

## 运行时辅助标记 [#runtime-gizmos]

运行时辅助标记可以在游戏运行期间绘制多种 CCK 组件的形状和状态，例如触发区域、指针形状、可拾取对象的抓取区域、交互范围、移动父级、物理影响器及伤害射线。此功能默认关闭。在 Settings 的 Experimental 标签页下找到 Runtime Gizmos 即可开启，其中每种辅助标记也有独立的开关。

| 设置 | 默认值 | 作用 |
| --- | --- | --- |
| Enable Gizmos | 关闭 | 总开关。关闭时不绘制任何辅助标记。 |
| Render on Top | 关闭 | 将辅助标记绘制在几何体前方，避免被遮挡。 |
| Show Text | 开启 | 显示部分辅助标记附带的文字标签，例如指针和触发器的标签。 |
| Show Own Gizmos | 开启 | 绘制本地玩家 avatar 上各对象的辅助标记。如果自身的触发器和指针妨碍观察，可关闭此项。 |

各类型的开关均默认开启。

| 辅助标记类型设置 | 覆盖范围 |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | 所有指针，包括游戏为玩家添加的指针（参见 [CVR Pointer](/cck/components/cvr-pointer)） |
| Advanced Avatar Trigger | 属于 avatar 的触发器（[CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)） |
| Spawnable Trigger | 属于道具的触发器（[CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)） |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster)，以及 [Object Health](/cck/components/object-health) 上的伤害数值 |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) 和 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | 自行绘制辅助标记的 Lua 脚本，参见 [DebugAPI](/lua/api/debug-api) |

指针和触发器的辅助标记仅在距摄像机 15 米以内绘制。只有 avatar 和道具上的触发器才会绘制辅助标记，属于世界本身的触发器不会绘制。

Show Own Gizmos 根据层判断是否绘制。关闭时会跳过本地玩家层（第 8 层，本地玩家的 avatar 所在的层）上的辅助标记。

### 隐藏单个对象的辅助标记 [#hiding-one-objects-gizmo]

在 GameObject 名称中的任意位置加入 `[NoGizmo]`，即可阻止游戏绘制该对象上组件的运行时辅助标记。名称检查区分大小写，且仅在组件首次启用时进行，因此在运行时重命名对象没有效果。此方法适用于可交互对象、可拾取对象、移动父级、物理影响器、力施加器、伤害射线组件、腿部组件、车轮和 Lua 脚本行为。指针和触发器的辅助标记不会检查名称，因此 `[NoGizmo]` 无法隐藏它们。

## 排查内容缺失的日志 [#logs-that-explain-missing-content]

Experimental 标签页还有两个开关，可让游戏向 `Player.log` 写入额外的日志（文件位置参见[游戏日志](/logs/)）。在活跃的实例中，这两个选项都会产生大量日志，检查结束后应再次关闭。

| 设置 | 记录内容 |
| --- | --- |
| Content Filter, Enable Verbose Logging | 记录游戏从 avatar、道具或世界中移除的每个组件，以及禁用的每项 Unity Event 调用，并注明原因和每次加载时的检查耗时。[确认被移除的内容](/cck/allowed-components#finding-out-what-was-removed)列出了对应的日志行。 |
| Synced Objects, Enable Verbose Logging | 以 `[sync]` 开头的日志，记录同步道具和世界对象的所有者、取得所有权的玩家、遗漏的更新（`missed 1 relay(s), asking for a resync`），以及同步值与其 Animator 参数不一致的情况，后一种日志以「so something is writing the parameter without going through the spawnable」结尾。 |

还有一些日志始终会写入文件。avatar 或其 Lookalike 未显示时，可搜索以下内容。

| 日志行 | 含义 |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | 本地过滤器阻止了 avatar 下载。原因以 `Visibility`、`Explicit`、`MaxDownloadSize` 或 `MaxDecompressedSize` 等名称表示。 |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | 服务器通告了某位玩家的 avatar。服务器处理失败时，该行以 `, failed job <id>` 结尾。 |
| `Lookalike for avatar <id> could not be read: <reason>` | 无法读取已下载的 Lookalike 文件（下载失败时会记录 `Unable to finish download job for lookalike/<id>`）。如果首次加载时发生这种情况，本地客户端会为该玩家显示备用形象。 |
| `Lookalike for avatar <id> could not be created: <reason>` | 已读取 Lookalike 文件，但无法设置某个细节层级。此时同样适用上一条的显示规则。 |
| `Lookalike <key> cannot be worn: its file could not be loaded`（或 `its rig could not be built`） | Wear Lookalike 操作失败。 |

[Lookalike](/avatars/lookalikes#log-lines)列出了各项原因，[服务器处理](/cck/content-filtering#server-processing)则列出了上传内容处理失败时的日志行。

## 本地构建测试 [#testing-local-builds]

CCK 的 Build & Test 按钮会构建内容，并通过 `chilloutvr://test/...` 链接将资源包交给正在运行的游戏，从而无需上传即可测试。该功能支持 avatar 和世界，HUD 会显示「Loading local test avatar」或「Loading local test world」。当前游戏版本无法以这种方式测试道具。HUD 虽然会显示「Loading local test prop」，道具却始终不会生成，其他玩家也不会收到任何内容。因此应上传道具后再生成（离线时也可生成，参见[离线道具生成](#spawning-props-offline)）。

加载本地测试世界时，游戏会先断开当前实例的连接，随后进入只有本地玩家的测试实例。此时实例详情页只会提示没有可用详情。

### 其他玩家看到的本地测试 avatar [#local-test-avatars-and-other-players]

在联网实例中加载本地测试 avatar 时，游戏会向服务器通告本次切换属于本地测试，无需发送资源包。其他玩家不会下载测试构建产物。其客户端会显示采用该玩家配色的备用形象（只有服务器发送 Lookalike 时才会显示 Lookalike），名牌下方的状态为 Incompatible。

佩戴本地测试 avatar 期间，游戏不会发送 Advanced Avatar Settings，因此其他玩家都收不到相应的参数值。切换 avatar 的频率有限制，构建和测试过于频繁时，HUD 会同时显示「Switching avatar too fast」和「Others still see your previous avatar」。

佩戴本地测试 avatar 时重新加载 avatar，游戏会从磁盘再次加载同一文件，无需获取最近上传的 avatar。如果文件已不存在（CCK 生成新测试资源包时会删除上一个测试包），游戏就不会重新加载，并会在日志中说明。游戏根据文件名、文件大小和最后写入时间区分本地测试资源包，因此即使重新构建后的文件大小相同，也会作为新资源包加载。

### Lookalike 预览 [#previewing-your-lookalike]

在已上传的 avatar 详情页中，Lookalike 面板上的 Wear Lookalike 可以在本地客户端佩戴该 avatar 的 Lookalike（参见 [Lookalike](/avatars/lookalikes#wearing-your-lookalike)）。对其他玩家而言，这也属于本地测试，他们会看到状态为 Incompatible 的备用形象，而且游戏不会发送任何 avatar 设置。使用 Reload Avatar 可重新加载此前佩戴的 avatar，结束预览。切换 avatar 也会结束预览。

## 离线道具生成 [#spawning-props-offline]

未连接到实例时，例如处于本地测试世界中，也可以生成已上传的道具。离线生成时，游戏会通过 API 获取道具详情，并且只在本地生成道具。此时不会同步任何数据，本地玩家被视为生成者，因此仅限所有者执行的逻辑可以正常运行。

如果 ChilloutVR 服务器仍在处理该道具，HUD 会显示 Prop is being processed。处理结束后，只要本地玩家仍处于同一世界，道具就会生成。如果处理失败或已暂停，HUD 会显示 Cannot spawn prop，并注明原因（参见[服务器处理](/cck/content-filtering#server-processing)）。

常规检查仍然有效。世界必须允许道具，本地内容过滤器中必须启用道具，世界不得对本地玩家隐藏道具，且离线道具也计入每位玩家的道具数量上限。

离线道具和实例道具不会同时存在。连接到实例时，离线生成的道具会立即销毁。断开实例连接时，该实例中的道具也会销毁。

## 测试启动选项 [#launch-options-for-testing]

在 Steam 的游戏属性中填写启动选项。视频和 VR 相关选项见 [Linux 上的 ChilloutVR](/linux)。

| 启动选项 | 用途 |
| --- | --- |
| `--xrloader=mockhmd` | 以 MockHMD 模式启动游戏。 |
| `--safe-mode` | 加载默认 avatar 和默认主世界，并关闭 OSC 服务器设置。自定义 avatar 或主世界导致游戏崩溃时，可使用此选项。登录后进入世界期间按住 Left Ctrl、Left Shift 和 S，也能在不使用启动选项的情况下加载默认 avatar 和默认世界。 |
| `--profile=<name>` | 将已保存的登录信息存放在该预设名称对应的单独文件中，以便主账号和测试账号同时保持登录。文件名不允许使用的字符会被移除。 |
| `--videoplayer-debug` | 启用 VLC 视频后端的详细日志，便于排查世界中的视频播放器异常。 |
