---
title: "OSC フェイストラッキング"
description: "OSC：/avatar/parameters の float、目と Unified Expressions 名、v2/、OSCQuery、顔の blob。"
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

PC 上のフェイストラッキングアプリから OSC を使ってアバターの表情を動かすには、`/avatar/parameters/<Name>` に個別の浮動小数点値を送る方法と、`/tracking/face/v1` に 102 バイトの blob をまとめて送る方法があります。フェイストラッキングモジュールに OSC を選ぶと、ゲームはどちらの形式の値も読み取り、アバターの [CVR Face Tracking](/cck/components/cvr-face-tracking) コンポーネントを通して表情に反映します。このページではパラメーター名とバイト順を説明します。ポートなど、その他の OSC の仕様は [OSC](/avatars/osc/) で確認できます。

## 有効化 [#turning-it-on]

Settings > Implementation > Face tracking の Eye Tracking Module と Mouth Tracking Module で OSC を選択します。目と口のモジュールは個別に選べます。OSC 自体も有効にする必要があります（[OSC](/avatars/osc/) を参照）。OSC モジュールは OSC サーバーの稼働中に限りトラッキングデータを返します。認識できる値を最後に受信してから 5 秒経つと、新しいデータが届くまでデータを返さなくなります。[パラメーターストリーム](/avatars/parameter-streams/) の Local Player Eye Tracking と Local Player Mouth Tracking も、同じ状態を読み取ります。

## 浮動小数点値による Animator とフェイストラッキングへの書き込み [#floats-feed-the-animator-and-face-tracking]

`/avatar/parameters/<Name>` に送った浮動小数点値は、2 つの用途に使われます。アバターに名前が完全に一致する Animator パラメーターがあれば、通常の OSC のパラメーター書き込みと同じように値を書き込みます。同時に、有効な OSC フェイストラッキングモジュールにも値が渡り、最後の `/` より後ろの名前でパラメーターを照合します。このため、`/avatar/parameters/EyeLidRight` と `/avatar/parameters/v2/EyeLidRight` はどちらもフェイストラッキングの `EyeLidRight` を動かします。Animator にこれらの名前を宣言しているかどうかは関係ありません。

Animator への書き込みでは名前全体を使うため、`v2/EyeLidRight` は名前が完全に一致する `v2/EyeLidRight` にだけ書き込みます。接頭辞を付けた名前であれば、接頭辞のないアバター独自のパラメーターと競合することはありません。整数値やブール値、引数のないメッセージは Animator パラメーターにのみ書き込まれます。フェイストラッキングが受け付けるのは浮動小数点値だけです。

## 目と眉のパラメーター [#eye-and-brow-parameters]

目の OSC モジュールは次の名前を認識します。

| パラメーター | 動作 |
| --- | --- |
| `EyeLeftX`、`EyeLeftY`、`EyeRightX`、`EyeRightY` | 左右それぞれの目の視線を `-1` から `1` で表します。両目の値を組み合わせて注視点を求め、符号に応じて左右と上下の視線用の表情にも振り分けます。 |
| `EyeLidRight`、`EyeLidLeft` | `0` で閉じ、`0.75` で自然に開き、`1` で大きく見開きます。目を閉じる動きは `0.75` から `0`、見開く動きは `0.75` から `1` の範囲です。 |
| `EyeSquintRight`、`EyeSquintLeft` | 目を細める度合いです。値をそのまま書き込みます。 |
| `PupilDiameterRight`、`PupilDiameterLeft` | 左右それぞれの瞳孔径です。モジュールは受信した値の最小値と最大値を記録します。その中間値より大きい値で瞳孔を広げ、小さい値で縮めます。 |
| `BrowPinchRight`、`BrowPinchLeft` | 眉を内側に寄せます。 |
| `BrowLowererRight`、`BrowLowererLeft` | 眉を下げます。 |
| `BrowInnerUpRight`、`BrowInnerUpLeft` | 眉の内側を上げます。 |
| `BrowOuterUpRight`、`BrowOuterUpLeft` | 眉の外側を上げます。 |

以前のゲームビルドで使われていた単一の `PupilDilation` パラメーターは、`PupilDiameterRight` と `PupilDiameterLeft` に置き換わりました。値の範囲はモジュールの稼働中に決まるため、起動直後の値は表情に均等に反映されないことがあります。

## 口、顎、舌（Unified Expressions） [#mouth-jaw-and-tongue-unified-expressions]

口の OSC モジュールは、Unified Expressions v2 の各パラメーター名を口まわりの 1 つの表情に対応付けます。認識する名前は次のとおりです。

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

`SoftPalateClose`、`ThroatSwallow`、`NeckFlexRight`、`NeckFlexLeft` は現行のゲームビルドで追加されました。

### 口まわりの符号付きパラメーター [#signed-mouth-parameters]

一部のパラメーターは 1 つの符号付き浮動小数点値を受け取り、モジュールが符号に応じて 2 つの表情に振り分けます。

| パラメーター | 正の値で動く表情 | 負の値で動く表情 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 右頬を膨らませる | 右頬をへこませる |
| `CheekPuffSuckLeft` | 左頬を膨らませる | 左頬をへこませる |
| `JawX` | 顎を右に動かす | 顎を左に動かす |
| `JawZ` | 顎を前に出す | 顎を後ろに引く |
| `MouthUpperX` | 上唇を右に動かす | 上唇を左に動かす |
| `MouthLowerX` | 下唇を右に動かす | 下唇を左に動かす |
| `TongueX` | 舌を右に動かす | 舌を左に動かす |
| `TongueY` | 舌を上に動かす | 舌を下に動かす |
| `TongueArchY` | 舌を上向きに反らせる | 舌を下向きに反らせる |
| `TongueShape` | 舌の形状を正方向に変える | 舌の形状を負方向に変える |

アバターにこれらの名前の Animator パラメーターを宣言している場合、そのパラメーターには符号付き浮動小数点値がそのまま書き込まれます。値の振り分けはフェイストラッキング側でのみ行われます。

## OSCQuery [#oscquery]

OSCQuery では、アバターに宣言されているすべてのパラメーターが `/avatar/parameters/` に列挙されます。目の OSC モジュールの稼働中は、`v2/EyeLeftX`、`v2/EyeLeftY`、`v2/EyeRightX`、`v2/EyeRightY`、`v2/EyeLidRight`、`v2/EyeLidLeft` も列挙されます。アバターに CVR Face Tracking コンポーネントがある場合は、目の OSC モジュールの稼働中に目の残りの `v2/` 付きの名前（`v2/EyeSquintRight`、`v2/PupilDiameterRight` など）が、口の OSC モジュールの稼働中に口のすべての `v2/` 付きの名前が追加されます。アバターのパラメーター名の末尾が追加する名前とすでに一致している場合は省略されます。このため、すべての表情のパラメーターを宣言していなくても、OSCQuery に対応したアプリから各表情の送信先を見つけられます。

OSCQuery には読み取り専用のブール値 `/avatar/avatarfullfacetracking` もあります。アバターに CVR Face Tracking コンポーネントがあり、同期対象のパラメーター名が `v2/` で始まるものや `/v2/` を含むものが一つもなく、目または口の OSC モジュールが稼働中なら真になります。送信側のアプリはこのフラグを読み取り（ゲームはアバターの切り替え時にも毎回送信します）、フェイストラッキング用 blob と `/avatar/parameters/` のどちらを使うか判断できます。

## フェイストラッキング用 blob [#face-blob]

ゲームは `/tracking/face/v1` 宛ての単一の OSC メッセージでもフェイストラッキングデータを受信できます。引数は 102 バイトちょうどの blob 一つです。Unified Expressions の各表情に 1 バイトを割り当て、`0` から `255` の値を `0` から `1` に変換します。目の OSC モジュールは先頭の 26 バイトを、口の OSC モジュールは残りの 76 バイトを読み取ります。バイト数が異なる blob や引数が複数あるメッセージは無視されます。同じフレーム内に複数の blob が届いた場合は、最新のものだけが使われます。視線は左右それぞれの目の 4 方向の表情から算出します。

| バイト | 表情の並び順 |
|-------|------------------|
| `0` to `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` to `9` | EyeClosedRight, EyeClosedLeft |
| `10` to `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` to `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` to `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` to `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` to `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` to `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` to `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` to `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` to `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## 動作確認 [#testing]

Settings > Implementation > OSC > Enable Verbose Logging を有効にし、ゲームログに `[Receiving] Found handler and Queued action for /tracking/face/v1` や使用しているパラメーターのアドレスが出力されているか確認します（[OSC](/avatars/osc/#testing-your-setup) を参照）。ほかのプレイヤーから表情の動きが見えるのは、近くにいてアバターの方向を見ているときだけです。詳細は[スケーリングとカリング](/avatars/scaling-and-culling/#network-ik-interest)で確認できます。
