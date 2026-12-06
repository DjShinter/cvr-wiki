---
title: "Lua-Skripting"
description: "Lua-Skripte werden über CVR Lua Client Behaviour an Avatare, Props und Welten gebunden und laufen in einem angepassten MoonSharp-Interpreter."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR führt [Lua](https://lua.org/about.html) mit einer angepassten Version des Interpreters [MoonSharp](https://moonsharp.org) aus. Das Skript wird über die Komponente `CVRLuaClientBehaviour` an einen Avatar, ein Prop oder eine Welt gebunden. Jeder Client, der den Inhalt lädt, führt das Skript aus.

Skripte laufen nur bei Spielern, die in Steam einen der optionalen Branches public-scripting oder public-nightly ausgewählt haben. Der Branch public-scripting folgt der stabilen Version. Der Standardbranch public führt weder Lua- noch WASM-Skripte aus.

## Funktionsumfang von Lua-Skripten [#what-a-script-can-do]

Ein Skript empfängt Ereignisse nach dem Muster von Unity (`Start`, `Update`, Kollisionen und weitere) sowie CVR-Spielereignisse, etwa beim Beitritt eines Spielers, beim Laden eines Avatars oder bei Änderungen am Verbindungsstatus einer Instanz. Es kann auf globale APIs (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) zugreifen, mit `Storage` Daten dauerhaft lokal speichern und mit `require(...)` Wrapper für Unity- und CCK-Typen laden. Für den Zugriff auf jedes API-Element eines Wrappers gilt das in [Kontext und Berechtigungen](/lua/api/context-and-permissions/) beschriebene Berechtigungsmodell mit vier Achsen.

Skripte laufen ausschließlich auf den Clients, wobei jeder Spieler eine eigene Kopie ausführt. Der aktuelle Spiel-Build enthält kein Lua-Netzwerkmodul.

Der Name *Lua* stammt aus dem Portugiesischen und bedeutet „Mond“. Da der Name keine Abkürzung ist, wird nur der Anfangsbuchstabe großgeschrieben.

## Erste Schritte [#start-here]

| Seite | Inhalt |
| --- | --- |
| [Erste Schritte mit Lua](/lua/getting-started/) | Einrichtung von VSCode für ein CCK-Projekt. |
| [Das erste Lua-Skript](/lua/hello-world/) | Erstellung und Upload eines Props, dessen Skript „Hello, world!“ ausgibt. |
| [API-Referenz](/lua/api/) | Globale Variablen, Ereignisse, API-Bindungen und Berechtigungen. |
| [Sicherheitshinweise für Lua-Skripte](/lua/security/) | Möglichkeiten und Grenzen beim Schutz von Daten durch clientseitige Skripte. |
| [Lua-Skripte mit KI-Unterstützung](/lua/ai-assisted-authoring/) | Eingrenzung der von Sprachmodellen erzeugten Skripte auf die tatsächlich verfügbare API. |

## Beispiele und Rezepte [#examples-and-recipes]

Die [Beispiele](/lua/examples/) enthalten vollständige Skripte für Themen von Raycasts und dauerhafter Speicherung bis zur Mesh-Erzeugung zur Laufzeit. Die [Rezepte](/lua/recipes/) bieten kurze Codeausschnitte für häufige Aufgaben. Der [Versionsverlauf](/lua/changelog/) dokumentiert, wie sich die API von einer Spielversion zur nächsten geändert hat.
