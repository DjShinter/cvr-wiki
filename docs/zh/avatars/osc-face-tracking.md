---
title: "OSC 面部追踪"
description: "OSC 参数写入 Animator 和面部追踪缓冲区的机制，以及 CVR 的 OSC 模块支持的完整 Unified Expressions 参数列表，涵盖眼部、眉部、口部、下颌和舌头。"
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

发往 `/avatar/parameters/<Name>` 的每个 OSC 浮点值都会同时进入 avatar 的 Animator 参数队列和面部追踪参数队列。因此，只要当前选用的面部追踪模块是 OSC 眼部或口部追踪模块，即使 Animator 未声明本页列出的参数名，这些参数也能驱动对应的面部追踪模块。OSC 的 `int` 和 `bool` 值只会更新 Animator 参数。眼部和口部模块一旦连续 5 秒未收到可识别的参数，就会停止报告数据。

## Animator 与面部追踪的参数队列 [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` 解析消息地址和参数值的类型，据此将参数送入相应的队列。

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

面部追踪载荷中的参数哈希仅根据路径以 `/` 分隔后的最后一段计算。

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

因此，`/avatar/parameters/EyeLidRight` 和 `/avatar/parameters/v2/EyeLidRight` 会得到相同的面部追踪参数哈希，而 avatar 的 Animator 参数队列使用完整的剩余路径（`v2/EyeLidRight`）作为参数名。带前缀的 VRC 风格名称因此会与无前缀的 Animator 参数区分开，只有 avatar 声明了 `v2/Foo` 这样包含前缀的完整参数名时才会匹配。

写入 Animator 统一通过 `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`，详见[参数写入方式](/avatars/parameter-setters/)。

## 眼部与眉部参数 [#eye-and-brow-parameters]

下表列出 OSC 眼部追踪模块（`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`）识别的参数及其作用。

| 参数 | 效果 |
| --- | --- |
| `EyeLeftX`、`EyeLeftY`、`EyeRightX`、`EyeRightY` | 左右眼各自的视线方向，取值为 `-1` 到 `1`。模块根据两眼的方向计算注视点，同时根据数值的正负驱动向左、向右、向上和向下看的表情。 |
| `EyeLidRight`、`EyeLidLeft` | 用 `InverseLerp(0.75, 0, value)` 计算闭眼程度（输入为 `0` 时完全闭眼），用 `InverseLerp(0.75, 1, value)` 计算眼睛睁大的程度。 |
| `EyeSquintRight`、`EyeSquintLeft` | 表示眯眼程度，直接写入收到的值。 |
| `PupilDiameterRight`、`PupilDiameterLeft` | 左右眼各自的瞳孔大小。模块使用已收到的最小值和最大值确定范围，高于范围中点的值驱动瞳孔放大，低于中点的值驱动瞳孔收缩。 |
| `BrowPinchRight`、`BrowPinchLeft` | 双眉向眉心收拢的程度。 |
| `BrowLowererRight`、`BrowLowererLeft` | 眉毛下压的程度。 |
| `BrowInnerUpRight`、`BrowInnerUpLeft` | 眉毛内侧上抬的程度。 |
| `BrowOuterUpRight`、`BrowOuterUpLeft` | 眉毛外侧上抬的程度。 |

`PupilDiameterRight` 和 `PupilDiameterLeft` 取代了早期游戏版本中两眼共用的 `PupilDilation`。由于模块在运行时才根据收到的值确定范围，启动后最先收到的几个值可能映射得不均匀。

## 口部、下颌和舌部参数（Unified Expressions） [#mouth-jaw-tongue-unified-expressions]

OSC 口部追踪模块（`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`）识别下列 Unified Expressions v2 参数名，并将每个参数映射到一个口部表情。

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

### 按正负值区分表情的口部参数 [#bipolar-mouth-parameters]

部分口部参数用同一个有符号浮点值驱动一对表情。模块根据数值的正负，选择要写入的 Unified Expressions 表情槽位。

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

按正负值分流只发生在面部追踪模块中，写入 Animator 参数的仍是原始有符号浮点值。

## 追踪数据超时 [#timeout]

眼部和口部追踪模块都会记录最近一次收到可识别参数的时间。如果连续 5 秒未再收到这类参数，`IsDataAvailable()` 就会返回 `false`，直到收到新数据。OSC 服务器未运行时也返回 `false`。

## OSCQuery 参数接口 [#oscquery-surface]

OSC 服务器绑定后，`OSCAvatarModule.SetupOSCQuery` 会在 `/avatar/parameters/...` 下公开 avatar 的所有参数。当前使用 OSC 眼部追踪模块时，还会注册带 `v2/` 前缀的眼部参数名，例如 `v2/EyeLeftX`、`v2/EyeLidRight`、`v2/PupilDiameterRight`。口部追踪模块也按同样的规则注册参数，即使这些名称未在 avatar 的 Animator 中声明。这样，远端 OSCQuery 客户端就可以通过标准的 `/avatar/parameters/` 通道发送面部追踪数据，创作者无需逐一声明每种表情。

:::note[public-nightly 分支更新]
从构建版本 27002562（2026-11-29）起，游戏也能通过 `/tracking/face/v1` 接收一条包含全部面部追踪数据的 OSC 消息。消息只接受一个参数，即长度恰好为 102 字节的二进制数据块，每个 Unified Expressions 表情占 1 字节，取值 0 到 255 映射为 0 到 1。OSC 眼部追踪模块读取前 26 字节，口部追踪模块读取其余 76 字节。游戏会忽略长度不符的数据块。OSCQuery 还列出两个只读项。`/avatar/name` 是当前 avatar 的名称，类型为字符串。`/avatar/avatarfullfacetracking` 为布尔值，只有当前 avatar 支持面部追踪、没有名称以 `v2/` 开头的同步参数，且 OSC 眼部或口部追踪模块正在运行时才为真。发送端应用可根据该标志选择发送二进制数据块或使用 `/avatar/parameters/` 通道。
:::
