---
title: "Mga Override Slot at Layer"
description: "Mga pangalan ng clip override ng Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), mga constant na ginagamit ng engine para sa mga pangalan ng layer, at pag-disable sa mga layer ng kamay habang tumatakbo ang lumang emote."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Sa `AnimatorOverrideController` ng avatar hinahanap ng laro ang mga clip override para sa emote, toggle, pag-upo at animation ng pagkamatay, gamit ang nakatakdang pangalan ng bawat override. May apat ding layer ng Animator na tinutukoy ng laro sa pangalan. Habang tumatakbo ang isang lumang emote, itinatakda ng laro sa `0` ang weight ng `LeftHand` at `RightHand` upang hindi makagambala sa emote ang animation ng mga kamay.

## Mga slot ng emote [#emote-slots]

| Pangalan ng slot | Pangalan ng default na clip | Gamit |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Default na emote 1 |
| `Emote2` | `Bow` | Default na emote 2 |
| `Emote3` | `Die` | Default na emote 3, na pansamantala ring ginagamit para sa clip override ng animation ng pagkamatay (tingnan sa ibaba). |
| `Emote4` | `Backflip` | Default na emote 4 |
| `Emote5` | `Point` | Default na emote 5 |
| `Emote6` | `Sad` | Default na emote 6 |
| `Emote7` | `Salute` | Default na emote 7 |
| `Emote8` | `Dance` | Default na emote 8 |

May array para sa bawat isa sa unang dalawang kolum. Nasa `AvatarAnimatorManager.DefaultEmoteSlotNames` ang mga pangalan ng slot na hinahanap ng `AnimatorOverrideController`, at nasa `AvatarAnimatorManager.DefaultEmoteNames` ang mga pangalan ng default na clip.

Habang sine-set up ang avatar, sinusuri ng `FindLegacyEmotesAndToggles()` ang bawat entry sa `_originalOverrides` at itinatala sa `_legacyOverrideEmoteNames` ang pangalan ng clip na ipinalit sa bawat slot na may override. Sa listahang iyon kinukuha ng menu ang mga label ng emote (`AvatarAnimatorManager.GetLegacyEmoteNames()`), kaya ang mismong pangalan ng clip ang nakikita ng mga manlalaro.

## Mga slot ng toggle [#toggle-slots]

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

Galing din sa pangalan ng mga ipinalit na clip ang mga label ng toggle sa menu (`AvatarAnimatorManager.GetLegacyToggleNames()`), at `Default, State 1..State 7` ang mga default na label. Ang value ng `Toggle`, isang integer na parameter ng Animator, ang nagtatakda kung aling slot ang aktibo (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/)).

## Mga espesyal na slot [#special-slots]

### `LocSitting` [#locsitting]

Ginagamit ng `CVRSeat` ang slot na ito kapag may custom na animation ng pag-upo ang seat, na nakalagay sa `overrideAnimation` nito. Kapag nagbago ang seat na inuupuan ng manlalaro, inilalapat ito ng `PlayerBase.SetSeat`.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Tumatakbo ito sa lahat ng kopya ng avatar, kaya nakikita rin ng ibang manlalaro ang animation ng pag-upo. Tinutukoy ng mga remote na kopya ang seat mula sa sitting flag ng manlalaro at sa movement parent na kinabibilangan nito. Muling inilalapat ang clip kapag nag-load o napalitan ang avatar habang nakaupo pa rin ang manlalaro. Bago ang 2026.4.0, sa lokal na kopya lamang ng avatar inilalapat ang animation ng seat.

Para lamang sa override ang slot na ito. Walang default na clip na ganito ang pangalan sa controller na kasama ng laro.

### `Emote3` (animation ng pagkamatay) [#emote3-death-animation]

Pansamantalang pinapalitan ng `PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` ang override sa `Emote3` upang patakbuhin ang animation ng pagkamatay, saka ibinabalik ang dating override matapos ang playback.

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

Kung may custom na override ang avatar para sa `Emote3` ("Die"), ibinabalik iyon ng laro sa pagtatapos ng animation ng pagkamatay. Sa combat system ng world lamang kinukuha ang clip na ipinapalit ng laro para sa animation na iyon.

## Mga constant para sa pangalan ng layer ng Animator [#animator-layer-name-constants]

Idinedeklara ng `AvatarDefinitions` ang apat na pangalan ng layer na ginagamit ng laro.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Hindi kailanman binabago ng laro ang weight ng layer na `Toggles`. Nakalaan ang constant na ito sa default na controller ng avatar at sa mga workflow na gumagamit ng override.

## Pag-set up ng controller [#controller-setup]

Sa pag-load ng avatar, sinusuri ng `AvatarAnimatorManager.SetupManager` ang controller ng Animator. Kung `AnimatorOverrideController` ang gamit, nilalagyan ng laro ng default na animation ang bawat slot na walang override (`CVRAnimatorManager.ReplaceDefaultAnimations`). Kung iba ang controller, pinapalitan iyon ng laro ng default nitong controller para sa mga avatar.

## Weight ng mga layer habang tumatakbo ang lumang emote [#legacy-emote-layer-weight-gating]

Sa bawat late update ng lokal na avatar, tumatakbo ang `PlayerBase.LegacyEmoteCheck()` at ipinapasa sa `ApplyEmoteState` ang resulta ng `AnimatorManager.IsLegacyEmotePlaying()`.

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

Sinusuri ng `IsLegacyEmotePlaying()` ang kasalukuyang clip sa layer na `Locomotion/Emotes` at ibinabalik ang `true` kung may `Emote` sa pangalan ng clip o kung kapangalan nito ang alinman sa mga emote sa listahan ng mga override. Kaya habang tumatakbo ang alinmang emote sa listahang iyon, kasama ang mga custom na emote, walang epekto ang mga layer ng kamay.

Hindi tumatakbo ang pagsusuring ito sa mga remote na avatar. Ipinapadala ng client ng gumagamit ng avatar sa movement packet ang IK state na nagsasaad kung may tumatakbong emote. Ginagamit ng bawat remote na client ang ipinadalang state sa pagtawag sa `ApplyEmoteState`, kaya umaayon sa state ng gumagamit ng avatar ang mga layer ng kamay sa bawat kopya.

Para manatiling aktibo ang mga layer ng kamay kapag nag-play sa `Locomotion/Emotes` ang isang clip na hindi emote, kailangang walang `Emote` sa pangalan ng clip at hindi ito kapangalan ng alinmang override. Madaling mawala ang bisa ng setup na ito kapag pinalitan ang pangalan ng clip, kaya mas maayos na ilagay ang clip sa hiwalay na layer.
