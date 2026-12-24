---
title: "Override-Slots und Layer"
description: "Namen der Override-Slots für Animationsclips (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), Namenskonstanten für Animator-Layer und Gewichtung der Hand-Layer bei Legacy-Emotes."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Für Emotes, Toggles, Sitzanimationen und die Todesanimation sucht das Spiel im `AnimatorOverrideController` des Avatars nach fest benannten Override-Slots. Auch vier Animator-Layer spricht das Spiel über feste Namen an. Während eines Legacy-Emotes setzt es die Gewichtung von `LeftHand` und `RightHand` auf `0`, damit die Handanimationen die Emote-Animation nicht überlagern.

## Emote-Slots [#emote-slots]

| Slotname | Name des Standardclips | Verwendung |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Standard-Emote 1 |
| `Emote2` | `Bow` | Standard-Emote 2 |
| `Emote3` | `Die` | Standard-Emote 3. Der Slot wird vorübergehend auch für die Todesanimation verwendet (siehe unten). |
| `Emote4` | `Backflip` | Standard-Emote 4 |
| `Emote5` | `Point` | Standard-Emote 5 |
| `Emote6` | `Sad` | Standard-Emote 6 |
| `Emote7` | `Salute` | Standard-Emote 7 |
| `Emote8` | `Dance` | Standard-Emote 8 |

Die Namen aus den ersten beiden Spalten stehen in zwei Arrays. In `AvatarAnimatorManager.DefaultEmoteSlotNames` sind die Slotnamen hinterlegt, nach denen der `AnimatorOverrideController` sucht. `AvatarAnimatorManager.DefaultEmoteNames` enthält die Namen der zugehörigen Standardclips.

Bei der Einrichtung des Avatars liest `FindLegacyEmotesAndToggles()` die Einträge in `_originalOverrides` und trägt für jeden überschriebenen Slot den Namen des eingesetzten Clips in `_legacyOverrideEmoteNames` ein. Da das Menü diese Liste über `AvatarAnimatorManager.GetLegacyEmoteNames()` abruft, erscheint dort der Name des Clips als Name des Emotes.

## Toggle-Slots [#toggle-slots]

| Slotname | Index in der Liste der Toggles |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Das Menü bezieht auch die Namen der Toggles aus den eingesetzten Clips (`AvatarAnimatorManager.GetLegacyToggleNames()`). Standardmäßig lauten die Beschriftungen `Default, State 1..State 7`. Welcher Slot aktiv ist, bestimmt der ganzzahlige Animator-Parameter `Toggle` (siehe [Animator-Parameter](/avatars/animator-parameters/)).

## Besondere Slots [#special-slots]

### `LocSitting` [#locsitting]

Wenn ein Sitz eine eigene Sitzanimation über `overrideAnimation` vorgibt, nutzt `CVRSeat` diesen Slot. Wechselt der Sitz eines Spielers, übernimmt `PlayerBase.SetSeat` die Animation wie folgt.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Das geschieht auf allen Clients, sodass auch andere Spieler die Sitzanimation sehen. Empfangende Clients ermitteln den Sitz anhand des Sitz-Flags und des Bewegungsbezugsobjekts, an dem der Spieler hängt. Wird der Avatar geladen oder gewechselt, während der Spieler sitzen bleibt, setzt das Spiel den Clip erneut ein. Vor 2026.4.0 erhielt nur die lokale Kopie des Avatars die Animation des Sitzes.

Im Standard-Controller gibt es keinen gleichnamigen Standardclip, da der Slot ausschließlich als Ziel für ein Clip-Override dient.

### `Emote3` (Todesanimation) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` ersetzt vorübergehend das Clip-Override für `Emote3`, spielt die Todesanimation ab und stellt anschließend das ursprüngliche Clip-Override wieder her.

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

Ist für `Emote3` („Die“) ein eigenes Clip-Override hinterlegt, wird es nach der Todesanimation wiederhergestellt. Den Clip für die Todesanimation liefert ausschließlich das Kampfsystem der Welt.

## Namenskonstanten für Animator-Layer [#animator-layer-name-constants]

Die vier festen Namen, über die das Spiel Animator-Layer anspricht, sind in `AvatarDefinitions` deklariert.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Die Gewichtung des Layers `Toggles` bleibt im Spiel unverändert. Die Konstante dient dem Standard-Controller für Avatare und der Arbeit mit Clip-Overrides.

## Einrichtung des Controllers [#controller-setup]

Beim Laden des Avatars prüft `AvatarAnimatorManager.SetupManager` den Typ des Animator Controllers. Ist ein `AnimatorOverrideController` zugewiesen, füllt das Spiel die Slots ohne Clip-Override mit seinen Standardanimationen (`CVRAnimatorManager.ReplaceDefaultAnimations`). Bei jedem anderen Typ setzt das Spiel seinen Standard-Controller für Avatare ein.

## Gewichtung der Hand-Layer bei Legacy-Emotes [#legacy-emote-layer-weight-gating]

Für den lokalen Avatar wird `PlayerBase.LegacyEmoteCheck()` bei jedem Late Update aufgerufen. Die Methode übergibt das Ergebnis von `AnimatorManager.IsLegacyEmotePlaying()` an `ApplyEmoteState`, das die Gewichtung der Hand-Layer anpasst.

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

`IsLegacyEmotePlaying()` prüft den Namen des Clips, der gerade auf dem Layer `Locomotion/Emotes` abgespielt wird. Die Methode gibt `true` zurück, wenn der Clipname `Emote` enthält oder dem Namen eines Clips in der Override-Liste entspricht. Damit werden die Hand-Layer für die Dauer jedes Emotes aus dieser Liste deaktiviert, auch bei eigenen Emotes.

Die Prüfung läuft nur auf dem Client des Avatarträgers. Dieser überträgt im Bewegungspaket einen IK-Zustand, der angibt, ob gerade ein Emote läuft. Mit diesem Zustand ruft jeder empfangende Client `ApplyEmoteState` auf, sodass für seine Kopie des Avatars dieselbe Hand-Layer-Gewichtung gilt.

Soll ein Clip außerhalb der Emotes auf dem Layer `Locomotion/Emotes` abgespielt werden, ohne die Gewichtung der Hand-Layer auf null zu setzen, darf sein Name weder `Emote` enthalten noch mit einem Clipnamen aus der Override-Liste übereinstimmen. Da diese Bedingung beim Umbenennen leicht verletzt wird, empfiehlt sich für solche Clips ein separater Layer.
