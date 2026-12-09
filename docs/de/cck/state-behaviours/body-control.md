---
title: "BodyControl"
description: "Zustandsverhalten, das beim Eintritt in einen Animator-Zustand oder beim Austritt die IK für Kopf, Becken, Arme, Beine und Fortbewegung des lokalen Spielers ein- oder ausschaltet."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

Mit BodyControl kann eine Avatar-Animation die Steuerung eines Körperteils vom Tracking übernehmen. Beim Eintritt oder Austritt setzt das Verhalten das IK-Gewicht des Körperteils für den lokalen Spieler. So kann ein Emote die Arme bewegen, eine Sitzpose die Beine in Position halten oder eine Tanzanimation das prozedurale Setzen der Füße unterbinden. Damit das Tracking den Körperteil wieder steuert, wird das Gewicht in einem späteren Zustand oder über eine Austrittsaufgabe zurückgesetzt.

## Felder [#fields]

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | leer | Aufgaben für `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | leer | Aufgaben für `OnStateExit`. |

Jeder Körperteil kann pro Liste höchstens einmal vorkommen. Der Editor bietet nur Körperteile an, die noch nicht in der Liste stehen. `OnValidate` entfernt Duplikate.

## Felder einer Aufgabe [#task-fields]

Jeder Eintrag ist ein `ABI.CCK.Components.BodyControlTask`.

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Körperteil oder Funktion (`Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` oder `Locomotion`). |
| `targetWeight` | `float` (0 bis 1) | `1` | Zu setzendes IK-Gewicht. Im Dropdown des Inspectors schreibt Enabled den Wert `1` und Disabled den Wert `0`. |
| `transitionDuration` | `float` | `0` | Wird vom aktuellen Spiel-Build nicht verwendet. |
| `isBlend` | `bool` | `false` | Für einen vom Editor ausgeblendeten Überblendmodus reserviert. Im aktuellen Spiel-Build bleibt eine Aufgabe mit aktivem `isBlend` ohne Wirkung. |

## Wirkung auf die Körperteile [#what-each-part-controls]

Die Gewichte werden für den lokalen Spieler gespeichert und in jedem Frame vom IK-System gelesen. Ein Körperteil folgt seinem Tracker nur, wenn sein Tracking aktiv ist und sein Gewicht über null liegt. Bei `0` übernimmt die Animation die Steuerung.

| Ziel | Wirkung bei Gewicht `0` |
| --- | --- |
| `Head` | Der Kopf folgt dem Headset nicht mehr über IK. |
| `Pelvis` | Das Becken folgt seinem Tracker nicht mehr. |
| `LeftArm`, `RightArm` | Der Arm wird nicht mehr zum Controller geführt. |
| `LeftLeg`, `RightLeg` | Das Bein folgt seinem Fuß-Tracker nicht mehr. |
| `Locomotion` | Das prozedurale Setzen der Füße wird abgeschaltet. Die Füße bleiben an der von der Animation vorgegebenen Position. |

## Eintritt und Austritt [#enter-and-exit]

Beim Eintritt und Austritt laufen die Aufgaben in Listenreihenfolge und setzen die Gewichte sofort. Das reguläre Ende des Zustands setzt die Gewichte nicht zurück. Ein deaktivierter Körperteil bleibt daher deaktiviert, bis eine weitere Aufgabe oder ein Skript ihn wieder aktiviert. Beim Entfernen des Avatars, etwa bei einem Avatarwechsel, setzt das Spiel alle Gewichte auf `1` zurück. Dadurch bleiben keine Gewichte aus dem vorherigen Avatar erhalten.

Lua-Skripte können dieselben Gewichte über die Methoden `SetBodyControl...Weight` der [Player API](/lua/api/player-api) setzen. Es gilt jeweils der zuletzt geschriebene Wert.

## Synchronisierungsregeln [#sync-rules]

BodyControl wirkt nur, wenn der zugehörige Animator unter dem lokalen Spieler liegt, also auf dem eigenen Avatar im eigenen Client. Alle anderen Clients prüfen dies beim ersten Aufruf und führen das Verhalten dann nicht aus. Andere Spieler sehen die Auswirkungen dennoch, weil sich die lokal erzeugte Pose ändert und diese Pose übertragen wird. Eine Option Local Only ist nicht erforderlich, da das Verhalten immer lokal ausgeführt wird.

## Avatare, Props und Welten [#avatars-props-and-worlds]

| Inhalt | Verfügbarkeit |
| --- | --- |
| Avatare | Beim Avatarträger auf dem Haupt-Animator und jedem anderen Animator des Avatars. |
| Props | Nein. Der Animator eines Props liegt nicht unter dem lokalen Spieler. |
| Welten | Nein. Aus einer Welt lassen sich die Gewichte über die Lua-[Player API](/lua/api/player-api) ändern. |
