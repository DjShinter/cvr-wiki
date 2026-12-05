---
title: "OSC フェイストラッキング"
description: "OSC の値が Animator とフェイストラッキング用バッファーの両方に書き込まれる仕組みと、ChilloutVR の OSC モジュールが認識する Unified Expressions の全パラメーター（目、眉、口、顎、舌）を紹介します。"
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

`/avatar/parameters/<Name>` に送信した OSC の浮動小数点値は、アバターの Animator 用とフェイストラッキング用の 2 つのパラメーターキューに入ります。目や口のトラッキングに OSC モジュールを使っていれば、Animator に宣言していなくても、このページにある名前でフェイストラッキングを動かせます。OSC の `int` と `bool` は Animator パラメーターだけを更新します。目と口の OSC モジュールは、認識できるパラメーターが 5 秒間届かないと、データを報告しなくなります。

## 2 つのキューに書き込む仕組み

`OSCAvatarModule.HandleIncoming` は、アドレスと値の型を判別します。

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

フェイストラッキング用ペイロードのハッシュは、パスを `/` で区切った最後の部分から計算します。

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

そのため、`/avatar/parameters/EyeLidRight` と `/avatar/parameters/v2/EyeLidRight` は、フェイストラッキングでは同じハッシュになります。Animator 用のキューでは、パラメーター名に接頭辞を含む `v2/EyeLidRight` 全体を使います。したがって、接頭辞付きの VRC 形式の名前は、接頭辞のない Animator パラメーターとは衝突しません。アバターで `v2/Foo` のように接頭辞込みの名前を宣言した場合は、その名前に一致します。

Animator への書き込みは、常に `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)` を通ります。詳しくは[パラメーターの書き込み](/avatars/parameter-setters/)を参照してください。

## 目と眉のパラメーター

目の OSC モジュール（`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`）は、次の名前を認識します。

| パラメーター | 効果 |
| --- | --- |
| `EyeLeftX`、`EyeLeftY`、`EyeRightX`、`EyeRightY` | 左右それぞれの視線です。範囲は `-1` から `1` です。両目の値を組み合わせて注視点を求め、符号に応じて左右と上下の視線用の表情にも振り分けます。 |
| `EyeLidRight`、`EyeLidLeft` | まばたきには `InverseLerp(0.75, 0, value)` を使い、`0` で目が完全に閉じます。目の見開きには `InverseLerp(0.75, 1, value)` を使います。 |
| `EyeSquintRight`、`EyeSquintLeft` | 目を細める度合いです。値をそのまま書き込みます。 |
| `PupilDiameterRight`、`PupilDiameterLeft` | 左右それぞれの瞳孔径です。モジュールはこれまで受け取った最小値と最大値を追跡します。その中間値より大きい値は瞳孔を広げ、小さい値は縮めます。 |
| `BrowPinchRight`、`BrowPinchLeft` | 眉を内側に寄せます。 |
| `BrowLowererRight`、`BrowLowererLeft` | 眉を下げます。 |
| `BrowInnerUpRight`、`BrowInnerUpLeft` | 眉の内側を上げます。 |
| `BrowOuterUpRight`、`BrowOuterUpLeft` | 眉の外側を上げます。 |

`PupilDiameterRight` と `PupilDiameterLeft` は、以前のゲームビルドで使っていた単一の `PupilDilation` パラメーターを置き換えます。値の範囲は実行時に決まるので、モジュールの起動直後は入力値に対する反応にばらつきが出ることがあります。

## 口、顎、舌（Unified Expressions）

口の OSC モジュール（`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`）は、Unified Expressions v2 の各パラメーター名を口まわりの表情 1 つに対応させます。次の名前を認識します。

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

`SoftPalateClose`、`ThroatSwallow`、`NeckFlexRight`、`NeckFlexLeft` は、現在のゲームビルドで追加されたパラメーターです。

### 正負で振り分ける口まわりのパラメーター

一部のパラメーターは符号付きの浮動小数点値を 1 つ受け取り、モジュールが符号に応じて Unified Expressions の 2 つのスロットに振り分けます。

| パラメーター | 正の値で動く表情 | 負の値で動く表情 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 右頬を膨らませる | 右頬を吸い込む |
| `CheekPuffSuckLeft` | 左頬を膨らませる | 左頬を吸い込む |
| `JawX` | 顎を右に動かす | 顎を左に動かす |
| `JawZ` | 顎を前に出す | 顎を後ろに引く |
| `MouthUpperX` | 上唇を右に動かす | 上唇を左に動かす |
| `MouthLowerX` | 下唇を右に動かす | 下唇を左に動かす |
| `TongueX` | 舌を右に動かす | 舌を左に動かす |
| `TongueY` | 舌を上に動かす | 舌を下に動かす |
| `TongueArchY` | 舌を上向きに反らせる | 舌を下向きに反らせる |
| `TongueShape` | 舌の形状を正方向に変える | 舌の形状を負方向に変える |

Animator パラメーターには、元の符号付きの浮動小数点値がそのまま入ります。振り分けるのはフェイストラッキング側だけです。

## タイムアウト

両方のモジュールは、認識できるパラメーターを最後に受け取った時刻を記録します。5 秒間届かないと、新しいデータが届くまで `IsDataAvailable()` は `false` を返します。OSC サーバーが動作していない間も `false` を返します。

## OSCQuery で公開されるパラメーター

OSC サーバーがバインドされると、`OSCAvatarModule.SetupOSCQuery` はアバターの全パラメーターを `/avatar/parameters/...` 以下に公開します。目のトラッキングに OSC モジュールを使っている場合は、`v2/` 付きの目のパラメーター（`v2/EyeLeftX`、`v2/EyeLidRight`、`v2/PupilDiameterRight` など）も追加します。口にも同じ仕組みがあり、どちらも Animator に該当する名前が宣言されていなくても公開されます。クリエイターがすべての表情を宣言していなくても、別の OSCQuery クライアントから標準の `/avatar/parameters/` 経由でフェイストラッキングのデータを送れます。

:::note[public-nightly で追加予定]
ビルド 27002562（2026-11-29）以降では、フェイストラッキングのデータを `/tracking/face/v1` 宛ての OSC メッセージ 1 通で送ることもできます。引数はちょうど 102 バイトのブロブ 1 つだけです。Unified Expressions の表情 1 つにつき 1 バイトを使い、0 から 255 の値を 0 から 1 に対応させます。目の OSC モジュールは先頭の 26 バイトを、口の OSC モジュールは残りの 76 バイトを読み取ります。102 バイト以外のブロブは無視されます。OSCQuery には、現在のアバター名を読み取り専用の文字列として返す `/avatar/name` と、読み取り専用の真偽値 `/avatar/avatarfullfacetracking` も表示されます。この真偽値は、アバターがフェイストラッキングに対応し、名前が `v2/` で始まる同期パラメーターがなく、目または口の OSC モジュールが動作している場合に真になります。送信側のアプリは、この値を読んでブロブと `/avatar/parameters/` のどちらで送るかを判断できます。
:::
