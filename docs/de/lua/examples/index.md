---
title: "Lua-Beispielskripte"
description: "Vollständige Lua-Beispielskripte für ChilloutVR mit Angabe des Inhaltstyps sowie Hinweisen zur Einrichtung und zum Testen."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Jedes Beispiel enthält ein vollständiges Skript für ein `CVR Lua ClientBehaviour` und beschreibt die erforderliche Einrichtung sowie das erwartete Verhalten beim Test. Die Beispiele sind für bestimmte Inhaltstypen geschrieben, da die Zugriffsmöglichkeiten eines Skripts davon abhängen, ob es sich auf einem Avatar, einem Prop oder in einer Welt befindet (siehe [Kontext und Berechtigungen](/lua/api/context-and-permissions/)). Vor der Verwendung in einem anderen Inhaltstyp sollten daher die Hinweise auf der jeweiligen Seite berücksichtigt werden.

| Beispiel | Inhaltstyp | Funktion |
|---------|---------|--------------|
| [Wirbelwürfel](/lua/examples/funny-cube/) | Prop | Dreht ein Prop um eine zufällige Achse und verändert seine Position. |
| [Deaktivierung eines GameObjects in der Heimatinstanz](/lua/examples/instances-disable-go-in-home/) | Beliebig | Blendet ein Objekt aus, solange sich der Spieler in der Heimatinstanz befindet. |
| [Teleportation aus dem Wasser](/lua/examples/player-teleport-away-from-water/) | Welt | Teleportiert den Spieler, sobald er vollständig unter Wasser ist. |
| [Aufwärtsschub per Daumengeste](/lua/examples/player-thumbs-up-launch/) | Welt | Schleudert den Spieler nach oben, sobald beide Hände die Geste „Daumen hoch“ ausführen. |
| [Raycast ab der Blickposition](/lua/examples/viewpoint-raycast/) | Avatar | Führt einen Raycast ab der Blickposition des Avatarträgers aus. |
| [Spielerprofil und Avatarbild](/lua/examples/player-profile-picture/) | Beliebig | Zeigt das eigene Profil- und Avatarbild auf zwei Flächen an. |
| [Dauerhafte Speicherung](/lua/examples/persistence/) | Welt | Speichert Einstellungen und Fortschritt auf dem Rechner des Spielers und lädt sie von dort. |
| [Mesh-Erstellung zur Laufzeit (Wackelwürfel)](/lua/examples/runtime-mesh-gen/) | Welt | Erstellt und animiert ein Mesh per Code. |
| [Benutzerdefinierte Ereignisse für Skripte](/lua/examples/sending-events-to-a-script/) | Beliebig | Ruft eine Funktion in einem anderen Skript auf. |

Zum Testen wird der Inhalt mit dem CCK hochgeladen und im Spiel auf dem Branch public-scripting oder public-nightly geladen. Die Ausgaben von `print` und Fehler des Skripts erscheinen in der Lua-Konsole des Main Menu und in `Player.log`. Ein durch einen Fehler beendetes Skript bleibt angehalten, bis das Prop erneut gespawnt, der Avatar neu geladen oder die Welt erneut betreten wird.
