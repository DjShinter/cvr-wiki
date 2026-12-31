---
title: "Lookalike"
description: "avatar 未显示时其他玩家看到的内容：为每个上传的 avatar 制作的 Lookalike、备用形象、Lookalike 设置和测试方法。"
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Lookalike 是 ChilloutVR 服务器为已上传的 avatar 制作的轻量副本。其他玩家的客户端在未显示原 avatar 时，会用它代替原 avatar，例如下载期间、因距离而隐藏时、被内容过滤器屏蔽时，或没有适用于观看者平台的版本时。Unity 中无需为此进行设置，但可以决定其他玩家能否获得 Lookalike，因此有必要了解它能呈现哪些效果，以及有哪些限制。

## Lookalike 的构成 [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 中没有 Lookalike 组件或设置，服务器会根据上传的内容制作 Lookalike。佩戴 avatar 时，可能显示其 Lookalike 的观看者客户端会像下载其他内容一样下载它，以便在不显示原 avatar 时使用。即使 avatar 超出观看者设定的大小限制，观看者也会下载 Lookalike，因为限制只适用于原 avatar。

Lookalike 最多有三个细节层级，每个层级包含一个网格和一张不超过 8192 × 8192 像素的压缩纹理。人形 avatar 的网格蒙皮绑定到原骨架的副本上，通用 avatar 则使用静态模型。文件中还保存了视点和语音点。

游戏使用自带的着色器绘制 Lookalike，不使用原 avatar 的材质。世界中的灯光和光照探针可对其照明，反射探针则不参与。在 PC 上，最高细节层级使用完整的着色效果，并投射和接收实时阴影。其余两个层级以及 Android 上的所有层级均使用逐顶点光照，无阴影。其他玩家的 Lookalike 和原 avatar 一样，绘制在 `PlayerNetwork` 层（10）上，所以能显示其他玩家的镜子和摄像机也能显示 Lookalike。

## 其他玩家看到的形象 [#when-other-players-see-it]

观看者的客户端对每位未显示原 avatar 的其他玩家，从三种形象中选择一种：该玩家的 Lookalike、备用形象或通用替代模型。备用形象是游戏内置的替代形象，使用该玩家设定的主色和辅色着色，动作方式与 Lookalike 相同。

| 观看者客户端的情况 | 观看者看到的形象 |
| --- | --- |
| avatar 正在排队、下载或准备加载，或观看者的副本正在等待佩戴者客户端 | 该 avatar 的 Lookalike |
| Avatar Distance Disabling 隐藏了 avatar（Disable Avatars at Distance 或 Max Shown Avatar Limit），包括 Unload Hidden Avatars After 已将其卸载的情况 | 该 avatar 的 Lookalike，前提是玩家位于观看者视野内，或 Cull Avatars by View 已关闭 |
| 玩家不在观看者视野内，被 Cull Avatars by View 隐藏 | 不显示任何形象 |
| Show Avatars for 设置、下载或解压后的大小限制，或 Flashing Effects、Screen Effects、Jumpscare 标签过滤器屏蔽了 avatar | 该 avatar 的 Lookalike |
| 没有观看者可用的版本（例如在 Android 上观看仅支持 PC 的 avatar）、客户端无法使用上传的内容，或服务器仍在处理 | 该 avatar 的 Lookalike |
| 观看者对佩戴者或该 avatar 选择了 Force Lookalike | 该 avatar 的 Lookalike |
| 无可用的 Lookalike：服务器未发送该 avatar 的 Lookalike（例如所有者已将其关闭），或文件无法下载或读取 | 备用形象 |
| 观看者的 Show Lookalikes for 设置未包含佩戴者 | 备用形象 |
| 观看者强制隐藏了 avatar | 备用形象 |
| 观看者因成人内容或 Explicit、Suggestive、Violence、Gore、Horror 标签而屏蔽 avatar，且所有者未标记此次烘焙不含原 avatar 的任何标签内容 | 备用形象 |
| avatar 已被移除，或服务器暂停了对它的处理 | 备用形象 |
| 佩戴者使用 Build & Test avatar 或预览自己的 Lookalike | 备用形象（仅在服务器发送 Lookalike 时显示 Lookalike） |
| 观看者的副本加载失败、服务器处理失败，或佩戴者客户端报告无法加载 avatar | 呈红色全息影像的备用形象 |

如果 avatar 仍在加载且暂未显示 Lookalike（观看者的设置排除了佩戴者、该 avatar 没有 Lookalike，或 Lookalike 本身仍在加载），备用形象会以全息影像的形式显示。

如果佩戴的是通用 avatar，或佩戴者客户端无法为 avatar 设置 IK，观看者会用游戏的通用替代模型取代人形 Lookalike 或备用形象，并按佩戴者的高度缩放模型（参见[缩放与剔除](/avatars/scaling-and-culling)）。由通用 avatar 制作的 Lookalike 会直接使用，表示加载失败的红色全息影像始终不会被替换。

如果佩戴 avatar 后，其 Lookalike 才变得可用，观看者会在服务器发送 Lookalike 后立即切换。观看者的剔除设置隐藏该玩家时，客户端还会暂缓下载原 avatar，因此会继续显示 Lookalike，直到玩家重新进入显示范围。

## 动作表现 [#how-it-moves]

Lookalike 每帧根据佩戴者的网络 IK 更新姿势。其人形骨骼（包括手指）跟随观看者客户端接收到的佩戴者姿势，髋部也跟随网络同步的姿势，但佩戴者客户端刚更换形象后的短暂时间内，髋部会保持静止位置。人形骨架之外的骨骼（头发、尾巴、耳朵、裙摆、配饰）保持静止姿势。

Lookalike 没有 Blend Shape，因此不会呈现面部表情、音素口型、眨眼或眼球转动。原 avatar 上的切换功能、材质动画、粒子、灯光、音频、Dynamic Bones、Magica Cloth、约束和脚本均不会在 Lookalike 上运行。

Lookalike 的手指通过网络 IK 复制原 avatar 的手指姿势，因此手势动画或手指追踪对原 avatar 手指产生的效果也会呈现出来，但前提是观看者客户端仍在接收手指数据。这要求佩戴者位于观看者视野内且距离足够近。如果玩家因距离或显示优先级而被隐藏，改为显示 Lookalike，观看者的客户端只会请求身体数据，手指便不再跟随。手势方面的细节见[手势](/avatars/hand-gestures)。

Lookalike 的大小随佩戴者当前的双眼高度变化，因此通用缩放也会作用于它。由通用 avatar 制作的 Lookalike 是按佩戴者高度缩放的静态模型。显示 Lookalike 时，佩戴者的头顶名牌位于其头部上方，语音发声位置和视点均跟随其头部。

## 细节层级 [#detail-levels]

观看者看到的细节层级取决于 Lookalike 在屏幕上呈现的高度，即从参与剔除判定且距离最近的摄像机观察时，其完整高度所占屏幕高度的比例（参见[参与判定的摄像机](/avatars/scaling-and-culling#cameras-that-count)）。

| | PC | Android |
| --- | --- | --- |
| 最高细节层级 | 约占屏幕高度的 6% 起 | 约 18% 起 |
| 中间层级 | 约 2% 起 | 约 6% 起 |
| 最低细节层级 | 低于上述比例 | 低于上述比例 |
| 同时处于最高细节层级的 Lookalike 数量 | 无限制 | 20 |
| 完整着色效果和实时阴影 | 最高细节层级 | 无 |
| 每帧用于创建 Lookalike 的时间预算 | 2 ms | 1 ms |

游戏先加载两个较低的细节层级，只有 Lookalike 在屏幕上足够大时才加载最高细节层级，并在最后一次需要该层级约 10 秒后将其释放。因此走近 Lookalike 时，可能需要稍等片刻才能看到清晰的形象。在人数较多的实例中，新的 Lookalike 也可能需要几帧才能显示。

## 内容标签与过滤器 [#content-tags-and-filters]

只有在观看者未显示原 avatar 的所有原因均属于以下情况时，其客户端才会使用 Lookalike：avatar 仍在加载或被 Avatar Distance Disabling 隐藏、Show Avatars for 设置、下载或解压后的大小限制、Flashing Effects、Screen Effects 或 Jumpscare 标签过滤器、上传的内容不兼容或仍在处理、使用 Build & Test avatar 或预览 Lookalike，以及 Force Lookalike。此外，观看者的 Show Lookalikes for 设置必须包含佩戴者，除非观看者已为该玩家强制启用 Lookalike。

成人内容（avatar 带有 `Explicit` 或 `Gore` 标签且观看者关闭了成人内容显示）以及 `Explicit`、`Suggestive`、`Violence`、`Gore` 和 `Horror` 标签过滤器也会隐藏 Lookalike，除非所有者已标记当前烘焙不含原 avatar 的任何标签内容。开启该选项后，上述原因也允许显示 Lookalike。强制隐藏佩戴者的观看者，以及 avatar 副本加载失败的观看者，始终会看到备用形象。

官方 Lookalike 文档称，屏蔽任一内容标签都会隐藏 Lookalike。当前游戏版本中，Explicit、Suggestive、Violence、Gore 和 Horror 符合这一描述，但观看者屏蔽 Flashing Effects、Screen Effects 或 Jumpscare 后仍可看到 Lookalike。完整的过滤检查顺序见[内容过滤](/cck/content-filtering#mature-content-and-content-tags)。

## 玩家端设置 [#what-players-choose]

| 选项 | 位置 | 作用 |
| --- | --- | --- |
| Show Lookalikes for | Settings 中的 Content Filters（保存为 `ContentFilterLookalikes`） | 可选 Nobody、Friends 或 Everyone（默认）。Friends 按佩戴 avatar 的玩家是否为好友判定。未包含的玩家在原本应显示 Lookalike 时会显示备用形象。修改该设置或好友列表后，立即对实例中的所有玩家生效。 |
| Avatar Visibility | Quick Menu 中的玩家页面 | 可选 Force Hide、Force Lookalike、Use Content Filter（默认）或 Force Show。 |
| 针对 avatar 的个人屏蔽设置 | avatar 的个人屏蔽设置 | 提供相同的 Lookalike 选项，适用于所有佩戴该 avatar 的玩家。针对玩家的设置优先于针对 avatar 的设置。 |
| Avatar Distance Disabling | Settings 中的 Content Filters | 因此设置而隐藏的 avatar 会显示为 Lookalike。新设置默认开启，距离为 25 m，好友也受此限制（参见[缩放与剔除](/avatars/scaling-and-culling#why-an-avatar-gets-culled)）。 |
| Highlight Players As Capsule | 玩家设置（`GeneralPlayerHighlightCapsule`，默认关闭，Android 上始终开启） | 指向任一玩家时，高亮显示胶囊体而非其 avatar。显示为 Lookalike 或备用形象的玩家始终使用胶囊体高亮。 |

Force Lookalike 始终显示该玩家的 Lookalike，名牌状态为 Lookalike，即使 Show Lookalikes for 设置未包含该玩家，本地客户端也不会下载其原 avatar。唯一的例外是成人内容：如果 avatar 带有 `Explicit` 或 `Gore` 标签，且观看者关闭了成人内容显示，则状态为 Mature。此时只有所有者标记此次烘焙不含原 avatar 的任何标签内容，且观看者的 Show Lookalikes for 设置包含佩戴者，才会显示 Lookalike，否则显示备用形象。Force Hide 会显示备用形象，状态为 Self Moderation。Force Show 则在 avatar 加载完成后显示 Shown 状态。

## 头顶名牌状态 [#the-nameplate-status]

玩家的 avatar 未显示的原因及加载进度会以简短的状态文字显示在其头顶名牌上。只有名牌本身可见时才会显示状态文字，即玩家必须处于视野内且距离不超过 25 m。已加载的 avatar 因距离被隐藏时，名牌上不会显示状态，除非观看者强制显示了该玩家（Shown），或替代显示的 Lookalike 仍在加载（Loading）。下表中的状态文字与游戏中的原文一致。

| 状态 | 显示条件 |
| --- | --- |
| Queued | avatar 正在等待下载，或等待玩家重新进入显示范围。 |
| Downloading N% | avatar 正在下载。 |
| Loading | avatar 已下载，正在准备加载，或替代显示的 Lookalike 仍在加载。 |
| Waiting for wearer | 副本已准备就绪，正在等待佩戴者客户端加载 avatar，并发送姿势和 avatar 设置（参见 [AAS 参数同步与保存](/avatars/aas-bookkeeping#how-values-reach-other-players)）。 |
| Processing | ChilloutVR 服务器仍在处理 avatar。 |
| Processing paused | 服务器因维护暂停处理。 |
| Failed to load | 无法加载资源包、准备过程失败（例如 Lua 或 WASM 脚本未能在 30 秒内完成初始化）、服务器处理失败，或佩戴者客户端报告无法加载 avatar。 |
| Removed | avatar 已不可用。 |
| Incompatible | 没有适用于观看者的版本（平台不符、版本不受支持、无有效密钥），或玩家正在使用 Build & Test avatar 或预览 Lookalike。 |
| Download size, Decompressed size | avatar 超出观看者设定的下载或解压后的大小限制。 |
| Mature | avatar 带有 `Explicit` 或 `Gore` 标签，且观看者关闭了成人内容显示。 |
| Lookalike | 观看者选择了 Force Lookalike。 |
| Self Moderation | 观看者强制隐藏了该玩家或 avatar。 |
| Visibility | 观看者的 Show Avatars for 设置隐藏了该 avatar。 |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | 观看者过滤的内容标签。 |
| Shown | 观看者选择了 Force Show，且 avatar 已加载。 |
| Not logged in | 登录房间内本地玩家名牌的状态。 |

存在多个原因时，状态会按 Self Moderation、Visibility、上表中的标签顺序显示第一个原因，并追加 ` +`，例如 `Visibility +`。

## Lookalike 所有者设置 [#your-lookalike-settings]

自己上传的 avatar 的详情页面中有 Lookalike 面板，其他人上传的 avatar 没有该面板。面板以静止姿势显示 Lookalike，采用游戏在约 5 秒内能够加载的最高细节层级，可通过拖动旋转预览。面板有两个开关，其设置针对该 avatar 保存在 ChilloutVR 服务器上。下表采用官方文档中的选项名称。

| 开关 | 作用 |
| --- | --- |
| Show my Lookalike to others | 决定其他玩家能否获得该 Lookalike。关闭后，其他玩家不会收到 Lookalike，原本应显示 Lookalike 时会改为显示备用形象。 |
| My Lookalike has none of my avatar's tags | 允许原本因 avatar 的成人内容或 Explicit、Suggestive、Violence、Gore、Horror 标签而只能看到备用形象的玩家看到 Lookalike。此开关针对单次烘焙。 |

保存设置时会显示以下消息之一。

| 消息 | 含义 |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | 已保存。同一实例中已有的其他玩家只有在佩戴者切换 avatar 或重新加入实例后才会收到变更。 |
| This lookalike was replaced. Check the new preview before confirming. | 当前查看的烘焙已被更新的版本替换，面板现已显示新的烘焙结果。 |
| Could not save lookalike settings. | 保存失败。 |
| Unable to load your lookalike settings. Try again. | 面板无法获取 Lookalike 设置。 |

游戏内无法请求重新烘焙。服务器如何烘焙 Lookalike、如何在 Community Hub 上申请重新烘焙，以及哪些材质的烘焙效果较差，见官方 [Lookalike](https://docs.chilloutvr.net/cck/avatar/lookalikes/) 文档。

## 佩戴自己的 Lookalike [#wearing-your-lookalike]

面板中的 Wear Lookalike 可让本地玩家佩戴该 avatar 的 Lookalike，仅在本地客户端生效，以便在镜子中观察形象并测试动作。使用此功能前，必须佩戴已上传且加载完成的 avatar。游戏会重新获取 Lookalike 设置，等待最高细节层级加载（最多 5 秒），随后将 avatar 替换为 Lookalike，由本地玩家的 IK 驱动人形骨架（通用 avatar 的 Lookalike 则以静态模型佩戴），并显示“Wearing lookalike locally”。

| 消息 | 含义 |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | 未佩戴已上传的 avatar、avatar 仍在加载、正在佩戴 Build & Test avatar，或已处于预览状态。 |
| No owner preview is available for this avatar on this platform. | 游戏无法获取 Lookalike 设置，或该 avatar 没有适用于当前平台的 Lookalike。 |
| The lookalike changed. Review the new bake first. | 打开面板后烘焙结果发生了变化，面板现已显示新的烘焙结果。 |
| Could not load the owner preview. | 启动预览时发生错误。 |
| Failed to wear the lookalike. | 无法加载文件或无法创建骨架。后一种情况下，游戏会重新加载原 avatar。 |

预览期间，其他玩家会将佩戴者视为本地测试中的玩家，看到以佩戴者的玩家颜色着色的备用形象，状态为 Incompatible，且不会收到任何 avatar 设置。选择 Reload Avatar 会重新加载预览前佩戴的 avatar 并结束预览，切换 avatar 也会结束预览。

## 本地 avatar 加载期间的形象 [#your-own-avatar-while-it-loads]

下载和加载本地 avatar 期间，本地玩家佩戴以玩家颜色着色的全息备用形象，由本地 IK 驱动人形骨架，切换时保留玩家选定的高度。本地头顶名牌会显示 Queued、Downloading N% 和 Loading 状态。除登录房间这一例外外，只要 avatar 在本地客户端无法加载或被屏蔽，无论原因是什么，本地玩家都会佩戴红色全息备用形象。登录房间内使用普通的备用形象，状态为 Not logged in。本地客户端不会根据自身的大小限制检查本地 avatar。

在桌面模式下，佩戴加载期间的备用形象时，视野会保留相对于原视点的偏移量，待新 avatar 加载完成后再平滑过渡到新 avatar 的视点。

## 烘焙能够呈现的效果 [#what-a-bake-can-show]

Lookalike 的外观完全取决于烘焙结果，每个细节层级只有一张纹理，使用游戏自带的着色器绘制。凡是依赖原 avatar 在运行时使用的着色器、Blend Shape 或动画的效果，均无法在 Lookalike 上呈现，粒子和脚本绘制的内容也无法呈现。通用 avatar 同样会获得 Lookalike，其 Lookalike 为静态模型。

标签开关按每次烘焙分别保存，因此只适用于面板中查看的那次烘焙。Lookalike 缺失、不可用或损坏时，会改为显示备用形象。如果 avatar 没有适用于观看者平台的版本，只要 Lookalike 可用，观看者仍然可以看到它。

## 指针、高亮与脚本 [#pointers-highlighting-and-scripts]

当本地客户端将其他玩家显示为 Lookalike 或备用形象时，该玩家原 avatar 的碰撞体、指针和接触检测组件均不存在于本地，游戏也不会为替代形象添加这些组件。仅保留玩家胶囊体，因此在原 avatar 显示之前，该玩家的手和头部无法在本地客户端激活触发器或接触检测。加载本地 avatar 时佩戴的备用形象采用人形骨架，并且会获得游戏自动生成的接触检测组件。

对于 avatar 尚未在当前客户端加载的玩家，脚本无法获取其 avatar。avatar 仍在加载、等待佩戴者、被屏蔽或过滤、被强制显示为 Lookalike，或因隐藏时间过长而卸载时，WASM 的 `Player.GetWornAvatar()` 返回 `null`。如果玩家仅因距离或显示优先级而被隐藏并显示为 Lookalike，在原 avatar 卸载之前，该方法仍会返回原 avatar，但其根对象处于非活动状态（参见 [Animator 参数](/avatars/animator-parameters#scripting-view)）。Lua 的 avatar 加载和清除事件只会针对原 avatar 触发，Lookalike 和备用形象均不会触发这些事件。显示远端玩家的 Lookalike 时，该玩家的视点和语音点（WASM 的 `Player.GetViewPoint()` 和 `GetVoicePoint()`）均跟随 Lookalike 的头部。

## 日志消息 [#log-lines]

`Player.log`（参见[游戏日志](/logs/)）中的以下日志可用于排查 Lookalike 无法显示或佩戴的原因。

| 日志消息 | 含义 |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | 无法解密或读取下载的文件（Lookalike 下载失败时则记录 `Unable to finish download job for lookalike/<id>`）。可能的原因包括 `Not a lookalike file`、`Lookalike file is cut short`、`Lookalike file is damaged`、`Lookalike file has a broken header`、`Lookalike file has a broken level <n>` 和 `Lookalike file ended early`。如果在 Lookalike 初次加载时发生错误，记录日志的客户端会显示备用形象。如果之后加载最高细节层级时发生错误，则保留较低细节层级的 Lookalike。 |
| `Lookalike for avatar <id> could not be created: <reason>` | 文件已读取，但无法创建其中一个细节层级。处理方式同上。 |
| `Lookalike <key> cannot be worn: its file could not be loaded`（或 `its rig could not be built`） | Wear Lookalike 操作失败。 |
| `Lookalike of avatar <id> cannot be worn: <reason>` | 无法为 Wear Lookalike 创建骨架，例如 `its file has no usable humanoid`。 |
| `Could not display lookalike: <reason>` | Lookalike 面板中的预览失败。 |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | 服务器通知客户端某个 avatar 处理失败。报告问题时附上任务 ID。 |

## 测试方法 [#testing]

1. 打开自己上传的 avatar 的详情页面，进入 Lookalike 面板并旋转预览，检查烘焙结果。
2. 按下 Wear Lookalike，在镜子前活动身体，观察 Lookalike 各部位的弯曲效果。
3. 重新加载原 avatar，再使用第二个客户端或与好友加入同一实例。在对方的 Quick Menu 中，将本地玩家的 Avatar Visibility 设为 Force Lookalike，确认对方能看到 Lookalike，且名牌状态为 Lookalike。靠近对方做出手势，观察 Lookalike 的手指是否跟随原 avatar 的手指，面部是否保持静止。
4. 如果 avatar 带有内容标签，使用屏蔽这些标签的账号，分别在更改标签开关前后进行检查。保存的变更只有在佩戴者切换 avatar 或重新加入实例后才会传给其他玩家。
5. 将 Avatar Visibility 恢复为 Use Content Filter。

## 相关文档 [#related]

[缩放与剔除](/avatars/scaling-and-culling)介绍距离隐藏和通用 avatar，[内容过滤](/cck/content-filtering)介绍过滤器及其检查顺序，[测试与性能工具](/cck/testing-and-performance#local-test-avatars-and-other-players)介绍测试期间其他玩家看到的形象。
