---
title: OpenFlight für CVR WASM
description: Die Portierung von Mattshark89s OpenFlight aus VRChat Udon auf CVR WASM übernimmt die Logik der Flugmodi und verzichtet auf die Auftriebsberechnung für Flügelschläge anhand der Handgeschwindigkeit.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

OpenFlight erzeugt Auftrieb anhand von Änderungen der Handposition. Bei einem erkannten Flügelschlag gibt das Skript dem Spieler einen Impuls nach oben, dessen Stärke proportional zur Handgeschwindigkeit ist. Da CVR WASM Skripten keine Hand-Transforms bereitstellt, lässt sich dieses Auftriebsmodell nicht nachbilden. Die Portierung behält die Logik bei, die bestimmt, wer wann fliegen darf (den Zustandsautomaten `FlightMode`, den Abgleich mit einer Avatar-Positivliste sowie die Methoden `CanFly` / `CannotFly`). Als Ersatz für die Flugsteuerung dient `SimpleHoverFlight`, das die Achsen von `CVRInput` auswertet.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Funktion | Umsetzung | Einzelheiten |
| --- | --- | --- |
| Enum `FlightMode` mit Zustandsautomat | Übernommen | Entspricht dem Original. |
| Positivliste in `AvatarDetection` | Übernommen | Die Inhalts-ID aus `Player.GetWornAvatar().GetContentId()` ersetzt die VRChat-Avatar-ID. |
| Umschalten eines untergeordneten GameObjects über `SwitchFlight(bool)` | Übernommen | Das GameObject wird wie im Original mit `SetActive(bool)` aktiviert oder deaktiviert. |
| Auftrieb durch Flügelschläge in `WingFlightPlusGlide` | Entfällt | Die benötigte Handgeschwindigkeit ist für Skripte nicht verfügbar. |
| Flug auf den VR-Modus beschränkt | Teilweise übernommen | Ein direkter Aufruf wie `IsUserInVR()` fehlt. Als Anhaltspunkt dient der Versatz des VR-Spielbereichs: Im Desktop-Modus liefert `LocalPlayer.GetPlaySpaceOffset()` stets `Vector3.zero`, während der Versatz in VR von null abweicht. Befindet sich der VR-Spieler genau im Mittelpunkt des Trackingbereichs, bleibt der Wert auch dort null, bis er sich bewegt. |
| Download der Avatar-Positivliste als JSON zur Laufzeit | Entfällt | Die Weltberechtigungen enthalten die Berechtigung HTTPS Requests, aber das aktuelle CCK-Modul bietet Skripten keine API für solche Anfragen. |

## Umsetzung in CVR WASM [#port-strategy]

Das Original umfasst drei für den Betrieb erforderliche Skripte (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) sowie zahlreiche Hilfsskripte für Benutzeroberfläche, Integrationen und Logausgaben. Die Portierung umfasst ebenfalls drei Skripte. `OpenFlight` enthält den Zustandsautomaten und verknüpft die Komponenten im selben Aufbau wie das Original. In `AvatarDetection` bleibt die öffentliche Methode `ReevaluateFlight()` der Einstiegspunkt, wobei die Positivliste im Inspector als statisches `string[]` hinterlegt wird. `SimpleHoverFlight` ersetzt `WingFlightPlusGlide` und wertet `CVRInput.Movement` sowie die Tasten `Jump` / `Sprint` aus. Es setzt die Geschwindigkeit mit `LocalPlayer.CharacterController.SetVelocity()`, wobei der Geschwindigkeitsvektor anhand von `LocalPlayer.CharacterController.GetRotation()` gedreht wird.

Die übrigen Bestandteile (`PoolController`, `PlayerInfoStore`, die Benutzeroberfläche und die Integration von `CyanPlayerObjectPool`) entfallen, weil diese Skripte die Spieler-Pools von VRChat synchronisieren und in CVR keine direkte Entsprechung haben.

## Einrichtung der Komponenten [#wiring]

1. `OpenFlight` an einem leeren Wurzelobjekt hinzufügen. Die Skalierung des Objekts im Weltkoordinatensystem muss 1 betragen.
2. `SimpleHoverFlight` an einem untergeordneten GameObject hinzufügen und dieses dem Feld `OpenFlight.wingedFlight` zuweisen.
3. `AvatarDetection` einem weiteren GameObject hinzufügen, die Komponente dem Feld `OpenFlight.avatarDetection` zuweisen, unter `flightWhitelist` die Inhalts-IDs der Avatare eintragen und das Objekt mit `OpenFlight` in das Feld Open Flight von `AvatarDetection` ziehen, da `ReevaluateFlight` ohne diese Zuweisung wirkungslos bleibt.
4. Beim Avatarwechsel `avatarDetection.ReevaluateFlight()` aufrufen. Da Skripte kein Ereignis für Avatarwechsel erhalten, den Aufruf über eine Schaltfläche, einen Timer oder `OnPlayerRespawned` auslösen.

## Test im Spiel [#test-it]

OpenFlight ist ein Weltskript und erlaubt das Fliegen nur in VR. Beim Start deutet es einen Versatz des VR-Spielbereichs von null als Desktop-Modus und wechselt in den Modus Off, sodass `ReevaluateFlight` anschließend wirkungslos bleibt. Für Build & Test im Desktop-Modus muss daher zunächst Ignore VR Check auf `OpenFlight` aktiviert werden. Anschließend wird ein Avatar angelegt, dessen Inhalts-ID in `flightWhitelist` steht, und `ReevaluateFlight` aufgerufen, etwa über eine Schaltfläche. Der Flugmodus wird aktiviert. Mit der Sprung- und der Sprinttaste bewegt sich der Spieler nach oben bzw. unten, während die Bewegungstasten die Richtung steuern. Nach dem Wechsel zu einem Avatar außerhalb der Liste und einem erneuten Aufruf von `ReevaluateFlight` wird der Flugmodus deaktiviert.

## Quellcode [#source]

Die drei Skripte der Portierung sind [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) und [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
