---
title: UdonSharp-Portierungen
description: Fünf auf CVR WASM portierte UdonSharp-Pakete aus der VRChat-Community mit Erläuterungen zu übernommenen Funktionen und nötigen Anpassungen.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Diese fünf UdonSharp-Pakete aus der VRChat-Community wurden auf CVR WASM portiert. Zu jedem Paket gehören der Quellcode und Hinweise dazu, welche Funktionen sich übernehmen ließen und wo Anpassungen nötig waren. Beim Umstieg von UdonSharp empfiehlt sich zuerst der [API-Vergleich zwischen UdonSharp und CVR WASM](/wasm/udonsharp-mapping/). An den Portierungen lässt sich anschließend nachvollziehen, wie die jeweiligen Techniken in der Praxis eingesetzt werden.

## Kurze Codebeispiele [#snippets]

Für die Übertragung einzelner Techniken stellt die Seite [Portierte UdonSharp-Codebeispiele](/wasm/examples/ports/snippets/) sechs kurze Ausschnitte aus der VRChat-Dokumentation ihren Entsprechungen für CVR WASM gegenüber. Die Beispiele behandeln unter anderem einen rotierenden Würfel, Teleportation, die Abfrage von Spielern und die Kommunikation zwischen Behaviours.

## Paketübersicht [#the-packages]

| Paket | Hauptfunktion | Umfang der Portierung |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Automatische Anpassung des Sitzes an den Avatar | Teilweise übernommen. Die Station entfällt, und statt Knochenpositionen dient die Avatargröße als Grundlage der Berechnung. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Fliegen mit Flügeln und Erkennung von Flügelschlägen | Nur die Grundfunktion, da der Flug mit Flügelschlägen Hand-Tracking voraussetzt. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klettern durch Festhalten an Wänden | Teilweise übernommen, mit der Blickposition als Ersatz für den Hand-Transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Aufheben und Bewegen anderer Spieler | In CVR über explizit gesendete Nachrichten umgesetzt. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat in der Welt mit Tastatureingabe | Nur der Controller. Die Benutzeroberfläche der Tastatur bleibt eine eigene Implementierungsaufgabe. |

## Paketübergreifende Einschränkungen [#what-doesnt-translate-regardless-of-package]

Einige Udon-Konzepte haben in CVR WASM keine direkte Entsprechung. Bei Paketen, die darauf aufbauen, sind funktionale Anpassungen über das bloße Suchen und Ersetzen von Bezeichnern hinaus erforderlich.

| Udon-Konzept | Umsetzung in CVR WASM |
| --- | --- |
| VRChat-Stationen | WASM hat keine Stations-API. Ein CVR Interactable mit der Aktion Sit At Position wird hinzugefügt, dessen Ereignisse On Enter Seat und On Exit Seat mit `[ExternallyVisible]`-Methoden des Skripts verbunden werden. |
| Hand-Transforms und Trackingdaten | Für `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` gibt es keine Entsprechung. Als Ersatz lässt sich die Blickposition am Kopf aus `Player.GetViewPoint()` verwenden oder die Bewegung über die Achsen von `CVRInput` steuern. |
| Knochenpositionen | Für `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` gibt es keine Entsprechung. Als Ersatz dient der einzelne Größenwert aus `Player.GetCurrentHeight()`. Andernfalls entfällt die Funktion. |
| `UdonSynced`-Felder | In WASM muss das Skript jede Synchronisierung selbst auslösen. Als Ersatz dienen `Networking.SendMessage` und `Networking.OnReceiveMessage`, wobei die Nutzdaten mit `BufferWriter` / `BufferReader` verarbeitet werden. |
| `OnDeserialization` / `RequestSerialization` | Keine Entsprechung. Bei einer Zustandsänderung wird der Zustand erneut an alle gesendet. |
| Hilfsfunktionen für Downloads in VRChat | Funktionen zum Herunterladen von Zeichenketten oder Bildern fehlen. Die Weltberechtigungen enthalten die Berechtigung HTTPS Requests (`HttpApiAllowed` mit `HttpAllowedDomains`), aber das aktuelle CCK-Modul bietet Skripten keine API für solche Anfragen. |

Der API-Vergleich enthält die vollständige Gegenüberstellung.

## Einbindung der Portierungen [#running-the-ports]

Die Quelldateien aller Portierungen liegen unter `/assets/examples/ports/<package>/`. Die Skripte des jeweiligen Pakets werden in den Ordner `Assets/` des Unity-Projekts kopiert und die auf der Paketseite beschriebenen Felder belegt. Alle fünf Portierungen sind für Welten vorgesehen.

Build & Test im CCK-Builder lädt die Welt auf dem eigenen Client, was für OpenFlight und HnFClimbing ausreicht. AAChair, PlayerPicker und UdonChat tauschen Nachrichten zwischen Spielern aus. Für deren Test muss die Welt hochgeladen und mit einem zweiten Client in derselben Instanz geprüft werden (ein weiterer Spieler oder ein zweites Konto). Auf jeder Paketseite sind die zu prüfenden Funktionen beschrieben.
