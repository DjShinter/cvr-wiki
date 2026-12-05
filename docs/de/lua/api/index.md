---
title: "Lua-API-Referenz"
description: "Übersicht über die Lua-API von ChilloutVR mit globalen Variablen, Ereignissen, Spiel-APIs, Speicher, Bindungen und Berechtigungen."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Hier findest du alles, was ein Lua-Skript in ChilloutVR aufrufen kann. Wenn du gerade anfängst, lies zuerst unter [Globale Variablen](./globals) nach, was jedes Skript ohne `require` zur Verfügung hat. Unter [Ereignisse](./events) findest du die Funktionen, die CVR in deinem Skript aufruft. Wenn ein Aufruf eine Ausnahme auslöst und du den Grund suchst, hilft dir meist [Kontext und Berechtigungen](./context-and-permissions) weiter.

## Grundlagen für Skripte

| Seite | Inhalt |
| --- | --- |
| [Globale Variablen](./globals) | Vorab registrierte globale Variablen, Module und Hilfsfunktionen. |
| [Ereignisse](./events) | Ereignisfunktionen von Unity und CVR. |
| [Lua Behaviour](./lua-behaviour) | Die globale Variable `Script` und Aufrufe in anderen Skripten. |
| [Kontext und Berechtigungen](./context-and-permissions) | Die Zugriffsprüfung anhand von vier Achsen bei jedem Zugriff auf einen Member über einen Wrapper. |

## Spiel-APIs

| Seite | Inhalt |
| --- | --- |
| [PlayerAPI](./player-api) | Spieler, Kernparameter, Bewegung und IK-Steuerung. |
| [AvatarAPI](./avatar-api) | Avatare, Knochen, Animator-Parameter und Bilder. |
| [InstancesAPI](./instances-api) | Die aktuelle Instanz. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Die aktuelle Welt. |
| [DebugAPI](./debug-api) | Laufzeit-Gizmos. |
| [Storage](./storage) | Dauerhafter lokaler Speicher. |

## Bindungen

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](./bindings) | Funktionsweise der Wrapper, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` und Hilfsfunktionen für die Komponentensuche. |
| [UnityEngine-Bindungen](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` und `UnityEngine.UI`. |
| [CCK- und RCC-Bindungen](./bindings-cck) | `CVR.CCK` und `RCC`. |
