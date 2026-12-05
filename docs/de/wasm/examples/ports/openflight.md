---
title: OpenFlight-Portierung
description: Mattshark89s OpenFlight aus VRChat Udon für CVR WASM. Die Portierung übernimmt die Logik der Flugmodi. Der Auftrieb aus der Geschwindigkeit der Hände entfällt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

In OpenFlight entsteht Auftrieb durch Änderungen der Handposition. Das Skript erkennt einen Flügelschlag und gibt dem Spieler einen Impuls nach oben, der proportional zur Geschwindigkeit der Hände ist. CVR WASM stellt Skripten keine Hand-Transforms bereit. Dieses Modell für Flügelschläge lässt sich deshalb nicht nachbilden. Die Portierung übernimmt die Logik, die festlegt, wer wann fliegen darf. Dazu gehören der Zustandsautomat `FlightMode`, die Prüfung gegen eine Avatar-Positivliste und die Methoden `CanFly` / `CannotFly`. Das Fliegen übernimmt als Ersatz `SimpleHoverFlight` über die Achsen von `CVRInput`.

## Welche Funktionen sich übertragen lassen

| Teil | Übertragbar? | Hinweise |
| --- | --- | --- |
| Enum `FlightMode` und Zustandsautomat | Ja | Unverändert |
| Positivliste in `AvatarDetection` | Ja | Verwendet `Player.GetWornAvatar().GetContentId()` anstelle der Avatar-ID aus VRChat. |
| Kindobjekt über `SwitchFlight(bool)` umschalten | Ja | Verwendet ebenfalls `SetActive(bool)`. |
| Auftrieb durch Flügelschläge in `WingFlightPlusGlide` | Nein | Benötigt die Geschwindigkeit der Hände, die Skripten nicht zur Verfügung steht. |
| Fliegen nur in VR | Teilweise | Einen direkten Aufruf wie `IsUserInVR()` gibt es nicht. Im Desktop-Modus liefert `LocalPlayer.GetPlaySpaceOffset()` immer `Vector3.zero`. In VR ist der Versatz des VR-Spielbereichs normalerweise ungleich null. Daran kannst du den Modus abschätzen. Steht ein VR-Spieler genau im Tracking-Mittelpunkt, ist der Wert ebenfalls null, bis er sich bewegt. |
| Avatar-Positivliste zur Laufzeit als JSON herunterladen | Nein | Die Weltberechtigungen enthalten ein HTTP-Flag (`HttpApiAllowed`). Den Download musst du selbst umsetzen. |

## Umsetzung in WASM

Für die Kernfunktion bringt das Original drei Laufzeitskripte mit (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), dazu Hilfsskripte für UI, Integration und Logausgaben. Die Portierung besteht ebenfalls aus drei Skripten. `OpenFlight` enthält den Zustandsautomaten und verbindet die Komponenten wie im Original. `AvatarDetection` behält die öffentliche Methode `ReevaluateFlight()` als Einstiegspunkt. Die Positivliste legst du im Inspector als statisches `string[]` fest. `SimpleHoverFlight` ersetzt `WingFlightPlusGlide`. Es liest `CVRInput.Movement` und die Tasten `Jump` / `Sprint`. Es setzt die Geschwindigkeit mit `LocalPlayer.CharacterController.SetVelocity()`. Den Vektor dreht es zuvor anhand von `LocalPlayer.CharacterController.GetRotation()`.

Die übrigen Teile entfallen (`PoolController`, `PlayerInfoStore`, die UI und die Integration von `CyanPlayerObjectPool`). Diese Skripte synchronisieren die Spieler-Pools von VRChat und haben in CVR keine direkte Entsprechung.

## Komponenten verbinden

1. Füge `OpenFlight` einem leeren Wurzelobjekt hinzu. Die Skalierung im Weltkoordinatensystem muss 1 sein.
2. Füge `SimpleHoverFlight` einem untergeordneten GameObject hinzu und weise dieses Kindobjekt `OpenFlight.wingedFlight` zu.
3. Füge `AvatarDetection` einem weiteren GameObject hinzu, weise die Komponente `OpenFlight.avatarDetection` zu und fülle `flightWhitelist` mit den Inhalts-IDs der Avatare.
4. Rufe `avatarDetection.ReevaluateFlight()` auf, wenn der Spieler den Avatar wechselt. Skripte erhalten kein Ereignis beim Avatarwechsel. Löse den Aufruf daher über einen Button, einen Timer oder `OnPlayerRespawned` aus.

## Quellcode

Die Portierung besteht aus [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) und [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
