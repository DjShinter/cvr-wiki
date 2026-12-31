---
title: "Hand Gestures"
description: "Values the game writes to GestureLeft and GestureRight, how each VR controller type and the desktop and gamepad controls produce them, and how a Lookalike shows your hands."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
---

The game writes each hand's gesture to `GestureLeft` and `GestureRight` as a float from `-1` to `6`: `-1` is hand open, `0` is neutral, `0` to `1` is an analog fist, and `2` to `6` are thumbs up, hand gun, point, victory and rock and roll. Which buttons or finger curls produce each value depends on the controller type, so this page goes through each one.

## Gesture values

These are the values and the names the CCK uses for them:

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

In VR the game picks one of three schemes from the type of controller in each hand: Valve Index controllers and XR hand tracking use finger curls, Vive wands and Windows Mixed Reality controllers use the trackpad, and every other controller (Touch style controllers, for example) uses the default scheme.

### Default (Touch-style controllers)

Controllers that don't match Index, hand tracking, Vive or Mixed Reality use the default scheme. It looks at whether your thumb rests on the thumbstick or either face button, whether the trigger is touched or pulled at all, and whether the grip is touched or squeezed at all.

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

Here the trackpad (`Primary2DAxis`) is read as an angle, and the gesture depends on which sector your thumb is in. Within the dead zone in the middle of the trackpad (30% of its radius) the gesture follows the trigger as an analog fist, and squeezing the grip past `0.5` without clicking the trackpad gives `-1`.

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

The game compares the five finger curls (`0` straight to `1` fully curled) with `0.5` and `0.75`:

| Finger curls | Gesture |
| --- | --- |
| All five below `0.5` | `-1` hand open |
| Thumb below `0.5`, the other four at `0.75` or more | `2` thumbs up |
| Thumb and index below `0.5`, the other three at `0.75` or more | `3` hand gun |
| Index below `0.5`, the other four at `0.75` or more | `4` finger point |
| Index and middle below `0.5`, thumb, ring and pinky at `0.75` or more | `5` victory |
| Middle below `0.5`, the other four at `0.75` or more | `6` |
| Index and pinky below `0.75`, middle at `0.5` or more, thumb and ring at `0.75` or more | `6` rock and roll |
| Any other shape with a finger at `0.75` or more | trigger value (analog fist) |
| Anything else | the previous value stays |

On Index controllers the gesture follows this table while Finger Gesture Recognition is on (Settings > Controls > VR Finger Tracking, on by default) or while skeletal gesture input is on. Skeletal gesture input is a toggle that starts off with Index controllers. Press the left controller's primary button (when one handed mode is off), or the `ControllerToggleGestures` binding in SteamVR, to switch it. Turning it on also turns individual finger tracking off, and the HUD shows a notice each time unless you turned off Skeletal Input Change under Settings > User Interface > HUD Notifications. With both off, the gesture keeps its last value.

With XR hand tracking the gesture follows the table while skeletal gesture input is on and Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, on by default) is on. There skeletal gesture input starts on, and a pinky pinch with your right palm facing the headset switches it. The gesture also holds its last value while that hand's palm faces the headset, or while a pinch you started in that pose is still held, because the game reads those pinches as button presses.

In SteamVR you can also bind `ControllerLockGestures`, which freezes both hands' gestures until you press it again.

### Desktop and gamepad

With the default key bindings, hold Left Shift for the left hand or Right Shift for the right hand and press a number key from 1 to 8. The gesture becomes the key minus two: 1 is hand open (`-1`), 2 neutral (`0`), 3 a full fist (`1`), 4 thumbs up, 5 hand gun, 6 finger point, 7 victory and 8 rock and roll. It stays until you set another, so Shift and 2 returns that hand to neutral. On a gamepad, hold the left or right shoulder button and press a D-pad direction; the eight directions, clockwise from up, stand for 1 to 8. This is the quickest way to test gesture animations without a headset.

## When a viewer doesn't see your avatar

When a viewer doesn't see your avatar (it is blocked, filtered, still loading or hidden at a distance), they see your [Lookalike](/avatars/lookalikes) or the fallback figure in its place, and neither reads `GestureLeft` or `GestureRight`. Both copy your avatar's finger pose from network IK instead, so whatever your gesture animations or finger tracking do to your avatar's fingers shows on them, but only while the viewer's client receives your finger data, which needs you to be in their view and close enough. For a player who is hidden by distance or rank and drawn as a Lookalike, the viewer's client asks for body data only, so the fingers stop following.
