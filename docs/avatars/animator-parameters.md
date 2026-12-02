---
title: "Animator Parameters"
description: "Every animator parameter the ChilloutVR game build reads or writes on an avatar Animator: the 25 core parameters, how they reach other players, the # local prefix, and the scripting view."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
---

The game drives 25 parameters on your avatar's Animator, listed in `AvatarDefinitions.CoreParameter`. Declare one with the matching name and type and the game writes it for you. Scripts, OSC and the AAS menu cannot write them. On other players' clients the values either come from your movement packet or are computed locally, and every other parameter syncs through [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Core parameters

All 25 core parameters are read-only to every external setter (see [Parameter Setters](/avatars/parameter-setters/)). The game itself writes them through typed properties on `AvatarAnimatorManager`.

| Name | Type | Reaches remote players through | Notes |
| --- | --- | --- | --- |
| `MovementX` | `float` | movement packet | Strafe input. On the local player it is input times the sprint multiplier, divided by the world sprint multiplier, so walking stays below `1.0` and sprinting reaches `1.0`. |
| `MovementY` | `float` | movement packet | Forward input, same scaling. |
| `Grounded` | `bool` | movement flag | True while grounded, swimming, sitting or paused. |
| `Crouching` | `bool` | movement flag | Crouch state. |
| `Prone` | `bool` | movement flag | Prone state. |
| `Flying` | `bool` | movement flag | True while flying or using zero-gravity controls. |
| `Sitting` | `bool` | movement flag | True while in a seat. |
| `Swimming` | `bool` | movement flag | True while the controller uses the swimming animation. |
| `GestureLeft` | `float` | movement packet | Left hand gesture, see [Hand Gestures](/avatars/hand-gestures/). |
| `GestureRight` | `float` | movement packet | Right hand gesture. |
| `GestureLeftIdx` | `int` | computed | `Mathf.RoundToInt(GestureLeft)`, written whenever `GestureLeft` is written. |
| `GestureRightIdx` | `int` | computed | Same for the right hand. |
| `Toggle` | `int` | movement packet (byte) | Selected toggle state, `0` to `7`. |
| `Emote` | `int` | movement packet (byte) | `0` is none, `1` to `8` play `Emote1` to `Emote8`. On the local player it returns to `0` after 0.1 s. |
| `CancelEmote` | `bool` | movement flag | Set when an emote should stop. Remote avatars also set it whenever the player moves. |
| `AFK` | `bool` | movement flag | True when VR AFK detection is on and the headset is off, or when the AFK toggle is used. |
| `IsLocal` | `bool` | computed | `true` on the local avatar, `false` on every remote copy. |
| `IsFriend` | `bool` | computed | Whether the viewer is friends with the wearer. Always `false` on the local avatar. |
| `DistanceTo` | `float` | computed | Distance from the local player to this avatar in metres. `0` on the local avatar. |
| `VisemeIdx` | `int` | computed | Current viseme `0` to `14`, from the receiver's own lip sync. |
| `VisemeLoudness` | `float` | computed | Viseme loudness. In viseme lip sync mode it is `1 - peak` while the viseme is `0` (silence), so invert it if you want a "talking" curve. In single-blendshape and jaw-bone modes it is the raw weight. |
| `VelocityX` | `float` | computed | World-space X velocity: controller velocity on the local avatar, network root velocity on remote avatars. |
| `VelocityY` | `float` | computed | World-space Y (vertical) velocity. |
| `VelocityZ` | `float` | computed | World-space Z velocity. |
| `IsAnimatorEnabled` | `bool` | computed | Set `true` when a remote avatar loads and `false` while the game culls the remote avatar (out of view, distance or rank culling). The local avatar never writes it, so give it a default of `true`. |

:::note[Coming in public-nightly]
Since build 27075534 (2026-12-02), the game keeps its own copy of every core value and writes it into the Animator when an avatar is set up, after a clip override is applied (seat or death animations), when a remote avatar's humanoid avatar is swapped, and when a hidden remote avatar becomes visible again. Controller defaults for core parameters are overwritten at those points. The copy starts with `IsAnimatorEnabled` at `true` and `DistanceTo` at `-1`, so the local avatar now gets `IsAnimatorEnabled` written as `true` on setup and no longer relies on the controller default the table above recommends.
:::

:::note[Coming in public-nightly]
Since build 27075534 (2026-12-02), `GestureLeftIdx` and `GestureRightIdx` are tracked even when the controller does not declare them, so `Player.Core` in Lua always reports them. On remote avatars the regular per-frame update sets `CancelEmote` to `true` only while an emote is playing and the player has movement input (and not during a combat death animation), and to `false` otherwise, instead of applying the wearer's flag. The game still forces it `true` on its own when a hidden remote avatar is shown again and at the start and end of a death animation, until the regular update runs again.
:::

### What changed

`Swimming`, `AFK` and `IsAnimatorEnabled` are now core parameters. In earlier game builds `Swimming` and `AFK` were writable, local-only parameters. Now they are read-only and reach remote players through the movement flags. `IsAnimatorEnabled` is new.

## How core values reach other players

Your movement packet carries `MovementX`, `MovementY`, `GestureLeft` and `GestureRight` as floats, `Emote` and `Toggle` as bytes, and `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` and `AFK` as flag bits. Every remote client writes those into its copy of your avatar each frame.

Each receiver computes the rest from its own state: `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` and `IsAnimatorEnabled`.

One exception: while a combat death animation plays, remote avatars stop applying `Grounded` and `Emote` from the packet until it finishes.

:::note[Coming in public-nightly]
Since build 27075534 (2026-12-02), the `CancelEmote` bit is still sent in your movement packet, but receivers no longer apply it. Each receiver computes `CancelEmote` itself from whether your emote is playing and whether you are moving, so it belongs with the computed values above.
:::

## Local-only `#` prefix

A parameter whose name starts with `#` is local:

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Local parameters and `Trigger` parameters never sync and use none of the AAS budget. Give a `#` name to menu state, debug toggles or anything else that should stay on your client.

## Everything else: AAS sync

A parameter that is not local, not a trigger, not core and not controlled by an animation curve syncs through Advanced Avatar Settings, provided Advanced Avatar Settings are enabled on the `CVRAvatar` (`avatarUsesAdvancedSettings`) and the parameter fits in the 3200-bit budget. [AAS Bookkeeping](/avatars/aas-bookkeeping/) has the details.

## Scripting view

Lua scripts can read a subset of these through `Player.Core` (see [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` and `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` and `VelocityX/Y/Z` are missing from `Player.Core`. If the avatar declares them, read them from the avatar with `Avatar.GetParameterAsBool` or `GetParameterAsFloat`.
