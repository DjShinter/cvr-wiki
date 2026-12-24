---
title: "缩放与剔除"
description: "当前游戏版本中的通用 avatar 缩放，包括高度范围、缩放应用方式、旧版缩放动画和 OSC 地址，以及远端 avatar 的剔除和网络数据限流。"
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

无论制作者是否提供了缩放菜单，任何 avatar 都可在游戏内调整大小。在观看者无需显示远端 avatar 或接收其全部数据时，游戏可以隐藏该 avatar 或减少网络传输。这些机制决定其他玩家的客户端如何处理 avatar 的根节点缩放、Animator 和面部动画。

## 通用缩放 [#universal-scaling]

通用缩放允许佩戴者为任意 avatar 选择高度，以米为单位表示双眼高度。加载时，游戏读取 [CVR Avatar](/cck/components/cvr-avatar) 的 View Position 的 Y 值，作为 avatar 的原始双眼高度。所有缩放均以此高度为基准。逻辑位于 `Assembly-CSharp.dll` 中的 `ABI_RC.Systems.AvatarScaling.UniversalScaling` 和 `ABI_RC.Core.Player.PlayerSetup`。

### 高度范围 [#range]

允许的高度范围取决于请求来源。

| 来源 | 范围 | 使用位置 |
|--------|-------|---------|
| 用户 | `0.2` 米到 `5` 米，或世界规则规定的更窄范围 | Avatar Scale 滑动条、缩放手势、重置高度操作、玩家页面的 Copy Height 按钮 |
| 外部 | `0.01` 米到 `10000` 米，若世界设有范围则使用该范围 | OSC `/avatar/eyeheight` 和模组 |
| 世界 | `0.01` 米到 `10000` 米 | 世界规则 |

世界规则可以禁用手动缩放，也可以缩小用户可选范围，上下限均限制在 `0.2` 到 `5` 米内。离开世界后，规则会清除。若高度曾由世界设置，则恢复为玩家自行选择的高度。当前版本的 CCK、Lua 或 WASM 均无法设置这些规则，只有模组可以。禁用手动缩放时，游戏会忽略用户请求和 OSC 请求。脚本可读取高度，例如用 Lua `Avatar` 的 `GetHeight`，或 WASM 的 `GetInitialHeight` 和 `GetCurrentHeight`，详见 [CVR 绑定](/wasm/api/cvr-bindings)，但无法设置高度。

### 缩放的应用方式 [#how-the-scale-is-applied]

游戏每帧在本地客户端写入 avatar 根节点的 `localScale`。

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` 是上传 avatar 时的根节点缩放，游戏只取其 Y 分量。因此，通用缩放生效时，根节点原有的非均匀缩放会变为等比缩放。缩放改变后，游戏会调整角色碰撞体（最小为 `0.05`）、活动空间、便携摄像机、菜单和手柄射线的大小。

本地客户端在网络根节点数据中发送双眼高度。其他客户端根据各自副本的双眼高度和根节点缩放，以相同方式应用该高度，并将玩家胶囊体调整为至少 `0.5` 米高，半径为 `height / 6`（最小为 `0.05` 米）。远端缩放依赖网络 IK 骨架，因此仅适用于人形 avatar。

| 设置键 | 默认值 | 含义 |
|-------------|---------|---------|
| `AvatarHeight` | `0`（未保存） | 上次选定的高度，单位为米。 |
| `AvatarScalingPersistHeight` | `false` | 切换 avatar 时保留该高度。关闭时，每个 avatar 都从自身双眼高度开始。 |
| `AvatarScalingSmooth` | `false` | 平滑过渡到新高度。 |
| `GestureAvatarScale` | `2` | VR 缩放手势，`0` 表示禁用，`1` 表示握持键，`2` 表示握持键和扳机。 |
| `GestureAvatarScaleInvert` | `false` | 交换放大和缩小对应的手部动作。 |
| `ControlScalingDetectLegacy` | `true` | 检测缩放动画，详见下文。 |

### 旧版缩放动画 [#legacy-scaling-animations]

旧版 avatar 可通过菜单开关或滑动条播放动画，改变根节点的 `localScale`。为避免与通用缩放冲突，游戏会检测这类变化。开启旧版检测后，如果距上次通用缩放变化已超过一秒，且根节点缩放变为游戏未写入的值，游戏便会切换到旧版模式，停止覆盖根节点缩放，允许动画生效，并将保存的高度设为对应值（`initialEyeHeight * animatedScale.y / InitialScale.y`）。该高度也会通过网络同步，因此其他玩家能看到动画改变后的尺寸。

下次使用滑动条、手势或 OSC 时，通用缩放会恢复并覆盖缩放动画。关闭旧版检测时，游戏始终覆盖根节点缩放，根节点的缩放动画不会生效。avatar 加载后的第一秒也不会检测，因此设置根节点缩放的默认状态会被覆盖。

### OSC 地址 [#osc-endpoints]

OSC avatar 模块公开缩放数据，只读值也会列在 OSCQuery 中。其他 OSC 接口见 [OSC 面部追踪](/avatars/osc-face-tracking)。

| 地址 | 方向 | 类型 | 含义 |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | 接收和发送 | float | 当前双眼高度，单位为米。发送一个浮点数可从外部请求设置高度。高度变化或更换 avatar 后，游戏会发送该值。 |
| `/avatar/eyeheightmin` | 发送 | float | 用户可选的最低高度。 |
| `/avatar/eyeheightmax` | 发送 | float | 用户可选的最高高度。 |
| `/avatar/eyeheightscalingallowed` | 发送 | bool | 世界规则禁用缩放时为 `false`，此时游戏会忽略对 `/avatar/eyeheight` 的写入。 |

### 制作时的缩放配置 [#what-to-do-as-a-creator]

1. 将 [CVR Avatar](/cck/components/cvr-avatar) 的 View Position 设在双眼位置。该点定义所有缩放的基准高度，位置过高会导致 avatar 在任意选定高度下都偏小。
2. 移除通过动画改变根节点缩放的尺寸开关和滑动条。所有玩家均可使用通用缩放，关闭旧版检测的玩家则看不到此类动画的效果。
3. 为需要改变尺寸的局部部位设置子对象动画。游戏只会覆盖根节点的缩放。

## 远端 avatar 剔除 [#remote-avatar-culling]

各客户端分别决定是否渲染每个远端 avatar，以及应请求多少网络数据。相关代码位于 `Assembly-CSharp.dll`，由 `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` 及其 `CullingJob` 处理。

### 纳入计算的摄像机 [#cameras-that-count]

游戏会按一组摄像机判断每个远端玩家的位置，包括本地玩家的视角（活动的音频监听器）以及最多八台重要摄像机。便携摄像机和路径摄像机会将自己注册为重要摄像机，因此它们拍摄的 avatar 即使不在玩家视线内，也会被视为在画面中。只有激活且启用的摄像机参与计算，镜子不在列表内。

只要玩家根节点距其中任意一台摄像机不超过 `3` 米，或与摄像机前向方向的夹角小于约 101 度（点积至少为 `-0.2`），游戏便将该玩家视为在视野内。这是宽锥形范围测试。下文中的距离均指到最近一台参与计算的摄像机的距离。

### 剔除条件 [#why-an-avatar-gets-culled]

观看者可在内容过滤器中分别启用下列三种隐藏规则。全部关闭时，游戏不会因剔除而隐藏 avatar。

| 原因 | 设置键 | 默认值 | 规则 |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`，距离由 `ContentFilterBlockAvatarsAtDistanceDistance` 指定 | 关闭，`10` 米 | 超过距离上限时隐藏，重新进入上限以内 `0.5` 米时恢复显示。 |
| `View` | `ContentFilterBlockAvatarsOutsideView` | 关闭 | 超出视野时隐藏。 |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`，数量由 `ContentFilterBlockAvatarsMaximumLimit` 指定 | 关闭，`10` | 按距离由近到远显示，直至达到数量上限。已显示的 avatar 在排序时享有 `1.5` 米的距离优势，避免在边界反复显隐。 |

除非观看者启用 `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`，好友不受距离和排名剔除影响，也不占用排名名额。

名牌单独剔除。玩家位于视野内且距离不超过 `25` 米时，其名牌才会显示。

### 剔除过程 [#what-happens-when-an-avatar-is-culled]

1. 将核心参数 `IsAnimatorEnabled` 设为 `false`。游戏在 avatar 被剔除的当帧写入该值，Animator 仍会据此求值一次。可借此将 avatar 切换到适合冻结的状态，详见 [Animator 参数](/avatars/animator-parameters)。
2. 停用 avatar 的根 GameObject。此操作发生在下一帧，Animator 在禁用期间保留状态。
3. 暂停应用移动数据包中的核心参数，并取消订阅该玩家的[高级 Avatar 设置](/avatars/aas-bookkeeping)数据流。隐藏期间，客户端不会应用这些更新。
4. 重新启用根节点以恢复显示。游戏将 `IsAnimatorEnabled` 改回 `true`，应用缓冲的 AAS 值并重写完整的核心参数值，同时强制开启 `CancelEmote` 一帧。

根节点停用后，avatar 上的 Animator、Dynamic Bones 和 Magica Cloth（见[动态模拟](/avatars/dynamics)）、Unity 约束、粒子、音源、灯光、Lua 脚本、Custom Render Texture 更新，以及其他仅在所属 GameObject 激活时运行的功能都会停止。avatar 之外的功能继续运行，包括玩家语音、仍按网络高度调整的玩家胶囊碰撞体、名牌、根节点位置和降低关注级别后的网络数据。

若 avatar 因距离或排名持续隐藏超过 `ExperimentalDormantAvatarSeconds`（默认为 `60` 秒），游戏将其完全卸载，回到范围内时再下载并重新构建。因视野剔除的 avatar 不会被卸载。

可见的远端 avatar 仍受 Unity 自身的剔除规则影响。游戏将其 Animator 的剔除模式设为 Cull Update Transforms，因此离开画面后状态机依然运行，但所有渲染器都不可见时不会写入骨骼。

## 网络 IK 关注级别 [#network-ik-interest]

除控制显隐外，每个客户端还会向服务器报告自己对各远端玩家的关注级别。该数值根据距最近参与计算的摄像机的距离、avatar 是否已渲染以及是否在视野内，按玩家分别计算，并设有 `0.5` 米的滞回区间以避免反复切换。变化值每 `0.15` 秒最多发送一次，服务器据此降低相应玩家网络 IK 数据包的大小和发送频率，类似语音流量控制。

游戏只对视野内的玩家请求面部、眼动和手指追踪数据。关注级别下降时，先停止请求面部和眼动追踪数据，再停止请求手指数据。关注级别最低时，数据包基本只携带根节点数据，身体肌肉的更新频率受限。隐藏的 avatar 另有较低的关注级别。具体距离档位由服务器协议规定，`Assembly-CSharp.dll` 并未公开这些值。

远端 avatar 的关注级别不再包含面部数据时，游戏会禁用它的口型同步和眼球转动组件。该副本上的音素口型、眨眼、眼球转动及 [OSC 面部追踪](/avatars/osc-face-tracking)值会停止更新，直至玩家重新靠近并进入视野。制作依赖面部追踪参数的效果时，应考虑到远处或观看者身后的 avatar 不会显示此类动作。

## 相关内容 [#related]

[Animator 参数](/avatars/animator-parameters)列出 `IsAnimatorEnabled` 和其他核心参数，[OSC 面部追踪](/avatars/osc-face-tracking)介绍其余 OSC 接口，View Position 则在 [CVR Avatar](/cck/components/cvr-avatar) 上设置。
