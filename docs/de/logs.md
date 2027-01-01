---
title: "Spiellogs"
description: "Speicherort der Logdatei (Player.log) von ChilloutVR, Zugriff aus dem Spiel, Inhalt des Spiellogs und das Unity-Editor-Log für CCK-Builds."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Wenn ein Avatar als blockiert erscheint, eine Welt nicht lädt oder ein Skript unerwartetes Verhalten zeigt, findet sich die Ursache meist im Spiellog. ChilloutVR protokolliert sämtliche Meldungen im Standardlog von Unity, `Player.log`. Bei Supportanfragen wird dieses Log in der Regel zuerst benötigt.

## Speicherort des Spiellogs [#where-the-log-is]

Das Spiel speichert `Player.log` im Unity-Verzeichnis für dauerhaft gespeicherte Daten. Bei ChilloutVR ist das der Ordner `ChilloutVR\ChilloutVR` unter `AppData\LocalLow`.

| System | Ordner |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` innerhalb der Steam-Bibliothek, in der das Spiel installiert ist |

Unter Windows lässt sich `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkt in die Adressleiste des Explorers oder den Dialog „Ausführen“ (Win+R) einfügen.

Bei jedem Spielstart entsteht eine neue Datei `Player.log`, während die bisherige Datei in `Player-prev.log` umbenannt wird. Das Log muss daher vor dem nächsten Spielstart gesichert werden. Nach einem Neustart steht die betreffende Sitzung noch in `Player-prev.log` zur Verfügung, nach einem zweiten Neustart geht sie verloren.

## Zugriff über das Spiel [#opening-it-from-the-game]

Im Hauptmenü unter Settings in der Kategorie Support befindet sich die Schaltfläche „Open Logs Folder“. Unter Windows öffnet sie den Explorer und markiert direkt `Player.log`. Existiert die Datei noch nicht, wird nur der Ordner geöffnet. Unter Proton startet die Schaltfläche den Explorer von Wine, sodass der Ordner über den angegebenen Pfad im Dateimanager der Desktopumgebung schneller erreichbar ist.

## Einträge im Spiellog [#what-is-in-it]

Die ersten Logzeilen enthalten die Spielversion, den aktiven Steam-Branch, die Build-ID und die beim Start verwendeten Datenpfade. Diese Angaben gehören in eine Fehlermeldung, da das Verhalten im Branch public häufig von dem in optionalen Branches wie public-nightly abweicht.

Die vom Spiel selbst protokollierten Meldungen tragen einen Zeitstempel und den Namen der ausgebenden Methode, etwa `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Meldungen direkt aus Unity enthalten keinen Zeitstempel und werden häufig von mehreren Zeilen eines Stacktraces begleitet. Bei der Fehlersuche sind Fehler und Ausnahmen der erste Anhaltspunkt. Eine Suche nach `Exception` oder `Error` führt schnell zu den entsprechenden Einträgen.

Für die Suche nach bestimmten Vorgängen eignen sich folgende Kennungen.

| Suchbegriff | Bedeutung |
| --- | --- |
| `[AssetFilter]` | Prüfung von Inhalten beim Laden. Die Einträge erfassen den Beginn der Filterung eines Avatars, Props oder einer Welt (`AF0000`), deren Dauer (`AF0002`) sowie Komponenten, die sich nicht entfernen ließen (`AF0004`). |
| `[Lua]` | Ausgaben und Fehler von Lua-Skripten. Darauf folgen der Pfad des Objekts, dem das Skript zugeordnet ist, und der Skriptname. |
| `threw` | Eine WASM-Hostfunktion hat innerhalb eines Skripts eine Ausnahme ausgelöst. Die Meldungen sind unter [Compilerfehler und Debugging](/wasm/errors-and-debugging/) erläutert. |

Die Ausgaben von `Debug.Log`, `Debug.LogWarning` und `Debug.LogError` in WASM-Skripten sowie von `print` in Lua-Skripten landen alle in derselben Datei. Da WASM-Ausgaben keine eigene Kennung erhalten, empfiehlt sich ein gut auffindbarer Präfix am Anfang jeder Meldung, etwa `[Door]`.

## Weitergabe eines Logs [#sharing-a-log]

Das Log liegt als reine Textdatei vor, lässt sich in jedem Texteditor öffnen und direkt an eine Fehlermeldung oder einen Supportbeitrag anhängen. Vor einer öffentlichen Weitergabe sollte der Inhalt geprüft werden, da die Datei den Benutzernamen, IDs geladener Welten und Inhalte sowie Pfade zum Windows-Benutzerordner enthalten kann.

## Unity-Editor-Log für CCK-Builds [#the-unity-editor-log-cck-builds]

Probleme beim Erstellen eines Builds oder beim Upload mit dem CCK werden im Fenster Console von Unity angezeigt und fehlen in `Player.log`. Unity schreibt diese Meldungen zusätzlich in das Editor-Log.

| System | Editor-Log |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Wie beim Spiellog bewahrt Unity das Log der vorherigen Sitzung im selben Verzeichnis auf, hier unter dem Namen `Editor-prev.log`. Das Editor-Log enthält außerdem die Details eines Editor-Absturzes, die in der Console nicht mehr angezeigt werden können.

## Verwandte Themen [#related]

Unter [ChilloutVR unter Linux](/linux/) finden sich Lösungen für häufige Proton-Probleme. Die Seite [Compilerfehler und Debugging](/wasm/errors-and-debugging/) erläutert die Fehlersuche bei WASM vom Build bis zur Ausführung im Spiel. Das Skripting mit Lua ist im [Lua-Bereich](/lua/) dokumentiert.
