---
title: "Lua-API-Referenz"
description: "Übersicht über globale Variablen, Ereignisse, Spiel-APIs, Speicherung, API-Bindungen und das Berechtigungsmodell der Lua-API von ChilloutVR."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Die Referenz erfasst alle Aufrufe, die Lua-Skripten in ChilloutVR offenstehen. Für den Einstieg eignen sich zunächst die [globalen Variablen](./globals), die jedes Skript ohne `require` nutzen kann, und anschließend die [Ereignisse](./events) mit den Funktionen, die ChilloutVR im Skript aufruft. Löst ein Aufruf eine Ausnahme aus, lässt sich die Ursache meist anhand von [Kontext und Berechtigungen](./context-and-permissions) klären.

## Grundlagen [#script-basics]

| Seite | Inhalt |
| --- | --- |
| [Globale Variablen](./globals) | Vorab registrierte globale Variablen, Module und Hilfsfunktionen |
| [Ereignisse](./events) | Ereignisfunktionen für Unity- und Spielereignisse |
| [Lua Behaviour](./lua-behaviour) | Globale Variable `Script` und Funktionsaufrufe in anderen Skripten |
| [Kontext und Berechtigungen](./context-and-permissions) | Vier Prüfachsen für jeden Zugriff auf ein API-Element über einen Wrapper |

## Spiel-APIs [#game-apis]

| Seite | Inhalt |
| --- | --- |
| [PlayerAPI](./player-api) | Spieler, Kernparameter, Bewegung und IK-Steuerung |
| [AvatarAPI](./avatar-api) | Avatare, Knochen, Animator-Parameter und Bilder |
| [InstancesAPI](./instances-api) | Aktuelle Instanz |
| [SpawnableAPI](./spawnable-api) | Props |
| [WorldAPI](./world-api) | Aktuelle Welt |
| [DebugAPI](./debug-api) | Laufzeit-Gizmos |
| [Storage](./storage) | Dauerhafte lokale Speicherung |

## Bindungen [#bindings]

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](./bindings) | Funktionsweise der Wrapper, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` und Hilfsfunktionen für den Zugriff auf Komponenten |
| [UnityEngine-Bindungen](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` und `UnityEngine.UI` |
| [CCK- und RCC-Bindungen](./bindings-cck) | `CVR.CCK` und `RCC` |
