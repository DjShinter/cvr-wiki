---
title: "Mga Override Slot at Layer"
description: "Mga pangalan ng clip override ng Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), mga constant para sa pangalan ng layer na gamit ng engine, at paano pinapahinto ng lumang emote ang mga layer ng kamay."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Para sa mga emote, toggle, pag-upo at animation ng pagkamatay, naghahanap ang laro ng partikular na mga pangalan ng clip override sa `AnimatorOverrideController` ng avatar mo. Apat din ang layer ng Animator na tinutukoy ng laro sa pangalan. Habang tumatakbo ang lumang emote, sine-set nito sa `0` ang weight ng mga layer na `LeftHand` at `RightHand` para hindi makagambala sa emote ang galaw ng kamay.

## Mga slot ng emote

| Pangalan ng slot | Pangalan ng default na clip | Gamit |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Default na emote 1 |
| `Emote2` | `Bow` | Default na emote 2 |
| `Emote3` | `Die` | Default na emote 3. Pansamantala ring ginagamit para sa override ng death animation (tingnan sa ibaba). |
| `Emote4` | `Backflip` | Default na emote 4 |
| `Emote5` | `Point` | Default na emote 5 |
| `Emote6` | `Sad` | Default na emote 6 |
| `Emote7` | `Salute` | Default na emote 7 |
| `Emote8` | `Dance` | Default na emote 8 |

Nasa mga array ang dalawang column. Nasa `AvatarAnimatorManager.DefaultEmoteSlotNames` ang mga pangalan ng slot (na hinahanap ng `AnimatorOverrideController`) at nasa `AvatarAnimatorManager.DefaultEmoteNames` ang mga pangalan ng default na clip.

Sa setup ng avatar, iniisa-isa ng `FindLegacyEmotesAndToggles()` ang `_originalOverrides` at itinatala sa `_legacyOverrideEmoteNames` ang pangalan ng override clip ng bawat slot na may override. Ipinapakita ng menu ang listahang iyon bilang mga pangalan ng emote (`AvatarAnimatorManager.GetLegacyEmoteNames()`), kaya ang pangalan ng clip mo ang makikita ng mga tao.

## Mga slot ng toggle

| Pangalan ng slot | Index sa listahan ng toggle |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Galing din sa mga pangalan ng override clip ang mga label sa menu (`AvatarAnimatorManager.GetLegacyToggleNames()`). Ang mga default ay `Default, State 1..State 7`. Pinipili ng integer na parameter ng Animator na `Toggle` ang aktibong slot (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/)).

## Mga espesyal na slot

### `LocSitting`

Ginagamit ng `CVRSeat` ang slot na ito kapag may custom na animation ng pag-upo ang upuan. Ito ang tawag na ginagawa ng `PlayerSetup.SetSittingAnimation(AnimationClip clip)`.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Walang default na clip sa stock controller na may ganitong pangalan. Para lang sa override ang slot na ito.

:::note[Coming in public-nightly]
Mula sa build 27075534 (2026-12-02), inilalagay ang custom na animation ng pag-upo sa slot na `LocSitting` sa lahat ng kopya ng avatar mo, kaya nakikita rin ito ng ibang manlalaro. Ibinabalik din ito kapag nag-load o napalitan ang avatar mo habang nakaupo ka pa rin.
:::

### `Emote3` (animation ng pagkamatay)

Pansamantalang pinapalitan ng `PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` ang override ng `Emote3`, pinapatakbo ang animation at saka ibinabalik ang dating override.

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

Kung gumawa ka ng sarili mong override para sa `Emote3` ("Die"), iyon ang ibabalik kapag natapos na ang animation ng pagkamatay. Mula sa combat system ng world ang mismong clip ng animation na iyon.

## Mga constant para sa pangalan ng layer ng Animator

Nasa `AvatarDefinitions` ang apat na pangalan ng layer na tinutukoy ng laro.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Hindi binabago ng laro ang weight ng layer na `Toggles`. Para sa default na controller ng avatar at sa paggamit ng mga override ang constant na ito.

## Setup ng controller

Kapag nag-load ang avatar, sinusuri ng `AvatarAnimatorManager.SetupManager` ang controller ng Animator. Kung `AnimatorOverrideController` ito, pinupunan ng laro ng mga default na animation ang mga slot na wala kang override (`CVRAnimatorManager.ReplaceDefaultAnimations`). Pinapalitan ang anumang ibang controller ng default na avatar controller ng laro.

## Weight ng mga layer habang tumatakbo ang lumang emote

Sa lokal na avatar, tumatakbo ang `PlayerBase.LegacyEmoteCheck()` sa bawat late update at ipinapasa nito sa `ApplyEmoteState` ang resulta ng `AnimatorManager.IsLegacyEmotePlaying()`.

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

Tinitingnan ng `IsLegacyEmotePlaying()` ang kasalukuyang clip sa layer na `Locomotion/Emotes`. Nagbabalik ito ng `true` kung may `Emote` sa pangalan ng clip o kung tugma ang pangalan nito sa isa sa mga pangalan ng override na emote. Kaya pinapahinto ng anumang emote sa listahan ng mga override, kasama ang mga custom na emote mo, ang mga layer ng kamay habang tumatakbo ito.

Sa mga remote na avatar, ang client ng gumagamit ng avatar ang nagpapadala ng IK state na nagsasabing may tumatakbong emote sa movement packet. Tinatawag ng bawat remote na client ang `ApplyEmoteState` gamit ang state na iyon para sumunod dito ang mga kamay sa mga remote na kopya.

Kung gusto mong maglagay ng clip na hindi emote sa layer na `Locomotion/Emotes` habang gumagana pa rin ang mga layer ng kamay, dapat walang `Emote` sa pangalan nito at hindi dapat ito kapangalan ng isang override. Madaling masira ang setup na iyon kapag pinalitan ang pangalan ng clip, kaya mas madaling panatilihin ang setup kung ilalagay mo ang clip sa hiwalay na layer.
