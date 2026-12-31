---
title: "Erste Schritte mit Lua"
description: "Ein CCK-Projekt zur Bearbeitung von Lua-Skripten für ChilloutVR mit VSCode und der Erweiterung LuaLS einrichten und ein erstes Skript-Asset erstellen."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Lua-Skripte für ChilloutVR sind reine Textdateien, die außerhalb von Unity bearbeitet werden. Das CCK unterstützt dafür den Editor VSCode mit der Erweiterung `sumneko.lua` (LuaLS). Nach der Installation des Editors und der Erweiterung wird das Projekt in Unity einmalig über *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* eingerichtet.

## Voraussetzungen [#install-the-tools]

Erforderlich sind ein funktionsfähiges CCK-Projekt in Unity sowie [Visual Studio Code](https://code.visualstudio.com/) mit der Erweiterung [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Zum Testen von Skripten im Spiel ist außerdem der Steam-Branch public-scripting oder public-nightly erforderlich, da der Standardbranch keine Skripte ausführt.

## Projektkonfiguration [#configure-the-project]

Die folgenden Schritte sind pro Projekt nur einmal erforderlich.

1. Alle VSCode-Fenster schließen, damit VSCode die Einstellungsdatei nicht überschreibt, solange sie dort geöffnet ist.
2. Im Unity-Editor *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* auswählen.

Der Menüeintrag ergänzt den CCK-Ordner `LuaStubs/Common` in der Einstellung `Lua.workspace.library` der Projektdatei `.vscode/settings.json`. Bei erneuter Auswahl wird der Eintrag wieder entfernt. Ein Häkchen im Menü zeigt an, dass das Projekt eingerichtet ist. Nach der Einrichtung bietet das CCK an, die Seite der Erweiterung und die Lua-Dokumentation zu öffnen.

:::note
CCK 4.0.3 Preview.2 liefert im Ordner `LuaStubs/Common` nur die Datei `config.json` und den leeren Ordner `library` mit. LuaLS erhält somit zwar den Ordner, aber keine API-Definitionen. Deshalb kennt die Autovervollständigung die API des Spiels nicht. Den tatsächlich verfügbaren API-Umfang dokumentieren die [API-Referenz](/lua/api/) und die [Bindungsübersicht](/lua/api/bindings/).
:::

## Projektordner als Arbeitsbereich [#open-the-project-not-the-file]

In VSCode wird der Projektordner geöffnet, also der Ordner, der `Assets` enthält. Beim Öffnen einzelner `*.lua`-Dateien fehlen LuaLS die Arbeitsbereichseinstellungen aus dem Projektordner, ohne die Autovervollständigung und Codeprüfung nicht funktionieren.

## Erstellung eines Skripts [#create-a-script]

Im Project-Fenster lässt sich über das Kontextmenü eines Ordners mit *Create* > *CVR Lua Script* eine Skriptdatei anlegen. Die neue Datei heißt bis zu ihrer Umbenennung `NewLuaScript.lua` und enthält die CCK-Vorlage mit den leeren Funktionen `Start()` und `Update()`. Die Datei wird in das Feld Script Asset eines `CVR Lua ClientBehaviour` gezogen. Das Feld akzeptiert ausschließlich `.lua`-Dateien.

Beim Import der Datei speichert Unity den Skripttext im Asset. Dieser gespeicherte Text wird auch beim Upload verwendet. Nach einer Änderung des Skripts in VSCode muss daher vor dem Erstellen des Builds zu Unity gewechselt werden, damit die Änderung übernommen wird. Im Inspector der Komponente lässt sich anhand des aktuell gespeicherten Skripttexts prüfen, ob die Änderung übernommen wurde.

Die nächsten Schritte beschreibt die Anleitung [Das erste Lua-Skript](/lua/hello-world/).
