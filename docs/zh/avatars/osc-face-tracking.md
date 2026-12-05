---
title: "OSC 面部追踪"
description: "OSC 如何把参数同时写入 Animator 和面部追踪缓冲区，以及 CVR 的 OSC 模块识别的完整 Unified Expressions 参数列表，涵盖眼睛、眉毛、嘴部、下颌和舌头。"
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

每个发送到 `/avatar/parameters/<Name>` 的 OSC 浮点值都会进入两个队列，分别供角色 Animator 参数和面部追踪参数使用。如果当前使用的是 OSC 眼部或口部追踪模块，即使你没有在 Animator 中声明本页列出的参数名，它们也能驱动面部追踪。OSC 的 `int` 和 `bool` 值只会更新 Animator 参数。OSC 眼部和口部模块如果有 5 秒没收到能识别的参数，就会停止报告数据。

## 同时写入两个队列

`OSCAvatarModule.HandleIncoming` 会解析地址和值的类型。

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

面部追踪数据的参数哈希只用路径按 `/` 分隔后的最后一段计算。

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

因此，`/avatar/parameters/EyeLidRight` 和 `/avatar/parameters/v2/EyeLidRight` 会得到相同的面部追踪参数哈希。角色的 Animator 参数队列则用完整的剩余路径（`v2/EyeLidRight`）作为参数名。这样，带前缀的 VRC 风格名称会与不带前缀的 Animator 参数区分开。要让带前缀的名称匹配角色参数，就要按完整名称声明，例如 `v2/Foo`。

写入 Animator 时，一律调用 `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`，详见[参数写入方式](/avatars/parameter-setters/)。

## 眼部与眉部参数

OSC 眼部模块（`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`）能识别下列名称。

| 参数 | 效果 |
| --- | --- |
| `EyeLeftX`、`EyeLeftY`、`EyeRightX`、`EyeRightY` | 每只眼睛的视线方向，范围为 `-1` 到 `1`。模块会合成注视点，还会按正负号拆分成向左、向右、向上和向下看的表情。 |
| `EyeLidRight`、`EyeLidLeft` | 闭眼程度为 `InverseLerp(0.75, 0, value)`（`0` 时完全闭眼），睁大眼睛的程度为 `InverseLerp(0.75, 1, value)`。 |
| `EyeSquintRight`、`EyeSquintLeft` | 眯眼程度，原值写入。 |
| `PupilDiameterRight`、`PupilDiameterLeft` | 每只眼睛的瞳孔大小。模块记录收到过的最小值和最大值。高于中点的值驱动瞳孔放大，低于中点的值驱动瞳孔收缩。 |
| `BrowPinchRight`、`BrowPinchLeft` | 眉毛向中间收拢。 |
| `BrowLowererRight`、`BrowLowererLeft` | 压低眉毛。 |
| `BrowInnerUpRight`、`BrowInnerUpLeft` | 抬高眉毛内侧。 |
| `BrowOuterUpRight`、`BrowOuterUpLeft` | 抬高眉毛外侧。 |

`PupilDiameterRight` 和 `PupilDiameterLeft` 取代了早期游戏版本中共用的 `PupilDilation` 参数。取值范围是模块在运行时根据收到的值确定的，所以模块刚启动时，最初几个值的映射可能不均匀。

## 嘴部、下颌和舌头（Unified Expressions）

OSC 口部模块（`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`）将每个 Unified Expressions v2 名称对应到一个口部表情。它能识别以下名称。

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

`SoftPalateClose`、`ThroatSwallow`、`NeckFlexRight` 和 `NeckFlexLeft` 是当前游戏版本新增的参数。

### 正负值对应不同表情的口部参数

有些参数用一个有符号浮点数表示两种表情。模块根据数值的正负，将它分别写入 Unified Expressions 对应的两个槽位之一。

| 参数 | 正值写入 | 负值写入 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 鼓起右脸颊 | 吸入右脸颊 |
| `CheekPuffSuckLeft` | 鼓起左脸颊 | 吸入左脸颊 |
| `JawX` | 下颌向右 | 下颌向左 |
| `JawZ` | 下颌向前 | 下颌向后 |
| `MouthUpperX` | 嘴部上半边向右 | 嘴部上半边向左 |
| `MouthLowerX` | 嘴部下半边向右 | 嘴部下半边向左 |
| `TongueX` | 舌头向右 | 舌头向左 |
| `TongueY` | 舌头向上 | 舌头向下 |
| `TongueArchY` | 舌面向上拱 | 舌面向下弯 |
| `TongueShape` | 舌形正向 | 舌形负向 |

只有面部追踪模块会按正负拆分，Animator 参数仍会收到原始有符号浮点值。

## 超时

两个模块都会记录最近一次收到可识别参数的时间。超过 5 秒没收到时，`IsDataAvailable()` 会返回 `false`，直到有新数据到达。OSC 服务器未运行时也会返回 `false`。

## OSCQuery 公开的参数

OSC 服务器绑定后，`OSCAvatarModule.SetupOSCQuery` 会在 `/avatar/parameters/...` 下公开角色的所有参数。如果当前使用的是 OSC 眼部模块，即使角色的 Animator 未声明这些名称，也会添加带 `v2/` 前缀的眼部参数名（如 `v2/EyeLeftX`、`v2/EyeLidRight`、`v2/PupilDiameterRight`）。OSC 口部模块也一样。这样，远端 OSCQuery 客户端就能通过标准的 `/avatar/parameters/` 通道发送面部追踪数据，角色创作者无需逐个声明每种表情。

:::note[即将在 public-nightly 中推出]
从构建号 27002562（2026-11-29）起，游戏也能通过 `/tracking/face/v1` 上的一条 OSC 消息接收面部追踪数据。这条消息的唯一参数是一个恰好为 102 字节的 blob，每个字节对应一种 Unified Expressions 表情，将 0 到 255 的值映射到 0 到 1。OSC 眼部模块读取前 26 个字节，OSC 口部模块读取其余 76 个字节。长度不符的 blob 会被忽略。OSCQuery 还会列出 `/avatar/name` 和 `/avatar/avatarfullfacetracking`。前者是只读字符串，表示当前角色的名称。后者是只读 bool 值，在角色支持面部追踪、没有名称以 `v2/` 开头的同步参数，且 OSC 眼部或口部模块正在运行时为 true。发送端可以读取这个标志，选择发送 blob 或使用 `/avatar/parameters/` 通道。
:::
