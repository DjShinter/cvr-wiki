---
title: "Overstyringsplasser og lag"
description: "Navn på overstyringsplasser for animasjonsklipp (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), lagkonstantene spillet bruker, og styring av håndlagene under eldre emotes."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Spillet slår opp navngitte overstyringsplasser i avatarens `AnimatorOverrideController` for å finne klipp til emotes, vekslevalg, sitteanimasjoner og dødsanimasjoner. Spillet viser også til fire Animator-lag ved navn. Når en eldre emote spilles av, setter spillet lagvekten for `LeftHand` og `RightHand` til `0` slik at håndlagene ikke påvirker bevegelsene i emote-klippet.

## Overstyringsplasser for emotes [#emote-slots]

| Overstyringsplass | Standardklipp | Bruk |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standardemote 1 |
| `Emote2` | `Bow` | Standardemote 2 |
| `Emote3` | `Die` | Standardemote 3. Spillet bruker også plassen midlertidig til et overstyrt klipp for dødsanimasjonen (se nedenfor). |
| `Emote4` | `Backflip` | Standardemote 4 |
| `Emote5` | `Point` | Standardemote 5 |
| `Emote6` | `Sad` | Standardemote 6 |
| `Emote7` | `Salute` | Standardemote 7 |
| `Emote8` | `Dance` | Standardemote 8 |

Navnene i de to første kolonnene ligger i hver sin tabell i koden. `AvatarAnimatorManager.DefaultEmoteSlotNames` inneholder navnene som `AnimatorOverrideController` slår opp, mens `AvatarAnimatorManager.DefaultEmoteNames` inneholder navnene på standardklippene.

Under oppsett av avataren går `FindLegacyEmotesAndToggles()` gjennom `_originalOverrides` og legger navnet på klippet for hver overstyrt plass i `_legacyOverrideEmoteNames`. Menyen henter navnene fra listen med `AvatarAnimatorManager.GetLegacyEmoteNames()`, slik at spillerne ser emotes med navnene du har gitt klippene.

## Overstyringsplasser for vekslevalg [#toggle-slots]

| Overstyringsplass | Indeks i listen over vekslevalg |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Menyen henter også navnene på vekslevalgene fra de overstyrte klippene, via `AvatarAnimatorManager.GetLegacyToggleNames()`, og bruker `Default, State 1..State 7` som standardnavn. Verdien i heltallsparameteren `Toggle` avgjør hvilken plass som er aktiv. Se [Animator-parametere](/avatars/animator-parameters/).

## Overstyringsplasser for sitte- og dødsanimasjoner [#special-slots]

### `LocSitting` [#locsitting]

`CVRSeat` bruker denne plassen når et sete angir en egendefinert sitteanimasjon i `overrideAnimation`. Når setet spilleren bruker, endres, håndterer `PlayerBase.SetSeat` overstyringen slik:

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Spillet gjør dette på alle kopier av avataren din, slik at andre spillere også ser sitteanimasjonen. Mottakerklientene finner setet via sitteflagget ditt og bevegelsesforelderen du er knyttet til. Spillet legger inn klippet på nytt hvis det laster inn eller bytter ut avataren din mens du fortsatt sitter. Før 2026.4.0 fikk bare din egen kopi av avataren setets animasjon.

Plassen finnes bare som mål for overstyringer. Standardkontrolleren har derfor ikke noe standardklipp med dette navnet.

### `Emote3` (dødsanimasjon) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` setter dødsanimasjonen midlertidig inn på plassen `Emote3`. Etter avspilling gjenoppretter metoden klippet som lå der fra før.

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

Hvis du har overstyrt `Emote3` («Die») med et eget klipp, gjenoppretter spillet det klippet når dødsanimasjonen er ferdig. Spillet henter selve dødsanimasjonen fra verdenen via kampsystemet.

## Navnekonstanter for Animator-lag [#animator-layer-name-constants]

I `AvatarDefinitions` er navnene på de fire Animator-lagene spillet viser til, definert som konstanter.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Spillet endrer aldri lagvekten for `Toggles`. Navnekonstanten finnes for standardkontrolleren for avatarer og for oppsett med overstyrte klipp.

## Oppsett av Animator-kontrolleren [#controller-setup]

Når spillet laster inn avataren, sjekker `AvatarAnimatorManager.SetupManager` hvilken kontroller Animator bruker. Hvis det er en `AnimatorOverrideController`, setter spillet inn standardanimasjonene på plassene du ikke har overstyrt, via `CVRAnimatorManager.ReplaceDefaultAnimations`. Spillet bytter ut alle andre kontrollere med standardkontrolleren for avatarer.

## Håndlagenes vekt under eldre emotes [#legacy-emote-layer-weight-gating]

For hvert bilde kjører spillet `PlayerBase.LegacyEmoteCheck()` på den lokale avataren i den sene oppdateringsfasen. Metoden sjekker med `AnimatorManager.IsLegacyEmotePlaying()` om en eldre emote spilles av, og sender resultatet til `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` ser på klippet som spilles av på laget `Locomotion/Emotes`. Metoden returnerer `true` hvis klippnavnet inneholder `Emote` eller samsvarer med navnet på et overstyrt emote-klipp. Derfor slår spillet av håndlagene så lenge det spiller av en emote fra listen over overstyringer, også hvis det er et klipp du har lagt til selv.

Klienten til spilleren som bruker avataren, er den eneste som sjekker klippet. I bevegelsespakken sender den en IK-tilstand som angir om en emote spilles av. Hver mottakerklient kaller `ApplyEmoteState` med denne tilstanden, slik at hendene på avatarkopiene følger samme tilstand som hendene på den lokale avataren.

Hvis du vil bruke `Locomotion/Emotes` til et klipp som ikke er en emote, og samtidig beholde lagvekten for hendene, må du velge et klippnavn som verken inneholder `Emote` eller samsvarer med et navn i listen over overstyringer. Siden en navneendring lett kan slå av håndlagene, er det enklere å legge klippet på et eget lag.
