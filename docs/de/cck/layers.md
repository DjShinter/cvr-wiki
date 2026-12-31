---
title: "Layer"
description: "Reservierte Unity-Layer in ChilloutVR, für Props zulässige Layer, Behandlung reservierter Layer beim Laden einer Welt, Kollisionsmatrix und der Layer Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

In ChilloutVR haben die meisten der 32 Unity-Layer eine feste Funktion. Das Spiel verschiebt Objekte, deren Layer für den jeweiligen Inhaltstyp unzulässig ist. Die Layer sind etwa für Weltkollisionen, Barrieren ausschließlich für Spieler, Props auf einem bestimmten Layer oder Objekte relevant, die nur in der tragbaren Kamera sichtbar sein sollen.

## Layer-Übersicht [#the-layer-table]

Das CCK trägt die Layer-Namen in den Tag Manager des Projekts ein. Die Namen der Layer 6 bis 15 werden stets auf die CCK-Vorgaben zurückgesetzt, während sich die Layer 16 bis 31 frei benennen lassen. Skripte beziehen die Layer-Nummern aus `CVRLayers` (`CVR.CVRLayers` in Lua, `CVRLayers` im Namensraum `CVR` in WASM). Da die Bezeichnungen für die Layer 13 bis 15 von denen im CCK abweichen, sind beide Varianten aufgeführt.

| Index | Name im CCK-Projekt | Name in `CVRLayers` für Skripte | Verwendung | Für Props zulässig |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Gewöhnliche Geometrie. Objekte auf unzulässigen Layern werden auf diesen Layer verschoben. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Integrierter Unity-Layer. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Wird von Raycasts nicht erfasst. Die Trigger von [Gravity Zone](/cck/components/gravity-zone) befinden sich auf diesem Layer. Partikel von Avataren und Props kollidieren nie damit. | ja |
| 3 | (leer) | `Layer3` | Vom Spiel ungenutzt. | nein |
| 4 | `Water` | `Water` | Layer für die Trigger von [Fluid Volume](/cck/components/fluid-volume). | ja |
| 5 | `UI` | `UI` | Benutzeroberflächen von Welten und Props. Die tragbare Kamera verfügt über eine eigene Umschaltoption dafür. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Blockiert `Default`, lässt Spieler jedoch passieren. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Blockiert Spieler, lässt jedoch `Default` passieren. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Eigener Avatar und Kollision des lokalen Spielers. | nein |
| 9 | `PlayerClone` | `PlayerClone` | Vom Spiel reserviert. | nein |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatare aller anderen Spieler. | nein |
| 11 | `MirrorReflection` | `MirrorReflection` | Bestandteil der Spiegelvorgabe Reflect Players. Auch die Spielerkamera rendert diesen Layer. | ja |
| 12 | `Camera Only` | `CameraOnly` | Nur in der tragbaren Kamera sichtbar, für den Spieler selbst ausgeblendet (siehe unten). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spieleigenes Post-Processing-Volume. | nein |
| 14 | `CVRReserved2` | `CVRReserved3` | Spiegel in Welten, damit sie sich nicht gegenseitig reflektieren. | nein |
| 15 | `CVRReserved3` | `UIInternal` | Spielmenüs und andere interne Benutzeroberflächen. | nein |
| 16 bis 31 | `CVRContent1` bis `CVRContent16` | `CVRContent1` bis `CVRContent16` | Frei für Welten und in der benutzerdefinierten Kollisionsmatrix berücksichtigt. | nein |

Das Verhalten von `PassPlayer` und `BlockPlayer` ergibt sich unmittelbar aus den Physikeinstellungen des Spiels, unabhängig von Komponenten. Die Third-Person-Kamera kann `PassPlayer` sowie die Layer 2, 4 und 8 bis 14 passieren.

## Avatare [#avatars]

Bei Avataren ist keine freie Layer-Wahl möglich. Beim Filtern einer Avatar-Kopie werden alle enthaltenen GameObjects auf `PlayerLocal` (8) für den eigenen Avatar beziehungsweise auf `PlayerNetwork` (10) für den Avatar eines anderen Spielers verschoben. Für ein [Lookalike](/avatars/lookalikes) oder die anstelle eines Avatars angezeigte Ersatzfigur gelten dieselben Layer: `PlayerLocal` (8) für die eigene Figur während des Ladens des Avatars oder der Vorschau des eigenen Lookalikes und `PlayerNetwork` (10) für die Figuren anderer Spieler. Die Avatar-Vorschau in den Menüs liegt auf `Camera Only` (12). Ihre Kamera rendert ausschließlich diesen Layer. Dasselbe gilt für die Lookalike-Vorschau in den Details des eigenen Avatars.

## Props [#props]

Props dürfen ausschließlich die Layer 0, 1, 2, 4, 5, 6, 7, 11 und 12 verwenden. Beim Laden eines Props verschiebt das Spiel jedes Objekt auf einem anderen Layer nach `Default`. Die Prüfung erfolgt einmalig anhand des erstellten Props, sodass spätere Layer-Zuweisungen durch Skripte nicht erneut geprüft werden.

`MirrorReflection` gehört im aktuellen Spiel-Build zu den zulässigen Layern, obwohl er in älteren Versionshinweisen fehlte.

## Welten [#worlds]

Welten dürfen alle Layer bis auf die vier vom Spiel intern verwendeten Layer 9 (`PlayerClone`), 13, 14 und 15 nutzen. In Skripten liefert `CVRLayers.IsInternalLayer(layer)` genau für diese Layer `true`. Beim Laden der Welt werden sämtliche Objekte auf diesen Layern nach `Default` verschoben. Das erfasst die Szene, später von der Welt gespawnte Prefabs und die Baumprototypen eines Terrains. Die Spiegelkomponente selbst weist Weltspiegeln Layer 14 zu (siehe [CVR Mirror](/cck/components/cvr-mirror)).

Auch für Lua gilt diese Regel zur Laufzeit. Das Setzen von `GameObject.layer` auf einen internen Layer löst die Ausnahme `InternalLayerUsedException` aus. Jeder andere Layer lässt sich über Lua auch an Props und Avataren setzen, weil deren Layer nur beim Laden des Inhalts geprüft werden. Der Setter von `GameObject.layer` in WASM-Skripten enthält keine solche Prüfung. Er nimmt in Welt- und Prop-Skripten für Objekte innerhalb des eigenen Inhalts beliebige Layer an. Daher sollte vor der Zuweisung eine Prüfung mit `CVRLayers.IsInternalLayer` erfolgen. In Avatar-Skripten löst der Setter wie jeder Aufruf mit Zugriffsprüfung eine Ausnahme aus (siehe [Berechtigungen](/wasm/permissions#avatar-scripts)).

## Kollisionsmatrix [#the-collision-matrix]

Das Spiel passt Kollisionen nur an, wenn mindestens ein Inhaltslayer (16 bis 31) beteiligt ist. Für Kollisionen zwischen den Layern 0 bis 15 gelten stets die unveränderlichen Physikeinstellungen des Spiels.

Ohne benutzerdefinierte Matrix kollidieren sämtliche Layer mit den Layern 16 bis 31, ausgenommen `UI` (5) und `UIInternal` (15). Sind in [CVR World](/cck/components/cvr-world) Use Advanced Settings und Use Custom Collision Matrix aktiviert, verwendet das Spiel für diese Layer-Paare die konfigurierte `collisionMatrix`. Mit Capture Collision Matrix übernimmt das CCK die Matrix aus den Physics-Einstellungen des Projekts. Vor dem Upload wird die Kollisionsmatrix daher zunächst in den Project Settings von Unity eingerichtet und anschließend übernommen.

| Zeile der Matrix | Wirkung im Spiel |
|------------|----------------|
| Beliebiger Layer gegen 16 bis 31 | Kollision gemäß der Konfiguration in der Matrix. |
| `PlayerLocal` (8) gegen 16 bis 31 | Bestimmt zusätzlich, ob der lokale Spielercontroller und die Third-Person-Kamera mit dem betreffenden Inhaltslayer kollidieren. |
| Paare innerhalb der Layer 0 bis 15 | Werden ignoriert. Die Einstellungen des Spiels gelten weiterhin. |

Das Spiel wendet die Matrix beim Laden der Welt an. Beim Wechsel in eine Welt ohne erweiterte Einstellungen wird die Standardmatrix wiederhergestellt.

## Kameras und der Layer Camera Only [#cameras-and-the-camera-only-layer]

Ist in der Welt eine Referenzkamera eingerichtet, ignoriert das Spiel deren Culling Mask. Die Spielerkamera rendert sämtliche Layer außer 12 (`Camera Only`), 13 und 15. Ohne Referenzkamera gilt die Standardmaske, ebenfalls ohne diese drei Layer. Beim Post-Processing der Spielerkamera wird das spieleigene Volume auf Layer 13 stets berücksichtigt, während Volumes auf Layer 12 unberücksichtigt bleiben.

Die tragbare Kamera übernimmt die Maske der Spielerkamera, ergänzt Layer 12 und entfernt Layer 15. Sie behält ihre eigenen Umschaltoptionen für `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) und `PlayerNetwork` (10) und berücksichtigt Post-Processing-Volumes auf Layer 12. Die Pfadkamera ergänzt ebenfalls Layer 12 und lässt die Layer 5 und 15 aus.

Auf `Camera Only` platzierte Objekte sind somit nur in der tragbaren Kamera und ihrem Pfadmodus sichtbar. Geeignete Beispiele sind ausgeblendete Hilfsobjekte, Hintergründe für Fotos oder Post-Processing-Volumes, die ausschließlich bei Aufnahmen wirken sollen. Spiegel reflektieren diesen Layer nur, wenn er in ihrer Reflexionsmaske enthalten ist. In diesem Fall gibt das CCK eine Warnung aus.

## Verwandte Themen [#related]

Unter [Inhaltsfilter](/cck/content-filtering) sind die Filtervorgänge beim Laden beschrieben, die Objekte zwischen Layern verschieben. [CVR Mirror](/cck/components/cvr-mirror) erläutert die Layer-Zuweisung bei Spiegeln.
