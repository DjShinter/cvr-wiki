---
title: OpenFlight für CVR WASM
description: Die Portierung von Mattshark89s OpenFlight aus VRChat Udon übernimmt die Logik der Flugmodi und verzichtet auf die Auftriebsberechnung anhand der Handgeschwindigkeit.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight erkennt Flügelschläge anhand von Änderungen der Handposition und gibt dem Spieler bei jedem erkannten Flügelschlag einen Impuls nach oben, dessen Stärke proportional zur Handgeschwindigkeit ist. Da CVR WASM Skripten keine Hand-Transforms bereitstellt, lässt sich dieses Auftriebsmodell dort nicht nachbilden. Die Portierung behält die Logik bei, die festlegt, wer wann fliegen darf. Dazu zählen der Zustandsautomat `FlightMode`, der Abgleich mit einer Avatar-Positivliste und die Methoden `CanFly` / `CannotFly`. Den eigentlichen Flug übernimmt als Ersatz `SimpleHoverFlight`, das die Achsen von `CVRInput` auswertet.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Funktion | Umsetzung | Einzelheiten |
| --- | --- | --- |
| Enum `FlightMode` mit Zustandsautomat | Übernommen | Entspricht dem Original. |
| Avatar-Positivliste in `AvatarDetection` | Übernommen | Die Inhalts-ID aus `Player.GetWornAvatar().GetContentId()` ersetzt die VRChat-Avatar-ID. |
| Umschalten eines untergeordneten GameObjects über `SwitchFlight(bool)` | Übernommen | Das GameObject wird wie im Original mit `SetActive(bool)` aktiviert oder deaktiviert. |
| Auftrieb durch Flügelschläge in `WingFlightPlusGlide` | Entfällt | Die benötigte Handgeschwindigkeit ist für Skripte nicht verfügbar. |
| Flug auf den VR-Modus beschränkt | Teilweise übernommen | Ein direkter Aufruf wie `IsUserInVR()` fehlt. Als Anhaltspunkt dient der Versatz des VR-Spielbereichs. Im Desktop-Modus liefert `LocalPlayer.GetPlaySpaceOffset()` stets `Vector3.zero`, während der Versatz in VR normalerweise von null abweicht. Befindet sich der VR-Spieler genau im Mittelpunkt des Trackingbereichs, bleibt der Wert auch dort null, bis er sich bewegt. |
| Download der Avatar-Positivliste als JSON zur Laufzeit | Entfällt | Die Weltberechtigungen enthalten ein HTTP-Flag (`HttpApiAllowed`). Der Download muss bei Bedarf eigens implementiert werden. |

## Umsetzung in CVR WASM [#port-strategy]

Das Original umfasst drei für den Betrieb erforderliche Skripte (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) sowie Hilfsskripte für die Benutzeroberfläche, Integrationen und Logausgaben. In der Portierung greifen ebenfalls drei Skripte ineinander. `OpenFlight` enthält den Zustandsautomaten und verknüpft die Komponenten wie im Original. In `AvatarDetection` bleibt die öffentliche Methode `ReevaluateFlight()` der Einstiegspunkt, wobei die Positivliste im Inspector als statisches `string[]` hinterlegt wird. `SimpleHoverFlight` ersetzt `WingFlightPlusGlide` und wertet `CVRInput.Movement` sowie die Tasten `Jump` / `Sprint` aus. Es setzt die Geschwindigkeit mit `LocalPlayer.CharacterController.SetVelocity()`, wobei der Geschwindigkeitsvektor zuvor anhand von `LocalPlayer.CharacterController.GetRotation()` gedreht wird.

Die übrigen Bestandteile (`PoolController`, `PlayerInfoStore`, die Benutzeroberfläche und die Integration von `CyanPlayerObjectPool`) entfallen, weil sie die Spieler-Pools von VRChat synchronisieren und in CVR keine direkte Entsprechung haben.

## Einrichtung der Komponenten [#wiring]

1. `OpenFlight` am leeren Wurzelobjekt hinzufügen. Die Skalierung des Objekts im Weltkoordinatensystem muss 1 betragen.
2. `SimpleHoverFlight` an einem untergeordneten GameObject hinzufügen und dieses GameObject dem Feld `OpenFlight.wingedFlight` zuweisen.
3. `AvatarDetection` einem weiteren GameObject hinzufügen, die Komponente dem Feld `OpenFlight.avatarDetection` zuweisen und unter `flightWhitelist` die Inhalts-IDs der Avatare eintragen.
4. Beim Avatarwechsel `avatarDetection.ReevaluateFlight()` aufrufen. Da Skripte kein Ereignis für Avatarwechsel erhalten, den Aufruf über eine Schaltfläche, einen Timer oder `OnPlayerRespawned` auslösen.

## Quellcode [#source]

Die drei Skripte der Portierung sind [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) und [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
