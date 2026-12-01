---
title: "Override Slots & Layers"
description: "Animator clip override names (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), layer name constants the engine uses, and how legacy emotes gate the hand layers."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
---

TL;DR: The engine looks up specific clip override names on your avatar's `AnimatorOverrideController` to drive emotes, toggles, sitting, and the death animation. It also references four animator layer name constants. While a legacy emote is playing, the game sets the `LeftHand` and `RightHand` layer weights to `0` so the hands don't fight the emote.

## Emote slots

| Slot name | Default clip name | Role |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Default emote 1 |
| `Emote2` | `Bow` | Default emote 2 |
| `Emote3` | `Die` | Default emote 3, also temporarily reused for the death animation override (see below) |
| `Emote4` | `Backflip` | Default emote 4 |
| `Emote5` | `Point` | Default emote 5 |
| `Emote6` | `Sad` | Default emote 6 |
| `Emote7` | `Salute` | Default emote 7 |
| `Emote8` | `Dance` | Default emote 8 |

The arrays are exposed as `AvatarAnimatorManager.DefaultEmoteSlotNames`, which holds the slot names (what `AnimatorOverrideController` looks up), and `AvatarAnimatorManager.DefaultEmoteNames`, which holds the default clip names.

`FindLegacyEmotesAndToggles()` walks `_originalOverrides` at avatar setup. For every overridden slot it records the override clip name in `_legacyOverrideEmoteNames`, which the menu later surfaces as the user-facing emote name list (`AvatarAnimatorManager.GetLegacyEmoteNames()`).

## Toggle slots

| Slot name | Index in toggle list |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

The user-facing labels for these are pulled from the override clip names (`AvatarAnimatorManager.GetLegacyToggleNames()`), defaulting to `Default, State 1..State 7`.

The integer animator parameter `Toggle` selects the active slot. See [Animator Parameters](/avatars/animator-parameters/).

## Special slots

### `LocSitting`

`PlayerSetup.SetSittingAnimation(AnimationClip clip)` calls:

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Used by `CVRSeat` when a seat supplies a custom sit animation. There is no default clip with this name in the stock controller. The slot exists purely as an override target.

### `Emote3` (death animation)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` temporarily replaces the `Emote3` override, plays it, then restores it:

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

If you author your own `Emote3` ("Die") override, that override is what's restored when the death playback ends. The death animation clip itself is supplied by the world via the combat system, not by the avatar.

## Animator layer name constants

`AvatarDefinitions` declares four layer name constants the runtime references:

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

`Toggles` is referenced as a constant but never re-weighted by the runtime. It exists for the default avatar controller and override workflows.

## Controller setup

When the avatar loads, `AvatarAnimatorManager.SetupManager` checks the Animator's controller. If it is an `AnimatorOverrideController`, the game fills in its default animations for slots you did not override (`CVRAnimatorManager.ReplaceDefaultAnimations`). If the Animator has any other controller, the game replaces it with its default avatar controller.

## Legacy emote layer-weight gating

On the local avatar, `PlayerBase.LegacyEmoteCheck()` runs every late update and passes `AnimatorManager.IsLegacyEmotePlaying()` to `ApplyEmoteState`:

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` looks at the current clip on the `Locomotion/Emotes` layer and returns `true` if the clip name contains `Emote` or matches one of the override emote names. Any emote in the override list, including your custom ones, gates the hand layers.

Remote avatars don't run this check. The wearer's client sends an "emote playing" IK state in its movement packet, and each remote client calls `ApplyEmoteState` with it, so remote hands follow the wearer's state.

To put a non-emote clip on the `Locomotion/Emotes` layer without zeroing the hand layers, its name must not contain `Emote` and must not match an override name. That is brittle; a separate layer is the cleaner option.
