---
title: "内容过滤"
description: "ChilloutVR 加载 avatar、道具和世界时的处理：过滤设置、大小限制、屏蔽、Lookalike、服务器处理和着色器过滤。"
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

所有 avatar、道具和世界在进入场景前都会经过游戏的内容过滤器。游戏会移除不允许使用的组件和观看者已关闭的组件，必要时替换着色器，并为加载的各个副本复制材质。了解这些规则，有助于排查编辑器中正常显示的内容为何在游戏中消失，以及如何调整内容，让其他玩家也能看到制作时预期的效果。

## 内容加载流程 [#what-happens-when-content-loads]

1. 如果 ChilloutVR 服务器仍在处理上传的内容，游戏会先等待处理完成（见[服务器处理](#server-processing)）。
2. 在下载 avatar 前，游戏会根据个人屏蔽设置、内容标签、Show Avatars for 设置，以及下载大小和解压后大小限制，判断观看者是否会显示该 avatar。如果不会显示，则不下载，观看者会看到佩戴者的 Lookalike 或备用形象，原因会显示在佩戴者的头顶名牌上（见[内容屏蔽、Lookalike 和名牌状态](#blocked-content-lookalikes-and-the-nameplate-status)）。本地玩家自己的 avatar 始终会下载，不受自身大小限制的约束，但加载时仍受成人内容设置影响。开启 Filter Own Avatar 时，内容标签过滤设置也会生效（见[成人内容和内容标签](#mature-content-and-content-tags)）。如果因此被屏蔽，本地玩家会使用呈红色全息影像的备用形象。
3. 加载资源包时，游戏会读取上传的内容是否标记为非 SPI。该标记已不再影响 avatar 和道具，对世界也仅用于决定 VR 模式下是否采用手动多通道渲染（见[不支持单通道实例化的着色器](#shaders-without-single-pass-instanced-support)）。游戏不再对旧版资源包应用[旧版内容修复](#legacy-content-fixes)。
4. 对每个资源包执行一次过滤，移除当前内容类型不允许使用的全部组件类型（具体名单见[允许使用的组件](/cck/allowed-components)），禁用不允许的 Unity Event 调用，将所有 GameObject 标签重置为 `Untagged`，并修正层设置。
5. 为观看者准备每个生成的副本，应用其过滤设置，检查单个副本的数量限制，将 avatar 移到玩家层，并按需复制材质。大量内容同时加载时，游戏会分帧完成这些工作，因此内容可能需要稍等片刻才会出现。
6. 如果副本准备失败，游戏会移除 avatar，观看者会看到呈红色全息影像的备用形象，佩戴者的名牌上显示 Failed to load。如果只有一个组件处理失败，游戏会移除该组件，并继续处理其余内容。

世界在加载场景时会同时执行第 4 和第 5 步，此后每次实例化预制件时也会再次执行这两步。世界不受观看者的过滤设置影响，以下设置均不会从世界中移除内容。

## 过滤设置 [#filter-settings]

每位玩家可在 Settings 的 Content Filters 选项卡中分别设置 avatar 和道具的过滤规则。avatar 的部分碰撞设置位于 Interactions 选项卡。每项过滤设置均有三个选项。

| 选项 | 含义 |
|--------|---------|
| Hide（碰撞设置中为 Disable） | 对所有玩家的内容执行移除。 |
| Friends | 仅保留好友的内容，即好友佩戴的 avatar 和好友生成的道具。本地玩家自己的 avatar 和道具也按好友内容处理。 |
| Show（碰撞设置中为 Everyone） | 始终保留。 |

下表列出各项设置移除的内容及其默认值。道具默认值一栏为空时，表示道具没有对应设置。

| 菜单设置 | 移除的内容 | avatar 默认值 | 道具默认值 |
|--------------|-----------|----------------|--------------|
| Loud Audio | 所有 `AudioSource`、[CVR Particle Sound](/cck/components/cvr-particle-sound) 和音频滤镜，无论音量大小 | Show | Show |
| Audio Filters | Unity 音频滤镜（合唱、失真、回声、高通、低通、混响）和 `SteamAudioSource` | Friends | Friends |
| Long Range Audio | 不移除组件，而是将 avatar 或道具上的 `AudioSource` 和 [CVR Particle Sound](/cck/components/cvr-particle-sound) 标记为短距离音频（见[音频](#audio)） | Show | Show |
| Particle Systems | `ParticleSystem` 及其渲染器和力场 | Show | Show |
| Cameras | `Camera`、`Projector`、[CVR Blitter](/cck/components/cvr-blitter)、[CVR Blitter Controller](/cck/components/cvr-blitter-controller)、[CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)、[CVR Material Data Provider](/cck/components/cvr-material-data-provider)、[CVR Render Controller](/cck/components/cvr-render-controller)、[CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`，同时关闭粒子系统的 Lights 模块 | Show | Show |
| Collider/Trigger（道具的设置位于 Prop Animator Triggers Interaction 下） | Box Collider、Capsule Collider、Sphere Collider 和 Mesh Collider，avatar 上还包括 Wheel Collider | Show | Show |
| Enable Colliders（avatar 在 Interactions 选项卡，道具为 Prop Physics Intercollision） | avatar 上除本地玩家自身 avatar 的触发器外的所有碰撞体。道具上移除实体碰撞体，触发器和车轮碰撞体仍保留，但不再与本地玩家碰撞 | Everyone | Everyone |
| Enable Selfcollision（Interactions 选项卡中的开关） | 关闭时移除本地 avatar 上的实体碰撞体 | On | |
| Enable Particle Collision（avatar 在 Interactions 选项卡，道具为 Prop Physics Intercollision） | 粒子与本地玩家层的碰撞 | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone，以及 Magica Cloth 的骨骼布料和骨骼弹簧 | Show | Show |
| Cloth Dynamics | Magica Cloth 的网格布料 | Show | Show |
| Dynamics Colliders | Dynamic Bone 和 Magica Cloth 的碰撞体 | Show | Show |
| Enable Movement Parent（Interactions 选项卡中 avatar 和道具共用的设置） | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Unity 和 Magica 的风区 | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | 保留组件，但替换着色器（见下文） | Show | Show |
| Scripts | Lua 脚本不会启动。在脚本分支上还会移除 WASM 脚本 | Friends | Friends |

菜单中的部分提示文字不够准确。Loud Audio 会移除所有音源，不限于音量较大的音源，而 Long Range Audio 只是缩短音频的传播距离，并不移除音源。

在脚本分支（public-scripting）上，Scripts 过滤设置会从 avatar 和道具中移除 WASM 脚本，选择屏蔽脚本的观看者甚至不会加载脚本副本。按默认设置，脚本只会在佩戴者或生成者及其好友的客户端上运行。世界不受过滤设置影响，因此世界脚本会在所有玩家的客户端上运行。

Quick Menu 的玩家列表中，Avatar Visibility 提供 Force Hide、Force Lookalike、Use Content Filter（默认）和 Force Show 四个选项，Prop Visibility 则提供 Force Hide、Use Content Filter 和 Force Show。玩家通过个人屏蔽设置对佩戴者或特定 avatar 选择 Force Show 时，即使过滤设置原本会移除摄像机、灯光、动态骨骼、动态网格、动态碰撞体和脚本，游戏也会保留这些功能。音频、粒子、碰撞体和着色器过滤仍然生效。对道具选择 Force Show 时，这些功能均不会因此保留。

Filter Own Avatar 默认开启，此时上述过滤设置会按好友内容的规则应用于本地 avatar。关闭后，本地 avatar 会按选择了 Force Show 的情况处理。测试时需注意，本地看到的自身 avatar 外观取决于自己的 Friends 过滤设置。

在默认的 `public` 分支上，Lua 和 WASM 脚本均未列入白名单，因此会从所有 avatar、道具和世界中移除。只有在脚本分支（public-scripting）上才会运行这两类脚本。

avatar 上保留下来的碰撞体如果尚未配有刚体，游戏会为其添加不受重力影响的运动学 `Rigidbody`。本地 avatar 的髋部骨骼下，实体碰撞体始终会被移除，以免推动本地玩家。avatar 和道具上的粒子碰撞始终不会命中第 2 层（`Ignore Raycast`），碰撞体作用力的上限为 `1000000`。

Show Lookalikes for（可选 Nobody、Friends 或 Everyone，默认为 Everyone，保存为 `ContentFilterLookalikes`）不会移除任何内容。该设置决定哪些玩家的 avatar 未显示时会显示其 Lookalike，其余玩家则显示备用形象（见 [Lookalike](/avatars/lookalikes)）。

### 大小限制 [#size-limits]

每位玩家还可分别为 avatar 和道具设置两项大小限制。下载大小默认为 `200` MB（`ContentFilterMaxDownloadSize`，道具为 `ContentFilterPropsMaxDownloadSize`），解压后大小默认为 `500` MB（`ContentFilterMaxDecompressedSize` 和 `ContentFilterPropsMaxDecompressedSize`）。此处 1 MB 等于 1,048,576 字节。下载大小即文件大小，解压后大小则以 ChilloutVR 服务器针对上传内容报告的数值为准，2026.6.0 版本更新说明将其描述为预计内存占用量。游戏先检查下载大小，限制值为 `0` 表示不限大小。服务器未报告解压后大小的上传内容始终能通过该项检查。玩家在旧版单一大小设置中选定的限制值会保留为下载大小限制。

本地 avatar、Build & Test 的 avatar、玩家通过个人屏蔽设置强制显示的 avatar 或道具，以及世界均不受大小检查约束。只要本地道具过滤（`PlayerLocalPropFiltering`，默认开启）处于开启状态，本地玩家自己的道具也必须符合自身设置的大小限制。如果超出其中一项限制，游戏会拒绝生成道具，显示 Prop spawn refused，并附上 "Over your max download size" 或 "Over your max decompressed size"。如果超出限制的道具仍被加载，游戏会将其移除并显示 Your prop was removed。

## 过滤时执行的数量限制 [#limits-applied-while-filtering]

部分组件按加载的副本计数，超出上限的组件会被移除。avatar 和道具各允许 100 个音源和 100 个音频滤镜，每个道具仅允许一个视频播放器。其他数量限制，以及玩家可开启的实验性 Advanced Safety 限制，见[内容限制](/cck/content-limits)。

## 音频 [#audio]

准备各个副本时，游戏会将每个 `AudioSource` 路由至 avatar、道具或世界的音频混音器组，并设置初始优先级，世界为 64，avatar 为 128，道具为 192。加载时仅设置一次优先级，此后不会重置。

无论 Spatial Blend 如何设置，avatar 和道具上的音源都会启用空间化，并经过游戏的空间化插件处理。游戏为该插件设定的距离上限分别为 avatar 音源 40 米、道具音源 80 米、短距离音源 15 米。观看者通过 Long Range Audio 设置屏蔽某个 avatar 或道具的远距离音频时，游戏会将其音源设为短距离音源，音源本身仍会保留。世界中的音源保留制作时的 Spatialize 设置。[CVR Particle Sound](/cck/components/cvr-particle-sound) 播放的声音也遵循所属内容类型对应的规则。

## 内容屏蔽、Lookalike 和名牌状态 [#blocked-content-lookalikes-and-the-nameplate-status]

观看者无法或不允许加载某个 avatar 时，游戏不再使用印有原因文字的替代 avatar。观看者会看到佩戴者的 [Lookalike](/avatars/lookalikes) 或备用形象。备用形象是游戏内置的替代模型，使用佩戴者设置的玩家颜色着色，原因则作为状态文字显示在佩戴者的头顶名牌上。如果佩戴者使用通用 avatar，人形 Lookalike 或备用形象会替换为游戏的通用替代模型。

只有所有原因均属于以下情况时，才会使用 Lookalike：内容不兼容、Build & Test avatar 或 Lookalike 预览、任一大小限制、Show Avatars for 设置、Flashing Effects、Screen Effects 或 Jumpscare 标签、服务器处理中，或选择了 Force Lookalike。如果创作者标明 Lookalike 不含 avatar 的任何标签，那么因成人内容及 Explicit、Suggestive、Violence、Gore 和 Horror 标签屏蔽时，也可以显示 Lookalike。除 Force Lookalike 外，还要求观看者的 Show Lookalikes for 设置包含佩戴者。强制隐藏 avatar 的观看者始终会看到备用形象。观看者的 avatar 副本加载失败时也会看到备用形象，且呈红色全息影像。

旧版替代 avatar 上的文字与当前名牌状态对应如下。

| 旧版替代 avatar 上的文字 | 名牌状态 |
|---------------------------------|------------------|
| Not Logged In | Not logged in，显示在登录房间内本地玩家自己的名牌上 |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load，也包括服务器处理失败和佩戴者自身客户端无法加载 avatar 的情况 |
| Content Incompatible | Incompatible，也包括 Build & Test avatar，目前还包括 Lookalike 预览 |
| Blocked by Max Size | Download size 或 Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation，强制隐藏时也显示该状态 |
| Avatar Blocked by Visibility | Visibility，由 Show Avatars for 设置触发 |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by（标签名称） | 对应的标签名称，同时存在其他原因时，末尾附加 ` +` |

新状态还会显示加载进度和个人屏蔽情况，包括 Queued、Downloading N%、Loading、Waiting for wearer、Processing、Processing paused、Lookalike 和 Shown。[Lookalike](/avatars/lookalikes#the-nameplate-status) 列出了各项状态及其含义。

本地 avatar 无法加载时，本地玩家自身也会使用呈红色全息影像的备用形象。Lookalike 和备用形象均不经过普通 avatar 的过滤和准备流程，但仍在相同的玩家层渲染，本地玩家使用 `PlayerLocal`（8），其他玩家使用 `PlayerNetwork`（10）。

道具没有备用模型，被屏蔽时直接不生成。本地玩家自己的道具被屏蔽时，HUD 会显示 Your prop was removed，并附上原因（"Prop Blocked by Self Moderation"、"Blocked by Download Size"、"Blocked by Decompressed Size" 或标签名称）。本地玩家自己的道具跳过可见性过滤，系统生成的道具则始终不会被屏蔽。

## 成人内容和内容标签 [#mature-content-and-content-tags]

内容标签来自上传时设置的元数据，包括 `Gore`、`Horror`、`Jumpscare`、`Explicit`（裸体）、`Suggestive`、`Violence`、`FlashingEffects`、`LoudAudio`、`ScreenEffects` 和 `LongRangeAudio`。游戏按以下顺序检查。

1. 通过个人屏蔽设置对佩戴者或特定 avatar 选择 Force Lookalike 后，游戏会在其他检查之前显示该 avatar 的 Lookalike（如果没有则显示备用形象），状态为 Lookalike。如果 avatar 带有 `Explicit` 或 `Gore` 标签，且观看者未开启成人内容，则改为按成人内容屏蔽（状态为 Mature）。本地玩家自己的 avatar 始终不受强制可见性设置影响。
2. 屏蔽被强制隐藏的 avatar 或道具。avatar 显示 Self Moderation 状态，道具则显示 Prop Blocked by Self Moderation。
3. 将带有 `Explicit` 或 `Gore` 标签的内容认定为成人内容。如果玩家未开启成人内容（账号必须已解锁该功能，并开启相应选项），则屏蔽内容并显示 Mature 状态（道具为 Prop Blocked for Mature Content）。通过个人屏蔽设置强制显示也无法解除此限制。
4. 显示通过前述检查且被强制显示的内容。
5. 逐项检查 `Explicit`、`Suggestive`、`FlashingEffects`、`ScreenEffects`、`Violence`、`Gore`、`Horror` 和 `Jumpscare`。如果 Avatar Tag Blocking 或 Prop Tag Blocking 下与其中任一标签对应的设置会隐藏该佩戴者或生成者的内容，则屏蔽内容。Explicit 和 Gore, Death, Cruelty 默认设为 Hide，其余默认为 Show。
6. 应用 Show Avatars for 或 Show Props for 设置（状态为 Visibility）。本地玩家自己的 avatar 和道具跳过此项检查。
7. 对通过检查的 avatar 和道具先检查下载大小，再检查解压后大小。强制显示的内容和本地玩家自己的 avatar 除外。

第 5 步和第 6 步可能同时生效，此时状态文字以 Visibility 开头，并附加 ` +`。avatar 在以下情况下仍可显示佩戴者的 Lookalike：Force Lookalike、Visibility、大小限制，以及 Flashing Effects、Screen Effects 和 Jumpscare 标签触发的屏蔽。除 Force Lookalike 外，观看者的 Show Lookalikes for 设置还必须包含佩戴者。因成人内容及其他标签屏蔽时，只有创作者标明 Lookalike 不含 avatar 的任何标签，才会显示 Lookalike。强制隐藏 avatar 时始终显示备用形象。详见 [Lookalike](/avatars/lookalikes#content-tags-and-filters)。

`LoudAudio` 和 `LongRangeAudio` 标签始终不会屏蔽整个 avatar 或道具。无论内容是否带有这些标签，上表中的音频过滤均直接作用于组件。

avatar 的 [Advanced Tagging](/cck/components/cvr-avatar) 功能支持对单个 GameObject 设置标签。只有开启 Enable Advanced Tagging（`enableAdvancedTagging`）时，列表中的条目才会生效。关闭后，即使列表中有条目，以下各项检查也会忽略它们。准备副本时，游戏会销毁带有观看者所过滤标签的全部条目对应的对象，并激活相应的 `fallbackGameObject`。观看者关闭成人内容时，带有 `Explicit` 或 `Gore` 标签的条目对应的对象也会被移除。如果账号尚未解锁成人内容，则会提前在加载资源包时移除它们。

## 服务器处理 [#server-processing]

ChilloutVR 服务器会处理上传的 avatar、道具和世界。如果 API 显示上传内容仍在处理，游戏会等待处理完成后再下载文件，等待时间没有上限。根据 2026.6.0 版本更新说明，服务器会修复内容与当前 Unity 版本的兼容性问题，并修补非 SPI 着色器，使其能够在 VR 中正常渲染。Build & Test 的资源包直接从本地磁盘加载，始终不会经过服务器处理。

| 内容 | 处理中 | 处理失败 | 暂停处理 |
|---------|-----------------------|-------------------|-------------------|
| 世界 | 加载指示器显示 Server Processing World。 | HUD 提示 World unavailable，"Processing it failed, job <id>"。加载指示器显示 Processing Failed。 | HUD 提示 World unavailable，"Processing is paused for maintenance"。加载指示器显示 Processing Paused。 |
| 本地 avatar | 本地玩家使用备用形象，名牌状态显示 Processing。 | HUD 显示 Avatar unavailable，"Processing it failed, job <id>"，本地玩家使用呈红色全息影像的备用形象。 | HUD 显示 Avatar unavailable，"Processing is paused for maintenance"，本地玩家使用呈红色全息影像的备用形象。 |
| 其他玩家的 avatar | 其名牌状态显示 Processing，观看者看到其 Lookalike 或备用形象。 | Failed to load，显示呈红色全息影像的备用形象 | Processing paused，显示备用形象 |
| 实例中的道具 | 道具在所有玩家的客户端上保持加载状态，处理完成后再加载。 | 生成者看到 Your prop was removed，"Processing it failed, job <id>"，道具被删除。 | 道具无法加载。 |
| 离线生成的道具 | HUD 显示 Prop is being processed，"It spawns once it's ready"。只有玩家仍在同一世界中时，处理完成的道具才会生成。 | HUD 显示 Cannot spawn prop，"Processing it failed, job <id>"。 | HUD 显示 Cannot spawn prop，"Processing is paused for maintenance"。 |

道具生成被拒绝时，还可能显示 Prop spawn refused，并附上 "Prop is being processed"、"Processing it failed" 或 "Processing is paused for maintenance"。世界处理失败时，日志记录 `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`。世界暂停处理时，日志记录 `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`。道具处理失败时，日志记录 `Prop <prop id> (<instance id>) failed processing, job <id>`。报告上传内容处理失败的问题时，提供处理任务 ID。

## 自定义着色器过滤 [#custom-shader-filtering]

通过 Custom Shaders 设置隐藏 avatar 或道具的自定义着色器时，游戏会为该副本中的所有材质分别创建独立实例，并通过 `Shader.Find` 按名称重新查找材质实例所用的着色器。如果能找到同名着色器，材质就使用该着色器，否则回退到 Unity 的 `Standard` 着色器。仅通过动画切换使用的材质也会经过处理，因此切换材质无法恢复原着色器。菜单中的 avatar 预览仅应用粒子和自定义着色器过滤。

由于 `Standard` 会保留名称相同的属性，如果材质也使用 `_MainTex` 保存主纹理、使用 `_Color` 保存颜色，回退后通常仍能维持大致相同的外观。

## 不支持单通道实例化的着色器 [#shaders-without-single-pass-instanced-support]

ChilloutVR 在 VR 模式下采用单通道实例化（SPI）立体渲染。为旧版双倍宽度立体渲染路径编写的着色器可能只在一只眼中显示。API 仍可将上传内容标记为非 SPI，但详情页面已不再显示相关警告，游戏也不再在任何世界中替换非 SPI avatar 和道具的着色器。根据 2026.6.0 版本更新说明，ChilloutVR 服务器现在会修补非 SPI 内容，使其能够在 SPI 下正常渲染。

游戏仍认定为非 SPI 的世界，在 VR 模式下会采用手动多通道渲染作为兼容方案，每只眼由独立的摄像机渲染，并启用全局着色器关键字 `CVR_NON_SPI_HACK`。日志会记录 `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.`。在这类世界中切换到 VR 模式已无需确认。桌面模式不受影响，因此应在 VR 模式下测试旧版内容。

## 旧版内容修复 [#legacy-content-fixes]

当前游戏版本已不再在加载时修复旧版资源包。如果 `MeshCollider` 使用的网格不可读，则保持原样。标记为非 SPI 的内容也会保留原着色器。使用 Unity 2019 构建的世界中，地形上的草不再恢复使用资源包里的草地摆动着色器。使用 Unity 6 之前的版本构建的内容中，TextMeshPro 文本也不再设置 `keepGammaVertexColors`。根据 2026.6.0 版本更新说明，这些与当前 Unity 版本相关的兼容性问题改由 ChilloutVR 服务器修复（见[服务器处理](#server-processing)）。不过，使用 Unity 6 之前的版本构建的世界仍会按着色器名称重新查找 TextMeshPro 材质所用的着色器。

如果 Mesh Collider 使用非默认的 Cooking Options 或采用非等比缩放，Unity 必须读取网格才能构建碰撞体。因此应为这类网格开启 Read/Write，游戏已不再创建可读的网格副本。

## 材质实例化 [#material-instancing]

avatar 和道具的各个副本不一定会分别复制所有材质。开启 Minimal Instancing 时（位于 Settings 的 Experimental 下的 Content Filter 中，默认开启），加载的副本仅会为含有渲染纹理的材质创建独立实例。如果内容含有 Lua 或 WASM 脚本、自定义着色器过滤替换了着色器，或玩家关闭了此设置，游戏则会复制所有材质。其余材质仍直接使用资源包中的共享材质，由该 avatar 或道具的所有已加载副本共用。

复制的材质所使用的渲染纹理、摄像机的目标纹理和视频播放器的输出纹理也会分别复制。实时 Custom Render Texture 改由游戏更新，而不再由 Unity 更新。只要有材质被复制，Animator Controller 也会一并复制，使材质切换动画指向复制后的材质。世界始终不使用按副本实例化的材质。

实际制作时需要注意，对共享材质的任何写入都会改变实例中的所有副本。[CVR Material Driver](/cck/components/cvr-material-driver) 写入的就是共享材质。如果需要各 avatar 拥有独立外观，应通过动画修改渲染器上的材质属性，Unity 会将变更应用到各个渲染器，而不会改动材质资源本身。

## 过滤器始终执行的其他处理 [#other-things-the-filter-always-does]

| 内容 | 变更 |
|----|--------|
| 所有内容 | 每个 GameObject 的标签均设为 `Untagged`。没有目标的 UnityEvent 调用、涉及该内容类型不允许使用的类型或方法的调用，以及指向内容之外对象的调用均会被禁用。 |
| avatar 和道具 | 渲染器的排序层设为 `0`，排序顺序的上限为 `1`。移除没有目标纹理的 `Camera`，将摄像机深度限制在 `1` 到 `99` 之间。为所有音源启用空间化（见[音频](#audio)）。 |
| 世界 | 禁用没有目标纹理的 `Camera`。位于保留层上的对象移到 `Default`（见[层](/cck/layers)）。 |
| 道具 | 位于不允许道具使用的层上的对象移到 `Default`（见[层](/cck/layers)）。 |
| avatar | 所有对象均移到本地或远端玩家层。 |

## 适应过滤规则的制作方式 [#making-your-content-survive-the-filter]

| 使用的功能 | 配置建议 |
|------------|---------|
| 音频 | 将音源数量控制在 100 个以下，设计声音时考虑空间化插件的距离限制（见[音频](#audio)），避免依赖 Spatial Blend 让声音传遍整个场景。避免依赖音频滤镜，因为大多数玩家只允许好友使用。 |
| 摄像机和投影器 | 为每台摄像机指定目标渲染纹理，并确保摄像机被过滤后内容仍能正常显示。 |
| 自定义着色器 | 为 `_MainTex` 和 `_Color` 设置值，使回退到 `Standard` 时仍有合理的显示效果，并使用支持 SPI 的着色器。 |
| 旧版上传内容 | 使用当前 CCK 重新上传。游戏已不再在加载时自行修补旧版内容。 |
| 网格碰撞体 | 为采用非默认 Cooking Options 或非等比缩放的 Mesh Collider 所用的网格开启 Read/Write。 |
| 带标签的部位 | 如实为 avatar 设置内容标签，并添加带有 `fallbackGameObject` 的 Advanced Tagging 条目，为被过滤的部位提供替代对象。 |
| 碰撞体、布料和灯光 | 将这些功能视为可选项，观看者可分别关闭它们。 |
| 脚本 | 确保脚本未运行时内容仍可使用。按默认设置，只有佩戴者或生成者及其好友的客户端会启动 Lua 脚本，并在脚本分支上保留 WASM 脚本。public 分支则会完全移除 Lua 和 WASM 脚本。 |
| 文件大小 | 将 avatar 和道具的下载大小控制在 200 MB 以下，解压后大小控制在 500 MB 以下。这是每位玩家的初始限制值，若要让调低限制的玩家也能加载，还需进一步缩小内容体积。 |
| avatar 未显示时的外观 | 检查 avatar 的 [Lookalike](/avatars/lookalikes)，其他玩家过滤或隐藏该 avatar，或尚未加载完成时，会看到这个形象。 |
| GameObject 标签 | 避免依赖这些标签，所有标签都会重置为 `Untagged`。 |
| UnityEvents | 只调用自身内容中允许使用的目标。 |
| 共享材质 | 除非材质已实例化，否则材质改动会显示在所有副本上（见上文）。 |

## 渲染到纹理的摄像机 [#cameras-that-render-to-a-texture]

摄像机向 `targetTexture` 渲染后，游戏会将其启用状态与所属 GameObject 的激活状态关联。停用该 GameObject 时，如果摄像机已启用，游戏会将其禁用。再次激活 GameObject 时，游戏会启用摄像机，即使在此期间脚本或动画已经禁用了摄像机。因此，在 GameObject 处于非活动状态时禁用这类摄像机组件，重新激活 GameObject 后摄像机仍会开启。

## 相关内容 [#related]

[允许使用的组件](/cck/allowed-components)列出了各类内容可保留的组件，以及如何查看哪些组件被移除。[内容限制](/cck/content-limits)介绍各类内容的数量上限，[层](/cck/layers)介绍层规则，[Lookalike](/avatars/lookalikes)介绍玩家未显示某个 avatar 时所看到的替代形象。[CCK 组件](/cck/components/)下的各个组件页面注明了各组件所属的过滤类别。
