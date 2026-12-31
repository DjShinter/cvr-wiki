---
title: "BodyControl"
description: "Zustandsverhalten, das beim Eintritt in einen Animator-Zustand oder beim Austritt die IK für Kopf, Becken, Arme, Beine und Fortbewegung des lokalen Spielers ein- oder ausschaltet."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

Mit BodyControl kann eine Avatar-Animation die Steuerung einzelner Körperteile anstelle des Trackings übernehmen. Beim Eintritt in einen Zustand oder beim Austritt ändert sich die IK-Gewichtung des jeweiligen Körperteils für den lokalen Spieler. So lassen sich beispielsweise die Arme über ein Emote bewegen, die Beine in einer Sitzpose fixieren oder die prozeduralen Schritte während einer Tanzanimation unterbinden. Damit wieder das Tracking die Körperteile steuert, wird die Gewichtung in einem späteren Zustand oder über die Aufgaben beim Austritt zurückgesetzt.

## Felder [#fields]

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | leer | Aufgaben beim Eintritt in den Zustand. |
| `ExitTasks` | `List<BodyControlTask>` | leer | Aufgaben beim Austritt aus dem Zustand. |

Pro Liste lässt sich jeder Körperteil höchstens einmal eintragen. Im Editor stehen nur bisher nicht eingetragene Körperteile zur Auswahl. Doppelte Einträge werden entfernt.

## Felder einer Aufgabe [#task-fields]

Für jeden Eintrag in den beiden Listen gelten die folgenden Felder.

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Auswahl des Körperteils oder der Fortbewegung: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` oder `Locomotion`. |
| `targetWeight` | `float` (0 bis 1) | `1` | IK-Gewichtung, die gesetzt wird. Im Dropdown des Inspectors setzt Enabled den Wert `1` und Disabled den Wert `0`. |
| `transitionDuration` | `float` | `0` | Wird im aktuellen Spiel-Build nicht verwendet. |
| `isBlend` | `bool` | `false` | Für einen im Editor ausgeblendeten Überblendmodus reserviert. Ist `isBlend` aktiviert, bleibt die Aufgabe im aktuellen Spiel-Build ohne Wirkung. |

## Wirkung auf die Körperteile [#what-each-part-controls]

Das Spiel speichert die Gewichtungen für den lokalen Spieler und das IK-System liest sie in jedem Frame. Ein Körperteil folgt seinem Tracker nur bei aktivem Tracking und einer Gewichtung größer als null. Bei `0` steuert die Animation den Körperteil.

| Ziel | Wirkung bei Gewichtung `0` |
| --- | --- |
| `Head` | Die IK richtet den Kopf nicht mehr am Headset aus. |
| `Pelvis` | Das Becken folgt dem zugehörigen Tracker nicht mehr. |
| `LeftArm`, `RightArm` | Der Arm wird nicht mehr in Richtung des Controllers geführt. |
| `LeftLeg`, `RightLeg` | Das Bein folgt dem zugehörigen Fuß-Tracker nicht mehr. |
| `Locomotion` | Prozedurale Schritte werden deaktiviert, sodass die Füße in der von der Animation vorgegebenen Position bleiben. |

## Eintritt und Austritt [#enter-and-exit]

Beim Eintritt und beim Austritt werden die Aufgaben in der Reihenfolge der jeweiligen Liste ausgeführt. Die Gewichtung ändert sich sofort. Da das Ende des Zustands keinen automatischen Reset auslöst, bleibt die IK für einen deaktivierten Körperteil ausgeschaltet, bis eine weitere Aufgabe oder ein Skript sie erneut aktiviert. Beim Entfernen des Avatars, beispielsweise bei einem Avatarwechsel, setzt das Spiel sämtliche Gewichtungen auf `1` zurück. So werden keine versehentlich beibehaltenen Gewichtungen auf den nächsten Avatar übertragen.

Dieselben Gewichtungen lassen sich auch in Lua-Skripten über die Methoden `SetBodyControl...Weight` der [Player API](/lua/api/player-api) setzen. Maßgeblich ist der zuletzt gesetzte Wert.

## Synchronisierungsregeln [#sync-rules]

BodyControl wirkt ausschließlich, wenn sich sein Animator in der Hierarchie des lokalen Spielers befindet, also am lokalen Avatar auf dem eigenen Client. Auf den übrigen Clients prüft das Verhalten diese Bedingung bei der ersten Ausführung und bleibt anschließend ohne Wirkung. Andere Spieler sehen das Ergebnis dennoch, weil die lokal veränderte Avatarpose übertragen wird. Da das Verhalten ausschließlich lokal ausgeführt wird, gibt es keine Option Local Only.

## Avatare, Props und Welten [#avatars-props-and-worlds]

| Inhalt | Verfügbarkeit |
| --- | --- |
| Avatare | Ja, beim Avatarträger am Hauptanimator sowie an jedem weiteren Animator des Avatars. |
| Props | Nein. Der Animator des Props befindet sich nicht in der Hierarchie des lokalen Spielers. |
| Welten | Nein. Die Gewichtungen lassen sich aus einer Welt über die Lua-[Player API](/lua/api/player-api) ändern. |
