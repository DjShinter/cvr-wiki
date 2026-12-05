---
title: "Override-slots en Animator-lagen"
description: "De namen van clipoverrides (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting) en Animator-lagen die het spel gebruikt, en hoe oude emotes de handlagen uitschakelen."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Voor emotes, schakelstanden, zitten en sterfanimaties zoekt het spel op naam naar clipoverrides op de `AnimatorOverrideController` van je avatar. Het spel gebruikt ook vier Animator-lagen met vaste namen. Tijdens een oude emote zet het spel het gewicht van de lagen `LeftHand` en `RightHand` op `0`, zodat de handanimaties de emote niet verstoren.

## Emote-slots

| Slotnaam | Naam van de standaardclip | Rol |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standaardemote 1 |
| `Emote2` | `Bow` | Standaardemote 2 |
| `Emote3` | `Die` | Standaardemote 3, ook tijdelijk gebruikt voor de override met de sterfanimatie (zie hieronder) |
| `Emote4` | `Backflip` | Standaardemote 4 |
| `Emote5` | `Point` | Standaardemote 5 |
| `Emote6` | `Sad` | Standaardemote 6 |
| `Emote7` | `Salute` | Standaardemote 7 |
| `Emote8` | `Dance` | Standaardemote 8 |

Beide kolommen zijn beschikbaar als arrays. `AvatarAnimatorManager.DefaultEmoteSlotNames` bevat de slotnamen die `AnimatorOverrideController` opzoekt en `AvatarAnimatorManager.DefaultEmoteNames` bevat de namen van de standaardclips.

Tijdens de initialisatie van de avatar loopt `FindLegacyEmotesAndToggles()` door `_originalOverrides` en slaat voor elk overschreven slot de naam van de vervangende clip op in `_legacyOverrideEmoteNames`. Het menu gebruikt die lijst later voor de namen van de emotes (`AvatarAnimatorManager.GetLegacyEmoteNames()`). De naam die je je clip geeft, is dus de naam die spelers zien.

## Slots voor schakelstanden

| Slotnaam | Index in de lijst met schakelstanden |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

De labels in het menu komen ook van de namen van de vervangende clips (`AvatarAnimatorManager.GetLegacyToggleNames()`). Zonder overrides zijn dat `Default, State 1..State 7`. De Animator-parameter `Toggle` is een geheel getal en kiest het actieve slot (zie [Animator-parameters](/avatars/animator-parameters/)).

## Speciale slots

### `LocSitting`

`CVRSeat` gebruikt dit slot als een zitplaats een eigen zitanimatie doorgeeft. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` doet dan deze aanroep.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

De standaardcontroller heeft geen standaardclip met deze naam. Het slot dient alleen als doel voor een override.

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) komt de eigen zitanimatie van een zitplaats op elke kopie van je avatar in het slot `LocSitting` terecht, zodat andere spelers de animatie ook zien. Het spel zet de animatie ook terug als je avatar laadt of wordt gewisseld terwijl je blijft zitten.
:::

### `Emote3` (sterfanimatie)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` vervangt de override voor `Emote3` tijdelijk, speelt de sterfanimatie af en zet daarna de oorspronkelijke override terug.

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

Heb je een eigen override gemaakt voor `Emote3` ("Die"), dan zet het spel die terug zodra de sterfanimatie is afgelopen. De wereld levert via het gevechtssysteem de clip voor de sterfanimatie.

## Constanten voor namen van Animator-lagen

`AvatarDefinitions` bevat vier laagnamen die het spel gebruikt.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Het spel verandert het gewicht van de laag `Toggles` nooit. De constante dient voor de standaardcontroller van avatars en voor het werken met overrides.

## Initialisatie van de controller

Bij het laden van de avatar controleert `AvatarAnimatorManager.SetupManager` de controller van de Animator. Als dit een `AnimatorOverrideController` is, vult het spel alle slots die je niet hebt overschreven in met de standaardanimaties (`CVRAnimatorManager.ReplaceDefaultAnimations`). Elke andere controller vervangt het spel door zijn eigen standaardcontroller voor avatars.

## Gewicht van de handlagen tijdens oude emotes

Op de lokale avatar draait `PlayerBase.LegacyEmoteCheck()` bij elke late update. De methode geeft de uitkomst van `AnimatorManager.IsLegacyEmotePlaying()` door aan `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` kijkt naar de huidige clip op de laag `Locomotion/Emotes` en geeft `true` terug als de naam `Emote` bevat of overeenkomt met de naam van een emote-override. Elke emote in de lijst met overrides schakelt dus tijdens het afspelen de handlagen uit, ook als je die emote zelf hebt gemaakt.

De client van de speler die de avatar draagt, stuurt in zijn bewegingspakket een IK-status mee die aangeeft of er een emote speelt. Bij avatars van andere spelers gebruikt elke ontvangende client die status rechtstreeks voor `ApplyEmoteState`. Zo volgen de handen de status van de speler die de avatar draagt.

Wil je een clip op de laag `Locomotion/Emotes` afspelen zonder de handlagen uit te schakelen, zorg dan dat de naam geen `Emote` bevat en niet overeenkomt met de naam van een override. Die voorwaarden kun je bij het hernoemen van een clip makkelijk over het hoofd zien. Zet de clip daarom liever op een aparte laag.
