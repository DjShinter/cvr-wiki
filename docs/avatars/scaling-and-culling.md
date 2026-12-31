---
title: "Scaling and Culling"
description: "Universal avatar scaling in the current game build (range, how the scale is applied, generic avatars, legacy scaling animations, settings, OSC) and how remote avatars are culled, drawn as Lookalikes, unloaded and their network data throttled."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
---

Every avatar can be resized in game, whether or not its creator built a scaling menu, and every remote avatar can be hidden, replaced by its Lookalike, or have its network data thinned out when the viewer doesn't need it. This page explains both, because they decide what your avatar's root scale, Animator and face actually do on other people's screens.

## Universal scaling

Universal scaling lets the wearer pick a height for any avatar. The height is the avatar's eye height in metres: when the avatar is uploaded and loaded, the game takes the Y of the [CVR Avatar](/cck/components/cvr-avatar) View Position as the avatar's natural eye height, and every scale is relative to that.

### Range

Where the request comes from decides how far it can go.

| Source | Range | Used by |
|--------|-------|---------|
| The player | `0.2` m to `5` m | The Avatar Height slider in the Main Menu (it starts at `0.25` m), its reset button, the scaling gesture and the Copy Height button on a player's page |
| OSC | `0.01` m to `10000` m | `/avatar/eyeheight`, see [OSC](/avatars/osc/) |

Worlds can't limit scaling in the current build. The game has room for a world height range and a switch that turns manual scaling off, which OSC reports as `/avatar/eyeheightmin`, `/avatar/eyeheightmax` and `/avatar/eyeheightscalingallowed`, but nothing in the CCK, Lua or WASM sets them, so they always read `0.2`, `5` and `true`. Scripts can read the height but not set it: Lua `Avatar` `GetHeight`, and in WASM `GetInitialHeight()` and `GetCurrentHeight()` on a `CVR.Player`, for example `LocalPlayer.PlayerObject.GetCurrentHeight()` (see [CVR bindings](/wasm/api/cvr-bindings)).

The VR scaling gesture is to grip with both hands (make fists) and move them together or apart. With Invert Scale Gesture off, bringing your hands together makes you taller and pulling them apart makes you smaller; the setting's tooltip in the menu describes it the other way round. With Avatar Scale Gesture on Grip + Trigger you also hold both triggers. While you hold it, the game shows the height between your hands and snaps to the avatar's natural height when you pass it.

### How the scale is applied

On your own client the game sets the avatar root's scale every frame to the Y of the root scale you uploaded with, times the chosen height divided by the natural eye height, on all three axes. Only the Y of your root scale is used, so a non uniform root scale becomes uniform while universal scaling is active. After the scale changes the game resizes your character collider (never below `0.05`), your play space, the portable camera, the menus and the controller rays.

Your height reaches other players as an eye height. Their clients apply it to their copy of your avatar the same way, from the eye height and root scale of their copy, and resize your player capsule to a height of at least `0.5` m and a radius of `height / 6` (at least `0.05` m).

This includes generic avatars: other players' clients scale a generic avatar's root from your eye height and the avatar's View Position height, but only when that height is above zero. Network IK posing still needs a humanoid. If the game can't set up IK for your avatar on your own client (in practice, an avatar whose `Animator` has no humanoid Avatar), your client sends it to others as generic. Their copy then gets no network IK, and where they would draw a humanoid Lookalike or the fallback figure in its place, they draw the game's generic stand in model instead (see [Lookalikes](/avatars/lookalikes)).

These player settings live under Settings > Interactions > Avatar Scaling:

| Setting (key) | Default | Meaning |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | on | Lets an avatar's own scaling animation take over, see below. |
| Persistent Height (`AvatarScalingPersistHeight`) | off | Keeps your chosen height when you change avatars and restart the game. Off means every avatar starts at its own eye height. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | off | Swaps the direction, so pulling your hands apart makes you taller. |
| Smooth Scaling (`AvatarScalingSmooth`) | off | Eases toward the new height instead of jumping. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip, or Grip + Trigger. |

The last chosen height is saved as `AvatarHeight` (`0` when none is saved).

### Legacy scaling animations

Older avatars scale themselves by animating the root scale from a menu toggle or slider. Universal scaling would fight that, so the game watches for it. When Detect Legacy Scaling is on and the root scale changes to something the game didn't write, more than one second after the last universal scale change, the game switches to legacy mode: it stops overriding the root scale, lets your animation through, and sets the stored height to match. Because that height is what other players receive, they see your animated size too.

The next time you use the slider, the gesture or OSC, universal scaling takes over again and overrides the animation. With Detect Legacy Scaling off, the game never stands down and root scale animations have no effect. Detection is also blocked for the first second after the avatar loads, so a default state that sets the root scale is simply overridden.

### OSC endpoints

The scale is exposed over OSC, and the read only values are also listed in OSCQuery. The rest of the OSC surface is on [OSC](/avatars/osc/).

| Address | Direction | Type | Meaning |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | in and out | float | Current eye height in metres. Sending one float sets the height; the game sends it whenever the height changes and after an avatar change. |
| `/avatar/eyeheightmin` | out | float | Minimum height the player may pick. |
| `/avatar/eyeheightmax` | out | float | Maximum height the player may pick. |
| `/avatar/eyeheightscalingallowed` | out | bool | Whether manual scaling is allowed. Always `true` in the current build, see [Range](#range). |

### What to do as a creator

1. Set the View Position on [CVR Avatar](/cck/components/cvr-avatar) at the eyes. It defines the eye height every scale is measured from, so a view point that is too high makes the avatar come out too small at any chosen height. This matters for generic avatars too: other players only scale a generic avatar whose View Position height is above zero.
2. Drop size toggles and sliders that animate the root scale. Universal scaling does the job for every player, and players with Detect Legacy Scaling off will never see your animation.
3. If you need a size effect on part of the avatar, animate a child object, not the root. Only the root is overridden. Do the same for position and rotation: the game puts the root's local position and rotation back after the `Animator` runs, on your client and on everyone else's (see [Override Slots & Layers](/avatars/override-slots-and-layers)), so only a child such as the armature can be moved by an animation.

To test, move the Avatar Height slider and watch yourself in a mirror, then check from a second client that other players see the same size.

## Remote avatar culling

Each client decides for every remote player whether to draw the avatar and how much network data to ask for.

### Cameras that count

The game checks every remote player against your own view and, while they are on, the portable camera and its path mode, so players they film count as on screen even when you look elsewhere. No other camera counts: not mirrors, and not cameras in worlds or props. With Cull Avatars by View on, a player outside your view (see below) that you watch in a mirror or on a world camera's screen is hidden there too.

A player is in view when their root is within `3` m of any of those cameras, or lies less than about 101 degrees from a camera's forward direction (dot product of at least `-0.2`). This is a wide cone, not a frustum test. The distance used everywhere below is the distance to the nearest counted camera.

### Why an avatar gets culled

Each reason below is a viewer setting under Settings > Content Filters > Avatar Distance Disabling. With all three off no avatar is hidden by culling, but distance hiding is on out of the box: a new or reset settings file starts with Disable Avatars at Distance on at `25` m and Filter Friends on. The game saves every setting, defaults included, so players who already had a settings file before 2026.6.0 keep their saved values; anyone who never changed these settings keeps the old defaults, distance hiding off at `10` m with friends exempt. The defaults below are the ones in the current game build.

| Reason | Setting (key) | Default | Rule |
|--------|---------------|---------|------|
| Distance | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), with the distance in Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` to `50` m) | on, `25` m | Hidden beyond the distance. A hidden avatar comes back `0.5` m inside it. |
| View | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | off | Hidden while not in view. |
| Rank | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), with the count in Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5` to `50`) | off, `10` | Only the nearest avatars up to the count are shown. Avatars already shown get a `1.5` m advantage so they don't flicker at the boundary. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) is on by default, so friends are hidden by distance and rank like everyone else. A viewer who turns it off exempts friends from distance and rank culling, and exempt friends don't take up places in the rank count. The old switch that showed a placeholder avatar at distance no longer exists; a hidden avatar is drawn as its Lookalike instead.

Nameplates are culled separately: a nameplate shows while its player is in view and within `25` m.

### What happens when an avatar is culled

While the avatar is hidden for distance or rank, the viewer's client draws the player's [Lookalike](/avatars/lookalikes), or the fallback figure, in its place, posed from network IK, as long as the player is in view or Cull Avatars by View is off. A player hidden by Cull Avatars by View gets nothing drawn.

1. In the frame the avatar becomes culled, the game sets the core parameter `IsAnimatorEnabled` to `false` and the Animator still evaluates once with it. Use it to put your avatar into a state you are happy to freeze in (see [Animator Parameters](/avatars/animator-parameters)).
2. In the next frame the avatar's root GameObject is deactivated and the Lookalike appears in its place. The Animator keeps its state while disabled.
3. While hidden, the client stops applying core parameters from the player's movement data and stops receiving their [Advanced Avatar Settings](/avatars/aas-bookkeeping) values.
4. When the avatar is shown again, it comes back at the end of that frame, after the frame's network pose has been written to it, and the Lookalike disappears at the same moment. The root is reactivated, `IsAnimatorEnabled` goes back to `true`, the latest Advanced Avatar Settings values are applied, the full set of core values is rewritten and `CancelEmote` is forced on for a frame.

Since the root is inactive, everything on the avatar stops: the Animator, Dynamic Bones and Magica Cloth (see [Dynamics](/avatars/dynamics)), Unity constraints, particles, audio sources, lights, Lua scripts and Custom Render Texture updates, along with anything else that only runs while its GameObject is active. What keeps running lives outside the avatar: the player's voice, the player capsule collider (still resized from their height), the nameplate, the root position, the Lookalike drawn in the avatar's place, and the network data (see [Network IK interest](#network-ik-interest)).

If an avatar stays hidden for distance or rank reasons for longer than Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, default `60`, `0` keeps them loaded), the game unloads it completely and downloads and builds it again when it comes back into range. View culling never unloads. The Lookalike stays while the avatar is unloaded, and when the player comes back into range their nameplate status shows Queued, Downloading N% and Loading until the avatar is back. A reloaded avatar starts from scratch, with its components set up again. While a player stays hidden for any of the three reasons, the download of their avatar waits, so a player who joins far away stays a Lookalike until they come into range.

A visible remote avatar keeps animating even when none of its renderers is on screen: the game sets the `Animator` of every avatar, yours and other players' copies, to Always Animate, so the state machine keeps running and bones keep being written. Only the game's own distance, view and rank culling stops it, by deactivating the whole avatar.

With Dehumanize Remote Avatars on (same section, off by default), a viewer's client takes the humanoid rig off other players' avatars that have at most 256 layers and 1024 parameters while it drives them from network IK, and puts it back, keeping the Animator's state, while they play an emote. The menu warns that emotes may hitch and reset transitions that are playing.

## Network IK interest

Separately from hiding, each viewer's client receives less of a player's tracking the farther that player is from the viewer's counted cameras, and less again while the avatar is hidden or out of view. The server sets the exact distance steps.

Face tracking, eye tracking and finger data are only requested for players in view. As interest drops, face and eye tracking go first, then fingers, and at the lowest levels little more than the root is sent, with body updates rate limited. A hidden player drawn as a Lookalike keeps receiving body updates at the normal rate for their distance, but no face, eye or finger data. Only hidden players with nothing drawn (outside your view while Cull Avatars by View is on) get the reduced interest for hidden avatars.

On a remote avatar whose interest no longer includes face data, the game disables its lip sync and eye movement, so visemes, blinking, eye movement and [OSC face tracking](/avatars/osc-face-tracking) values stop updating on that copy until the player is close and in view again. Keep that in mind when you build effects that depend on face tracking parameters: people far away or behind the viewer won't see them move.

## Related

[Animator Parameters](/avatars/animator-parameters) lists `IsAnimatorEnabled` and the other core parameters, [Lookalikes](/avatars/lookalikes) covers what viewers draw in place of a hidden avatar, [OSC](/avatars/osc) covers the rest of the OSC surface, and [CVR Avatar](/cck/components/cvr-avatar) is where you set the View Position.
