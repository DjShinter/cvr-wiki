---
title: "Handgesten"
description: "Gestenwerte in GestureLeft und GestureRight, ihre Ermittlung je nach VR-Controller und ihre Zuordnung zu den Blendshapes blockierter Avatare."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Für die linke Hand setzt das Spiel `GestureLeft`, für die rechte `GestureRight`, jeweils auf einen Float-Wert zwischen `-1` und `6`. Der Wert `-1` steht für die offene Hand, `0` für die neutrale Haltung. Zwischen `0` und `1` gibt der Wert stufenlos an, wie weit sich die Faust schließt. Die Werte `2` bis `6` stehen der Reihe nach für Daumen hoch, Fingerpistole, Zeigegeste, Victory-Zeichen und Rock-and-Roll-Zeichen. Welche Tasten oder Fingerbeugungen zu diesen Werten führen, hängt vom Controller-Typ ab.

## Gestenwerte [#gesture-values]

Die Bezeichnungen zu den Gestenwerten stehen im CCK unter `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Wert | Geste |
| --- | --- |
| `-1` | Offene Hand |
| `0` | Neutrale Handhaltung |
| `0` bis `1` | Stufenloses Schließen der Faust (bei `1` ganz geschlossen) |
| `2` | Daumen hoch |
| `3` | Fingerpistole |
| `4` | Zeigegeste |
| `5` | Victory-Zeichen (Peace-Zeichen) |
| `6` | Rock-and-Roll-Zeichen |

In `GestureLeftIdx` und `GestureRightIdx` steht der jeweilige Gestenwert auf eine ganze Zahl gerundet (siehe [Animator-Parameter](/avatars/animator-parameters/)). Lua-Skripte können diese Indizes über `Player.Core` auslesen (siehe [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gestenerkennung nach Eingabegerät [#per-device-behaviour]

Je nach Controller-Typ wählt `CVRXRModule.Update_Gestures()` eines von drei Eingabeschemata.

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

### Standardschema (Touch und vergleichbare Controller) [#default-touch-style-controllers]

Das Standardschema erfasst alle Controller außer Index, Vive und Mixed Reality und gilt nur, wenn kein Hand-Tracking verwendet wird. Der Daumen gilt als aufgelegt, sobald eines der Signale `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch` aktiv ist. Für Trigger und Grip prüft das Spiel jeweils, ob eine Berührung oder ein positiver Achsenwert vorliegt. Beim Trigger sind die Bedingungen `TriggerTouch` oder `Trigger > 0`, beim Grip `GripTouch` oder `Grip > 0`.

| Daumenkontakt | Trigger | Grip | Geste |
| --- | --- | --- | --- |
| nein | nein | nein | `-1` offene Hand |
| ja | ja | ja | Faust, abhängig vom Grip-Wert stufenlos geschlossen |
| nein | ja | `> 0.5` | `2` Daumen hoch |
| nein | nein | `> 0.5` | `3` Fingerpistole |
| ja | nein | `> 0.5` | `4` Zeigegeste |
| ja | nein | nein | `5` Victory-Zeichen |
| ja | `> 0.5` | nein | `6` Rock-and-Roll-Zeichen |

Alle übrigen Kombinationen ergeben `0`. Sind alle drei Eingaben aktiv, gibt allein der Wert der Grip-Achse an, wie weit die Faust geschlossen ist.

### Vive und Windows Mixed Reality [#vive-and-windows-mixed-reality]

Die Geste richtet sich nach dem Winkelsektor, in dem der Daumen auf dem Trackpad liegt. Für die Winkelberechnung verwendet das Spiel `Primary2DAxis` oder, solange ein Emote gedrückt gehalten wird, dessen Override. Innerhalb der durch `VrViveGestureDeadZone` festgelegten Totzone lässt sich die Faust über den Trigger stufenlos schließen. Überschreitet der Grip-Wert `0.5`, ohne dass das Trackpad gedrückt wird, ergibt sich `-1`.

| Trackpad-Sektor | Linke Hand | Rechte Hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` und `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| Innerhalb der Totzone, ohne Trackpad-Klick | Trigger-Wert | Trigger-Wert |
| Grip `> 0.5`, ohne Trackpad-Klick | `-1` | `-1` |

### Index und XR-Hand-Tracking [#index-and-xr-hand-tracking]

`Update_Gestures_Index` wertet die normalisierte Beugung aller fünf Finger anhand zweier Schwellenwerte aus. Unterhalb von `VrIndexLowerBound` gilt der Beugungswert als niedrig, ab `VrIndexUpperBound` als hoch.

| Daumen | Zeigefinger | Mittelfinger | Ringfinger | Kleiner Finger | Geste |
| --- | --- | --- | --- | --- | --- |
| niedrig | niedrig | niedrig | niedrig | niedrig | `-1` offene Hand |
| mindestens ein Finger mit hohem Beugungswert | | | | | Trigger-Wert für das stufenlose Schließen der Faust, sofern keine der nachstehenden Kombinationen zutrifft |
| niedrig | hoch | hoch | hoch | hoch | `2` Daumen hoch |
| niedrig | niedrig | hoch | hoch | hoch | `3` Fingerpistole |
| hoch | niedrig | hoch | hoch | hoch | `4` Zeigegeste |
| hoch | niedrig | niedrig | hoch | hoch | `5` Victory-Zeichen |
| hoch | hoch | niedrig | hoch | hoch | `6` |
| hoch | unter dem oberen Schwellenwert | ab dem unteren Schwellenwert | hoch | unter dem oberen Schwellenwert | `6` Rock-and-Roll-Zeichen |

Das Spiel speichert den ermittelten Gestenwert in `GestureRaw`. Bei Index-Controllern wird der Wert übernommen, wenn entweder Skelett-Tracking eingeschaltet ist oder Gesten aus dem Finger-Tracking abgeleitet werden. Beim XR-Hand-Tracking gilt `GestureRaw` als Geste, solange Skelett-Tracking eingeschaltet ist und die Hand gerade keine Schaltfläche bedient.

## Blockierte Avatare [#blocked-avatars]

Für blockierte Avatare zeigt `CVRBlockedAvatarController` ein Hand-Mesh mit sieben Blendshapes an. Um das Mesh zu animieren, ordnet das Spiel den Werten aus `GestureLeft` und `GestureRight` die folgenden Blendshape-Indizes zu.

| Geste | Blendshape-Index |
| --- | --- |
| `-1` offene Hand | `0` |
| `4` Zeigegeste | `1` |
| `3` Fingerpistole | `2` |
| `5` Victory-Zeichen | `3` |
| anderer Wert ungleich null (etwa beim stufenlosen Schließen der Faust) | `4` |
| `2` Daumen hoch | `5` |
| `6` Rock-and-Roll-Zeichen | `6` |
