---
title: HnFClimbing für CVR WASM
description: Die Portierung von HeroesNFools' HnFClimbing aus VRChat Udon auf CVR WASM ermöglicht das Klettern durch Festhalten anhand der Grip-Achsen von CVRInput und der Blickposition am Kopf.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing ermöglicht VR-Spielern das Klettern durch Festhalten an Wänden. Das Skript erkennt die Grip-Eingabe des Controllers und richtet die Bewegung des Spielers an der Hand aus, mit der er sich festgehalten hat. Da CVR WASM zwar Grip-Achsen (`CVRInput.GripLeft`, `CVRInput.GripRight`), aber keine Hand-Transforms bereitstellt, verwendet die Portierung die Blickposition am Kopf (`Player.GetViewPoint()`) als Ersatz für die Handposition und bewegt den Spieler über `LocalPlayer.CharacterController`. Das Greifen anderer Spieler entfällt, weil diese Funktion Zugriff auf deren Knochen benötigt.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Funktion | Umsetzung |
| --- | --- |
| Erkennung der Grip-Eingabe | Übernommen über `CVRInput.GripLeft` / `GripRight` |
| Erkennung des Triggerbereichs an der Wand | Übernommen über `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spielerbewegung beim Festhalten | Teilweise übernommen. Die Blickposition dient als Ersatz für die Handposition, die Bewegung erfolgt über `LocalPlayer.CharacterController.SetPosition`. |
| Ausdaueranzeige und Regeneration | Übernommen, da beides nur auf Zahlenwerten beruht. |
| HUD an der Hand | Teilweise übernommen. Das HUD folgt stattdessen dem Kopf, da Hand-Transforms nicht verfügbar sind. |
| Synchronisierung der Spielergröße | Teilweise übernommen, da CVR kein Ereignis für Änderungen der Avatargröße bereitstellt. |
| Greifen anderer Spieler anhand ihrer Knochen | Entfällt wegen des fehlenden Zugriffs auf die Knochen anderer Spieler. |
| Einstellung der Sprunghöhe | Über `LocalPlayer.CharacterController.SetJumpImpulse` möglich, in der Portierung jedoch nicht enthalten. |

## Umsetzung in CVR WASM [#port-strategy]

Sobald ein Spieler den Triggerbereich der Wand betritt, wird `OnPlayerTriggerEnter(Player player)` im Behaviour der Wand ausgelöst. Das Skript berücksichtigt nur den lokalen Spieler (`LocalPlayer.PlayerObject`) und hält in `insideTrigger` fest, ob er sich im Triggerbereich befindet. In `Update` prüft das Skript, ob `insideTrigger` gesetzt ist und der Wert einer Grip-Achse über dem Schwellenwert liegt. Sind beide Bedingungen erfüllt, ermittelt es die Blickposition relativ zur Spielerposition aus `LocalPlayer.CharacterController.GetPosition()`. Ändert sich dieser Versatz, verschiebt das Skript den Spieler um denselben Betrag in Gegenrichtung. Durch die Messung relativ zur Spielerposition geht die vom Skript selbst verursachte Bewegung nicht in die Berechnung ein.

In jedem Frame, in dem sich der Spieler festhält, setzt das Skript die Geschwindigkeit auf null, damit die Schwerkraft ihn nicht von der Wand zieht. Anschließend ruft es `LocalPlayer.CharacterController.SetPosition(..., false)` und `SignalDiscontinuity()` auf. Die Ausdauer nimmt während des Festhaltens ab und regeneriert sich in der übrigen Zeit.

Das HUD (`HnFStaminaBar`) folgt in jedem `LateUpdate` dem Kopf, wobei sich seine Position aus `view.GetPointPosition()` + `view.GetPointRotation() * headOffset` ergibt. Die Option `renderOnLeftHand` des Originals entfällt, weil kein Hand-Transform als Befestigungspunkt verfügbar ist.

## Einrichtung der Komponenten [#wiring]

1. Der bekletterbaren Wand einen Collider mit `IsTrigger = true` und die Komponente `HnFClimbing` hinzufügen.
2. Für das HUD ein separates Wurzelobjekt mit `HnFStaminaBar` anlegen. Den Feldern `currentStaminaOutput` und `maxStaminaOutput` die `Text`-Komponenten im Weltkoordinatensystem zuweisen. Bei vorhandenem Animator auch `staminaGraphicAnimator` belegen. Anschließend das HUD auf `HnFClimbing.staminaBar` ziehen.
3. `GripThreshold` (0,75 ist ein geeigneter Ausgangswert), `MaxStamina` (Höchstdauer für ununterbrochenes Festhalten in Sekunden) und `StaminaRecoveryRate` einstellen.

## Test im Spiel [#test-it]

Das Kletterskript ist für Welten vorgesehen. Der Test erfolgt in VR über Build & Test im CCK-Builder. Im Triggerbereich der Wand wird die Grip-Eingabe über dem Schwellenwert gehalten und der Kopf nach unten bewegt. Dadurch bewegt sich der Spieler an der Wand nach oben. Die Ausdaueranzeige leert sich während des Festhaltens und füllt sich nach dem Loslassen wieder. Sobald die Ausdauer aufgebraucht ist, fällt der Spieler herunter.

## Quellcode [#source]

Die Portierung umfasst [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) und [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
