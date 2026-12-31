---
title: "缩放与剔除"
description: "ChilloutVR 的通用缩放（范围、通用 avatar、旧版缩放、OSC），以及远端 avatar 的剔除、Lookalike 替代显示和卸载。"
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "b5d2b85bf110"
---

无论制作者是否提供了缩放菜单，所有 avatar 都可以在游戏内调整大小。观看者无需看到某个远端 avatar 或接收其全部数据时，游戏可以隐藏该 avatar、改为显示 Lookalike 或减少网络数据传输。这些机制决定了其他玩家的客户端上 avatar 的根节点缩放、Animator 和面部动画会如何表现。

## 通用缩放 [#universal-scaling]

通用缩放允许佩戴者为任意 avatar 选择高度，以米为单位表示 avatar 的眼睛高度。avatar 上传并加载后，游戏将 [CVR Avatar](/cck/components/cvr-avatar) 的 View Position 的 Y 值作为其原始眼睛高度，所有缩放都以此为基准。

### 高度范围 [#range]

可设置的高度范围取决于请求来源。

| 来源 | 范围 | 使用位置 |
|--------|-------|---------|
| 玩家 | `0.2` 米到 `5` 米 | Main Menu 中的 Avatar Height 滑动条（起始值为 `0.25` 米）、对应的重置按钮、缩放手势以及玩家页面上的 Copy Height 按钮 |
| OSC | `0.01` 米到 `10000` 米 | `/avatar/eyeheight`，详见 [OSC](/avatars/osc/) |

当前游戏版本中，世界无法限制缩放。游戏预留了世界可设置的高度范围和禁用手动缩放的开关，分别通过 OSC 的 `/avatar/eyeheightmin`、`/avatar/eyeheightmax` 和 `/avatar/eyeheightscalingallowed` 报告对应的值，但 CCK、Lua 和 WASM 都无法设置这些值，因此读取结果始终为 `0.2`、`5` 和 `true`。脚本可以读取高度，但无法设置高度。Lua 使用 `Avatar` 的 `GetHeight`，WASM 使用 `GetInitialHeight()` 和 `GetCurrentHeight()` 获取 `CVR.Player` 的高度，例如 `LocalPlayer.PlayerObject.GetCurrentHeight()`（见 [CVR 绑定](/wasm/api/cvr-bindings)）。

VR 缩放手势的操作方式是双手按住握持键（握拳），再让双手靠拢或分开。关闭 Invert Scale Gesture 时，双手靠拢会增大高度，分开则会减小高度，菜单中该设置的工具提示恰好将方向说反了。Avatar Scale Gesture 设为 Grip + Trigger 时，还需同时按住两个扳机。保持手势期间，游戏会在双手之间显示高度，调整高度经过 avatar 的原始眼睛高度时会自动吸附到该值。

### 缩放的应用方式 [#how-the-scale-is-applied]

本地客户端每帧都会设置 avatar 根节点的缩放。三个轴上的缩放值均为上传时根节点缩放的 Y 值乘以选定高度与原始眼睛高度之比。游戏只使用根节点缩放的 Y 值，因此通用缩放生效时，原本各轴不同的缩放会变为等比缩放。缩放变化后，游戏会调整角色碰撞体（最小为 `0.05`）、活动空间、便携摄像机、菜单和手柄射线的大小。

其他玩家的客户端接收到的是佩戴者的眼睛高度，再根据各自 avatar 副本的眼睛高度和根节点缩放，以相同方式应用该值。玩家的胶囊体也会相应调整，高度至少为 `0.5` 米，半径为 `height / 6`（最小为 `0.05` 米）。

通用 avatar 也适用此规则。只要 avatar 的 View Position 高度大于零，其他玩家的客户端就会根据佩戴者的眼睛高度和该字段的高度缩放通用 avatar 的根节点。通过网络 IK 驱动姿势仍需要人形 avatar。如果本地客户端无法为 avatar 设置 IK（实际情况是 avatar 的 `Animator` 没有人形 Avatar），客户端就会将其作为通用 avatar 同步给其他玩家。其他客户端上的副本不会接收网络 IK，在本应显示人形 Lookalike 或备用形象的情况下，会改为显示游戏的通用替代模型（见 [Lookalike](/avatars/lookalikes)）。

以下玩家设置位于 Settings > Interactions > Avatar Scaling：

| 设置（键） | 默认值 | 含义 |
|---------------|---------|---------|
| Detect Legacy Scaling（`ControlScalingDetectLegacy`） | 开启 | 允许 avatar 自身的缩放动画接管缩放，详见下文。 |
| Persistent Height（`AvatarScalingPersistHeight`） | 关闭 | 切换 avatar 或重启游戏后仍保留选定的高度。关闭时，每个 avatar 都从自身的眼睛高度开始。 |
| Invert Scale Gesture（`GestureAvatarScaleInvert`） | 关闭 | 反转缩放方向，使双手分开时高度增大。 |
| Smooth Scaling（`AvatarScalingSmooth`） | 关闭 | 平滑过渡到新高度，避免直接跳变。 |
| Avatar Scale Gesture（`GestureAvatarScale`） | Grip + Trigger | 可选 Disabled、Grip 或 Grip + Trigger。 |

上次选定的高度保存在 `AvatarHeight` 中（未保存时为 `0`）。

### 旧版缩放动画 [#legacy-scaling-animations]

旧版 avatar 通常使用菜单开关或滑动条播放动画，通过改变根节点缩放调整大小。为避免通用缩放与这类动画冲突，游戏会检测根节点缩放的变化。开启 Detect Legacy Scaling 后，如果距上次通用缩放变化已超过一秒，且根节点缩放变为游戏未写入的值，游戏就会切换到旧版模式，停止覆盖根节点缩放，让动画生效，并将保存的高度调整为对应值。其他玩家接收到的正是该高度，因此也能看到动画改变后的尺寸。

下次使用滑动条、缩放手势或 OSC 时，通用缩放会重新接管并覆盖动画。关闭 Detect Legacy Scaling 时，游戏始终覆盖根节点缩放，根节点的缩放动画不会生效。avatar 加载后的第一秒内也不进行检测，因此设置根节点缩放的默认状态会直接被覆盖。

### OSC 地址 [#osc-endpoints]

缩放数据可通过 OSC 访问，其中只读值也会列在 OSCQuery 中。其他 OSC 接口见 [OSC](/avatars/osc/)。

| 地址 | 方向 | 类型 | 含义 |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | 接收和发送 | float | 当前眼睛高度，单位为米。发送一个浮点数即可设置高度。高度变化或更换 avatar 后，游戏会发送该值。 |
| `/avatar/eyeheightmin` | 发送 | float | 玩家可选的最低高度。 |
| `/avatar/eyeheightmax` | 发送 | float | 玩家可选的最高高度。 |
| `/avatar/eyeheightscalingallowed` | 发送 | bool | 是否允许手动缩放。当前游戏版本中始终为 `true`，详见[高度范围](#range)。 |

### 制作时的缩放配置 [#what-to-do-as-a-creator]

1. 将 [CVR Avatar](/cck/components/cvr-avatar) 的 View Position 设在双眼位置。该字段定义了所有缩放所依据的眼睛高度，视点设得过高会导致 avatar 在任意选定高度下都偏小。通用 avatar 也需注意这一点，只有 View Position 高度大于零时，其他玩家的客户端才会缩放该 avatar。
2. 移除通过动画改变根节点缩放的尺寸开关和滑动条。所有玩家都可以使用通用缩放，关闭 Detect Legacy Scaling 的玩家则无法看到此类动画的效果。
3. 为需要改变尺寸的 avatar 局部部位设置子对象动画，避开根节点。游戏只会覆盖根节点的缩放。位置和旋转也应如此处理。在本地客户端和其他玩家的客户端上，游戏都会在 `Animator` 运行后恢复根节点的局部位置和旋转（见[覆盖槽位与动画层](/avatars/override-slots-and-layers)），因此动画只能移动骨架等子对象。

测试时，调整 Avatar Height 滑动条并在镜中观察 avatar，再从第二个客户端确认其他玩家所见的尺寸是否一致。

## 远端 avatar 剔除 [#remote-avatar-culling]

各客户端分别决定是否渲染每个远端玩家的 avatar，以及应请求多少网络数据。

### 纳入计算的摄像机 [#cameras-that-count]

游戏会根据本地玩家的视野以及启用中的便携摄像机和路径模式判断每个远端玩家是否在画面内。这样，即使本地玩家看向别处，被便携摄像机拍摄的玩家也会被视为在画面内。其他摄像机均不参与计算，包括镜子以及世界和道具内的摄像机。开启 Cull Avatars by View 后，即使通过镜子或世界摄像机的屏幕观察视野外的玩家（见下文），该玩家也会在其中隐藏。

只要玩家根节点距其中任意一台摄像机不超过 `3` 米，或与某台摄像机的前向方向夹角小于约 101 度（点积至少为 `-0.2`），游戏就会将该玩家视为在视野内。判断依据是一个宽锥形范围，而非视锥体。下文中的距离均指到最近一台参与计算的摄像机的距离。

### 剔除条件 [#why-an-avatar-gets-culled]

下列三种剔除条件均可由观看者在 Settings > Content Filters > Avatar Distance Disabling 中设置。全部关闭时，游戏不会因剔除而隐藏 avatar，但距离隐藏默认开启。新建或重置的设置文件默认开启 Disable Avatars at Distance，距离为 `25` 米，同时开启 Filter Friends。游戏会保存所有设置，包括默认值，因此在 2026.6.0 之前已有设置文件的玩家会继续使用已保存的值。如果从未修改过这些设置，则会保留旧默认值，即关闭距离隐藏、距离为 `10` 米且好友不受限制。下表列出当前游戏版本的默认值。

| 原因 | 设置（键） | 默认值 | 规则 |
|--------|---------------|---------|------|
| 距离 | Disable Avatars at Distance（`ContentFilterBlockAvatarsAtDistance`），距离由 Avatars Disable Distance（`ContentFilterBlockAvatarsAtDistanceDistance`，`5` 到 `50` 米）指定 | 开启，`25` 米 | 超过设定距离时隐藏。隐藏的 avatar 进入距离上限以内 `0.5` 米时恢复显示。 |
| 视野 | Cull Avatars by View（`ContentFilterBlockAvatarsOutsideView`） | 关闭 | 处于视野外时隐藏。 |
| 排名 | Use Max Avatar Limit（`ContentFilterBlockAvatarsUseMaximumLimit`），数量由 Max Shown Avatar Limit（`ContentFilterBlockAvatarsMaximumLimit`，`5` 到 `50`）指定 | 关闭，`10` | 仅按距离由近到远显示至数量上限。已显示的 avatar 在排序时享有 `1.5` 米的距离优势，避免在边界反复显隐。 |

Filter Friends（`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`）默认开启，因此好友同样受距离和排名剔除影响。观看者关闭该设置后，好友不再受这两种剔除规则限制，也不占用排名名额。旧版用于控制是否在远处显示占位 avatar 的开关已移除，隐藏的 avatar 会改为显示对应的 Lookalike。

名牌单独进行剔除，只有玩家处于视野内且距离不超过 `25` 米时才会显示。

### 剔除过程 [#what-happens-when-an-avatar-is-culled]

avatar 因距离或排名隐藏期间，只要玩家仍在视野内，或 Cull Avatars by View 处于关闭状态，观看者的客户端就会改为渲染该玩家的 [Lookalike](/avatars/lookalikes) 或备用形象，并通过网络 IK 驱动其姿势。因 Cull Avatars by View 而隐藏的玩家则完全不会被渲染。

1. avatar 被剔除的当帧，游戏将核心参数 `IsAnimatorEnabled` 设为 `false`，Animator 仍会根据该值求值一次。可利用该参数将 avatar 切换到适合冻结的状态（见 [Animator 参数](/avatars/animator-parameters)）。
2. 下一帧，游戏停用 avatar 的根 GameObject，改为显示 Lookalike。Animator 在禁用期间保留状态。
3. 隐藏期间，客户端停止应用来自玩家移动数据的核心参数，也停止接收该玩家的 [Advanced Avatar Settings（AAS）](/avatars/aas-bookkeeping) 值。
4. avatar 恢复显示时，游戏先写入当帧的网络姿势，再在帧结束时显示 avatar，同时隐藏 Lookalike。根节点重新激活，`IsAnimatorEnabled` 恢复为 `true`，最新的 AAS 值随即应用，全部核心参数值也会重新写入，并强制启用 `CancelEmote` 一帧。

根节点停用后，avatar 上的所有功能都会停止运行，包括 Animator、Dynamic Bones 和 Magica Cloth（见[动态模拟](/avatars/dynamics)）、Unity 约束、粒子、音源、灯光、Lua 脚本、Custom Render Texture 更新，以及任何仅在所属 GameObject 激活时运行的功能。avatar 之外的功能则继续运行，包括玩家语音、玩家的胶囊碰撞体（仍按玩家高度调整大小）、名牌、根节点位置、替代显示的 Lookalike 以及网络数据（见[网络 IK 关注级别](#network-ik-interest)）。

如果 avatar 因距离或排名持续隐藏，且时长超过 Unload Hidden Avatars After 的设定值（Settings > Experimental > Remote Avatar Optimizations，`ExperimentalDormantAvatarSeconds`，默认 `60`，`0` 表示保持加载），游戏会将其完全卸载，待其回到范围内时重新下载并构建。视野剔除不会触发卸载。卸载期间仍会显示 Lookalike，玩家回到范围内时，名牌会显示 Queued、Downloading N% 和 Loading 等状态，直至 avatar 恢复显示。重新加载的 avatar 会从初始状态开始运行，所有组件均会重新初始化。玩家因上述任意一种原因隐藏时，avatar 的下载也会暂缓，因此在远处加入实例的玩家会一直以 Lookalike 显示，直到进入范围内。

即使远端 avatar 的所有渲染器都不在画面内，只要该 avatar 未被隐藏，动画就会继续运行。游戏将所有 avatar 的 `Animator` 都设为 Always Animate，包括本地 avatar 和其他玩家的副本，因此状态机会持续运行，也会持续写入骨骼。只有游戏自身的距离、视野和排名剔除会停用整个 avatar，使动画停止。

开启 Dehumanize Remote Avatars（位于同一设置分类，默认关闭）后，观看者的客户端在通过网络 IK 驱动其他玩家的 avatar 时，会暂时移除其人形骨架，前提是该 avatar 最多有 256 个动画层和 1024 个参数。播放表情动作时，客户端会恢复人形骨架，并保留 Animator 的状态。菜单提示此功能可能导致表情动作播放不流畅，并重置正在进行的过渡。

## 网络 IK 关注级别 [#network-ik-interest]

除了控制显隐，每个观看者的客户端还会根据玩家距参与计算的摄像机的距离减少接收的追踪数据，距离越远，接收到的数据越少。avatar 隐藏或处于视野外时，接收到的数据还会进一步减少。具体距离档位由服务器决定。

游戏只对视野内的玩家请求面部追踪、眼动追踪和手指数据。关注级别下降时，先停止请求面部和眼动追踪数据，再停止请求手指数据。关注级别最低时，传输的数据基本只剩根节点数据，身体数据的更新频率也受到限制。玩家隐藏后以 Lookalike 显示时，观看者客户端仍会按对应距离的正常频率接收身体数据更新，但没有面部、眼动或手指数据。只有完全不渲染的隐藏玩家（开启 Cull Avatars by View 时处于视野外的玩家）才会采用隐藏 avatar 的较低关注级别。

远端 avatar 的关注级别不再包含面部数据时，游戏会禁用该副本的口型同步和眼球转动。因此，音素口型、眨眼、眼球转动以及 [OSC 面部追踪](/avatars/osc-face-tracking) 值都会停止更新，直到玩家重新靠近并进入视野。制作依赖面部追踪参数的效果时，需要考虑到远处或处于观看者身后的 avatar 不会显示这些动作。

## 相关内容 [#related]

[Animator 参数](/avatars/animator-parameters)列出 `IsAnimatorEnabled` 和其他核心参数，[Lookalike](/avatars/lookalikes)介绍 avatar 隐藏后观看者所见的替代形象，[OSC](/avatars/osc)介绍其余 OSC 接口，View Position 则在 [CVR Avatar](/cck/components/cvr-avatar) 上设置。
