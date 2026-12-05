---
title: "Spiellogs"
description: "Wo ChilloutVR sein Log ablegt, wie du es aus dem Spiel öffnest und was darin steht. Dazu kommt das Unity-Editor-Log für Builds mit dem CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Wenn ein Avatar blockiert ist, eine Welt nicht lädt oder ein Skript Probleme macht, findest du die Ursache meist im Spiellog. ChilloutVR schreibt seine Meldungen in das Standardlog von Unity, `Player.log`. Wenn du jemanden um Hilfe bittest, wird diese Person meist zuerst nach dieser Datei fragen.

## Wo das Log liegt

Das Spiel schreibt `Player.log` in den Ordner, in dem Unity dauerhaft Daten ablegt. Bei ChilloutVR ist das `ChilloutVR\ChilloutVR` unter `AppData\LocalLow`.

| System | Ordner |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in der Steam-Bibliothek, in der das Spiel installiert ist |

Unter Windows kannst du `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkt in die Adressleiste im Explorer oder in den Dialog „Ausführen“ (Win+R) einfügen.

Bei jedem Start legt das Spiel ein neues `Player.log` an und benennt das vorige in `Player-prev.log` um. Sichere das Log, bevor du das Spiel neu startest. Nach einem Neustart findest du die gesuchte Sitzung noch in `Player-prev.log`. Nach dem zweiten Neustart ist sie weg.

## Das Log im Spiel öffnen

Öffne das Hauptmenü, geh zu Settings und wähle unter Support die Schaltfläche „Open Logs Folder“. Unter Windows öffnet sich der Explorer und markiert `Player.log`. Falls die Datei noch fehlt, öffnet sich nur der Ordner. Unter Proton startet die Schaltfläche den Explorer von Wine. Schneller geht es dort über den Pfad aus der Tabelle oben.

## Was im Log steht

In den ersten Zeilen stehen die Spielversion, der Steam-Branch, die Build-ID und die Datenpfade, mit denen das Spiel gestartet ist. Gib sie in einer Fehlermeldung mit an. Das Verhalten unterscheidet sich oft zwischen dem öffentlichen Branch und optionalen Branches wie public-nightly.

Meldungen des Spiels enthalten einen Zeitstempel und den Namen der Methode, die sie geschrieben hat, etwa `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Meldungen, die direkt aus Unity kommen, haben keinen Zeitstempel. Oft folgen darauf ein paar Zeilen Stacktrace. Such zuerst nach `Exception` oder `Error`, um schnell zu den Ausnahmen und Fehlern zu kommen.

Für bestimmte Probleme kannst du gezielt nach diesen Einträgen suchen.

| Suchbegriff | Was du findest |
| --- | --- |
| `[AssetFilter]` | Prüfungen beim Laden von Inhalten. Du siehst, wann der Filter für einen Avatar, ein Prop oder eine Welt startet (`AF0000`), wie lange er gebraucht hat (`AF0002`), welche Komponenten er nicht entfernen konnte (`AF0004`) und bei welchen älteren Inhalten das Spiel versucht, die Shader wiederherzustellen (`AF0010`). |
| `[Lua]` | Ausgaben und Fehler von Lua-Skripten. Danach stehen der Pfad des Objekts, auf dem das Skript liegt, und der Name des Skripts. |
| `threw` | Eine WASM-Hostfunktion hat in einem Skript eine Ausnahme ausgelöst. [Compilerfehler und Debugging](/wasm/errors-and-debugging/) erklärt diese Meldungen. |

Meldungen aus `Debug.Log`, `Debug.LogWarning` und `Debug.LogError` in WASM-Skripten sowie aus `print` in Lua-Skripten landen alle in derselben Datei. WASM-Meldungen haben keine eigene Kennzeichnung. Beginne sie deshalb mit etwas, wonach du suchen kannst, zum Beispiel `[Door]`.

## Ein Log teilen

Das Log ist eine Textdatei. Du kannst sie in jedem Texteditor öffnen und direkt an eine Fehlermeldung oder einen Supportbeitrag anhängen. Lies sie vor dem öffentlichen Teilen kurz durch. Darin können dein Benutzername, die IDs geladener Welten und sonstiger Inhalte sowie Pfade zu deinem Windows-Benutzerordner stehen.

## Das Unity-Editor-Log (Builds mit dem CCK) [#the-unity-editor-log-cck-builds]

Wenn beim Bauen oder Hochladen mit dem CCK etwas schiefläuft, findest du die Meldungen in der Console von Unity. Unity schreibt sie auch ins Editor-Log. `Player.log` erfasst solche Meldungen nicht.

| System | Editor-Log |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Wie beim Spiellog liegt die vorige Sitzung im selben Ordner, hier als `Editor-prev.log`. Im Editor-Log stehen auch Details zu Abstürzen des Editors, die Unity vorher nicht mehr in der Console anzeigen konnte.

## Verwandte Themen

Unter [ChilloutVR unter Linux](/linux/) findest du Lösungen für häufige Probleme mit Proton. [Compilerfehler und Debugging](/wasm/errors-and-debugging/) hilft dir bei WASM-Fehlern vom Build bis zur Ausführung im Spiel. Der [Lua-Bereich](/lua/) behandelt das Skripting mit Lua.
