---
title: "Lua-Skripting"
description: "ChilloutVR führt Lua-Skripte auf Avataren, Props und Welten mit einem angepassten MoonSharp-Interpreter aus. Du bindest sie über die Komponente CVRLuaClientBehaviour ein."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR führt [Lua](https://lua.org/about.html) mit einem angepassten [MoonSharp](https://moonsharp.org)-Interpreter aus. Mit der Komponente `CVRLuaClientBehaviour` fügst du einem Avatar, Prop oder einer Welt ein Skript hinzu. Jeder Client, der den Inhalt lädt, führt das Skript aus.

Skripte laufen nur für Spieler, die in Steam den Branch public-scripting oder public-nightly ausgewählt haben. public-scripting folgt der stabilen Version. Auf dem Standardbranch public bleiben Lua- und WASM-Skripte deaktiviert.

## Was ein Skript kann

Ein Skript empfängt Ereignisse nach dem Vorbild von Unity (`Start`, `Update`, Kollisionen und weitere) sowie Spielereignisse von CVR, etwa wenn Spieler beitreten, Avatare geladen werden oder sich der Verbindungsstatus einer Instanz ändert. Außerdem stehen dir globale APIs (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), die dauerhafte lokale Speicherung mit `Storage` und Wrapper für Unity- und CCK-Typen zur Verfügung, die du mit `require(...)` lädst. Für jeden Member eines Wrappers gelten die vier Berechtigungsachsen aus [Kontext und Berechtigungen](/lua/api/context-and-permissions/).

Skripte laufen ausschließlich auf dem Client. Jeder Spieler führt seine eigene Kopie aus. Der aktuelle Spiel-Build enthält kein Lua-Netzwerkmodul.

Der Name wird *Lua* geschrieben und ist das portugiesische Wort für Mond. Er ist keine Abkürzung.

## Erste Schritte

| Seite | Inhalt |
| --- | --- |
| [Einstieg in Lua](/lua/getting-started/) | Richte VSCode für ein CCK-Projekt ein. |
| [Dein erstes Skript](/lua/hello-world/) | Schreibe ein Prop-Skript, das „Hello, world!“ ausgibt, und lade das Prop hoch. |
| [API-Referenz](/lua/api/) | Globale Variablen, Ereignisse, Bindungen und Berechtigungen. |
| [Sicherheit](/lua/security/) | Welche Daten ein Skript auf dem Client schützen kann und wo die Grenzen liegen. |
| [Skripte mit KI schreiben](/lua/ai-assisted-authoring/) | Beschränke Skripte aus Sprachmodellen auf die tatsächlich verfügbare API. |

## Beispiele und Rezepte

Die [Beispiele](/lua/examples/) sind vollständige Skripte für Raycasts, dauerhafte Speicherung und Meshes, die du zur Laufzeit erzeugst. Die [Rezepte](/lua/recipes/) sind kurze Codeausschnitte für häufige Aufgaben. Änderungen an der API zwischen Spielversionen findest du im [Versionsverlauf](/lua/changelog/).
