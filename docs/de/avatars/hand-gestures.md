---
title: "Handgesten"
description: "Welche Werte das Spiel in GestureLeft und GestureRight schreibt, wie die einzelnen VR-Controller-Typen sie erzeugen und wie blockierte Avatare sie verwenden."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Das Spiel schreibt die Gesten der linken und der rechten Hand in `GestureLeft` und `GestureRight` als Float-Werte von `-1` bis `6`. `-1` steht für die offene Hand, `0` für die neutrale Handhaltung. Von `0` bis `1` schließt sich die Faust stufenlos. Die Werte `2` bis `6` stehen für Daumen hoch, Fingerpistole, Zeigen, Victory-Zeichen und Rock-and-Roll-Zeichen. Welche Tasten oder Fingerbewegungen diese Werte auslösen, hängt vom Controller-Typ ab.

## Gestenwerte

Das CCK führt diese Gesten in `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Wert | Geste |
| --- | --- |
| `-1` | Offene Hand |
| `0` | Neutrale Handhaltung |
| `0` bis `1` | Faust, stufenlos (bei `1` ganz geschlossen) |
| `2` | Daumen hoch |
| `3` | Fingerpistole |
| `4` | Zeigen |
| `5` | Victory-Zeichen (Peace-Zeichen) |
| `6` | Rock-and-Roll-Zeichen |

`GestureLeftIdx` und `GestureRightIdx` enthalten denselben Wert, auf eine ganze Zahl gerundet (siehe [Animator-Parameter](/avatars/animator-parameters/)). In Lua kannst du beide über `Player.Core` lesen (siehe [PlayerAPI](/lua/api/player-api#gesture-values)).

## Eingabe je nach Gerät

`CVRXRModule.Update_Gestures()` wählt je nach Controller-Typ eines von drei Eingabeschemata.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Standard (Controller im Touch-Stil)

Das Standardschema greift, wenn du weder Index-, Vive- oder Mixed-Reality-Controller noch Handtracking verwendest. Es prüft, ob der Daumen Kontakt hat (einer der Werte `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), ob der Trigger aktiv ist (`TriggerTouch` oder `Trigger > 0`) und ob der Grip aktiv ist (`GripTouch` oder `Grip > 0`).

| Daumenkontakt | Trigger | Grip | Geste |
| --- | --- | --- | --- |
| nein | nein | nein | `-1` offene Hand |
| ja | ja | ja | stufenlose Faust nach Grip-Wert |
| nein | ja | `> 0.5` | `2` Daumen hoch |
| nein | nein | `> 0.5` | `3` Fingerpistole |
| ja | nein | `> 0.5` | `4` Zeigen |
| ja | nein | nein | `5` Victory-Zeichen |
| ja | `> 0.5` | nein | `6` Rock-and-Roll-Zeichen |

Jede andere Kombination ergibt `0`. Für die stufenlose Faust müssen alle drei Eingaben aktiv sein. Wie weit sich die Faust schließt, bestimmt die Grip-Achse.

### Vive und Windows Mixed Reality

Das Spiel wertet die Trackpad-Eingabe als Winkel aus (`Primary2DAxis` oder der Emote-Override, solange du ihn gedrückt hältst). Die Geste hängt davon ab, in welchem Sektor dein Daumen liegt. Innerhalb von `VrViveGestureDeadZone` steuert der Trigger die stufenlose Faust. Drückst du den Grip über `0.5` hinaus, ohne das Trackpad zu klicken, ergibt das `-1`.

| Trackpad-Sektor | Linke Hand | Rechte Hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` und `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| innerhalb der Totzone, ohne Klick | Trigger-Wert | Trigger-Wert |
| Grip `> 0.5`, ohne Klick | `-1` | `-1` |

### Index und XR-Handtracking

`Update_Gestures_Index` vergleicht die fünf normalisierten Werte für die Fingerbeugung mit zwei Schwellenwerten. Unter `VrIndexLowerBound` gilt ein Fingerwert als niedrig, ab `VrIndexUpperBound` als hoch.

| Daumen | Zeigefinger | Mittelfinger | Ringfinger | Kleiner Finger | Geste |
| --- | --- | --- | --- | --- | --- |
| niedrig | niedrig | niedrig | niedrig | niedrig | `-1` offene Hand |
| ein beliebiger Fingerwert ist hoch | | | | | Trigger-Wert (stufenlose Faust), sofern keine der folgenden Zeilen zutrifft |
| niedrig | hoch | hoch | hoch | hoch | `2` Daumen hoch |
| niedrig | niedrig | hoch | hoch | hoch | `3` Fingerpistole |
| hoch | niedrig | hoch | hoch | hoch | `4` Zeigen |
| hoch | niedrig | niedrig | hoch | hoch | `5` Victory-Zeichen |
| hoch | hoch | niedrig | hoch | hoch | `6` |
| hoch | unter der oberen Schwelle | ab der unteren Schwelle | hoch | unter der oberen Schwelle | `6` Rock-and-Roll-Zeichen |

Das Spiel speichert das Ergebnis in `GestureRaw`. Bei Index-Controllern übernimmt es den Wert als Geste, solange das Skelett-Tracking eingeschaltet ist oder das Spiel Gesten aus dem Fingertracking ableitet. Beim XR-Handtracking übernimmt es `GestureRaw`, wenn das Skelett-Tracking eingeschaltet ist und die Hand gerade keine Schaltfläche bedient.

## Blockierte Avatare

Bei einem blockierten Avatar zeigt `CVRBlockedAvatarController` ein Hand-Mesh mit sieben Blendshapes an. Gesteuert wird es über `GestureLeft` und `GestureRight`. Das Spiel ordnet die Gestenwerte den folgenden Blendshape-Indizes zu.

| Geste | Blendshape-Index |
| --- | --- |
| `-1` offene Hand | `0` |
| `4` Zeigen | `1` |
| `3` Fingerpistole | `2` |
| `5` Victory-Zeichen | `3` |
| jeder andere Wert ungleich null (etwa die stufenlose Faust) | `4` |
| `2` Daumen hoch | `5` |
| `6` Rock-and-Roll-Zeichen | `6` |
