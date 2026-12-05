---
title: UdonSharp-Portierungen
description: Fünf UdonSharp-Pakete aus der VRChat-Community für CVR WASM, mit Hinweisen dazu, was sich übernehmen ließ und was angepasst werden musste.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Diese fünf UdonSharp-Pakete aus der VRChat-Community wurden auf CVR WASM portiert. Zu jedem Paket findest du den Quellcode und erfährst, welche Funktionen sich übernehmen ließen und welche angepasst werden mussten. Wenn du von UdonSharp kommst, lies zuerst den [API-Vergleich zwischen UdonSharp und CVR WASM](/wasm/udonsharp-mapping/). Auf diesen Seiten siehst du dann, wie du die APIs in der Praxis einsetzt.

## Kurze Codebeispiele

Unter [Portierte UdonSharp-Codebeispiele](/wasm/examples/ports/snippets/) findest du sechs kurze Ausschnitte aus der VRChat-Dokumentation neben ihren Entsprechungen für CVR WASM. Die Beispiele zeigen unter anderem, wie du einen Würfel drehst, Spieler teleportierst, Spieler abfragst und Daten zwischen Behaviours austauschst.

## Die Pakete

| Paket | Hauptfunktion | Wie gut übertragbar? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stuhl, der sich an den Avatar anpasst | Teilweise. Die Station entfällt, und die Avatargröße ersetzt die Berechnung anhand der Knochen. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Fliegen mit Flügeln und Erkennung von Flügelschlägen | Nur die Grundfunktion. Für Flügelschläge wäre Handtracking nötig. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Wände durch Greifen hochklettern | Teilweise. Die Blickposition dient als Ersatz für den Hand-Transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Andere Spieler aufheben und bewegen | Angepasst. In CVR läuft das über explizite Netzwerknachrichten. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat in der Welt mit Tastatur | Nur der Controller. Die Tastatur-UI baust du selbst. |

## Grenzen, die für alle Pakete gelten

Für manche Udon-Funktionen gibt es in CVR WASM keine direkte Entsprechung. Pakete, die darauf aufbauen, musst du an diesen Stellen umbauen.

| Udon-Funktion | Umsetzung in CVR WASM |
| --- | --- |
| VRChat-Stationen | Verwende die CCK-Komponente `CVRSeat` mit ihren UnityEvents `onEnterSeat` / `onExitSeat`. WASM hat keine API für Stationen. |
| Hand-Transforms und Trackingdaten | Für `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` gibt es keine Entsprechung. Nutze die Blickposition am Kopf aus `Player.GetViewPoint()` oder steuere die Bewegung über die Achsen von `CVRInput`. |
| Knochenpositionen | Für `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` gibt es keine Entsprechung. Nutze den Größenwert aus `Player.GetCurrentHeight()` oder lass die Funktion weg. |
| `UdonSynced`-Felder | In WASM musst du jede Synchronisierung selbst auslösen. Verwende `Networking.SendMessage` und `Networking.OnReceiveMessage` und packe und lies die Nutzdaten mit `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Es gibt keine Entsprechung. Sende den Zustand bei jeder Änderung erneut an alle. |
| Download-Hilfsfunktionen aus VRChat | Die CVR-Weltberechtigungen haben ein HTTP-Flag (`HttpApiAllowed` mit `HttpAllowedDomains`), dem der Spieler zustimmen muss. Eine Komponente zum Herunterladen von Texten oder Bildern gibt es nicht. |

Die vollständige Tabelle findest du auf der Seite zum API-Vergleich.

## Portierungen verwenden

Die Quelldateien der Portierungen findest du unter `/assets/examples/ports/<package>/`. Kopiere die benötigten `.cs`-Dateien in den Ordner `Assets/` deines CVR-WASM-Projekts in Unity und weise die GameObjects in den Feldern zu, die auf der Seite des jeweiligen Pakets beschrieben sind.
