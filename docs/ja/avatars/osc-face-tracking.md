---
title: "OSC フェイストラッキング"
description: "OSC の値を Animator とフェイストラッキング用バッファーの両方に書き込む仕組みと、ChilloutVR の OSC モジュールが認識する Unified Expressions の全パラメーター（目、眉、口、顎、舌）を解説します。"
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

`/avatar/parameters/<Name>` に届いた OSC の浮動小数点値は、アバターの Animator 用とフェイストラッキング用の両方のキューに入ります。目または口のトラッキングに該当する OSC モジュールが使われていれば、このページに挙げる名前を Animator に宣言していなくても、その名前で表情を動かせます。OSC の `int` と `bool` で更新できるのは Animator パラメーターだけです。目と口の OSC モジュールはそれぞれ、認識できるパラメーターが 5 秒間届かなければデータを返さなくなります。

## Animator とフェイストラッキングへの書き込み [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` は受信したアドレスからパラメーター名を取り出し、値の型に応じてキューに振り分けます。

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

フェイストラッキング用ペイロードのハッシュを求めるときは、パスを `/` で区切って最後の要素だけを使います。

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

このため、フェイストラッキングでは `/avatar/parameters/EyeLidRight` と `/avatar/parameters/v2/EyeLidRight` から同じハッシュが得られます。一方、Animator 用のキューは、接頭辞を含む `v2/EyeLidRight` 全体をパラメーター名として扱います。接頭辞付きの VRC 形式の名前は Animator の接頭辞なしのパラメーターと区別されます。たとえば `v2/Foo` が Animator のパラメーターに一致するのは、アバター側で接頭辞を含めて同じ名前を宣言している場合に限ります。

Animator 側では、どの値も `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)` を介して書き込みます。この経路の詳細は[パラメーターの書き込み](/avatars/parameter-setters/)で確認できます。

## 目と眉のパラメーター [#eye-and-brow-parameters]

アイトラッキング用の OSC モジュール `ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule` が認識するパラメーターは、次のとおりです。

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

瞳孔径を左右別々に指定する `PupilDiameterRight` と `PupilDiameterLeft` は、以前のゲームビルドで使っていた単一のパラメーター `PupilDilation` に代わるものです。モジュールは実行時に受け取った値から範囲を求めるため、起動直後は入力値に対する反応にばらつきが出ることがあります。

## 口、顎、舌（Unified Expressions） [#mouth-jaw-tongue-unified-expressions]

口のトラッキング用の OSC モジュール `ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule` では、以下の Unified Expressions v2 の名前をそれぞれ口まわりの表情一つに対応付けます。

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

このうち、`SoftPalateClose`、`ThroatSwallow`、`NeckFlexRight`、`NeckFlexLeft` は現行のゲームビルドから使えます。

### 口まわりの符号付きパラメーター [#bipolar-mouth-parameters]

以下のパラメーターでは、符号付きの浮動小数点値を一つ受け取り、その正負に応じて Unified Expressions の二つのスロットのどちらに値を書き込むかを決めます。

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

符号による振り分けはフェイストラッキング側だけで行うため、Animator パラメーターには受信した符号付きの浮動小数点値がそのまま入ります。

## タイムアウト [#timeout]

目と口のモジュールはそれぞれ、認識できるパラメーターを最後に受信した時刻を記録します。その時刻から 5 秒間、認識できるパラメーターが届かなければ、次のデータが届くまで `IsDataAvailable()` は `false` を返します。OSC サーバーが動作していない間も戻り値は `false` です。

## OSCQuery でのパラメーター公開 [#oscquery-surface]

OSC サーバーがバインドされると、`OSCAvatarModule.SetupOSCQuery` がアバターのすべてのパラメーターを `/avatar/parameters/...` 以下に公開します。アイトラッキングに OSC モジュールを使っていれば、`v2/` 付きの目のパラメーター（`v2/EyeLeftX`、`v2/EyeLidRight`、`v2/PupilDiameterRight` など）も公開します。口のトラッキングにも同じ仕組みがあり、いずれも公開にあたって Animator 側での宣言は不要です。クリエイターがすべての表情を宣言していなくても、リモートの OSCQuery クライアントから標準の `/avatar/parameters/` 経由でフェイストラッキングのデータを送信できます。

:::note[public-nightly での変更予定]
ビルド 27002562（2026-11-29）以降は、フェイストラッキングの値を `/tracking/face/v1` 宛ての OSC メッセージ 1 件にまとめて送信できます。引数にはちょうど 102 バイトのバイナリデータ（OSC の blob 型）を一つだけ指定し、Unified Expressions の各表情に 1 バイトずつ割り当てて、0 から 255 までの値を 0 から 1 に対応付けます。目の OSC モジュールは先頭の 26 バイトを、口の OSC モジュールは残りの 76 バイトを読み取ります。データの長さが 102 バイトと異なる場合、ゲームはそのデータを無視します。OSCQuery には、現在のアバター名を読み取り専用の文字列で返す `/avatar/name` と、読み取り専用のブール値を返す `/avatar/avatarfullfacetracking` も表示されます。後者は、アバターにフェイストラッキングがあり、名前が `v2/` で始まる同期パラメーターがなく、目または口の OSC モジュールが動作している場合に真になります。送信側のアプリはこの値を読み取り、バイナリデータにまとめるか、`/avatar/parameters/` 経由で送るかを判断できます。
:::
