---
title: "Mga Galaw ng Kamay"
description: "Mga value na isinusulat ng laro sa GestureLeft at GestureRight, ang mga input na katumbas ng bawat value ayon sa uri ng VR controller at ang paggamit ng mga value sa mga naka-block na avatar."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Isinusulat ng laro ang galaw ng kaliwa at kanang kamay sa `GestureLeft` at `GestureRight` bilang float mula `-1` hanggang `6`. Bukas ang kamay sa `-1` at neutral sa `0`, habang mula `0` hanggang `1` ang analog na kamao. Mula `2` hanggang `6` naman ang thumbs up, baril gamit ang mga daliri, pagturo, peace sign at rock and roll, ayon sa pagkakasunod-sunod. Nakadepende sa uri ng controller kung aling mga pindot o pagbaluktot ng daliri ang katumbas ng bawat value, gaya ng nakasaad sa mga seksiyon sa ibaba.

## Mga value ng galaw [#gesture-values]

Sa CCK, nakatala ang mga pangalan ng galaw sa `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Value | Galaw |
| --- | --- |
| `-1` | Bukas na kamay |
| `0` | Neutral |
| `0` hanggang `1` | Analog na kamao (ganap na nakatikom sa `1`) |
| `2` | Thumbs up |
| `3` | Baril gamit ang mga daliri |
| `4` | Pagturo |
| `5` | Peace sign |
| `6` | Rock and roll |

Nasa `GestureLeftIdx` at `GestureRightIdx` ang parehong mga value na ni-round sa pinakamalapit na buong numero (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/)), at mababasa ang mga ito sa Lua gamit ang `Player.Core` (tingnan ang [PlayerAPI](/lua/api/player-api#gesture-values)).

## Pagtukoy ng galaw ayon sa device [#per-device-behaviour]

Nakabatay sa uri ng controller kung alin sa tatlong paraan ng pagtukoy ng galaw ang gagamitin ng `CVRXRModule.Update_Gestures()`.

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

### Default na paraan (mga controller na gaya ng Touch) [#default-touch-style-controllers]

Para sa mga controller na hindi kabilang sa Index, hand tracking, Vive o Mixed Reality, default na paraan ang ginagamit ng laro. Sinusuri nito kung nakadikit ang hinlalaki sa controller (alinman sa `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), kung aktibo ang trigger (`TriggerTouch` o `Trigger > 0`) at kung aktibo ang grip (`GripTouch` o `Grip > 0`).

| Pagdikit ng hinlalaki | Trigger | Grip | Galaw |
| --- | --- | --- | --- |
| hindi | hindi | hindi | `-1` bukas na kamay |
| oo | oo | oo | analog na kamao ayon sa value ng grip |
| hindi | oo | `> 0.5` | `2` thumbs up |
| hindi | hindi | `> 0.5` | `3` baril gamit ang mga daliri |
| oo | hindi | `> 0.5` | `4` pagturo |
| oo | hindi | hindi | `5` peace sign |
| oo | `> 0.5` | hindi | `6` rock and roll |

Sa anumang ibang kombinasyon, `0` ang resulta. Lalabas lamang ang analog na kamao kung aktibo ang tatlong input, at sa grip axis kinukuha ang value nito sa halip na sa trigger.

### Vive at Windows Mixed Reality [#vive-and-windows-mixed-reality]

Binabasa ng laro bilang anggulo ang input sa trackpad (`Primary2DAxis`, o ang emote override habang nakapindot ito), kaya nakabatay ang galaw sa bahagi ng trackpad na dinidikitan ng hinlalaki. Sa loob ng `VrViveGestureDeadZone`, sumusunod sa value ng trigger ang analog na kamao. Kapag lumampas sa `0.5` ang value ng grip nang walang click sa trackpad, `-1` ang resulta.

| Bahagi ng trackpad | Kaliwang kamay | Kanang kamay |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` at `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| sa loob ng dead zone at walang click | value ng trigger | value ng trigger |
| grip `> 0.5` at walang click | `-1` | `-1` |

### Index at XR hand tracking [#index-and-xr-hand-tracking]

Inihahambing ng `Update_Gestures_Index` ang normalized na antas ng pagbaluktot ng bawat isa sa limang daliri sa dalawang threshold. Mababa ang turing sa value kung hindi ito umabot sa `VrIndexLowerBound`, at mataas naman kung umabot o lumampas ito sa `VrIndexUpperBound`.

| Hinlalaki | Hintuturo | Gitnang daliri | Palasingsingan | Kalingkingan | Galaw |
| --- | --- | --- | --- | --- | --- |
| mababa | mababa | mababa | mababa | mababa | `-1` bukas na kamay |
| mataas ang value ng kahit isang daliri | | | | | value ng trigger (analog na kamao), maliban kung may tumutugmang hanay sa ibaba |
| mababa | mataas | mataas | mataas | mataas | `2` thumbs up |
| mababa | mababa | mataas | mataas | mataas | `3` baril gamit ang mga daliri |
| mataas | mababa | mataas | mataas | mataas | `4` pagturo |
| mataas | mababa | mababa | mataas | mataas | `5` peace sign |
| mataas | mataas | mababa | mataas | mataas | `6` |
| mataas | mas mababa sa upper bound | katumbas o lampas sa lower bound | mataas | mas mababa sa upper bound | `6` rock and roll |

Iniimbak ang resulta bilang `GestureRaw`. Sa mga Index controller, nakabatay sa resultang ito ang galaw habang naka-enable ang skeletal toggle o ang pagtukoy ng galaw gamit ang finger tracking. Sa XR hand tracking, sinusunod ang `GestureRaw` habang naka-enable ang skeletal toggle at walang interaksiyon ang kamay sa anumang button.

## Mga naka-block na avatar [#blocked-avatars]

Kapag naka-block ang isang avatar, nagpapakita ang `CVRBlockedAvatarController` ng mesh ng kamay na may pitong blendshape. Kinokontrol nito ang mesh gamit ang `GestureLeft` at `GestureRight`, na itinutugma muna sa mga index ng blendshape bago gamitin.

| Galaw | Blendshape index |
| --- | --- |
| `-1` bukas na kamay | `0` |
| `4` pagturo | `1` |
| `3` baril gamit ang mga daliri | `2` |
| `5` peace sign | `3` |
| iba pang value na hindi zero (halimbawa, ang analog na kamao) | `4` |
| `2` thumbs up | `5` |
| `6` rock and roll | `6` |
