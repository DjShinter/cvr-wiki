---
title: "Hand Gestures"
description: "Values the game writes to GestureLeft and GestureRight, how each VR controller type produces them, and how blocked avatars use them."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
---

The game writes each hand's gesture to `GestureLeft` and `GestureRight` as a float from `-1` to `6`: `-1` is hand open, `0` is neutral, `0` to `1` is an analog fist, and `2` to `6` are thumbs up, hand gun, point, victory and rock and roll. Which buttons or finger curls produce each value depends on the controller type, so this page goes through each one.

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

`GestureLeftIdx` and `GestureRightIdx` hold the same value rounded to a whole number (see [Animator Parameters](/avatars/animator-parameters/)), and Lua reads them through `Player.Core` (see [PlayerAPI](/lua/api/player-api#gesture-values)).

## Per-device behaviour

`CVRXRModule.Update_Gestures()` picks one of three schemes based on the controller type:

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

Controllers that don't match Index, hand tracking, Vive or Mixed Reality use the default scheme. It looks at whether the thumb is touching (any of `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), whether the trigger is active (`TriggerTouch` or `Trigger > 0`) and whether the grip is active (`GripTouch` or `Grip > 0`).

| Thumb touch | Trigger | Grip | Gesture |
| --- | --- | --- | --- |
| no | no | no | `-1` hand open |
| yes | yes | yes | analog fist, from the grip value |
| no | yes | `> 0.5` | `2` thumbs up |
| no | no | `> 0.5` | `3` hand gun |
| yes | no | `> 0.5` | `4` finger point |
| yes | no | no | `5` victory |
| yes | `> 0.5` | no | `6` rock and roll |

Any other combination gives `0`. Note that the analog fist needs all three inputs active and follows the grip axis rather than the trigger.

### Vive and Windows Mixed Reality

Here the trackpad (`Primary2DAxis`, or the emote override while one is held) is read as an angle, and the gesture depends on which sector your thumb is in. Inside `VrViveGestureDeadZone` the gesture follows the trigger as an analog fist, and squeezing the grip past `0.5` without clicking the trackpad gives `-1`.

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

`Update_Gestures_Index` compares the five normalized finger curls against two thresholds. A finger below `VrIndexLowerBound` counts as low, and one at or above `VrIndexUpperBound` counts as high.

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

The result is stored as `GestureRaw`. On Index controllers the gesture follows it while the skeletal toggle is on or gesture inference from finger tracking is enabled. With XR hand tracking it follows `GestureRaw` while the skeletal toggle is on and the hand is not interacting with a button.

## Blocked avatars

When an avatar is blocked, `CVRBlockedAvatarController` shows a hand mesh with seven blendshapes and drives it from `GestureLeft` and `GestureRight`. The gesture values are mapped to blendshape indices rather than used directly:

| Gesture | Blendshape index |
| --- | --- |
| `-1` hand open | `0` |
| `4` finger point | `1` |
| `3` hand gun | `2` |
| `5` victory | `3` |
| any other non-zero value (for example the analog fist) | `4` |
| `2` thumbs up | `5` |
| `6` rock and roll | `6` |

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the blocked avatar and its gesture driven hand mesh are gone, so this mapping no longer applies. A blocked avatar is shown as its Lookalike or a plain fallback body that follows the player's pose (see [Content Filtering](/cck/content-filtering#blocked-content-and-the-fallback-avatar)).
:::
