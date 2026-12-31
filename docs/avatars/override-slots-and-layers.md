---
title: "Override Slots & Layers"
description: "The clip names the game swaps for emotes, toggles, seat animations and the combat death animation (Emote1 to Emote8, ToggleDefault to ToggleState7, LocSitting), how the Quick Menu names them, and the four animator layers the game uses."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
---

Emotes, the eight toggle states, seat animations and the combat death animation all work by swapping clips in the Animation Overrides controller on your [CVR Avatar](/cck/components/cvr-avatar). The game finds each slot by the name of a clip in the controller your override controller is built on, so a slot only works when that base controller contains a clip with exactly that name. The CCK's default `AvatarAnimator` controller has all of them.

## How the game sets up your controller

When your avatar loads, the game puts the Animation Overrides controller from CVR Avatar on the avatar's root `Animator`. Slots you leave empty in it get the game's own clip of the same name when the game has one. If the avatar has no override controller and its `Animator` holds a plain Animator Controller, the game replaces that controller with its default avatar controller and your own layers are gone.

The game also sets a few `Animator` options on the root, whatever you saved:

| Option | Value |
|--------|-------|
| Apply Root Motion | Off, so root motion in your clips never moves the player |
| Update Mode | Normal (the CCK refuses to build any other mode) |
| Keep Animator State On Disable | On, so states and parameters survive the avatar being hidden |
| Culling Mode | Always Animate, on your own avatar and on other players' copies |

Animations can't move or rotate the root object itself (the GameObject with CVR Avatar and the `Animator`). On your own client the game stores the root's local position and rotation before the `Animator` runs and puts them back right after, also around the game's own forced `Animator` updates. On other players' clients the root of your avatar is reset to the player's position and rotation every frame. A clip that animates the root's position or rotation therefore has no visible effect, so animate a child such as the armature instead. Root scale is not reset, so legacy scaling animations are still detected (see [Scaling and Culling](/avatars/scaling-and-culling#legacy-scaling-animations)). Before 2026.6.0 the game didn't put the root back.

## Emote slots

| Slot | Default clip |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, also borrowed for the combat death animation (see below) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

The Quick Menu's avatar actions page has an Emotes category with eight buttons. Each button shows the name of the clip you put in that slot, or the default name above for an empty slot, so the name of your clip is what players read. A button named like one of the defaults keeps that emote's icon, and any other name gets the custom emote icon. Pressing a button sets the core parameter `Emote` to the slot number for 0.1 s, and your controller has to transition on that value (see [Animator Parameters](/avatars/animator-parameters/)). Moving while an emote plays sets `CancelEmote`, which is how the default controller leaves the emote. On desktop the number keys 1 to 8 play the same eight emotes.

## Toggle slots

| Slot | Default button name | `Toggle` value |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

The same Quick Menu page has a Toggles category with eight buttons, labelled with the clip names of your overridden toggle slots and the default names for the rest. A button sets the core parameter `Toggle` to its value, and that value reaches other players in your movement data. Toggle states are separate from Advanced Avatar Settings and use none of its sync budget. On desktop, Ctrl with a number key from 1 to 8 picks toggle states `0` to `7`.

## Seat animations: `LocSitting`

When a world's or prop's [CVR Interactable](/cck/components/cvr-interactable) Sit At Position action has an Overwrite Sit Animation, the game swaps that clip into your `LocSitting` slot while you sit there and puts your own `LocSitting` clip back when you get up. It does this on everyone's copy of your avatar, not only your own: other clients pick the seat up from your sitting state and the seat you are attached to. The clip is also put back in if your avatar loads or changes while you stay seated. Before 2026.4.0, only your own copy got the seat's animation.

## Combat death animation: `Emote3`

In a world with a [Combat System](/cck/components/combat-system), other players see a death animation on your avatar when you are downed. Their client swaps the game's own death clip into your `Emote3` slot, plays slot 3, and after the Combat System's Respawn Time puts your own `Emote3` clip back. Neither the world nor your avatar chooses that clip, and your own copy of your avatar doesn't play it. While it runs, their copy ignores the `Grounded` and `Emote` values in your movement data.

## Layers the game uses

| Layer name | What the game does with it |
|------------|----------------------------|
| `Locomotion/Emotes` | Reads the clip playing on it to tell whether an emote is playing |
| `LeftHand` | Sets the weight to `0` while an emote plays and to `1` when it ends |
| `RightHand` | Same as `LeftHand` |
| `Toggles` | Nothing; the name is only part of the default controller |

A clip on `Locomotion/Emotes` counts as an emote when its name contains `Emote` or equals one of the eight emote names: your override clip names, plus the default names (`Wave`, `Bow` and so on) of slots you left empty. Any such clip, your own included, turns the two hand layers off while it plays, so the hand gestures don't fight the emote. After the first emote the game leaves both hand layers at weight `1`, even if your controller started them at another weight.

Other players' copies don't look at the clip. Your client tells them in your movement data that an emote is playing; their copy then switches the hand layers the same way, stops following your tracked pose and plays the emote from its own `Animator` until it ends.

To put a clip on `Locomotion/Emotes` without turning the hand layers off, give it a name that doesn't contain `Emote` and doesn't match an emote name. Renaming a clip breaks that easily, so putting the clip on its own layer is the safer choice.
