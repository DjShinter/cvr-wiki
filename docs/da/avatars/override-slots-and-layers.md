---
title: "Override-pladser og lag"
description: "Navne på override-pladser til animationsklip (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), de lagnavne spillet bruger, og hvordan emotes fra det ældre system styrer håndlagene."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Når din avatar afspiller en emote, skifter tilstand, sætter sig eller dør, slår spillet bestemte override-navne op på din avatars `AnimatorOverrideController`. Spillet bruger også navnene på fire Animator-lag. Mens en emote fra det ældre system afspilles, sætter spillet vægten af lagene `LeftHand` og `RightHand` til `0`, så håndbevægelserne ikke forstyrrer emote-animationen.

## Override-pladser til emotes

| Pladsens navn | Standardklippets navn | Funktion |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standardemote 1 |
| `Emote2` | `Bow` | Standardemote 2 |
| `Emote3` | `Die` | Standardemote 3. Pladsen bruges også midlertidigt til at indsætte dødsanimationen (se nedenfor). |
| `Emote4` | `Backflip` | Standardemote 4 |
| `Emote5` | `Point` | Standardemote 5 |
| `Emote6` | `Sad` | Standardemote 6 |
| `Emote7` | `Salute` | Standardemote 7 |
| `Emote8` | `Dance` | Standardemote 8 |

Begge kolonner findes som arrays. `AvatarAnimatorManager.DefaultEmoteSlotNames` indeholder navnene på pladserne (dem, `AnimatorOverrideController` slår op), og `AvatarAnimatorManager.DefaultEmoteNames` indeholder navnene på standardklippene.

Under opsætningen gennemgår `FindLegacyEmotesAndToggles()` listen `_originalOverrides` og gemmer navnet på erstatningsklippet for hver ændret plads i `_legacyOverrideEmoteNames`. Menuen bruger senere den liste som navne på dine emotes (`AvatarAnimatorManager.GetLegacyEmoteNames()`). Det navn, du giver klippet, er altså det, spillerne ser.

## Override-pladser til skiftetilstande

| Pladsens navn | Indeks i listen over skiftetilstande |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Menuteksterne kommer også fra navnene på erstatningsklippene (`AvatarAnimatorManager.GetLegacyToggleNames()`). Standardnavnene er `Default, State 1..State 7`. Heltalsparameteren `Toggle` i Animator vælger den aktive plads (se [Animator-parametre](/avatars/animator-parameters/)).

## Særlige override-pladser

### `LocSitting`

`CVRSeat` bruger denne plads, når en siddeplads leverer sin egen siddeanimation. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` foretager dette kald:

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Standardcontrolleren har intet standardklip med det navn. Pladsen bruges kun til at indsætte et erstatningsklip.

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) indsætter spillet siddepladsens egen animation i `LocSitting` på alle kopier af din avatar, så andre spillere også ser den. Spillet sætter også animationen tilbage, hvis din avatar indlæses eller udskiftes, mens du bliver siddende.
:::

### `Emote3` (dødsanimation)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` erstatter midlertidigt klippet på pladsen `Emote3`, afspiller dødsanimationen og sætter derefter det oprindelige klip tilbage:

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

Hvis du har sat dit eget klip på pladsen `Emote3` ("Die"), sætter spillet det tilbage, når dødsanimationen er færdig. Verdenen leverer selve dødsanimationen via kampsystemet.

## Konstanter for Animator-lagenes navne

`AvatarDefinitions` angiver fire lagnavne, som spillet bruger:

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Spillet ændrer aldrig vægten af laget `Toggles`. Konstanten er til brug med standardcontrolleren og ved udskiftning af klip.

## Opsætning af controlleren

Når avataren indlæses, tjekker `AvatarAnimatorManager.SetupManager` controlleren på dens Animator. Hvis det er en `AnimatorOverrideController`, indsætter spillet sine standardanimationer på de pladser, hvor du ikke har indsat egne klip (`CVRAnimatorManager.ReplaceDefaultAnimations`). Hvis du bruger en anden type controller, indsætter spillet sin egen standardcontroller til avatarer.

## Sådan styrer ældre emotes håndlagenes vægt

På den lokale avatar kører `PlayerBase.LegacyEmoteCheck()` ved hver sen opdatering og giver resultatet af `AnimatorManager.IsLegacyEmotePlaying()` videre til `ApplyEmoteState`:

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

`IsLegacyEmotePlaying()` ser på det aktuelle klip på laget `Locomotion/Emotes`. Metoden returnerer `true`, hvis klippets navn indeholder `Emote` eller matcher navnet på en af de emotes, der er indsat som erstatningsklip. Alle emotes på override-listen slår derfor håndlagene fra, mens de spiller. Det gælder også dine egne.

Andre spilleres klienter kører ikke selv dette tjek. Klienten hos den spiller, der bruger avataren, sender en IK-tilstand i sin bevægelsespakke, der angiver, om en emote afspilles. Hver modtager kalder `ApplyEmoteState` med værdien, så håndlagene hos modtageren følger spillerens tilstand.

Hvis du vil afspille et klip på laget `Locomotion/Emotes` uden at nulstille håndlagenes vægt, skal du vælge et navn, der hverken indeholder `Emote` eller matcher navnet på et erstatningsklip. Det kan nemt holde op med at virke, hvis du omdøber et klip. Læg derfor hellere klippet på sit eget lag.
