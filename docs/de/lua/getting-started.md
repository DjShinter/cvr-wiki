---
title: "Erste Schritte mit Lua"
description: "Einrichtung eines CCK-Projekts zur Bearbeitung von Lua-Skripten für ChilloutVR mit VSCode und LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-Skripte für ChilloutVR sind reine Textdateien, die sich mit dem vom CCK unterstützten Editor VSCode und der Erweiterung `sumneko.lua` (LuaLS) bearbeiten lassen. Nach der Installation von VSCode und der Erweiterung wird das Projekt in Unity einmalig über *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* eingerichtet.

## Voraussetzungen [#install-the-tools]

1. Ein funktionsfähiges CCK-Projekt in Unity einrichten.
2. [Visual Studio Code](https://code.visualstudio.com/) mit der Erweiterung [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) installieren.

## Projektkonfiguration [#configure-the-project]

Die folgenden Schritte sind pro Projekt nur einmal erforderlich.

1. Alle VSCode-Fenster schließen. Solange die Einstellungsdatei in VSCode geöffnet ist, kann der Editor sie überschreiben.
2. Im Unity-Editor *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* auswählen.

Der Menüeintrag ergänzt den CCK-Ordner `LuaStubs/Common` in der Einstellung `Lua.workspace.library` der Projektdatei `.vscode/settings.json`. Ein Häkchen im Menü zeigt an, dass das Projekt eingerichtet ist. Bei erneuter Auswahl wird der Ordner wieder aus der Einstellung entfernt. Nach der Einrichtung bietet das CCK an, die Seite der Erweiterung und die Lua-Dokumentation zu öffnen.

:::note
CCK 4.0.2 Preview.3 liefert in `LuaStubs/Common` nur die Datei `config.json` und den leeren Ordner `library` mit. LuaLS findet dadurch zwar den Ordner, erhält daraus jedoch kaum oder gar keine API-Definitionen. Den tatsächlich verfügbaren API-Umfang dokumentieren die [API-Referenz](/lua/api/) und die [Bindungsübersicht](/lua/api/bindings/).
:::

## Projektordner als Arbeitsbereich [#open-the-project-not-the-file]

In VSCode wird der gesamte Projektordner geöffnet, also der Ordner, der `Assets` enthält. Werden nur einzelne `*.lua`-Dateien geöffnet, fehlen LuaLS die Arbeitsbereichseinstellungen aus dem Projektordner, die für Autovervollständigung und Codeprüfung erforderlich sind.

## Erstellung eines Skripts [#create-a-script]

Im Project-Fenster lässt sich über das Kontextmenü eines Ordners mit *Create* > *CVR Lua Script* eine Skriptdatei anlegen. Das CCK verwendet dafür eine Vorlage mit den leeren Funktionen `Start()` und `Update()`. Die nächsten Schritte beschreibt die Anleitung [Das erste Lua-Skript](/lua/hello-world/).
