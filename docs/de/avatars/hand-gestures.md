---
title: "Handgesten"
description: "Werte von GestureLeft und GestureRight in ChilloutVR: Gesten je nach VR-Controller, im Desktop-Modus und per Gamepad sowie Handdarstellung bei Lookalikes."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Das Spiel setzt die Geste der jeweiligen Hand in `GestureLeft` und `GestureRight` als Float-Wert zwischen `-1` und `6`. Dabei steht `-1` für die offene Hand, `0` für die neutrale Handhaltung und der Bereich von `0` bis `1` für das stufenlose Schließen der Faust. Die Werte `2` bis `6` stehen für Daumen hoch, Fingerpistole, Zeigegeste, Victory-Zeichen und Rock-and-Roll-Zeichen. Welche Tastenbetätigungen oder Fingerbeugungen zu den jeweiligen Werten führen, hängt vom Controller-Typ ab.

## Gestenwerte [#gesture-values]

Das CCK verwendet für die Gestenwerte folgende Bezeichnungen:

| Wert | Geste |
| --- | --- |
| `-1` | Hand open (offene Hand) |
| `0` | Neutral (neutrale Handhaltung) |
| `0` bis `1` | Fist, analog (stufenloses Schließen der Faust) (bei `1` ganz geschlossen) |
| `2` | Thumbs up (Daumen hoch) |
| `3` | Hand gun (Fingerpistole) |
| `4` | Finger point (Zeigegeste) |
| `5` | Victory (peace), Victory-Zeichen |
| `6` | Rock and roll (Rock-and-Roll-Zeichen) |

In `GestureLeftIdx` und `GestureRightIdx` steht der jeweilige Gestenwert auf eine ganze Zahl gerundet (siehe [Animator-Parameter](/avatars/animator-parameters/)). In Lua lassen sich diese Werte über `Player.Core` auslesen (siehe [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gestenerkennung nach Eingabegerät [#per-device-behaviour]

Im VR-Modus wählt das Spiel für jede Hand abhängig vom Controller-Typ eines von drei Eingabeschemata. Valve-Index-Controller und XR-Hand-Tracking nutzen die Fingerbeugung, Vive-Controller und Windows-Mixed-Reality-Controller das Trackpad. Für alle übrigen Controller, etwa Touch-Controller, gilt das Standardschema.

### Standardschema (Touch und vergleichbare Controller) [#default-touch-style-controllers]

Das Standardschema gilt für alle Controller außer Index, Vive und Mixed Reality, sofern kein Hand-Tracking verwendet wird. Ausschlaggebend ist, ob der Daumen auf dem Analogstick oder einer der beiden Tasten auf der Controller-Oberseite liegt, ob der Trigger berührt oder zumindest teilweise gedrückt wird und ob der Grip berührt oder zumindest teilweise gedrückt wird.

| Daumenkontakt | Trigger | Grip | Geste |
| --- | --- | --- | --- |
| nein | nein | nein | `-1` offene Hand |
| ja | ja | ja | Faust, abhängig vom Grip-Wert stufenlos geschlossen |
| nein | ja | `> 0.5` | `2` Daumen hoch |
| nein | nein | `> 0.5` | `3` Fingerpistole |
| ja | nein | `> 0.5` | `4` Zeigegeste |
| ja | nein | nein | `5` Victory-Zeichen |
| ja | `> 0.5` | nein | `6` Rock-and-Roll-Zeichen |

Alle übrigen Kombinationen ergeben `0`. Für das stufenlose Schließen der Faust müssen alle drei Eingaben aktiv sein. Der Grad der Beugung ergibt sich aus der Grip-Achse, unabhängig vom Trigger-Wert.

### Vive und Windows Mixed Reality [#vive-and-windows-mixed-reality]

Das Spiel wertet das Trackpad (`Primary2DAxis`) anhand des Winkels aus. Die Geste richtet sich nach dem Winkelsektor, auf dem der Daumen liegt. Innerhalb der mittigen Totzone des Trackpads (30 % seines Radius) lässt sich die Faust über den Trigger stufenlos schließen. Überschreitet der Grip-Wert `0.5`, ohne dass das Trackpad gedrückt wird, ergibt sich `-1`.

| Trackpad-Sektor | Linke Hand | Rechte Hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` und `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| innerhalb der Totzone, ohne Trackpad-Klick | Trigger-Wert | Trigger-Wert |
| Grip `> 0.5`, ohne Trackpad-Klick | `-1` | `-1` |

### Index und XR-Hand-Tracking [#index-and-xr-hand-tracking]

Das Spiel vergleicht die Beugungswerte der fünf Finger (von `0` für gestreckt bis `1` für vollständig gebeugt) mit den Schwellenwerten `0.5` und `0.75`.

| Fingerbeugung | Geste |
| --- | --- |
| Alle fünf unter `0.5` | `-1` offene Hand |
| Daumen unter `0.5`, die übrigen vier ab `0.75` | `2` Daumen hoch |
| Daumen und Zeigefinger unter `0.5`, die übrigen drei ab `0.75` | `3` Fingerpistole |
| Zeigefinger unter `0.5`, die übrigen vier ab `0.75` | `4` Zeigegeste |
| Zeige- und Mittelfinger unter `0.5`, Daumen, Ringfinger und kleiner Finger ab `0.75` | `5` Victory-Zeichen |
| Mittelfinger unter `0.5`, die übrigen vier ab `0.75` | `6` |
| Zeigefinger und kleiner Finger unter `0.75`, Mittelfinger ab `0.5`, Daumen und Ringfinger ab `0.75` | `6` Rock-and-Roll-Zeichen |
| Jede andere Fingerstellung mit mindestens einem Finger ab `0.75` | Trigger-Wert (stufenlos geschlossene Faust) |
| Alle übrigen Fingerstellungen | Der bisherige Wert bleibt erhalten |

Bei Index-Controllern gilt diese Tabelle, solange Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, standardmäßig aktiviert) oder die skelettbasierte Gestenerkennung eingeschaltet ist. Bei Index-Controllern ist die skelettbasierte Gestenerkennung zunächst ausgeschaltet. Sie lässt sich über die Primärtaste des linken Controllers (bei deaktiviertem Einhandmodus) oder die Tastenbelegung `ControllerToggleGestures` in SteamVR umschalten. Beim Einschalten wird zugleich das Tracking einzelner Finger deaktiviert. Das HUD zeigt bei jedem Wechsel einen Hinweis an, sofern die Option Skeletal Input Change unter Settings > User Interface > HUD Notifications nicht deaktiviert wurde. Sind beide Arten der Gestenerkennung ausgeschaltet, bleibt der letzte Gestenwert erhalten.

Beim XR-Hand-Tracking gilt die Tabelle, solange die skelettbasierte Gestenerkennung und Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, standardmäßig aktiviert) eingeschaltet sind. Hier ist die skelettbasierte Gestenerkennung zunächst eingeschaltet. Sie lässt sich durch Zusammenführen von Daumen und kleinem Finger umschalten, während die rechte Handfläche zum Headset zeigt. Der Gestenwert bleibt ebenfalls erhalten, solange die jeweilige Handfläche zum Headset zeigt oder eine in dieser Haltung begonnene Pinch-Geste weiterhin gehalten wird, da das Spiel solche Gesten als Tasteneingaben auswertet.

In SteamVR lässt sich außerdem `ControllerLockGestures` belegen, um die Gesten beider Hände bis zur nächsten Betätigung beizubehalten.

### Desktop-Modus und Gamepad [#desktop-and-gamepad]

Bei der Standardtastenbelegung lässt sich die Geste der linken Hand mit Left Shift und die der rechten Hand mit Right Shift in Verbindung mit einer Zifferntaste von 1 bis 8 einstellen. Der Gestenwert entspricht der Ziffer minus zwei: 1 steht für die offene Hand (`-1`), 2 für Neutral (`0`), 3 für die vollständig geschlossene Faust (`1`), 4 für Daumen hoch, 5 für die Fingerpistole, 6 für die Zeigegeste, 7 für das Victory-Zeichen und 8 für das Rock-and-Roll-Zeichen. Die Geste bleibt bis zur nächsten Änderung erhalten. Mit Shift und 2 lässt sich die jeweilige Hand daher in die neutrale Haltung zurücksetzen. Beim Gamepad wird die linke oder rechte Schultertaste zusammen mit einer Richtung auf dem Steuerkreuz gedrückt. Die acht Richtungen entsprechen im Uhrzeigersinn ab oben den Ziffern 1 bis 8. Auf diese Weise lassen sich Gestenanimationen besonders schnell ohne Headset testen.

## Gesten bei ausgeblendeten Avataren [#when-a-viewer-doesnt-see-your-avatar]

Wird ein Avatar bei einem anderen Spieler nicht angezeigt (weil er blockiert oder gefiltert wird, noch lädt oder aufgrund der Entfernung ausgeblendet ist), erscheint stattdessen sein [Lookalike](/avatars/lookalikes) oder die Ersatzfigur. Beide übernehmen die Fingerhaltung des Avatars aus den per Netzwerk übertragenen IK-Daten und verwenden dafür weder `GestureLeft` noch `GestureRight`. Gestenanimationen und Finger-Tracking wirken sich also auch auf die Finger dieser Figuren aus, solange der empfangende Client die Fingerdaten erhält. Dazu muss sich der Avatarträger im Sichtbereich und in ausreichender Nähe befinden. Wird ein Spieler aufgrund seiner Entfernung oder seines Rangs in der Anzeigereihenfolge ausgeblendet und als Lookalike dargestellt, fordert der empfangende Client nur Körperdaten an. Die Finger folgen dann nicht mehr der Fingerhaltung des Avatars.
