---
title: "Animator Parameters"
description: "Every animator parameter ChilloutVR reads or writes on an avatar: the 25 core parameters, how they reach other players, the # local prefix and scripting."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
---

The game drives 25 parameters on your avatar's Animator. Declare one with the matching name on your controller and the game writes it for you; scripts, OSC and the Advanced Settings menu cannot write them. On other players' clients the values either come from your movement data or are computed by their client, and every other parameter syncs through [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Core parameters

All 25 core parameters are read only to every other way of writing parameters (see [Parameter Setters](/avatars/parameter-setters/)). The Type column is the kind of value the game writes. You can declare a core parameter with another type and the game converts the value the same way it converts any write: an Int is rounded, a Bool is `true` at `0.5` or more, and a Trigger is set at `0.5` or more and reset below it. The CCK's default `AvatarAnimator` controller declares `Emote` and `Toggle` as Float and `CancelEmote` as a Trigger.

| Name | Type | Reaches remote players through | Notes |
| --- | --- | --- | --- |
| `MovementX` | `float` | movement data | Strafe input. On the local player it is input times the sprint multiplier, divided by the world sprint multiplier, so walking stays below `1.0` and sprinting reaches `1.0`. |
| `MovementY` | `float` | movement data | Forward input, same scaling. |
| `Grounded` | `bool` | movement flag | True while grounded, swimming, sitting or paused. |
| `Crouching` | `bool` | movement flag | Crouch state. |
| `Prone` | `bool` | movement flag | Prone state. |
| `Flying` | `bool` | movement flag | True while flying or using zero-gravity controls. |
| `Sitting` | `bool` | movement flag | True while in a seat. |
| `Swimming` | `bool` | movement flag | True while the controller uses the swimming animation. |
| `GestureLeft` | `float` | movement data | Left hand gesture, see [Hand Gestures](/avatars/hand-gestures/). |
| `GestureRight` | `float` | movement data | Right hand gesture. |
| `GestureLeftIdx` | `int` | computed | `GestureLeft` rounded to the nearest whole number, written whenever `GestureLeft` is written. |
| `GestureRightIdx` | `int` | computed | Same for the right hand. |
| `Toggle` | `int` | movement data (byte) | Selected toggle state, `0` to `7`. |
| `Emote` | `int` | movement data (byte) | `0` is none, `1` to `8` play `Emote1` to `Emote8`. On the local player it returns to `0` after 0.1 s. |
| `CancelEmote` | `bool` | computed | Set when an emote should stop. Remote copies compute it each frame, see below. |
| `AFK` | `bool` | movement flag | True when VR AFK detection is on and the headset is off, or when the AFK toggle is used. |
| `IsLocal` | `bool` | computed | `true` on the local avatar, `false` on every remote copy. |
| `IsFriend` | `bool` | computed | Whether the viewer is friends with the wearer. Always `false` on the local avatar. |
| `DistanceTo` | `float` | computed | Distance from the local player to this avatar in metres. `0` on the local avatar. |
| `VisemeIdx` | `int` | computed | Current viseme `0` to `14`, from the receiver's own lip sync. |
| `VisemeLoudness` | `float` | computed | Viseme loudness. In viseme lip sync mode it is `1 - peak` while the viseme is `0` (silence), so invert it if you want a "talking" curve. In single-blendshape and jaw-bone modes it is the raw weight. |
| `VelocityX` | `float` | computed | World-space X velocity: controller velocity on the local avatar, network root velocity on remote avatars. |
| `VelocityY` | `float` | computed | World-space Y (vertical) velocity. |
| `VelocityZ` | `float` | computed | World-space Z velocity. |
| `IsAnimatorEnabled` | `bool` | computed | `true` from setup on. On remote avatars it is `false` while the game culls the avatar (out of view, distance or rank culling). |

Don't rely on the default values your controller gives core parameters. The game writes its own values over them when the avatar is set up, after a seat or death animation is swapped into an [override slot](/avatars/override-slots-and-layers/), when a viewer's Dehumanize Remote Avatars setting removes or restores your avatar's humanoid rig, and when a hidden remote avatar is shown again. At setup `IsAnimatorEnabled` is `true` on every avatar, yours included, and `DistanceTo` is `-1` until its first update. Lua's `Player.Core` reports `GestureLeftIdx` and `GestureRightIdx` even when your controller doesn't declare them.

### What changed

`Swimming`, `AFK` and `IsAnimatorEnabled` are now core parameters. In earlier game builds `Swimming` and `AFK` were writable, local-only parameters. Now they are read-only and reach remote players through the movement flags. `IsAnimatorEnabled` is new.

CCK 4.0.4 excludes `IsAnimatorEnabled` from the Advanced Avatar Settings sync budget.

## How core values reach other players

Your movement data carries `MovementX`, `MovementY`, `GestureLeft` and `GestureRight` as floats, `Emote` and `Toggle` as bytes, and `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` and `AFK` as flag bits. Every remote client writes those into its copy of your avatar each frame. Your own `CancelEmote` is not applied on their side; they compute it, see below.

One exception: while a combat death animation plays, remote copies stop applying `Grounded` and `Emote` from your movement data until it finishes.

Each receiver computes the rest from its own state: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` and `IsAnimatorEnabled`.

On your own avatar `CancelEmote` is `true` while an emote plays and you give movement input. On remote avatars the per frame update sets `CancelEmote` to `true` only while an emote is playing and the player has movement input (and not during a combat death animation), and to `false` otherwise. The game also forces it `true` when a hidden remote avatar is shown again and at the start and end of a death animation, until the next regular update. Before 2026.4.0, receivers applied the wearer's own `CancelEmote` value from the movement data.

## Local-only `#` prefix

A parameter whose name starts with `#` is local. Local parameters and `Trigger` parameters never sync and use none of the AAS budget. Give a `#` name to menu state, debug toggles or anything else that should stay on your client.

## Everything else: AAS sync

A parameter that is not local, not a trigger, not core and not controlled by an animation curve syncs through Advanced Avatar Settings, provided the Advanced Settings checkbox on [CVR Avatar](/cck/components/cvr-avatar) is ticked and the parameter fits in the 3200-bit budget. [AAS Bookkeeping](/avatars/aas-bookkeeping/) has the details.

## Scripting view

Lua scripts can read a subset of these through `Player.Core` (see [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` and `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` and `VelocityX/Y/Z` are missing from `Player.Core`. If the avatar declares them, read them from the avatar with `Avatar.GetParameterAsBool` or `GetParameterAsFloat`.

WASM world and prop scripts can read, but not change, any player's core parameters on the root `Animator` of their avatar. Get the avatar with `GetWornAvatar()` on a `CVR.Player` and its root with `GetRootObject()`, then call `GetComponent<Animator>()` and `GetFloat`, `GetBool` or `GetInteger`. Check each step for `null`, because the player's avatar may not be loaded on this client: it may still be loading, be blocked or filtered, be forced into its Lookalike, or have been unloaded after being hidden for a while. A player hidden only by distance or by the viewer's Max Shown Avatar Limit is drawn as a [Lookalike](/avatars/lookalikes), but `GetWornAvatar()` still returns their avatar until the game unloads it (Unload Hidden Avatars After, 60 seconds by default), and a player hidden by Cull Avatars by View keeps returning it, because view culling never unloads. Either way the root is inactive and the core parameters stop updating until the avatar is shown again (see [Scaling and Culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Look the animator up again rather than keeping it, because it is replaced when the player changes avatars or a hidden avatar is loaded again. A parameter the controller doesn't declare reads as `0`. The setters throw, because the avatar isn't your content (`... requires Self scope, the target object is ExternalContent.`), and in an avatar script `GetComponent` and the getters throw as well, like every call with an access check (see [Parameter Setters](/avatars/parameter-setters/#wasm-scripts)).

This world or prop script logs a line every frame while the local player points with the left hand and `Grounded` is true:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

To watch the values while you test, use an OSC monitor on the game's sending port: the game reports every declared parameter over OSC when its value changes, core parameters included (see [OSC](/avatars/osc/)).
