---
title: "Override-slots en Animator-lagen"
description: "De vaste namen van override-slots (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting) en Animator-lagen, met de regeling van de handlagen tijdens legacy-emotes."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Voor emotes, schakelstanden, zit- en sterfanimaties zoekt het spel op de `AnimatorOverrideController` van de avatar naar clipoverrides met vaste namen. Van de vier Animator-lagen die het spel op naam aanspreekt, krijgen `LeftHand` en `RightHand` tijdens een legacy-emote het gewicht `0`, zodat de handanimaties de emote niet verstoren.

## Override-slots voor emotes [#emote-slots]

| Slotnaam | Naam van de standaardclip | Gebruik |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standaardemote 1 |
| `Emote2` | `Bow` | Standaardemote 2 |
| `Emote3` | `Die` | Standaardemote 3 en tijdelijk ook het slot voor de clipoverride van de sterfanimatie (zie hieronder) |
| `Emote4` | `Backflip` | Standaardemote 4 |
| `Emote5` | `Point` | Standaardemote 5 |
| `Emote6` | `Sad` | Standaardemote 6 |
| `Emote7` | `Salute` | Standaardemote 7 |
| `Emote8` | `Dance` | Standaardemote 8 |

Voor beide kolommen is er een array. In `AvatarAnimatorManager.DefaultEmoteSlotNames` staan de namen waarmee `AnimatorOverrideController` de slots opzoekt, in `AvatarAnimatorManager.DefaultEmoteNames` de namen van de standaardclips.

Tijdens de initialisatie van de avatar doorloopt `FindLegacyEmotesAndToggles()` de lijst `_originalOverrides` en legt het voor elk slot met een clipoverride de naam van de vervangende clip vast in `_legacyOverrideEmoteNames`. Het menu haalt de namen van emotes later uit die lijst (`AvatarAnimatorManager.GetLegacyEmoteNames()`), zodat spelers de naam van de vervangende clip zien.

## Override-slots voor schakelstanden [#toggle-slots]

| Slotnaam | Index van de schakelstand |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Ook voor schakelstanden ontleent het menu de labels aan de namen van de vervangende clips (`AvatarAnimatorManager.GetLegacyToggleNames()`). Zonder clipoverrides toont het menu `Default, State 1..State 7`. De Animator-parameter `Toggle` bepaalt met een geheel getal welk slot actief is (zie [Animator-parameters](/avatars/animator-parameters/)).

## Speciale override-slots [#special-slots]

### `LocSitting` [#locsitting]

Als een zitplaats in `overrideAnimation` een eigen zitanimatie opgeeft, gebruikt `CVRSeat` dit slot. Zodra een speler van zitplaats wisselt, verwerkt `PlayerBase.SetSeat` de animatie als volgt.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Het spel past de zitanimatie toe op alle kopieën van de avatar, zodat andere spelers de animatie ook zien. Hun clients leiden de zitplaats af uit de zitvlag en de movement parent waaraan de speler is gekoppeld. Als de avatar wordt geladen of gewisseld terwijl de speler blijft zitten, stelt het spel de clip opnieuw in. Vóór 2026.4.0 kreeg alleen de lokale kopie van de avatar de animatie van de zitplaats.

De standaardcontroller bevat geen standaardclip met deze naam, want het slot dient uitsluitend als doel voor een clipoverride.

### `Emote3` (sterfanimatie) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` zet tijdelijk de sterfanimatie in het override-slot `Emote3`, speelt de clip af en herstelt daarna de oorspronkelijke clipoverride.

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

Als voor `Emote3` (‘Die’) een eigen vervangende clip is ingesteld, zet het spel die terug zodra de sterfanimatie is afgelopen. De clip voor de sterfanimatie komt via het gevechtssysteem uit de wereld zelf en is onafhankelijk van de avatar.

## Vaste namen van Animator-lagen [#animator-layer-name-constants]

`AvatarDefinitions` bevat de constanten voor de vier laagnamen die het spel gebruikt.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Het spel past het gewicht van de laag `Toggles` nooit aan. De constante is bedoeld voor de standaardcontroller van avatars en voor het werken met clipoverrides.

## Initialisatie van de controller [#controller-setup]

Zodra de avatar laadt, controleert `AvatarAnimatorManager.SetupManager` welke controller aan de Animator is toegewezen. Bij een `AnimatorOverrideController` vult het spel de slots zonder clipoverride met zijn standaardanimaties (`CVRAnimatorManager.ReplaceDefaultAnimations`). Een ander type controller wordt vervangen door de standaardcontroller van het spel voor avatars.

## Gewicht van de handlagen tijdens legacy-emotes [#legacy-emote-layer-weight-gating]

Voor de lokale avatar voert het spel bij elke late update `PlayerBase.LegacyEmoteCheck()` uit. Die methode geeft het resultaat van `AnimatorManager.IsLegacyEmotePlaying()` door aan `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` controleert de actieve clip op de laag `Locomotion/Emotes` en geeft `true` terug als de naam `Emote` bevat of overeenkomt met een naam uit de lijst met emotes die een clipoverride hebben. Daardoor zijn de handlagen uitgeschakeld zolang een emote uit die lijst speelt, ook bij zelfgemaakte emotes.

Bij avatars van andere spelers voert de ontvangende client die controle niet uit. De client van de speler die de avatar draagt, stuurt in het bewegingspakket een IK-status mee die aangeeft of er een emote speelt. Elke ontvangende client geeft die status door aan `ApplyEmoteState`, zodat de handlagen op alle clients de toestand van de emote volgen.

Wanneer op `Locomotion/Emotes` een clip speelt die geen emote is, blijven de handlagen alleen actief als de clipnaam geen `Emote` bevat en niet gelijk is aan de naam van een clipoverride. Bij het hernoemen van de clip zijn die voorwaarden gemakkelijk over het hoofd te zien. Gebruik daarom bij voorkeur een aparte laag.
