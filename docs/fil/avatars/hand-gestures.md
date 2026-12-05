---
title: "Mga Galaw ng Kamay"
description: "Mga value na isinusulat ng laro sa GestureLeft at GestureRight, kung paano nakukuha ang mga ito sa bawat uri ng VR controller, at kung paano ginagamit ang mga ito sa mga naka-block na avatar."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Isinusulat ng laro ang galaw ng kaliwa at kanang kamay sa `GestureLeft` at `GestureRight` bilang float mula `-1` hanggang `6`. Bukas ang kamay sa `-1`, neutral sa `0`, at analog na kamao mula `0` hanggang `1`. Ang `2` hanggang `6` ay thumbs up, baril gamit ang mga daliri, pagturo, peace sign at rock and roll. Depende sa uri ng controller kung aling mga pindot o pagbaluktot ng daliri ang nagbibigay ng bawat value.

## Mga value ng galaw

Nasa `ABI.CCK.Scripts.CVRCommon.GestureIndex` ang mga pangalan nito sa CCK.

| Value | Galaw |
| --- | --- |
| `-1` | Bukas na kamay |
| `0` | Neutral |
| `0` hanggang `1` | Analog na kamao (saradong kamao sa `1`) |
| `2` | Thumbs up |
| `3` | Baril gamit ang mga daliri |
| `4` | Pagturo |
| `5` | Peace sign |
| `6` | Rock and roll |

Ang `GestureLeftIdx` at `GestureRightIdx` ay may parehong mga value na ni-round sa buong numero (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/)). Mababasa ang mga ito sa Lua gamit ang `Player.Core` (tingnan ang [PlayerAPI](/lua/api/player-api#gesture-values)).

## Paano gumagana sa bawat device

Pumipili ang `CVRXRModule.Update_Gestures()` ng isa sa tatlong paraan depende sa uri ng controller.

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

### Default (mga controller na gaya ng Touch)

Default ang gamit para sa mga controller na hindi pasok sa Index, hand tracking, Vive o Mixed Reality. Tinitingnan nito kung may nakadikit na hinlalaki (alinman sa `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), kung aktibo ang trigger (`TriggerTouch` o `Trigger > 0`), at kung aktibo ang grip (`GripTouch` o `Grip > 0`).

| Nakadikit ang hinlalaki | Trigger | Grip | Galaw |
| --- | --- | --- | --- |
| hindi | hindi | hindi | `-1` bukas na kamay |
| oo | oo | oo | analog na kamao, batay sa value ng grip |
| hindi | oo | `> 0.5` | `2` thumbs up |
| hindi | hindi | `> 0.5` | `3` baril gamit ang mga daliri |
| oo | hindi | `> 0.5` | `4` pagturo |
| oo | hindi | hindi | `5` peace sign |
| oo | `> 0.5` | hindi | `6` rock and roll |

`0` ang value sa iba pang kombinasyon. Para sa analog na kamao, kailangang aktibo ang tatlong input at sa grip axis kinukuha ang value.

### Vive at Windows Mixed Reality

Binabasa bilang anggulo ang input mula sa trackpad (`Primary2DAxis`, o ang emote override habang pinipindot ito). Depende ang galaw sa bahagi ng trackpad kung nasaan ang hinlalaki mo. Sa loob ng `VrViveGestureDeadZone`, sumusunod ang analog na kamao sa value ng trigger. Kapag piniga mo ang grip nang lampas sa `0.5` nang hindi kini-click ang trackpad, `-1` ang value.

| Bahagi ng trackpad | Kaliwang kamay | Kanang kamay |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` at `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| nasa loob ng dead zone, walang click | value ng trigger | value ng trigger |
| grip `> 0.5`, walang click | `-1` | `-1` |

### Index at XR hand tracking

Ikinukumpara ng `Update_Gestures_Index` ang mga normalized na value ng pagbaluktot ng limang daliri sa dalawang threshold. Itinuturing na mababa ang value ng daliri kung mas mababa ito sa `VrIndexLowerBound`. Mataas naman ito kung umabot o lumampas sa `VrIndexUpperBound`.

| Hinlalaki | Hintuturo | Gitnang daliri | Palasingsingan | Kalingkingan | Galaw |
| --- | --- | --- | --- | --- | --- |
| mababa | mababa | mababa | mababa | mababa | `-1` bukas na kamay |
| mataas ang alinmang daliri | | | | | value ng trigger (analog na kamao), maliban kung may tugmang row sa ibaba |
| mababa | mataas | mataas | mataas | mataas | `2` thumbs up |
| mababa | mababa | mataas | mataas | mataas | `3` baril gamit ang mga daliri |
| mataas | mababa | mataas | mataas | mataas | `4` pagturo |
| mataas | mababa | mababa | mataas | mataas | `5` peace sign |
| mataas | mataas | mababa | mataas | mataas | `6` |
| mataas | mas mababa sa upper bound | umabot sa lower bound o mas mataas | mataas | mas mababa sa upper bound | `6` rock and roll |

Sine-save ang resulta sa `GestureRaw`. Sa mga Index controller, sumusunod dito ang galaw habang naka-on ang skeletal toggle o naka-enable ang pagtukoy ng galaw mula sa finger tracking. Sa XR hand tracking, sumusunod ang galaw sa `GestureRaw` habang naka-on ang skeletal toggle at walang button na ginagamit ang kamay.

## Mga naka-block na avatar

Kapag naka-block ang avatar, nagpapakita ang `CVRBlockedAvatarController` ng hand mesh na may pitong blendshape at kinokontrol ito gamit ang `GestureLeft` at `GestureRight`. Bawat value ng galaw ay itinutugma sa isang blendshape index.

| Galaw | Blendshape index |
| --- | --- |
| `-1` bukas na kamay | `0` |
| `4` pagturo | `1` |
| `3` baril gamit ang mga daliri | `2` |
| `5` peace sign | `3` |
| iba pang value na hindi zero (halimbawa, ang analog na kamao) | `4` |
| `2` thumbs up | `5` |
| `6` rock and roll | `6` |
