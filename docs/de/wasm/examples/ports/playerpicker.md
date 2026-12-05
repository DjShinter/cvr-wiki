---
title: PlayerPicker-Portierung
description: Reimajos PickingAvatarsUp aus VRChat Udon für CVR WASM. Der gehaltene Spieler folgt dem anderen Spieler anhand von Netzwerknachrichten und bewegt sich dabei auf seinem eigenen Client.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Im Original kannst du einen anderen Spieler greifen, wenn deine Hand nah genug an seinen Avatar-Knochen ist. Solange du ihn hältst, teleportiert das Skript seinen Ursprung in jedem Frame. In CVR WASM kann jeder Client nur seinen eigenen lokalen Spieler bewegen. Deshalb sendet der Spieler, der zugreift, eine Nachricht an alle. Auf dem Client des gehaltenen Spielers bewegt dessen eigenes Skript ihn dann zum anderen Spieler. So bleiben die Zugriffsgrenzen gewahrt, und im Spiel sieht es weiterhin so aus, als würde der Spieler hochgehoben.

## Welche Funktionen sich übertragen lassen

| Funktion | Übertragbar? |
| --- | --- |
| Nächsten Spieler innerhalb eines Radius finden | Ja, mit `Player.GetRemotePlayers()` und `GetViewPoint().GetPointPosition()` |
| Gehaltenen Spieler bewegen | Ja, per Nachricht. Der gehaltene Spieler bewegt sich mit `LocalPlayer.CharacterController.SetPosition()` selbst. |
| Positivliste | Ja, als kommagetrennte Liste von Benutzer-IDs |
| Abstand zwischen Hand und Knochen prüfen | Nein. Die Knochen anderer Spieler sind für Skripte unzugänglich. Als Annäherung dient die Blickposition. |
| Alte Logik für künstlichen Bodenkontakt | Entfällt, weil sie in CVR überflüssig ist. |
| Häufige Logausgaben und Ereignisse | Entfallen. |

## Umsetzung in WASM

Die Portierung verwendet zwei Netzwerknachrichten.

| Tag | Nutzdaten | Richtung | Wirkung beim Empfänger |
| --- | --- | --- | --- |
| `MSG_HOLD` | Netzwerk-ID des Ziels | Greifender Spieler → Ziel | Das Ziel setzt `beingHeld = true` und bewegt sich ab jetzt selbst. |
| `MSG_RELEASE` | Netzwerk-ID des Ziels | Greifender Spieler → Ziel | Das Ziel setzt `beingHeld = false` und beendet diese Bewegung. |

Auf dem Client des gehaltenen Spielers bewegt `LateUpdate` den lokalen Spieler in jedem Frame zum Transform des greifenden Spielers. Das Skript setzt erst die Geschwindigkeit auf null und ruft dann `SetPosition` und `SignalDiscontinuity` auf. Die Zuständigkeit für die Bewegung bleibt damit beim Client des gehaltenen Spielers.

## Warum der gehaltene Spieler sich selbst bewegt

Im Original steuert der greifende Spieler die Bewegung des gehaltenen Spielers. In CVR bewegt `LocalPlayer.CharacterController` immer den Spieler auf dem Client, der den Aufruf ausführt. Wenn ein Spieler einen anderen bewegen soll, muss die Bewegung daher immer auf dem Client des betroffenen Spielers laufen. Unter [Netzwerk](../../networking.md) findest du das Nachrichtenmodell im Detail.

## Komponenten verbinden

1. Füge `PlayerPicker` einem Triggerbereich zum Greifen oder dem Wurzelobjekt eines Props hinzu, das du in der Hand hältst.
2. Verbinde einen CCK-Button oder einen Triggerbereich mit `OnGrabClicked()` und `OnReleaseClicked()`.
3. Auf der Empfängerseite brauchst du nichts einzurichten. Das Weltskript läuft auf jedem Client. Die Kopie von `PlayerPicker` auf dem Client des gehaltenen Spielers empfängt die Nachricht und bewegt den eigenen Spieler.
4. Lass `whitelist` leer, wenn alle zugreifen dürfen, oder trage eine kommagetrennte Liste von Benutzer-IDs ein. Die Prüfung ruft `GetUserId()` auf. Ohne die Weltberechtigung `AccessUserIdentity` liefert der Aufruf eine GUID, die nur aus Nullen besteht. Fordere die Berechtigung einmal beim Start an (siehe [Weltberechtigungen](../../world-permissions.md)) oder lass die Positivliste leer.

## Quellcode

Das vollständige Skript findest du in [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
