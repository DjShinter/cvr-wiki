---
title: PlayerPicker-Portierung
description: In der Portierung von Reimajos PickingAvatarsUp aus VRChat Udon für CVR WASM folgt der gehaltene Spieler dem greifenden Spieler, indem sein eigener Client auf Netzwerknachrichten reagiert.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Um einen anderen Spieler zu greifen, prüft das Original den Abstand zwischen der Hand und den Knochen des anderen Avatars. Sobald der Spieler gegriffen wurde, teleportiert das Skript dessen Ursprung in jedem Frame. In CVR WASM darf jeder Client nur seinen lokalen Spieler bewegen. Deshalb meldet der greifende Spieler in der Portierung per Broadcast, dass er einen anderen Spieler hält. Das Skript auf dem Client des gehaltenen Spielers bewegt ihn daraufhin zum greifenden Spieler. So bleibt die Bewegung innerhalb der Zugriffsgrenzen und sieht im Spiel weiterhin wie ein Hochheben aus.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Funktion | Portierungsstatus |
| --- | --- |
| Suche nach dem nächstgelegenen Spieler innerhalb des Radius | Ja, mit `Player.GetRemotePlayers()` und `GetViewPoint().GetPointPosition()` |
| Bewegung des gehaltenen Spielers | Ja, per Nachricht. Der Client des gehaltenen Spielers führt die Bewegung mit `LocalPlayer.CharacterController.SetPosition()` selbst aus. |
| Positivliste | Ja, als kommagetrennte Liste von Benutzer-IDs |
| Abstandsprüfung zwischen Hand und Knochen | Nein. Da die Knochen anderer Spieler für Skripte nicht zugänglich sind, dient die Blickposition als Näherung. |
| Ältere Logik zur Simulation von Bodenkontakt | Entfällt, da sie in CVR nicht benötigt wird. |
| Übermäßige Logausgaben und Ereignisauslösungen | Nicht portiert |

## Umsetzung in WASM [#port-strategy]

Für das Greifen und Loslassen verwendet die Portierung je eine Netzwerknachricht.

| Tag | Nutzdaten | Richtung | Wirkung beim Empfänger |
| --- | --- | --- | --- |
| `MSG_HOLD` | Netzwerk-ID des gehaltenen Spielers | Greifender Spieler → gehaltener Spieler | Der empfangende Client setzt `beingHeld = true` und übernimmt die Bewegung seines lokalen Spielers. |
| `MSG_RELEASE` | Netzwerk-ID des gehaltenen Spielers | Greifender Spieler → gehaltener Spieler | Der empfangende Client setzt `beingHeld = false` und beendet die Bewegung seines lokalen Spielers. |

Auf dem Client des gehaltenen Spielers führt `LateUpdate` die Bewegung in jedem Frame aus. Das Skript setzt zuerst die Geschwindigkeit auf null und bewegt den lokalen Spieler anschließend mit `SetPosition` zum Transform des greifenden Spielers. Darauf folgt der Aufruf von `SignalDiscontinuity`. Die Zuständigkeit für die Bewegung bleibt vollständig bei diesem Client.

## Zuständigkeit für die Bewegung [#why-the-inversion-matters]

Im Original geht die Bewegung vom greifenden Spieler aus. In CVR bewegt `LocalPlayer.CharacterController` jedoch ausschließlich den lokalen Spieler des Clients, der den Aufruf ausführt. Soll ein Spieler die Bewegung eines anderen veranlassen, muss dessen eigener Client sie daher nach demselben Prinzip ausführen. Das Kapitel [Netzwerk](../../networking.md) beschreibt das Nachrichtenmodell im Detail.

## Einrichtung der Komponenten [#wiring]

1. `PlayerPicker` einem Triggerbereich zum Greifen oder dem Wurzelobjekt eines Props hinzufügen, das in der Hand gehalten wird.
2. Eine CCK-Schaltfläche oder einen Triggerbereich mit `OnGrabClicked()` und `OnReleaseClicked()` verbinden.
3. Auf der Empfängerseite keine weiteren Komponenten einrichten. Da das Weltskript auf jedem Client läuft, empfängt die lokale Kopie von `PlayerPicker` die Nachricht auf dem Client des gehaltenen Spielers und führt dort die Bewegung aus.
4. `whitelist` leer lassen, wenn alle Spieler die Greiffunktion nutzen dürfen, oder eine kommagetrennte Liste von Benutzer-IDs eintragen. Die Prüfung erfolgt über `GetUserId()`. Solange der Spieler die Weltberechtigung `AccessUserIdentity` nicht erteilt hat, liefert der Aufruf eine GUID, die nur aus Nullen besteht. Die Berechtigung daher einmal beim Start anfordern (siehe [Weltberechtigungen](../../world-permissions.md)) oder die Positivliste leer lassen.

## Quellcode [#source]

Das vollständige Skript steht in der Datei [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
