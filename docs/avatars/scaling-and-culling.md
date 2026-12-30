---
title: "Scaling and Culling"
description: "Universal avatar scaling in the current game build (range, how the scale is applied, legacy scaling animations, OSC endpoints) and how remote avatars are culled and their network data throttled."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
---

Every avatar can be resized in game, whether or not its creator built a scaling menu, and every remote avatar can be hidden or have its network data thinned out when the viewer doesn't need it. This page explains both, because they decide what your avatar's root scale, Animator and face actually do on other people's screens.

## Universal scaling

Universal scaling lets the wearer pick a height for any avatar. The height is the avatar's eye height in metres: on load the game takes the Y of the [CVR Avatar](/cck/components/cvr-avatar) View Position as the avatar's natural eye height, and every scale is relative to that. The scaling logic lives in `ABI_RC.Systems.AvatarScaling.UniversalScaling` and `ABI_RC.Core.Player.PlayerSetup` in `Assembly-CSharp.dll`.

### Range

Where the request comes from decides how far it can go.

| Source | Range | Used by |
|--------|-------|---------|
| User | `0.2` m to `5` m, or the narrower range a world rule sets | The Avatar Scale slider, the scaling gesture, the reset height action and the Copy Height button on a player's page |
| External | `0.01` m to `10000` m, or the world range when one is set | OSC `/avatar/eyeheight` and mods |
| World | `0.01` m to `10000` m | World rules |

A world rule can disallow manual scaling or narrow the user range (both limits clamped to `0.2` to `5` m), and leaving the world clears the rules. If the world had set your height, you go back to the height you chose yourself. In the current build nothing in the CCK, Lua or WASM sets these rules; only mods can. While manual scaling is disallowed, user and OSC requests are ignored. Scripts can read the height (Lua `Avatar` `GetHeight`, WASM `GetInitialHeight` and `GetCurrentHeight`, see [CVR bindings](/wasm/api/cvr-bindings)) but not set it.

### How the scale is applied

On your own client the game writes the avatar root's `localScale` every frame:

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` is the root scale the avatar was uploaded with, and only its Y is used, so a non uniform root scale becomes uniform while universal scaling is active. After the scale changes the game resizes your character collider (never below `0.05`), your play space, the portable camera, the menus and the controller rays.

Your height travels in your network root data as an eye height. Other clients apply it to their copy of your avatar the same way, from the eye height and root scale of their copy, and resize your player capsule to a height of at least `0.5` m and a radius of `height / 6` (at least `0.05` m). The remote scale is only driven for humanoid avatars, because it rides on the network IK rig.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), other players also see universal scaling on generic (non humanoid) avatars, as long as the avatar has an `Animator` and its eye height is above zero. Only the network IK posing stays humanoid only.
:::

| Setting key | Default | Meaning |
|-------------|---------|---------|
| `AvatarHeight` | `0` (none saved) | Last chosen height in metres. |
| `AvatarScalingPersistHeight` | `false` | Keep that height when switching avatars. Off means every avatar starts at its own eye height. |
| `AvatarScalingSmooth` | `false` | Ease toward the new height instead of jumping. |
| `GestureAvatarScale` | `2` | VR scaling gesture: `0` disabled, `1` grip, `2` grip and trigger. |
| `GestureAvatarScaleInvert` | `false` | Swap which hand motion grows and which shrinks. |
| `ControlScalingDetectLegacy` | `true` | Detect scaling animations, see below. |

### Legacy scaling animations

Older avatars scale themselves by animating the root `localScale` from a menu toggle or slider. Universal scaling would fight that, so the game watches for it. When legacy detection is on and the root scale changes to something the game didn't write, more than one second after the last universal scale change, the game switches to legacy mode: it stops overriding the root scale, lets your animation through, and sets the stored height to match (`initialEyeHeight * animatedScale.y / InitialScale.y`). Because that height is what gets networked, other players see your animated size too.

The next time you use the slider, the gesture or OSC, universal scaling takes over again and overrides the animation. With legacy detection off, the game never stands down and root scale animations have no effect. Detection is also blocked for the first second after the avatar loads, so a default state that sets the root scale is simply overridden.

### OSC endpoints

The OSC avatar module exposes the scale. The read only values are also listed in OSCQuery. The rest of the OSC surface is on [OSC Face Tracking](/avatars/osc-face-tracking).

| Address | Direction | Type | Meaning |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | in and out | float | Current eye height in metres. Sending one float sets the height as an external request; the game sends it whenever the height changes and after an avatar change. |
| `/avatar/eyeheightmin` | out | float | Minimum height the user may pick. |
| `/avatar/eyeheightmax` | out | float | Maximum height the user may pick. |
| `/avatar/eyeheightscalingallowed` | out | bool | `false` when a world rule disallows scaling; writes to `/avatar/eyeheight` are then ignored. |

### What to do as a creator

1. Set the View Position on [CVR Avatar](/cck/components/cvr-avatar) at the eyes. It defines the eye height every scale is measured from, so a view point that is too high makes the avatar come out too small at any chosen height.
2. Drop size toggles and sliders that animate the root scale. Universal scaling does the job for every player, and players with legacy detection off will never see your animation.
3. If you need a size effect on part of the avatar, animate a child object, not the root. Only the root is overridden.

## Remote avatar culling

Each client decides for every remote player whether to draw the avatar and how much network data to ask for. The code is `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` with its `CullingJob`, both in `Assembly-CSharp.dll`.

### Cameras that count

The game measures every remote player against a list of cameras: your own view (the active audio listener), plus up to eight important cameras. The portable camera and the path camera register themselves as important, so avatars they film are treated as on screen even when you are looking elsewhere. Only cameras that are active and enabled count. Mirrors are not on the list.

A player is in view when their root is within `3` m of any of those cameras, or lies less than about 101 degrees from a camera's forward direction (dot product of at least `-0.2`). This is a wide cone, not a frustum test. The distance used everywhere below is the distance to the nearest counted camera.

### Why an avatar gets culled

Hiding avatars is opt in. Each reason below is a viewer setting under the content filter, and with all three off no avatar is hidden by culling.

| Reason | Setting key | Default | Rule |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, distance in `ContentFilterBlockAvatarsAtDistanceDistance` | off, `10` m | Hidden beyond the distance. A hidden avatar comes back `0.5` m inside it. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | off | Hidden while not in view. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, count in `ContentFilterBlockAvatarsMaximumLimit` | off, `10` | Only the nearest avatars up to the count are shown. Avatars already shown get a `1.5` m advantage so they don't flicker at the boundary. |

Friends are exempt from distance and rank culling unless the viewer turns on `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`, and exempt friends don't take up places in the rank count.

Nameplates are culled separately: a nameplate shows while its player is in view and within `25` m.

### What happens when an avatar is culled

1. In the frame the avatar becomes culled, the game sets the core parameter `IsAnimatorEnabled` to `false` and the Animator still evaluates once with it. Use it to put your avatar into a state you are happy to freeze in (see [Animator Parameters](/avatars/animator-parameters)).
2. In the next frame the avatar's root GameObject is deactivated. The Animator keeps its state while disabled.
3. While hidden, the client stops applying core parameters from the movement packet and unsubscribes from the player's [Advanced Avatar Settings](/avatars/aas-bookkeeping) stream.
4. When the avatar is shown again, the root is reactivated, `IsAnimatorEnabled` goes back to `true`, buffered AAS values are applied, the full set of core values is rewritten and `CancelEmote` is forced on for a frame.

Since the root is inactive, everything on the avatar stops: the Animator, Dynamic Bones and Magica Cloth (see [Dynamics](/avatars/dynamics)), Unity constraints, particles, audio sources, lights, Lua scripts and Custom Render Texture updates, along with anything else that only runs while its GameObject is active. What keeps running lives outside the avatar: the player's voice, the player capsule collider (still resized from the networked height), the nameplate, the root position, and the network data at a reduced interest.

If an avatar stays hidden for distance or rank reasons for longer than `ExperimentalDormantAvatarSeconds` (default `60`), the game unloads it completely and downloads and builds it again when it comes back into range. View culling never unloads.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), a culled avatar is no longer simply gone. The viewer sees the avatar's Lookalike, a simplified body generated from your upload that follows the player's pose without running any of your avatar's components, or a plain fallback body in the player's colours if there is none or the viewer doesn't show Lookalikes for that player (see [Content Filtering](/cck/content-filtering#blocked-content-and-the-fallback-avatar)). Your avatar itself is still deactivated exactly as described above.
:::

Visible remote avatars are still subject to Unity's own culling: the game sets their Animator culling mode to Cull Update Transforms, so the state machine keeps running off screen but bones aren't written while none of the avatar's renderers are visible.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), remote avatar Animators use Always Animate like your own, so bones keep being written while the avatar's renderers are off screen. Anything that follows the Animator's culling mode, such as Magica Cloth set to `AnimatorLinkage`, follows that change; hiding by culling still deactivates the whole avatar.
:::

## Network IK interest

Separately from hiding, every client tells the game server how interested it is in each remote player. The interest value is worked out per player from the distance to the nearest counted camera, whether the avatar is drawn, and whether it is in view, with a `0.5` m hysteresis so it doesn't flap. Changed values are sent at most every `0.15` s, and the server lowers the size and rate of that player's network IK packets to match, much like flow control for voice.

Face tracking, eye tracking and finger data are only requested for players in view. As interest drops, face and eye tracking go first, then fingers, and at the lowest levels the packet carries little more than the root, with body muscle updates rate limited. Hidden avatars get their own reduced interest. The exact distance steps are part of the server protocol and are not exposed in `Assembly-CSharp.dll`.

On a remote avatar whose interest no longer includes face data, the game disables its lip sync and eye movement components, so visemes, blinking, eye movement and [OSC face tracking](/avatars/osc-face-tracking) values stop updating on that copy until the player is close and in view again. Keep that in mind when you build effects that depend on face tracking parameters: people far away or behind the viewer won't see them move.

## Related

[Animator Parameters](/avatars/animator-parameters) lists `IsAnimatorEnabled` and the other core parameters, [OSC Face Tracking](/avatars/osc-face-tracking) covers the rest of the OSC surface, and [CVR Avatar](/cck/components/cvr-avatar) is where you set the View Position.
