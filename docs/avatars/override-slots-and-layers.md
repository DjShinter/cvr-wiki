---
title: "Override Slots & Layers"
description: "Animator clip override names (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), layer name constants the engine uses, and how legacy emotes gate the hand layers."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
---

Emotes, toggles, sitting and the death animation all work by the game looking up specific clip override names on your avatar's `AnimatorOverrideController`. The game also refers to four animator layers by name, and while a legacy emote is playing it sets the `LeftHand` and `RightHand` layer weights to `0` so the hands don't fight the emote.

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

Both columns are available as arrays: `AvatarAnimatorManager.DefaultEmoteSlotNames` holds the slot names (what `AnimatorOverrideController` looks up) and `AvatarAnimatorManager.DefaultEmoteNames` holds the default clip names.

At avatar setup, `FindLegacyEmotesAndToggles()` walks `_originalOverrides` and records the override clip name of every overridden slot in `_legacyOverrideEmoteNames`. The menu later shows that list to the user as the emote names (`AvatarAnimatorManager.GetLegacyEmoteNames()`), so the name of your clip is the name people see.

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

The labels shown in the menu also come from the override clip names (`AvatarAnimatorManager.GetLegacyToggleNames()`) and default to `Default, State 1..State 7`. The integer animator parameter `Toggle` selects the active slot (see [Animator Parameters](/avatars/animator-parameters/)).

## Special slots

### `LocSitting`

`CVRSeat` uses this slot when a seat supplies a custom sit animation. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` calls:

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

The stock controller has no default clip with this name. The slot exists only as an override target.

:::note[Coming in public-nightly]
Since build 27075534 (2026-12-02), `PlayerSetup.SetSittingAnimation` is gone: a seat calls `SetSeat` on `ABI_RC.Core.Player.PlayerBase`, whose `ApplySeatAnimation` sets or restores the `LocSitting` override from the seat's clip. Remote avatars go through the same path, so other players see the custom sit animation, and it is reapplied when an avatar loads or is replaced while its player stays seated.
:::

### `Emote3` (death animation)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` temporarily replaces the `Emote3` override, plays it and then restores it:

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

If you made your own `Emote3` ("Die") override, that is what gets restored when the death playback ends. The death animation clip itself comes from the world through the combat system, not from the avatar.

## Animator layer name constants

`AvatarDefinitions` declares four layer names that the game refers to:

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

The game never changes the weight of the `Toggles` layer. The constant is there for the default avatar controller and override workflows.

## Controller setup

When the avatar loads, `AvatarAnimatorManager.SetupManager` checks the Animator's controller. If it is an `AnimatorOverrideController`, the game fills in its default animations for any slots you did not override (`CVRAnimatorManager.ReplaceDefaultAnimations`). Any other controller is replaced with the game's default avatar controller.

:::note[Coming in public-nightly]
Since build 27075534 (2026-12-02), `ReplaceDefaultAnimations` is a static method of `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` instead of `CVRAnimatorManager`, and `SetupManager` calls it from there.
:::

## Legacy emote layer-weight gating

On the local avatar, `PlayerBase.LegacyEmoteCheck()` runs every late update and passes the result of `AnimatorManager.IsLegacyEmotePlaying()` to `ApplyEmoteState`:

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

`IsLegacyEmotePlaying()` looks at the current clip on the `Locomotion/Emotes` layer and returns `true` if its name contains `Emote` or matches one of the override emote names. That means any emote in the override list, your custom ones included, turns the hand layers off while it plays.

Remote avatars don't run this check. Instead the wearer's client sends an "emote playing" IK state in its movement packet, and each remote client calls `ApplyEmoteState` with it, so remote hands follow the wearer's state.

If you want a non-emote clip on the `Locomotion/Emotes` layer without zeroing the hand layers, its name must not contain `Emote` and must not match an override name. That is easy to break by renaming a clip, so putting the clip on a separate layer is the cleaner option.
