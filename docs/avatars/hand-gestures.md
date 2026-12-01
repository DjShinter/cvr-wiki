---
title: "Hand Gestures"
description: "Values the game writes to GestureLeft and GestureRight, how each VR controller type produces them, and how blocked avatars use them."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
---

TL;DR: `GestureLeft` and `GestureRight` are floats from `-1` to `6`. `-1` is hand open, `0` neutral, `0` to `1` an analog fist, and `2` to `6` thumbs up, hand gun, point, victory and rock and roll. Which buttons or finger curls produce each value depends on the controller type.

## Gesture values

The CCK names these in `ABI.CCK.Scripts.CVRCommon.GestureIndex`:

| Value | Gesture |
| --- | --- |
| `-1` | Hand open |
| `0` | Neutral |
| `0` to `1` | Fist, analog (`1` is a full fist) |
| `2` | Thumbs up |
| `3` | Hand gun |
| `4` | Finger point |
| `5` | Victory (peace) |
| `6` | Rock and roll |

`GestureLeftIdx` and `GestureRightIdx` hold the same value rounded to a whole number (see [Animator Parameters](/avatars/animator-parameters/)). Lua reads them through `Player.Core` (see [PlayerAPI](/lua/api/player-api#gesture-values)).

## Per-device behaviour

`CVRXRModule.Update_Gestures()` picks a scheme from the controller type:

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

### Default (Touch-style controllers)

The default scheme uses three inputs: thumb touch (any of `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), trigger active (`TriggerTouch` or `Trigger > 0`) and grip active (`GripTouch` or `Grip > 0`).

| Thumb touch | Trigger | Grip | Gesture |
| --- | --- | --- | --- |
| no | no | no | `-1` hand open |
| yes | yes | yes | analog fist, from the **grip** value |
| no | yes | `> 0.5` | `2` thumbs up |
| no | no | `> 0.5` | `3` hand gun |
| yes | no | `> 0.5` | `4` finger point |
| yes | no | no | `5` victory |
| yes | `> 0.5` | no | `6` rock and roll |

Any other combination gives `0`. The analog fist needs all three inputs active and follows the grip axis, not the trigger.

### Vive and Windows Mixed Reality

The scheme reads the trackpad (`Primary2DAxis`, or the emote override while one is held) as an angle and picks a gesture by sector. Inside `VrViveGestureDeadZone` the gesture follows the trigger (analog fist). Squeezing the grip past `0.5` without clicking the trackpad gives `-1`.

| Trackpad sector | Left hand | Right hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` and `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| inside the dead zone, no click | trigger value | trigger value |
| grip `> 0.5`, no click | `-1` | `-1` |

### Index and XR hand tracking

`Update_Gestures_Index` compares the five normalized finger curls against `VrIndexLowerBound` ("low", below it) and `VrIndexUpperBound` ("high", at or above it).

| Thumb | Index | Middle | Ring | Pinky | Gesture |
| --- | --- | --- | --- | --- | --- |
| low | low | low | low | low | `-1` hand open |
| any finger high | | | | | trigger value (analog fist), unless a row below matches |
| low | high | high | high | high | `2` thumbs up |
| low | low | high | high | high | `3` hand gun |
| high | low | high | high | high | `4` finger point |
| high | low | low | high | high | `5` victory |
| high | high | low | high | high | `6` |
| high | below upper | at least lower | high | below upper | `6` rock and roll |

The result is stored as `GestureRaw`. On Index controllers the gesture follows it while the skeletal toggle is on or gesture inference from finger tracking is enabled. With XR hand tracking it follows while the skeletal toggle is on and the hand is not interacting with a button.

## Blocked avatars

`CVRBlockedAvatarController` drives a seven-blendshape hand mesh on blocked avatars from `GestureLeft` and `GestureRight`. Gesture values are not used as blendshape indices directly:

| Gesture | Blendshape index |
| --- | --- |
| `-1` hand open | `0` |
| `4` finger point | `1` |
| `3` hand gun | `2` |
| `5` victory | `3` |
| any other non-zero value (for example the analog fist) | `4` |
| `2` thumbs up | `5` |
| `6` rock and roll | `6` |
