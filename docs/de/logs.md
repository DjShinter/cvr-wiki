---
title: "Spiellogs"
description: "Speicherort und Inhalt des Spiellogs von ChilloutVR, Zugriff aus dem Spiel und das Unity-Editor-Log für CCK-Builds."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Wenn ein Avatar als blockiert angezeigt wird, eine Welt nicht lädt oder ein Skript unerwartet reagiert, lässt sich die Ursache meist im Spiellog finden. ChilloutVR schreibt sämtliche Meldungen in das Standardlog von Unity, `Player.log`, das bei der Fehlersuche in der Regel zuerst angefordert wird.

## Speicherort des Spiellogs [#where-the-log-is]

Das Spiel legt `Player.log` im Unity-Ordner für dauerhaft gespeicherte Daten ab, bei ChilloutVR also in `ChilloutVR\ChilloutVR` unter `AppData\LocalLow`.

| System | Ordner |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` relativ zum Verzeichnis der Steam-Bibliothek mit der Spielinstallation |

Der Pfad `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` lässt sich unter Windows direkt in die Adressleiste des Explorers oder in den Dialog „Ausführen“ (Win+R) einfügen.

Bei jedem Spielstart legt ChilloutVR eine neue Datei `Player.log` an und benennt die bisherige in `Player-prev.log` um. Das Log sollte deshalb vor einem Neustart gesichert werden. Nach einem Neustart ist die gesuchte Sitzung noch in `Player-prev.log` enthalten, nach dem zweiten ist sie verloren.

## Zugriff über das Spiel [#opening-it-from-the-game]

Die Schaltfläche „Open Logs Folder“ befindet sich im Hauptmenü unter Settings > Support. Unter Windows öffnet sie den Explorer und markiert dort `Player.log`. Solange die Datei noch nicht existiert, wird nur der Ordner geöffnet. Unter Proton startet die Schaltfläche den Explorer von Wine, sodass sich der Ordner über den Pfad aus der Tabelle im Dateimanager der Desktopumgebung schneller öffnen lässt.

## Einträge im Spiellog [#what-is-in-it]

In den ersten Zeilen verzeichnet das Spiellog die Spielversion, den Steam-Branch und die Build-ID sowie die beim Start verwendeten Datenpfade. Diese Angaben sollten in einer Fehlermeldung enthalten sein, da sich das Spiel im öffentlichen Branch oft anders verhält als in Branches, die eigens ausgewählt werden, etwa public-nightly.

Die vom Spiel selbst geschriebenen Logzeilen enthalten einen Zeitstempel und den Namen der ausgebenden Methode, etwa `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Auf Meldungen direkt aus Unity, die keinen Zeitstempel tragen, folgen häufig einige Zeilen mit einem Stacktrace. Ausnahmen und Fehler sind der erste Anhaltspunkt bei der Fehlersuche und lassen sich über `Exception` oder `Error` schnell finden.

Mit den folgenden Suchbegriffen lässt sich das Log gezielt nach bestimmten Meldungen durchsuchen.

| Suchbegriff | Bedeutung |
| --- | --- |
| `[AssetFilter]` | Prüfung von Inhalten beim Laden. Die Einträge zeigen den Beginn der Filterung eines Avatars, eines Props oder einer Welt (`AF0000`), ihre Dauer (`AF0002`), Komponenten, die der Filter nicht entfernen konnte (`AF0004`), und ältere Inhalte, für die das Spiel versucht, die Shader wiederherzustellen (`AF0010`). |
| `[Lua]` | Ausgaben und Fehler von Lua-Skripten, gefolgt vom Pfad des Objekts, an dem das Skript hängt, und vom Namen des Skripts. |
| `threw` | Ausnahme, die eine WASM-Hostfunktion in einem Skript ausgelöst hat. Die Bedeutung solcher Meldungen ist unter [Compilerfehler und Debugging](/wasm/errors-and-debugging/) erläutert. |

Die Ausgaben von `Debug.Log`, `Debug.LogWarning` und `Debug.LogError` in WASM-Skripten stehen in derselben Datei wie die Ausgaben von `print` in Lua-Skripten. Da WASM-Ausgaben keine eigene Kennzeichnung erhalten, empfiehlt sich am Anfang der Meldung eine gut auffindbare Kennung wie `[Door]`.

## Weitergabe eines Logs [#sharing-a-log]

Das Log enthält reinen Text und lässt sich daher in jedem Texteditor öffnen und unverändert an eine Fehlermeldung oder einen Supportbeitrag anhängen. Vor der Veröffentlichung sollte der Inhalt kurz geprüft werden, da das Log den Benutzernamen, die IDs der geladenen Welten und sonstigen Inhalte sowie Pfade zum Windows-Benutzerordner enthalten kann.

## Unity-Editor-Log für CCK-Builds [#the-unity-editor-log-cck-builds]

Probleme beim Erstellen eines Builds oder beim Upload mit dem CCK werden im Unity-Fenster Console gemeldet und zusätzlich im Editor-Log erfasst. In `Player.log` stehen diese Einträge nicht.

| System | Editor-Log |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Wie beim Spiellog wird das Log der vorherigen Sitzung im selben Ordner aufbewahrt, hier unter dem Namen `Editor-prev.log`. Das Editor-Log enthält außerdem Einzelheiten zu Editor-Abstürzen, die in der Console nicht mehr angezeigt werden.

## Verwandte Themen [#related]

Lösungen für häufige Probleme mit Proton sind unter [ChilloutVR unter Linux](/linux/) beschrieben. Für Probleme mit WASM-Skripten erläutert [Compilerfehler und Debugging](/wasm/errors-and-debugging/) die Fehlersuche vom Build bis zur Ausführung im Spiel. Das Skripting mit Lua ist im [Lua-Bereich](/lua/) dokumentiert.
