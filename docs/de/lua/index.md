---
title: "Lua-Skripting"
description: "ChilloutVR führt Lua-Skripte über einen angepassten MoonSharp-Interpreter auf Avataren, Props und Welten aus. Die Skripte werden mit der Komponente CVR Lua ClientBehaviour eingebunden."
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

ChilloutVR führt Skripte in [Lua](https://lua.org/about.html) mit einer angepassten Version des Interpreters [MoonSharp](https://moonsharp.org) aus. Eine `.lua`-Datei wird über die Komponente `CVR Lua ClientBehaviour` an einen Avatar, ein Prop oder eine Welt gebunden und zusammen mit dem Inhalt über das CCK hochgeladen. Mit Lua lassen sich kleinere Verhaltensweisen umsetzen, die auf Spieler und Ereignisse reagieren, etwa eine Tür, die sich für ihren Besitzer öffnet, ein Prop, das einem Spieler folgt, oder eine Welt, die eine Einstellung dauerhaft speichert.

## Ausführung von Skripten [#where-scripts-run]

Skripte laufen nur bei Spielern, die in Steam einen der optionalen Branches public-scripting oder public-nightly ausgewählt haben. Der Branch public-scripting folgt der stabilen Version. Der Standardbranch public entfernt Lua-Komponenten aus allen Inhalten. Daher sollte der Inhalt auch ohne sein Skript funktionieren.

Jeder Spieler führt auf seinem Rechner eine eigene Kopie des Skripts aus. Da der aktuelle Spiel-Build keine Netzwerkkommunikation für Lua unterstützt, können die Kopien auf verschiedenen Rechnern nicht miteinander kommunizieren. Welche Spieler das Skript ausführen, hängt vom Inhaltstyp ab.

| Inhalt | Ausführende Spieler |
| --- | --- |
| Avatar | Standardmäßig nur der Avatarträger. Ist "Run only for Avatar's Wearer" an der Komponente deaktiviert, läuft das Skript auf jedem Client, der den Avatar lädt. |
| Prop | Standardmäßig nur der Spieler, der das Prop gespawnt hat. Ist "Run only for Prop's Spawner" deaktiviert, läuft das Skript auf jedem Client, der das Prop lädt. |
| Welt | Alle Spieler in der Welt. |

Spieler können Skripte auf Avataren und Props zusätzlich über den Scripts-Filter in den Einstellungen des Inhaltsfilters blockieren. Standardmäßig erlaubt der Filter nur Skripte auf Inhalten, die Freunde tragen oder gespawnt haben. Dabei behandelt er eigene Inhalte wie die Inhalte von Freunden. Weltskripte lassen sich auf diese Weise nicht blockieren. Weitere Einzelheiten sind unter [Kontext und Berechtigungen](/lua/api/context-and-permissions/) beschrieben.

## Funktionsumfang von Lua-Skripten [#what-a-script-can-do]

Ein Skript definiert Funktionen, die das Spiel beim Eintreten von Ereignissen aufruft. Dazu gehören Unity-Ereignisse wie `Start`, `Update` und Kollisionen sowie Spielereignisse wie der Beitritt eines Spielers, das Laden eines Avatars oder die Änderung des Verbindungsstatus einer Instanz. Innerhalb dieser Funktionen lassen sich die globalen Spiel-APIs (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), die dauerhafte lokale Speicherung über `Storage` und die mit `require(...)` geladenen Unity- und CCK-Typen nutzen.

Ein Skript hat Lesezugriff auf fast alle Objekte in der Szene. Eigenschaften lassen sich nur auf Objekten innerhalb des eigenen Inhalts setzen, und für die meisten Methoden, die Änderungen vornehmen, gilt dieselbe Beschränkung. Einige Methoden funktionieren jedoch auch auf fremden Inhalten, etwa `AudioSource.Play`, `Rigidbody.AddForce`, Materialänderungen über `renderer.material` und Aufrufe in anderen Skripten. Manche Aufrufe sind dem Besitzer des Inhalts oder einem bestimmten Inhaltstyp vorbehalten. Ein unzulässiger Aufruf löst einen Fehler aus und stoppt das Skript. Im Spiel erscheint dazu keine Meldung für die Spieler. Der Fehler lässt sich im Spiellog oder in der Lua-Konsole im Main Menu nachlesen.

Da `pcall` und `xpcall` nicht verfügbar sind, können Skripte Fehler nicht abfangen. Werte sollten daher vor der Verwendung geprüft werden, beispielsweise mit `IsValid`. Ein gestopptes Skript bleibt bis zum erneuten Laden des Inhalts gestoppt. Der Interpreter folgt Lua 5.2, weshalb für Bitoperationen die Bibliothek `bit32` anstelle der bitweisen Operatoren aus Lua 5.3 verwendet wird. Unter [Globale Variablen](/lua/api/globals#standard-library) ist der verfügbare Umfang der Standardbibliothek aufgeführt.

Der Name *Lua* bedeutet auf Portugiesisch „Mond“. Da es sich um keine Abkürzung handelt, wird nur der Anfangsbuchstabe großgeschrieben.

## Erste Schritte [#start-here]

| Seite | Inhalt |
| --- | --- |
| [Erste Schritte mit Lua](/lua/getting-started/) | Einrichtung von VSCode für ein CCK-Projekt. |
| [Das erste Lua-Skript](/lua/hello-world/) | Erstellung, Upload und Test eines Props, das „Hello, world!“ ausgibt. |
| [API-Referenz](/lua/api/) | Globale Variablen, Ereignisse, Spiel-APIs, API-Bindungen und Berechtigungen. |
| [Sicherheitshinweise für Lua-Skripte](/lua/security/) | Möglichkeiten und Grenzen beim Schutz von Daten durch clientseitige Skripte. |
| [Lua-Skripte mit KI-Unterstützung](/lua/ai-assisted-authoring/) | Beschränkung von Skripten, die ein Sprachmodell erstellt, auf die tatsächlich verfügbare API. |

## Beispiele und Rezepte [#examples-and-recipes]

Die [Beispiele](/lua/examples/) enthalten vollständige Skripte mit Anleitungen zur Einrichtung. Die Themen reichen von Raycasts und dauerhafter Speicherung bis zur Mesh-Erzeugung zur Laufzeit, während die [Rezepte](/lua/recipes/) kurze Codeausschnitte für häufige Aufgaben bieten. Änderungen der API zwischen den Spielversionen sind im [Versionsverlauf](/lua/changelog/) dokumentiert.
