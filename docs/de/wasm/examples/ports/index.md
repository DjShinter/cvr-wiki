---
title: UdonSharp-Portierungen
description: Fünf auf CVR WASM portierte UdonSharp-Pakete aus der VRChat-Community mit Quellcode und Erläuterungen zu übernommenen Funktionen und nötigen Anpassungen.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Diese Übersicht versammelt fünf UdonSharp-Pakete aus der VRChat-Community, die auf CVR WASM portiert wurden. Zu jedem Paket gehören der Quellcode und Hinweise dazu, welche Funktionen sich übernehmen ließen und wo Anpassungen nötig waren. Beim Umstieg von UdonSharp empfiehlt sich zuerst der [API-Vergleich zwischen UdonSharp und CVR WASM](/wasm/udonsharp-mapping/). An den Portierungen lässt sich anschließend nachvollziehen, wie die APIs in der Praxis eingesetzt werden.

## Kurze Codebeispiele [#snippets]

Für die Übertragung einzelner Techniken stellt die Seite [Portierte UdonSharp-Codebeispiele](/wasm/examples/ports/snippets/) sechs kurze Ausschnitte aus der VRChat-Dokumentation ihren Entsprechungen für CVR WASM gegenüber. Die Beispiele zeigen unter anderem einen rotierenden Würfel, die Teleportation und Abfrage von Spielern sowie die Kommunikation zwischen Behaviours.

## Paketübersicht [#the-packages]

| Paket | Hauptfunktion | Umfang der Portierung |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Automatische Anpassung der Sitzhöhe an den Avatar | Teilweise übernommen. Die Station entfällt, und der Sitzversatz wird anhand der Avatargröße berechnet. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Fliegen mit Flügeln und Erkennung von Flügelschlägen | Nur die Grundfunktion, da Flügelschläge Hand-Tracking voraussetzen. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klettern durch Festhalten an Wänden | Teilweise übernommen, mit der Blickposition als Ersatz für den Hand-Transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Aufheben und Bewegen anderer Spieler | In CVR über explizit gesendete Netzwerknachrichten umgesetzt. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat in der Welt mit Tastatureingabe | Nur der Controller. Die Bildschirmtastatur bleibt eine eigene Implementierungsaufgabe. |

## Paketübergreifende Einschränkungen [#what-doesnt-translate-regardless-of-package]

Einige Udon-Funktionen haben in CVR WASM keine direkte Entsprechung. Bei Paketen, die darauf aufbauen, reicht es deshalb nicht, Bezeichner zu suchen und zu ersetzen. Die betroffenen Funktionen müssen angepasst werden.

| Udon-Funktion | Umsetzung in CVR WASM |
| --- | --- |
| VRChat-Stationen | In WASM gibt es keine Stations-API. Für Sitzplätze lässt sich die CCK-Komponente `CVRSeat` mit ihren UnityEvents `onEnterSeat` / `onExitSeat` verwenden. |
| Hand-Transforms und Trackingdaten | Da es für `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` keine Entsprechung gibt, kann die Blickposition am Kopf aus `Player.GetViewPoint()` als Ersatz dienen. Alternativ lässt sich die Bewegung über die Achsen von `CVRInput` steuern. |
| Knochenpositionen | Für `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` gibt es keine Entsprechung. Als Ersatz lässt sich der einzelne Größenwert aus `Player.GetCurrentHeight()` verwenden. Andernfalls entfällt die Funktion. |
| `UdonSynced`-Felder | In WASM muss das Skript jede Synchronisierung selbst auslösen. Dazu verwendet es `Networking.SendMessage` und `Networking.OnReceiveMessage` sowie `BufferWriter` / `BufferReader` zum Schreiben und Lesen der Nutzdaten. |
| `OnDeserialization` / `RequestSerialization` | Da es keine Entsprechung gibt, wird der Zustand bei jeder Änderung erneut an alle gesendet. |
| Hilfsfunktionen für Downloads in VRChat | Die CVR-Weltberechtigungen enthalten ein HTTP-Flag (`HttpApiAllowed` mit `HttpAllowedDomains`), das der Spieler freigeben muss. Eine eigene Komponente zum Herunterladen von Zeichenketten oder Bildern gibt es nicht. |

Der API-Vergleich enthält die vollständige Gegenüberstellung.

## Einbindung der Portierungen [#running-the-ports]

Die Quelldateien aller Portierungen liegen unter `/assets/examples/ports/<package>/`. Zur Einbindung werden die benötigten `.cs`-Dateien in den Ordner `Assets/` des CVR-WASM-Projekts in Unity kopiert. Anschließend werden die GameObjects den Feldern zugewiesen, die auf der Seite des jeweiligen Pakets beschrieben sind.
