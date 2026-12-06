---
title: HnFClimbing für CVR WASM
description: Die CVR-WASM-Portierung von HeroesNFools’ HnFClimbing aus VRChat Udon nutzt beim Klettern die Grip-Achsen von CVRInput und die Blickposition am Kopf.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Mit HnFClimbing lässt sich in VR an Wänden klettern. Das Original erkennt, wenn der Spieler den Grip am Controller betätigt, und richtet die Bewegung an der Hand aus, mit der er zugegriffen hat. CVR WASM stellt Skripten die Grip-Achsen (`CVRInput.GripLeft`, `CVRInput.GripRight`) bereit, aber keine Hand-Transforms. Deshalb verwendet die Portierung die Blickposition am Kopf (`Player.GetViewPoint()`) als Ersatz für die Handposition und bewegt den Spieler über `LocalPlayer.CharacterController`. Das Greifen anderer Spieler entfällt, weil es Zugriff auf deren Knochen erfordert.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Funktion | Umsetzung |
| --- | --- |
| Erkennung der Grip-Eingabe | Übernommen über `CVRInput.GripLeft` / `GripRight` |
| Betreten und Verlassen des Triggerbereichs an der Wand | Übernommen über `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spielerbewegung beim Festhalten | Teilweise übernommen. Die Blickposition dient als Ersatz für die Handposition, während `LocalPlayer.CharacterController.SetPosition` den Spieler bewegt. |
| Ausdaueranzeige und Regeneration | Übernommen, da beides nur auf Zahlenwerten beruht. |
| HUD an der Hand | Teilweise übernommen. Da Hand-Transforms nicht verfügbar sind, folgt das HUD dem Kopf. |
| Synchronisierung der Avatargröße | Teilweise übernommen, da CVR kein Ereignis für Änderungen der Avatargröße bereitstellt. |
| Greifen anderer Spieler anhand ihrer Knochen | Entfällt wegen des fehlenden Zugriffs auf die Knochen anderer Spieler. |
| Einstellung der Sprunghöhe | Über `LocalPlayer.CharacterController.SetJumpImpulse` möglich, in der Portierung jedoch nicht enthalten. |

## Umsetzung in CVR WASM [#port-strategy]

Sobald ein Spieler den Triggerbereich der Wand betritt, wird `OnPlayerTriggerEnter(Player player)` im Behaviour der Wand ausgelöst. Das Skript berücksichtigt nur den lokalen Spieler (`LocalPlayer.PlayerObject`) und hält in `insideTrigger` fest, ob er sich im Triggerbereich befindet. In `Update` prüft das Skript, ob `insideTrigger` gesetzt ist und der Wert einer Grip-Achse über dem Schwellenwert liegt. Sind beide Bedingungen erfüllt, ermittelt es die Blickposition relativ zur Spielerposition aus `LocalPlayer.CharacterController.GetPosition()`. Ändert sich dieser Versatz, verschiebt es den Spieler um denselben Betrag in Gegenrichtung. Durch die Messung relativ zur Spielerposition geht die vom Skript selbst verursachte Bewegung nicht in die Berechnung ein.

Beim Festhalten setzt das Skript die Geschwindigkeit in jedem Frame auf null, damit die Schwerkraft den Spieler nicht nach unten zieht, und ruft anschließend `LocalPlayer.CharacterController.SetPosition(..., false)` und `SignalDiscontinuity()` auf. Die Ausdauer nimmt ab, solange sich der Spieler festhält, und regeneriert sich in der übrigen Zeit.

Das HUD (`HnFStaminaBar`) folgt dem Kopf, indem es seine Position in jedem `LateUpdate` aus `view.GetPointPosition()` + `view.GetPointRotation() * headOffset` berechnet. Die Option `renderOnLeftHand` aus dem Original entfällt, da kein Hand-Transform als Befestigungspunkt verfügbar ist.

## Einrichtung der Komponenten [#wiring]

1. Der bekletterbaren Wand einen Collider mit `IsTrigger = true` und die Komponente `HnFClimbing` hinzufügen.
2. Für das HUD ein separates Wurzelobjekt mit `HnFStaminaBar` anlegen. Den Feldern `currentStaminaOutput` und `maxStaminaOutput` die `Text`-Komponenten im Weltkoordinatensystem zuweisen und bei vorhandenem Animator auch `staminaGraphicAnimator` belegen. Anschließend das HUD auf `HnFClimbing.staminaBar` ziehen.
3. `GripThreshold` auf einen geeigneten Schwellenwert einstellen (0,75 ist ein guter Ausgangswert), dann `MaxStamina` (Höchstdauer für ununterbrochenes Festhalten in Sekunden) und `StaminaRecoveryRate` anpassen.

## Quellcode [#source]

Die Portierung umfasst [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) und [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
