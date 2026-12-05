---
title: "Overstyringsplasser og lag"
description: "Navn på overstyringsplasser for animasjonsklipp (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), navn på Animator-lag og hvordan eldre emotes slår av håndlagene."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Spillet slår opp bestemte overstyringsplasser på avatarens `AnimatorOverrideController` når det skal spille av emotes, veksle mellom tilstander eller bruke sitte- eller dødsanimasjoner. Spillet bruker også navnet på fire Animator-lag. Når en eldre emote spilles av, setter spillet vekten for `LeftHand` og `RightHand` til `0` slik at håndlagene ikke forstyrrer animasjonen.

## Plasser for emotes

| Navn på plass | Navn på standardklipp | Rolle |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standardemote 1 |
| `Emote2` | `Bow` | Standardemote 2 |
| `Emote3` | `Die` | Standardemote 3. Brukes også midlertidig til å overstyre dødsanimasjonen (se nedenfor). |
| `Emote4` | `Backflip` | Standardemote 4 |
| `Emote5` | `Point` | Standardemote 5 |
| `Emote6` | `Sad` | Standardemote 6 |
| `Emote7` | `Salute` | Standardemote 7 |
| `Emote8` | `Dance` | Standardemote 8 |

Begge navnekolonnene finnes som tabeller i koden. `AvatarAnimatorManager.DefaultEmoteSlotNames` inneholder navnene på plassene (som `AnimatorOverrideController` slår opp), og `AvatarAnimatorManager.DefaultEmoteNames` inneholder navnene på standardklippene.

Når avataren settes opp, går `FindLegacyEmotesAndToggles()` gjennom `_originalOverrides` og lagrer klippnavnet for hver plass som er overstyrt, i `_legacyOverrideEmoteNames`. Menyen henter emote-navnene fra denne listen (`AvatarAnimatorManager.GetLegacyEmoteNames()`), så navnet du gir klippet, er det spillerne ser.

## Plasser for vekslevalg

| Navn på plass | Indeks i listen over vekslevalg |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Også navnene på vekslevalgene i menyen kommer fra klippnavnene (`AvatarAnimatorManager.GetLegacyToggleNames()`). Standardnavnene er `Default, State 1..State 7`. Heltallsparameteren `Toggle` velger hvilken plass som er aktiv (se [Animator-parametere](/avatars/animator-parameters/)).

## Spesialplasser

### `LocSitting`

`CVRSeat` bruker denne plassen når et sete har en egendefinert sitteanimasjon. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` gjør dette kallet.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Standardkontrolleren har ikke noe standardklipp med dette navnet. Plassen brukes bare som mål for en overstyring.

:::note[Coming in public-nightly]
Fra og med bygg 27075534 (2026-12-02) settes setets egendefinerte sitteanimasjon inn på `LocSitting`-plassen på alle kopier av avataren din, slik at andre spillere også ser den. Animasjonen legges tilbake hvis avataren lastes inn eller byttes ut mens du fortsatt sitter.
:::

### `Emote3` (dødsanimasjon)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` erstatter klippet på `Emote3` midlertidig, spiller av dødsanimasjonen og legger det forrige klippet tilbake.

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

Hvis du har overstyrt `Emote3` («Die») med ditt eget klipp, legges det tilbake når dødsanimasjonen er ferdig. Det er verdens kampsystem som leverer selve dødsanimasjonen.

## Konstanter for navn på Animator-lag

`AvatarDefinitions` definerer fire navn på lag som spillet bruker.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Spillet lar vekten for `Toggles`-laget stå som den er. Konstanten brukes til standardkontrolleren for avatarer og ved overstyring av klipp.

## Oppsett av kontrolleren

Når avataren lastes inn, sjekker `AvatarAnimatorManager.SetupManager` hvilken kontroller Animator bruker. Hvis det er en `AnimatorOverrideController`, fyller spillet inn standardanimasjonene på de plassene du har latt stå uten overstyring (`CVRAnimatorManager.ReplaceDefaultAnimations`). Alle andre kontrollere erstattes med spillets standardkontroller for avatarer.

## Slik styrer eldre emotes vekten for håndlagene

På den lokale avataren kjører `PlayerBase.LegacyEmoteCheck()` ved hver sene oppdatering og sender resultatet fra `AnimatorManager.IsLegacyEmotePlaying()` til `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` sjekker klippet som spilles på laget `Locomotion/Emotes`, og returnerer `true` hvis navnet inneholder `Emote` eller er lik navnet på et av de overstyrte emote-klippene. Alle emotes i listen over overstyringer slår derfor av håndlagene mens de spilles av, også dine egne.

Det er klienten til spilleren som bruker avataren, som gjør denne sjekken. Den sender IK-tilstanden for om en emote spilles av, i bevegelsespakken. Hver mottakerklient kaller `ApplyEmoteState` med denne tilstanden, slik at hendene på kopien følger tilstanden hos spilleren.

Hvis du vil spille av et vanlig klipp på `Locomotion/Emotes` uten å sette vekten for håndlagene til null, må du gi klippet et navn som verken inneholder `Emote` eller er lik et av navnene i listen over overstyringer. Et navnebytte kan fort endre oppførselen, så det er enklere å legge klippet på et eget lag.
