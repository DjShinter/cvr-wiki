---
title: "Platser för åsidosättning och lager"
description: "Namnen på klipp som kan ersättas i Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), spelmotorns konstanter för lagernamn och hur äldre emotes styr vikten för handlagren."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

För emotes, växlingslägen, sittande och dödsanimationen letar spelet efter klipp med bestämda namn i avatarens `AnimatorOverrideController`. Spelet använder också fyra Animator-lager som det slår upp med namn. När en äldre emote spelas upp sätter spelet vikten för lagren `LeftHand` och `RightHand` till `0` så att handlagren inte påverkar animationen.

## Platser för emotes

| Platsnamn | Standardklippets namn | Funktion |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standardemote 1 |
| `Emote2` | `Bow` | Standardemote 2 |
| `Emote3` | `Die` | Standardemote 3. Platsen återanvänds tillfälligt för att lägga in dödsanimationen (se nedan). |
| `Emote4` | `Backflip` | Standardemote 4 |
| `Emote5` | `Point` | Standardemote 5 |
| `Emote6` | `Sad` | Standardemote 6 |
| `Emote7` | `Salute` | Standardemote 7 |
| `Emote8` | `Dance` | Standardemote 8 |

Båda namnkolumnerna finns som arrayer. `AvatarAnimatorManager.DefaultEmoteSlotNames` innehåller platsnamnen (de som `AnimatorOverrideController` slår upp) och `AvatarAnimatorManager.DefaultEmoteNames` innehåller standardklippens namn.

När avataren ställs in går `FindLegacyEmotesAndToggles()` igenom `_originalOverrides` och sparar namnet på ersättningsklippet för varje åsidosatt plats i `_legacyOverrideEmoteNames`. Menyn hämtar sedan listan med `AvatarAnimatorManager.GetLegacyEmoteNames()` och visar klippnamnen som namn på emotes. Det är alltså namnet du ger klippet som spelarna ser.

## Platser för växlingslägen

| Platsnamn | Index i listan över växlingslägen |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Även växlingslägena i menyn får sina namn från ersättningsklippen (`AvatarAnimatorManager.GetLegacyToggleNames()`). Standardnamnen är `Default, State 1..State 7`. Heltalsparametern `Toggle` i Animator väljer vilken plats som är aktiv (se [Animator-parametrar](/avatars/animator-parameters/)).

## Särskilda platser

### `LocSitting`

`CVRSeat` använder den här platsen när en sittplats har en egen sittanimation. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` gör följande anrop.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Standardkontrollern saknar ett standardklipp med det här namnet. Platsen finns bara som mål för en åsidosättning.

:::note[Coming in public-nightly]
Sedan bygge 27075534 (2026-12-02) läggs sittplatsens anpassade animation in på platsen `LocSitting` i allas kopior av din avatar. Andra spelare ser alltså också animationen. Den tillämpas igen om din avatar laddas eller byts ut medan du sitter kvar.
:::

### `Emote3` (dödsanimation)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` byter tillfälligt ut ersättningsklippet för `Emote3`, spelar upp dödsanimationen och återställer sedan det tidigare klippet.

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

Om du har gjort ett eget ersättningsklipp för `Emote3` ("Die") återställs det klippet när dödsanimationen är klar. Klippet för själva dödsanimationen kommer från världens stridssystem.

## Konstanter för lagernamn i Animator

I `AvatarDefinitions` finns de fyra lagernamn som spelet använder.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Spelet ändrar aldrig vikten för lagret `Toggles`. Konstanten finns för avatarens standardkontroller och för arbetet med att ersätta klipp.

## Så ställs kontrollern in

När avataren laddas kontrollerar `AvatarAnimatorManager.SetupManager` vilken kontroller Animator använder. Om det är en `AnimatorOverrideController` fyller spelet i sina standardanimationer på de platser du lämnat orörda (`CVRAnimatorManager.ReplaceDefaultAnimations`). Övriga typer av kontroller ersätts med spelets standardkontroller för avatarer.

## Så påverkar äldre emotes handlagrens vikt

På den lokala avataren körs `PlayerBase.LegacyEmoteCheck()` i varje sen uppdatering och skickar resultatet från `AnimatorManager.IsLegacyEmotePlaying()` till `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` tittar på det aktuella klippet i lagret `Locomotion/Emotes` och returnerar `true` om klippets namn innehåller `Emote` eller stämmer överens med namnet på en av de emotes som har ersatts. Alla emotes i listan över ersättningsklipp, även dina egna, stänger därför av handlagren medan de spelas upp.

För andra spelares avatarer skickar bärarens klient ett IK-tillstånd i rörelsepaketet som anger om en emote spelas upp. Varje mottagare anropar `ApplyEmoteState` med det tillståndet, så händerna på kopian följer bärarens tillstånd.

Om du vill spela ett annat slags klipp på lagret `Locomotion/Emotes` och behålla handlagrens vikt måste klippets namn vara fritt från `Emote` och skilja sig från namnen på ersättningsklippen. Ett namnbyte kan lätt ändra det beteendet. Lägg klippet i ett eget lager om du vill slippa bero på namnet.
