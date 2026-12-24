---
title: "Animator-lager och platser för ersättningsklipp"
description: "Namnen på platserna för ersättningsklipp i Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), spelets konstanter för lagernamn och hur äldre emotes styr handlagrens vikter."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Spelet hämtar klippen för emotes, växlingslägen, sittanimationer och dödsanimationen från namngivna platser i avatarens `AnimatorOverrideController`. Det använder också fyra Animator-lager som det slår upp efter namn. När en äldre emote spelas upp sätter spelet lagervikten för både `LeftHand` och `RightHand` till `0` så att lagrens handanimationer inte påverkar emoten.

## Platser för emotes [#emote-slots]

| Plats för ersättningsklipp | Standardklipp | Funktion |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standardklipp för emote 1 |
| `Emote2` | `Bow` | Standardklipp för emote 2 |
| `Emote3` | `Die` | Standardklipp för emote 3. Spelet använder tillfälligt samma plats för dödsanimationens ersättningsklipp (se nedan). |
| `Emote4` | `Backflip` | Standardklipp för emote 4 |
| `Emote5` | `Point` | Standardklipp för emote 5 |
| `Emote6` | `Sad` | Standardklipp för emote 6 |
| `Emote7` | `Salute` | Standardklipp för emote 7 |
| `Emote8` | `Dance` | Standardklipp för emote 8 |

De två namnkolumnerna motsvarar varsin array. `AvatarAnimatorManager.DefaultEmoteSlotNames` innehåller de platsnamn som `AnimatorOverrideController` slår upp, medan `AvatarAnimatorManager.DefaultEmoteNames` innehåller namnen på standardklippen.

När avataren konfigureras går `FindLegacyEmotesAndToggles()` igenom `_originalOverrides`. För varje plats med ett ersättningsklipp sparar metoden klippets namn i `_legacyOverrideEmoteNames`. Menyn hämtar sedan listan via `AvatarAnimatorManager.GetLegacyEmoteNames()`, så spelarna ser ersättningsklippets namn i menyn för emotes.

## Platser för växlingslägen [#toggle-slots]

| Plats för ersättningsklipp | Index i listan över växlingslägen |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Menyn hämtar även namnen på växlingslägena från ersättningsklippen (`AvatarAnimatorManager.GetLegacyToggleNames()`). Som standard visas `Default, State 1..State 7`. Heltalsparametern `Toggle` i Animator anger vilken plats som är aktiv (se [Animator-parametrar](/avatars/animator-parameters/)).

## Särskilda platser för ersättningsklipp [#special-slots]

### `LocSitting` [#locsitting]

När en sittplats tillhandahåller en egen sittanimation i `overrideAnimation` använder `CVRSeat` den här platsen. När spelarens sittplats ändras tillämpar `PlayerBase.SetSeat` animationen.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Alla kopior av den sittande spelarens avatar får animationen, så att även andra spelare ser den. Andra klienter identifierar sittplatsen med hjälp av spelarens sittflagga och den rörelseförälder som spelaren är kopplad till. Spelet lägger tillbaka klippet om avataren läses in eller byts ut medan spelaren sitter kvar. Före 2026.4.0 fick bara bärarens egen avatarkopia sittanimationen.

Standardkontrollern har inget klipp med det här namnet. Platsen är enbart avsedd för ett ersättningsklipp.

### `Emote3` (dödsanimation) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` spelar upp dödsanimationen genom att tillfälligt ersätta klippet på platsen `Emote3`. Efter uppspelningen återställer metoden det tidigare ersättningsklippet.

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

Om avataren har ett eget ersättningsklipp för `Emote3` (”Die”) återställs det när dödsanimationen är klar. Själva dödsanimationen tillhandahålls av världen via stridssystemet, oberoende av avatarens klipp.

## Konstanter för Animator-lagrens namn [#animator-layer-name-constants]

`AvatarDefinitions` anger de fyra lagernamn som spelet använder.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Spelet ändrar aldrig lagervikten för `Toggles`. Konstanten är avsedd för avatarens standardkontroller och används vid arbete med ersättningsklipp.

## Konfiguration av kontrollern [#controller-setup]

När avataren läses in kontrollerar `AvatarAnimatorManager.SetupManager` vilken typ av kontroller som används i Animator. Om det är en `AnimatorOverrideController` fyller spelet i sina standardanimationer på alla platser där klippet inte har ersatts (`CVRAnimatorManager.ReplaceDefaultAnimations`). En kontroller av någon annan typ byts ut mot spelets standardkontroller för avatarer.

## Handlagrens vikt vid äldre emotes [#legacy-emote-layer-weight-gating]

Vid varje sen uppdatering av den lokala avataren skickar `PlayerBase.LegacyEmoteCheck()` resultatet från `AnimatorManager.IsLegacyEmotePlaying()` till `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` läser av vilket klipp som är aktivt på lagret `Locomotion/Emotes` och returnerar `true` om klippnamnet innehåller `Emote` eller motsvarar namnet på ett ersättningsklipp för en emote. Så länge en emote från listan över ersättningsklipp spelas upp är handlagren därför avstängda, även när emoten är anpassad.

Mottagaren gör ingen egen kontroll för andra spelares avatarer. Bärarens klient anger i stället i rörelsepaketets IK-tillstånd om en emote spelas upp, och varje mottagare anropar `ApplyEmoteState` med det tillståndet så att händerna på kopian följer bärarens tillstånd.

För att handlagren ska behålla sin vikt när ett klipp som inte är en emote spelas upp på `Locomotion/Emotes` får klippets namn varken innehålla `Emote` eller sammanfalla med namnet på ett ersättningsklipp. Eftersom ett namnbyte lätt kan ändra beteendet är det enklare att lägga klippet på ett separat lager.
