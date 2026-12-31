---
title: "OSC 面部追踪"
description: "OSC 面部追踪：/avatar/parameters 浮点、眼部及 Unified Expressions 名、v2/ 前缀、OSCQuery、面部追踪数据块"
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

电脑上的面部追踪软件可以通过 OSC 以两种方式驱动 avatar 的面部表情：逐个向 `/avatar/parameters/<Name>` 发送浮点值，或向 `/tracking/face/v1` 发送一个 102 字节的数据块。选用 OSC 作为面部追踪模块后，游戏可以读取任一格式的数据，并通过 avatar 上的 [CVR Face Tracking](/cck/components/cvr-face-tracking) 组件呈现表情。本页列出参数名和字节顺序，端口及其他 OSC 接口见 [OSC](/avatars/osc/)。

## 启用方式 [#turning-it-on]

在 Settings > Implementation > Face tracking > Eye Tracking Module 和 Mouth Tracking Module 中选择 OSC。两个模块可以分别选择。OSC 本身也必须开启（见 [OSC](/avatars/osc/)）。OSC 模块只在 OSC 服务器运行期间报告数据，最后一次收到可识别的值后经过 5 秒便停止报告，直到收到新数据。Local Player Eye Tracking 和 Local Player Mouth Tracking 两种[参数流](/avatars/parameter-streams/)类型读取的也是这一状态。

## 浮点值写入 Animator 和面部追踪模块 [#floats-feed-the-animator-and-face-tracking]

向 `/avatar/parameters/<Name>` 发送浮点值时，如果 avatar 声明了完全同名的 Animator 参数，游戏会像处理其他 OSC 参数写入一样更新该参数。同时，正在使用的 OSC 面部追踪模块也会收到该值，并根据最后一个 `/` 之后的名称进行匹配。因此，无论 Animator 是否声明了相应名称，`/avatar/parameters/EyeLidRight` 和 `/avatar/parameters/v2/EyeLidRight` 都会驱动面部追踪中的 `EyeLidRight`。

Animator 则按完整名称匹配：`v2/EyeLidRight` 只会写入名称恰好为 `v2/EyeLidRight` 的参数。因此，带前缀的名称不会与自定义的无前缀参数冲突。整数值、布尔值以及不带参数的消息只会写入 Animator 参数，面部追踪仅接收浮点值。

## 眼部与眉部参数 [#eye-and-brow-parameters]

OSC 眼动追踪模块识别以下参数名。

| 参数 | 效果 |
| --- | --- |
| `EyeLeftX`、`EyeLeftY`、`EyeRightX`、`EyeRightY` | 左右眼各自的视线方向，取值为 `-1` 到 `1`。模块结合两眼方向计算注视点，同时根据数值的正负分别驱动向左、向右、向上和向下看的表情。 |
| `EyeLidRight`、`EyeLidLeft` | `0` 表示闭眼，`0.75` 表示自然睁眼，`1` 表示睁大眼睛。闭眼时从 `0.75` 减小到 `0`，睁大时从 `0.75` 增大到 `1`。 |
| `EyeSquintRight`、`EyeSquintLeft` | 眯眼程度，直接写入收到的值。 |
| `PupilDiameterRight`、`PupilDiameterLeft` | 左右眼各自的瞳孔大小。模块持续记录收到的最小值和最大值。高于范围中点的值驱动瞳孔放大，低于中点的值驱动瞳孔收缩。 |
| `BrowPinchRight`、`BrowPinchLeft` | 眉毛向眉心收拢。 |
| `BrowLowererRight`、`BrowLowererLeft` | 眉毛下压。 |
| `BrowInnerUpRight`、`BrowInnerUpLeft` | 眉毛内侧上抬。 |
| `BrowOuterUpRight`、`BrowOuterUpLeft` | 眉毛外侧上抬。 |

`PupilDiameterRight` 和 `PupilDiameterLeft` 取代了早期游戏版本中两眼共用的 `PupilDilation` 参数。模块在运行中逐渐确定范围，因此刚启动时收到的数值可能映射得不均匀。

## 口部、下颌和舌部参数（Unified Expressions） [#mouth-jaw-and-tongue-unified-expressions]

OSC 口部追踪模块将每个 Unified Expressions v2 参数名映射到一个口部表情，识别的名称如下。

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

当前游戏版本新增了 `SoftPalateClose`、`ThroatSwallow`、`NeckFlexRight` 和 `NeckFlexLeft`。

### 有符号口部参数 [#signed-mouth-parameters]

部分参数使用一个有符号浮点值，模块根据数值的正负分别驱动一对表情。

| 参数 | 正值对应的表情 | 负值对应的表情 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 右脸颊鼓起 | 右脸颊内吸 |
| `CheekPuffSuckLeft` | 左脸颊鼓起 | 左脸颊内吸 |
| `JawX` | 下颌右移 | 下颌左移 |
| `JawZ` | 下颌前移 | 下颌后移 |
| `MouthUpperX` | 口部上半部右移 | 口部上半部左移 |
| `MouthLowerX` | 口部下半部右移 | 口部下半部左移 |
| `TongueX` | 舌头右移 | 舌头左移 |
| `TongueY` | 舌头上抬 | 舌头下压 |
| `TongueArchY` | 舌面上拱 | 舌面下弯 |
| `TongueShape` | 正向舌形 | 负向舌形 |

如果 avatar 声明了其中某个参数名，相应的 Animator 参数仍会收到原始有符号浮点值。只有面部追踪模块会按正负值拆分表情。

## OSCQuery [#oscquery]

OSCQuery 会在 `/avatar/parameters/` 下列出 avatar 声明的全部参数。OSC 眼动追踪模块运行期间，还会列出 `v2/EyeLeftX`、`v2/EyeLeftY`、`v2/EyeRightX`、`v2/EyeRightY`、`v2/EyeLidRight` 和 `v2/EyeLidLeft`。如果 avatar 上有 CVR Face Tracking 组件，OSC 眼动追踪模块运行期间还会加入其他带 `v2/` 前缀的眼部参数名（如 `v2/EyeSquintRight`、`v2/PupilDiameterRight`），OSC 口部追踪模块运行期间则会加入所有带 `v2/` 前缀的口部参数名。如果已有自定义参数以相应名称结尾，就不会再添加该名称。这样，即使创作者没有逐一声明表情参数，支持 OSCQuery 的应用也能找到每种表情的输入通道。

OSCQuery 还列出只读布尔值 `/avatar/avatarfullfacetracking`。当 avatar 上有 CVR Face Tracking 组件，没有名称以 `v2/` 开头或包含 `/v2/` 的同步参数，且 OSC 眼动或口部追踪模块正在运行时，该值为真。发送端应用可以读取此标志（游戏每次更换 avatar 后也会发送该值），选择使用面部追踪数据块或 `/avatar/parameters/` 通道。

## 面部追踪数据块 [#face-blob]

游戏还支持通过 `/tracking/face/v1` 接收一条 OSC 消息，其中唯一的参数是长度恰好为 102 字节的二进制数据块。每个 Unified Expressions 表情占 1 字节，取值 `0` 到 `255` 映射为 `0` 到 `1`。OSC 眼动追踪模块读取前 26 字节，OSC 口部追踪模块读取其余 76 字节。游戏会忽略长度不符的数据块或包含多个参数的消息，同一帧收到多个数据块时只使用最新的一个。每只眼睛的视线方向根据该眼的四种视线表情计算得出。

| 字节 | 表情（按顺序） |
|-------|------------------|
| `0` 到 `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` 到 `9` | EyeClosedRight, EyeClosedLeft |
| `10` 到 `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` 到 `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` 到 `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` 到 `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` 到 `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` 到 `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` 到 `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` 到 `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` 到 `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## 测试 [#testing]

开启 Settings > Implementation > OSC > Enable Verbose Logging，在游戏日志中查找 `[Receiving] Found handler and Queued action for /tracking/face/v1` 或所发送的参数地址（见 [OSC](/avatars/osc/#testing-your-setup)）。其他玩家只有在靠近并注视佩戴者时才能看到面部表情变化，见[缩放与剔除](/avatars/scaling-and-culling/#network-ik-interest)。
