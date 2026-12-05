---
title: HnFClimbing-Portierung
description: HeroesNFools' HnFClimbing aus VRChat Udon für CVR WASM. Beim Klettern nutzt das Skript die Grip-Achsen von CVRInput und die Blickposition am Kopf.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Mit HnFClimbing kannst du in VR an Wänden hochklettern. Das Skript erkennt, wenn du die Grip-Taste am Controller drückst, und richtet deine Bewegung an der Hand aus, mit der du zugegriffen hast. CVR WASM stellt die Grip-Achsen (`CVRInput.GripLeft`, `CVRInput.GripRight`) bereit, aber keine Hand-Transforms. Die Portierung verwendet deshalb die Blickposition am Kopf (`Player.GetViewPoint()`) als Ersatz und bewegt den Spieler über `LocalPlayer.CharacterController`. Andere Spieler kannst du in der Portierung nicht greifen, da das Skript dafür auf deren Knochen zugreifen müsste.

## Welche Funktionen sich übertragen lassen

| Funktion | Übertragbar? |
| --- | --- |
| Grip-Erkennung | Ja, über `CVRInput.GripLeft` / `GripRight` |
| Trigger-Erkennung an der Wand | Ja, über `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spielerbewegung beim Festhalten | Teilweise. Die Blickposition ersetzt die Handposition. `LocalPlayer.CharacterController.SetPosition` bewegt den Spieler. |
| Ausdaueranzeige und Regeneration | Ja, beides beruht auf Zahlenwerten. |
| HUD an der Hand | Teilweise. Das HUD folgt dem Kopf, da Hand-Transforms fehlen. |
| Synchronisierung der Spielergröße | Teilweise. CVR hat kein Ereignis für Änderungen der Avatargröße. |
| Andere Spieler an Knochen greifen | Nein, das Skript hat keinen Zugriff auf fremde Knochen. |
| Sprunghöhe anpassen | Möglich über `LocalPlayer.CharacterController.SetJumpImpulse`. Die Portierung enthält diese Funktion nicht. |

## Umsetzung in WASM

`OnPlayerTriggerEnter(Player player)` wird im Behaviour der Wand ausgelöst, sobald ein Spieler ihren Triggerbereich betritt. Das Skript filtert das Ereignis auf den lokalen Spieler (`LocalPlayer.PlayerObject`) und merkt sich den Zustand in `insideTrigger`. In `Update` misst es bei gesetztem `insideTrigger` und einer Grip-Achse über dem Schwellenwert die Blickposition relativ zu `LocalPlayer.CharacterController.GetPosition()`. Es bewegt den Spieler um die Änderung dieses Versatzes in die Gegenrichtung. Weil es relativ zum Spieler misst, fließt die vom Skript selbst verursachte Bewegung nicht in die Änderung ein.

Solange der Spieler sich festhält, setzt das Skript die Geschwindigkeit in jedem Frame auf null, damit die Schwerkraft ihn nicht nach unten zieht. Dann ruft es `LocalPlayer.CharacterController.SetPosition(..., false)` und `SignalDiscontinuity()` auf. Beim Festhalten sinkt die Ausdauer. Sobald der Spieler loslässt, erholt sie sich.

Das HUD (`HnFStaminaBar`) folgt dem Kopf und berechnet seine Position bei jedem `LateUpdate` mit `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Die Option `renderOnLeftHand` aus dem Original entfällt, da kein Hand-Transform verfügbar ist.

## Komponenten verbinden

1. Füge der bekletterbaren Wand einen Collider mit `IsTrigger = true` sowie `HnFClimbing` hinzu.
2. Erstelle ein separates Wurzelobjekt für das HUD mit `HnFStaminaBar`. Weise `currentStaminaOutput` und `maxStaminaOutput` die `Text`-Komponenten im Weltkoordinatensystem zu. Weise auch `staminaGraphicAnimator` zu, falls du dafür einen Animator hast. Ziehe dann das HUD auf `HnFClimbing.staminaBar`.
3. Passe `GripThreshold` (0,75 ist ein guter Ausgangswert), `MaxStamina` (Sekunden, die du dich am Stück festhalten kannst) und `StaminaRecoveryRate` an.

## Quellcode

Die Portierung besteht aus [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) und [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
