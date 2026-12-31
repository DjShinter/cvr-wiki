---
title: PlayerPicker-Portierung
description: "Portierung von Reimajos PickingAvatarsUp (VRChat Udon) auf ChilloutVR WASM, bei der der gehaltene Spieler dem Greifenden per Netzwerknachrichten folgt."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

Das Original hebt einen anderen Spieler hoch, indem es den Abstand der Hand zu dessen Knochen prüft und den Ursprung des gehaltenen Spielers in jedem Frame teleportiert. Da in CVR WASM jeder Client ausschließlich seinen eigenen lokalen Spieler bewegen darf, kehrt sich der Ablauf bei der Portierung um. Beim Greifen wird eine Nachricht übermittelt, dass der andere Spieler gehalten wird. Daraufhin bewegt dessen eigenes Skript ihn auf seinem Client zum greifenden Spieler. Die Bewegung bleibt damit innerhalb der zulässigen Zugriffsgrenzen und wirkt weiterhin wie ein Hochheben.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Funktion | Portierungsstatus |
| --- | --- |
| Nächstgelegenen Spieler innerhalb eines Radius ermitteln | Ja, mit `Player.GetRemotePlayers()` und `GetViewPoint().GetPointPosition()` |
| Gehaltenen Spieler bewegen | Ja, per Nachricht. Der gehaltene Spieler bewegt sich mit `LocalPlayer.CharacterController.SetPosition()` selbst. |
| Positivliste | Ja, als kommagetrennte Liste von Benutzer-IDs |
| Abstand zwischen Hand und Knochen prüfen | Nein, die Knochen anderer Spieler sind nicht zugänglich. Als Näherung dient die Blickposition. |
| Ältere Simulation von Bodenkontakt | Entfällt, da in CVR nicht erforderlich. |
| Übermäßige Logausgaben und Ereignisauslösungen | Nicht portiert |

## Umsetzung in WASM [#port-strategy]

Die Portierung verwendet zwei Netzwerknachrichten.

| Tag | Nutzdaten | Richtung | Wirkung beim Empfänger |
| --- | --- | --- | --- |
| `MSG_HOLD` | Netzwerk-ID des Zielspielers | Greifender Spieler → Zielspieler | Der Zielspieler setzt `beingHeld = true` und beginnt, sich selbst zu bewegen. |
| `MSG_RELEASE` | Netzwerk-ID des Zielspielers | Greifender Spieler → Zielspieler | Der Zielspieler setzt `beingHeld = false` und beendet die Bewegung. |

Auf dem Client des gehaltenen Spielers bewegt `LateUpdate` den lokalen Spieler in jedem Frame zur Position des Objekts `PlayerPicker`. Dabei wird zunächst die Geschwindigkeit auf null gesetzt, gefolgt von den Aufrufen `SetPosition` und `SignalDiscontinuity`. Die Zuständigkeit für die Bewegung liegt ausschließlich bei diesem Client.

## Zuständigkeit für die Bewegung [#why-the-inversion-matters]

Im Original geht die Bewegung des gehaltenen Spielers vom greifenden Spieler aus. In CVR bewegt `LocalPlayer.CharacterController` ausschließlich den lokalen Spieler des Clients, der den Aufruf ausführt. Bei allen Mechaniken, mit denen ein Spieler die Bewegung eines anderen veranlasst, muss daher dessen eigener Client die Bewegung übernehmen. Die Seite [Netzwerk](../../networking.md) erläutert das Nachrichtenmodell im Detail.

## Einrichtung der Komponenten [#wiring]

1. `PlayerPicker` einem Weltobjekt hinzufügen, das der greifende Spieler tragen kann, etwa einem `CVR Pickup Object` mit einem `CVR Object Sync`. Da der gehaltene Spieler auf seinem eigenen Client in jedem Frame zur Position dieses Objekts bewegt wird, muss sich das Objekt auf allen Clients bewegen. Dafür sorgt der Object Sync, solange das Objekt gehalten wird.
2. Demselben Objekt ein `CVR Interactable` hinzufügen (oder einen UI-`Button` verwenden) und bei einer Aktion unter Method Call die Methode `PlayerPicker.OnGrabClicked` zuweisen, bei einer weiteren `OnReleaseClicked`, etwa mit den Triggern On Pickup Use Down und On Pickup Use Up. Broadcast Type auf Local Not Networked belassen, damit nur der Client des greifenden Spielers die Aktionen ausführt.
3. Auf der Empfängerseite sind keine weiteren Einstellungen erforderlich. Da das Weltskript auf jedem Client läuft, empfängt die Kopie von `PlayerPicker` auf dem Client des Zielspielers die Nachricht und bewegt dessen lokalen Spieler.
4. `whitelist` leer lassen, um allen Spielern das Greifen zu erlauben, oder mit kommagetrennten Benutzer-IDs befüllen. Die Positivliste wird über `GetUserId()` geprüft. Solange der Spieler die Weltberechtigung `AccessUserIdentity` nicht erteilt hat, gibt der Aufruf eine GUID zurück, die nur aus Nullen besteht. Die Berechtigung daher einmal beim Start anfordern (siehe [Weltberechtigungen](../../world-permissions.md)) oder die Positivliste leer lassen.

## Funktionstest [#test-it]

Da es sich um ein Weltskript für zwei Spieler handelt, muss die Welt hochgeladen und mit zwei Clients betreten werden. Zum Greifen wird das Objekt `PlayerPicker` in einem Abstand von höchstens `Grab Radius` (standardmäßig 1 m) zum Kopf des anderen Spielers gehalten und die Greiftaste betätigt. Maßgeblich ist der Abstand zum Objekt. Auf dem anderen Client wird der Spieler in jedem Frame zur Position des Objekts bewegt, sodass er ihm beim Tragen folgt. Beim Loslassen endet die Bewegung. Ist `whitelist` befüllt, muss sichergestellt sein, dass Spieler außerhalb der Positivliste niemanden greifen können.

## Quellcode [#source]

Das vollständige Skript steht in [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
