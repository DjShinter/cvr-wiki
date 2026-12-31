---
title: "Lua-API-Referenz"
description: "Übersicht über globale Variablen, Ereignisse, Spiel-APIs, Speicherung, API-Bindungen und das Berechtigungsmodell der Lua-API von ChilloutVR."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Diese Referenz erfasst alle Aufrufe, die Lua-Skripten in ChilloutVR offenstehen. Für den Einstieg eignen sich zunächst die [globalen Variablen](./globals), die jedes Skript ohne `require` erhält, und anschließend die [Ereignisse](./events) mit den Funktionen, die das Spiel im Skript aufruft. Löst ein Aufruf einen Fehler aus und beendet das Skript, lässt sich die Ursache meist anhand von [Kontext und Berechtigungen](./context-and-permissions) klären.

## Grundlagen [#script-basics]

| Seite | Inhalt |
| --- | --- |
| [Globale Variablen](./globals) | Globale Variablen und Funktionen, die jedes Skript zu Beginn erhält, Bound Objects, Module und Standardbibliothek. |
| [Ereignisse](./events) | Funktionen für Unity- und Spielereignisse, Startreihenfolge, Zeitlimits und Fehler. |
| [Lua Behaviour](./lua-behaviour) | Globale Variable `Script` und Funktionsaufrufe in anderen Skripten. |
| [Kontext und Berechtigungen](./context-and-permissions) | Welche Spieler das Skript ausführen, welche Änderungen zulässig sind, dem Besitzer vorbehaltene Aufrufe und Zugriffsfehler. |

## Spiel-APIs [#game-apis]

| Seite | Inhalt |
| --- | --- |
| [PlayerAPI](./player-api) | Spieler, Kernparameter, Bewegung und IK-Steuerung. |
| [AvatarAPI](./avatar-api) | Avatare, Knochen, Animator-Parameter und Bilder. |
| [InstancesAPI](./instances-api) | Aktuelle Instanz. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Aktuelle Welt. |
| [DebugAPI](./debug-api) | Laufzeit-Gizmos. |
| [Storage](./storage) | Dauerhafte lokale Speicherung. |

## Bindungen [#bindings]

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](./bindings) | Verwendung von Unity-Typen in Lua, Spiel-API-Objekte, Suche nach Komponenten und die Module `System`, `CVR` und `TextMeshPro`. |
| [UnityEngine-Bindungen](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` und `UnityEngine.UI`. |
| [CCK- und RCC-Bindungen](./bindings-cck) | `CVR.CCK` und `RCC`. |
