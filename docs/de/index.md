---
title: cvr.wiki
description: Inoffizielle Referenz für die Arbeit an ChilloutVR-Inhalten, von CCK-Komponenten und Avataren bis zum Skripting mit WASM und Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki ist eine inoffizielle Referenz für die Entwicklung von Avataren, Props, Welten und Skripten für ChilloutVR. Die Angaben wurden anhand des aktuellen CCK (4.0.3) und des aktuellen Spiel-Builds geprüft. Die folgende Übersicht führt je nach Vorhaben zum passenden Themenbereich.

## Themen [#sections]

| Thema | Inhalt |
|---------|--------|
| [ChilloutVR unter Linux](/linux/) | Lösungen für häufige Probleme beim Spielen unter Proton und bei der Arbeit mit dem CCK. Dazu gehören Störungen bei Videoplayern und im VR-Modus sowie Wiedergabeausfälle nach einem yt-dlp-Update. |
| [Spiellogs](/logs/) | Speicherort und relevante Einträge von `Player.log`, Zugriff auf die Datei sowie das Unity-Editor-Log für CCK-Builds. |
| [Avatare](/avatars/) | Animator-Parameter, Handgesten, Override-Slots, Face-Tracking über OSC, Parameter-Streams und die Synchronisierung der Advanced Avatar Settings. |
| [CCK-Komponenten](/cck/) | Referenz zu allen CCK-Komponenten mit ihren Eigenschaften, ihrem Verhalten zur Laufzeit und Hinweisen zu Sonderfällen. |
| [Lua-Skripting](/lua/) | Die Lua-Laufzeitumgebung MoonSharp mit globalen Bezeichnern, Ereignissen, API-Bindungen, Berechtigungen, Beispielen und Versionsverlauf. |
| [WASM-Skripting](/wasm/) | Die in einer Sandbox ausgeführte WASM-Laufzeitumgebung mit API-Referenz, Beispielen, UdonSharp-Portierungen und Validator. |

## Quellen [#sources]

Die Seiten werden anhand der veröffentlichten Pakete des CCK und des WASM CCK sowie des aktuellen Spiel-Builds geprüft. Das Feld `source:` nennt bei Bedarf die dokumentierte Klasse, etwa `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, damit sie sich direkt nachschlagen lässt.

Die Website wird unabhängig von Disconeering LLC, dem Unternehmen hinter ChilloutVR, und vom ChilloutVR Team betrieben.
