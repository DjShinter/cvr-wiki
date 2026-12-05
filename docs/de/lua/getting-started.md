---
title: "Einstieg in Lua"
description: "Richte ein CCK-Projekt ein, damit du Lua-Skripte für ChilloutVR mit VSCode und der LuaLS-Erweiterung bearbeiten kannst."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-Skripte für ChilloutVR sind einfache Textdateien. Das CCK unterstützt VSCode mit der Erweiterung `sumneko.lua` (LuaLS). Installiere VSCode und die Erweiterung und wähle dann in Unity einmal pro Projekt *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Werkzeuge installieren

1. Richte ein funktionsfähiges CCK-Projekt in Unity ein.
2. Installiere [Visual Studio Code](https://code.visualstudio.com/) mit der Erweiterung [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Projekt konfigurieren

Diese Einrichtung ist nur einmal pro Projekt nötig.

1. Schließe alle VSCode-Fenster. Solange VSCode die Einstellungsdatei geöffnet hat, kann es sie überschreiben.
2. Wähle im Unity Editor *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Der Menüeintrag trägt den CCK-Ordner `LuaStubs/Common` in die Einstellung `Lua.workspace.library` in der Datei `.vscode/settings.json` des Projekts ein. Wenn du den Menüeintrag erneut auswählst, entfernt er den Eintrag wieder. Ein Häkchen im Menü zeigt an, dass das Projekt eingerichtet ist. Nach der Einrichtung bietet dir das CCK an, die Seite der Erweiterung und die Lua-Dokumentation zu öffnen.

:::note
In CCK 4.0.2 Preview.3 enthält `LuaStubs/Common` nur die Datei `config.json` und einen leeren Ordner `library`. LuaLS findet also den Ordner, erhält aber kaum oder gar keine API-Definitionen. Welche APIs verfügbar sind, steht in der [API-Referenz](/lua/api/) und der [Bindungsübersicht](/lua/api/bindings/).
:::

## Den Projektordner öffnen

Öffne in VSCode den gesamten Projektordner (den Ordner über `Assets`). Wenn du nur einzelne `*.lua`-Dateien öffnest, fehlen LuaLS die Arbeitsbereichseinstellungen aus dem Projektordner. Ohne sie funktionieren die Autovervollständigung und die Codeprüfung nicht.

## Ein Skript erstellen

Klicke im Project-Fenster mit der rechten Maustaste auf einen Ordner und wähle *Create* > *CVR Lua Script*. Das CCK erstellt die Datei aus einer Vorlage mit den beiden leeren Funktionen `Start()` und `Update()`. Mach dann mit [Dein erstes Skript](/lua/hello-world/) weiter.
