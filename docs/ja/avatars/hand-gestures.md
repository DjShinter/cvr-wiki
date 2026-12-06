---
title: "ハンドジェスチャー"
description: "GestureLeft と GestureRight の値の意味、VR コントローラーの種類ごとの判定方法、ブロック済みアバターでの表示との対応を解説します。"
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

ゲームは、左手と右手のジェスチャーをそれぞれ `GestureLeft` と `GestureRight` に、`-1` から `6` までの浮動小数点値として書き込みます。手を開いた状態は `-1`、ニュートラルは `0` で、手を握るときは握り具合に応じて `0` から `1` まで連続的に変化します。残りの `2` から `6` は、サムズアップ、指鉄砲、指差し、ピース、ロックンロールの順です。こうした値を出すためのボタン操作や指の曲げ方は、コントローラーの種類によって異なります。

## ジェスチャー値 [#gesture-values]

CCK でのジェスチャー名と値の対応は、`ABI.CCK.Scripts.CVRCommon.GestureIndex` に定義されています。

| 値 | ジェスチャー |
| --- | --- |
| `-1` | 開いた手 |
| `0` | ニュートラル |
| `0` から `1` | 握りこぶしのアナログ値（`1` で完全に握った状態） |
| `2` | サムズアップ |
| `3` | 指鉄砲 |
| `4` | 指差し |
| `5` | V サイン（ピース） |
| `6` | ロックンロール |

`GestureLeftIdx` と `GestureRightIdx` には、左右それぞれのジェスチャー値を整数に丸めた値が入ります。型や更新のタイミングは [Animator パラメーター](/avatars/animator-parameters/)で確認できます。Lua でこの値を読み取るには、`Player.Core` を使います（[PlayerAPI](/lua/api/player-api#gesture-values)）。

## デバイス別のジェスチャー判定 [#per-device-behaviour]

`CVRXRModule.Update_Gestures()` では、コントローラーの種類によって次の 3 通りの判定方式を使い分けます。

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### 既定の方式（Touch 系コントローラー） [#default-touch-style-controllers]

Index、ハンドトラッキング、Vive、Mixed Reality のいずれにも該当しないコントローラーでは、親指の接触（`Primary2DAxisTouch`、`PrimaryTouch`、`SecondaryTouch` のいずれか）、トリガーの入力（`TriggerTouch` または `Trigger > 0`）、グリップの入力（`GripTouch` または `Grip > 0`）の組み合わせでジェスチャーを決めます。

| 親指の接触 | トリガー | グリップ | ジェスチャー |
| --- | --- | --- | --- |
| なし | なし | なし | `-1`、開いた手 |
| あり | あり | あり | グリップ値に応じた握りこぶし |
| なし | あり | `> 0.5` | `2`、サムズアップ |
| なし | なし | `> 0.5` | `3`、指鉄砲 |
| あり | なし | `> 0.5` | `4`、指差し |
| あり | なし | なし | `5`、ピース |
| あり | `> 0.5` | なし | `6`、ロックンロール |

表にない組み合わせの値は `0` です。握りこぶしのアナログ値を出すには 3 つすべての入力が必要ですが、握り具合を決めるのはトリガーではなくグリップ軸の値です。

### Vive と Windows Mixed Reality [#vive-and-windows-mixed-reality]

トラックパッドでは、親指の位置がどの角度範囲に入るかでジェスチャーが決まります。角度は `Primary2DAxis` から求めますが、エモート用のオーバーライドを押している間はその入力を使います。`VrViveGestureDeadZone` の内側では、トリガーの入力に応じて握りこぶしのアナログ値が変化します。また、トラックパッドをクリックせずにグリップを握り、入力値が `0.5` を超えると、ジェスチャー値は `-1` になります。

| トラックパッドの範囲 | 左手 | 右手 |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` と `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| デッドゾーン内でクリックなし | トリガー値 | トリガー値 |
| グリップが `> 0.5` でクリックなし | `-1` | `-1` |

### Index と XR ハンドトラッキング [#index-and-xr-hand-tracking]

`Update_Gestures_Index` は 5 本の指それぞれの曲げ具合を正規化した値で判定し、`VrIndexLowerBound` 未満なら「低」、`VrIndexUpperBound` 以上なら「高」として扱います。

| 親指 | 人差し指 | 中指 | 薬指 | 小指 | ジェスチャー |
| --- | --- | --- | --- | --- | --- |
| 低 | 低 | 低 | 低 | 低 | `-1`、開いた手 |
| いずれかの指が高 | | | | | トリガー値に応じた握りこぶし。ただし、以降の行に該当しない場合に限ります。 |
| 低 | 高 | 高 | 高 | 高 | `2`、サムズアップ |
| 低 | 低 | 高 | 高 | 高 | `3`、指鉄砲 |
| 高 | 低 | 高 | 高 | 高 | `4`、指差し |
| 高 | 低 | 低 | 高 | 高 | `5`、ピース |
| 高 | 高 | 低 | 高 | 高 | `6` |
| 高 | 上側のしきい値未満 | 下側のしきい値以上 | 高 | 上側のしきい値未満 | `6`、ロックンロール |

判定結果は `GestureRaw` に格納されます。Index コントローラーでこの値がジェスチャーに反映されるのは、スケルトン入力がオンか、フィンガートラッキングによるジェスチャー推定が有効なときです。XR ハンドトラッキングでは、スケルトン入力がオンで、その手でボタンを操作していない場合に `GestureRaw` を使います。

## ブロック済みアバター [#blocked-avatars]

ブロック済みアバターでは、`CVRBlockedAvatarController` がブレンドシェイプを 7 個持つ手のメッシュを表示します。手を動かす際は、`GestureLeft` と `GestureRight` の値を表に従ってブレンドシェイプのインデックスに変換してから使います。

| ジェスチャー | ブレンドシェイプのインデックス |
| --- | --- |
| `-1`、開いた手 | `0` |
| `4`、指差し | `1` |
| `3`、指鉄砲 | `2` |
| `5`、ピース | `3` |
| どの行にも当てはまらない非ゼロの値（握りこぶしのアナログ値など） | `4` |
| `2`、サムズアップ | `5` |
| `6`、ロックンロール | `6` |
