---
title: "Override-Slots und Layer"
description: "Welche Namen das Spiel für Clip-Overrides (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting) und Animator-Layer verwendet und wie Legacy-Emotes die Hand-Layer beeinflussen."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Für Emotes, Toggles, Sitzanimationen und die Todesanimation sucht das Spiel im `AnimatorOverrideController` deines Avatars nach Clip-Overrides mit bestimmten Namen. Es spricht auch vier Animator-Layer direkt über ihre Namen an. Solange ein Legacy-Emote läuft, setzt das Spiel die Gewichtung der Layer `LeftHand` und `RightHand` auf `0`, damit die Handanimationen dem Emote nicht in die Quere kommen.

## Emote-Slots

| Slot-Name | Name des Standardclips | Funktion |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standard-Emote 1 |
| `Emote2` | `Bow` | Standard-Emote 2 |
| `Emote3` | `Die` | Standard-Emote 3, dient vorübergehend auch als Override-Slot für die Todesanimation (siehe unten) |
| `Emote4` | `Backflip` | Standard-Emote 4 |
| `Emote5` | `Point` | Standard-Emote 5 |
| `Emote6` | `Sad` | Standard-Emote 6 |
| `Emote7` | `Salute` | Standard-Emote 7 |
| `Emote8` | `Dance` | Standard-Emote 8 |

Die Namensspalten stehen auch als Arrays zur Verfügung. `AvatarAnimatorManager.DefaultEmoteSlotNames` enthält die Slot-Namen, nach denen der `AnimatorOverrideController` sucht. `AvatarAnimatorManager.DefaultEmoteNames` enthält die Namen der Standardclips.

Beim Einrichten des Avatars geht `FindLegacyEmotesAndToggles()` die Liste `_originalOverrides` durch und speichert für jeden überschriebenen Slot den Namen des eingesetzten Clips in `_legacyOverrideEmoteNames`. Das Menü bezieht die Emote-Namen später aus dieser Liste (`AvatarAnimatorManager.GetLegacyEmoteNames()`). Der Name, den du deinem Clip gibst, ist also auch der Name, den Spieler im Menü sehen.

## Toggle-Slots

| Slot-Name | Index in der Toggle-Liste |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Auch hier übernimmt das Menü die Namen der eingesetzten Clips (`AvatarAnimatorManager.GetLegacyToggleNames()`). Die Standardbeschriftungen lauten `Default, State 1..State 7`. Der ganzzahlige Animator-Parameter `Toggle` wählt den aktiven Slot aus (siehe [Animator-Parameter](/avatars/animator-parameters/)).

## Besondere Slots

### `LocSitting`

`CVRSeat` verwendet diesen Slot, wenn ein Sitz eine eigene Sitzanimation vorgibt. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` führt diesen Aufruf aus.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Der mitgelieferte Controller hat keinen Standardclip mit diesem Namen. Der Slot dient ausschließlich als Ziel für einen Override.

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) wird die eigene Sitzanimation eines Sitzes bei allen Spielern in den Slot `LocSitting` ihrer Kopie deines Avatars eingetragen. Dadurch sehen auch andere Spieler die Animation. Wenn dein Avatar geladen oder gewechselt wird, während du sitzen bleibst, trägt das Spiel die Animation erneut ein.
:::

### `Emote3` (Todesanimation)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` ersetzt vorübergehend den Override für `Emote3`, spielt die Todesanimation ab und stellt anschließend den vorherigen Override wieder her.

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

Wenn du für `Emote3` („Die“) einen eigenen Override erstellt hast, stellt das Spiel ihn nach der Todesanimation wieder her. Den Clip für die Todesanimation liefert die Welt über ihr Kampfsystem.

## Namenskonstanten für Animator-Layer

`AvatarDefinitions` deklariert vier Layer-Namen, die das Spiel verwendet.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Das Spiel ändert die Gewichtung des Layers `Toggles` nie. Die Konstante ist für den Standard-Controller des Avatars und für die Arbeit mit Overrides vorgesehen.

## Einrichtung des Controllers

Beim Laden des Avatars prüft `AvatarAnimatorManager.SetupManager` den Controller des Animators. Ist er ein `AnimatorOverrideController`, ergänzt das Spiel seine Standardanimationen für alle Slots, die du nicht überschrieben hast (`CVRAnimatorManager.ReplaceDefaultAnimations`). Jeden anderen Controller ersetzt das Spiel durch seinen Standard-Controller für Avatare.

## Gewichtung der Hand-Layer bei Legacy-Emotes

Beim lokalen Avatar läuft `PlayerBase.LegacyEmoteCheck()` in jedem Late Update und übergibt das Ergebnis von `AnimatorManager.IsLegacyEmotePlaying()` an `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` prüft den gerade abgespielten Clip auf dem Layer `Locomotion/Emotes`. Die Methode liefert `true`, wenn der Name `Emote` enthält oder mit dem Namen eines Emote-Overrides übereinstimmt. Jedes Emote in der Override-Liste schaltet also beim Abspielen die Hand-Layer ab. Das gilt auch für eigene Emotes.

Auf anderen Clients läuft diese Prüfung für deinen Avatar nicht. Dein Client schickt im Bewegungspaket einen IK-Zustand mit, der angibt, ob ein Emote läuft. Jeder empfangende Client ruft damit `ApplyEmoteState` auf, damit sich die Hände auch dort so verhalten wie auf deinem Client.

Soll auf dem Layer `Locomotion/Emotes` ein Clip außerhalb der Emotes laufen, ohne dass die Gewichtung der Hand-Layer auf null fällt, darf sein Name weder `Emote` enthalten noch mit einem Override-Namen übereinstimmen. Beim Umbenennen eines Clips ist diese Bedingung leicht verletzt. Lege den Clip deshalb am besten auf einen eigenen Layer.
