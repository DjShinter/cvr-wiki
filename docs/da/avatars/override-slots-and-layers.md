---
title: "Erstatningsklip og Animator-lag"
description: "Navnene på pladserne til erstatningsklip (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), spillets konstanter for Animator-lagenes navne og håndlagenes vægt ved emotes fra det ældre system."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Til emotes, skiftetilstande, siddeanimationer og dødsanimationen slår spillet bestemte navne på pladser til erstatningsklip op i avatarens `AnimatorOverrideController`. Spillet bruger også navnene på fire Animator-lag. Mens en emote fra det ældre system afspilles, sætter spillet vægten for `LeftHand` og `RightHand` til `0`, så håndlagenes animationer ikke forstyrrer emoten.

## Pladser til erstatningsklip for emotes [#emote-slots]

| Plads til erstatningsklip | Standardklip | Funktion |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standardemote 1 |
| `Emote2` | `Bow` | Standardemote 2 |
| `Emote3` | `Die` | Standardemote 3, hvis plads også bruges midlertidigt til dødsanimationen (se nedenfor). |
| `Emote4` | `Backflip` | Standardemote 4 |
| `Emote5` | `Point` | Standardemote 5 |
| `Emote6` | `Sad` | Standardemote 6 |
| `Emote7` | `Salute` | Standardemote 7 |
| `Emote8` | `Dance` | Standardemote 8 |

Navnene i de to første kolonner findes i hvert sit array. `AvatarAnimatorManager.DefaultEmoteSlotNames` indeholder de navne på pladserne til erstatningsklip, som `AnimatorOverrideController` slår op, mens `AvatarAnimatorManager.DefaultEmoteNames` indeholder navnene på standardklippene.

Under opsætningen gennemgår `FindLegacyEmotesAndToggles()` listen `_originalOverrides` og gemmer navnet på hvert klip, der erstatter et standardklip på en plads, i `_legacyOverrideEmoteNames`. I menuen får hver emote senere sit navn fra det tilhørende erstatningsklip (`AvatarAnimatorManager.GetLegacyEmoteNames()`), så spillerne ser det navn, du har givet klippet.

## Pladser til erstatningsklip for skiftetilstande [#toggle-slots]

| Plads til erstatningsklip | Indeks i listen over skiftetilstande |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Menuen viser også navnene på erstatningsklippene for skiftetilstande (`AvatarAnimatorManager.GetLegacyToggleNames()`), med `Default, State 1..State 7` som standardnavne. Heltalsparameteren `Toggle` i Animator afgør, hvilken plads der er aktiv (se [Animator-parametre](/avatars/animator-parameters/)).

## Særlige pladser til erstatningsklip [#special-slots]

### `LocSitting` [#locsitting]

`CVRSeat` bruger denne plads, når et sæde leverer sin egen siddeanimation (feltet `overrideAnimation`). Når spilleren skifter sæde, anvender `PlayerBase.SetSeat` animationen sådan.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Spillet indsætter klippet i alle klienters kopier af avataren, så andre spillere også ser siddeanimationen. Deres klienter finder sædet ud fra spillerens siddeflag og den bevægelsesforælder, spilleren er knyttet til. Spillet indsætter klippet igen, hvis avataren indlæses eller udskiftes, mens spilleren bliver siddende. Før 2026.4.0 fik kun spillerens egen kopi af avataren sædets animation.

Standardcontrolleren har intet klip med pladsens navn, fordi pladsen udelukkende er beregnet til erstatningsklip.

### `Emote3` (dødsanimation) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` indsætter midlertidigt dødsanimationen på pladsen `Emote3`, afspiller den og gendanner derefter det tidligere klip.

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

Hvis du har lagt dit eget klip på pladsen `Emote3` ("Die"), gendanner spillet det, når dødsanimationen er færdig. Selve dødsanimationsklippet kommer fra verdenens kampsystem, ikke fra avataren.

## Navnekonstanter for Animator-lag [#animator-layer-name-constants]

`AvatarDefinitions` definerer fire navne på Animator-lag, som spillet bruger.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Spillet lader vægten for `Toggles` være uændret. Navnekonstanten bruges i forbindelse med spillets standardcontroller til avatarer og ved udskiftning af klip.

## Opsætning af controlleren [#controller-setup]

Ved indlæsning af avataren undersøger `AvatarAnimatorManager.SetupManager`, hvilken controller Animator bruger. Hvis den er af typen `AnimatorOverrideController`, udfylder spillet pladserne med standardanimationer, hvor du ikke har valgt erstatningsklip (`CVRAnimatorManager.ReplaceDefaultAnimations`). Controllere af andre typer erstatter spillet med sin standardcontroller til avatarer.

## Håndlagenes vægt ved emotes fra det ældre system [#legacy-emote-layer-weight-gating]

Ved hver sen opdatering på den lokale avatar kører `PlayerBase.LegacyEmoteCheck()`, som sender resultatet af `AnimatorManager.IsLegacyEmotePlaying()` videre til `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` undersøger det aktuelle klip på laget `Locomotion/Emotes` og returnerer `true`, hvis klippets navn indeholder `Emote` eller er identisk med navnet på et erstatningsklip til en emote. Spillet slår derfor håndlagene fra under afspilning af alle emotes på listen over erstatningsklip, også dem, du selv har lagt ind.

For kopier af avataren på andre klienter undlader spillet den lokale kontrol. Klienten hos den spiller, der bruger avataren, sender i stedet en IK-tilstand med bevægelsespakken, som angiver, om en emote afspilles. Hver modtager giver værdien videre til `ApplyEmoteState`, så håndlagene følger tilstanden hos spilleren, der bruger avataren.

Hvis du vil afspille et klip, der ikke er en emote, på laget `Locomotion/Emotes` uden at sætte håndlagenes vægt til nul, må klippets navn hverken indeholde `Emote` eller være identisk med navnet på et erstatningsklip. Da en omdøbning let kan bryde den regel, er det enklere at lægge klippet på sit eget lag.
