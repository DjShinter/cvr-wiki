---
title: "Layer"
description: "Reservierte Unity-Layer in ChilloutVR, für Props zulässige Layer, Behandlung reservierter Layer beim Laden einer Welt, Kollisionsmatrix und der Layer Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR weist den meisten der 32 Unity-Layer feste Aufgaben zu und verschiebt Objekte von Layern, die für den Inhalt nicht zulässig sind. Das betrifft Weltkollisionen, Barrieren für Spieler, Props auf bestimmten Layern und Objekte, die nur in der tragbaren Kamera erscheinen sollen.

## Layer-Übersicht [#the-layer-table]

Das CCK trägt die Layer-Namen in den Tag Manager des Projekts ein. Die Layer 6 bis 15 werden immer auf die CCK-Namen zurückgesetzt. Für die Layer 16 bis 31 bleiben selbst gewählte Namen erhalten. Die Konstanten in `ABI_RC.Core.CVRLayers` verwenden für die Layer 13 bis 15 abweichende Namen, daher sind beide Varianten aufgeführt.

| Index | Name im CCK-Projekt | Konstante im Spiel | Verwendung | Für Props zulässig |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Gewöhnliche Geometrie. Objekte auf unzulässigen Layern werden hierhin verschoben. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Integrierter Unity-Layer. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Wird von Raycasts nicht getroffen. Trigger für [Gravity Zone](/cck/components/gravity-zone) liegen hier. Partikel an Avataren und Props kollidieren nie mit diesem Layer. | ja |
| 3 | (leer) | `Layer3` | Vom Spiel ungenutzt. | nein |
| 4 | `Water` | `Water` | Trigger für [Fluid Volume](/cck/components/fluid-volume) liegen hier. | ja |
| 5 | `UI` | `UI` | Oberflächen von Welten und Props. Die tragbare Kamera hat dafür einen eigenen Schalter. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Blockiert `Default`, lässt Spieler passieren. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Blockiert Spieler, lässt `Default` passieren. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Eigener Avatar und Kollision des lokalen Spielers. | nein |
| 9 | `PlayerClone` | `PlayerClone` | Vom Spiel reserviert. | nein |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatare aller anderen Spieler. | nein |
| 11 | `MirrorReflection` | `MirrorReflection` | Teil der Spiegelvorgabe **Reflect Players**. Wird auch von der Spielerkamera gerendert. | ja |
| 12 | `Camera Only` | `CameraOnly` | In der tragbaren Kamera sichtbar, in der Spielersicht ausgeblendet (siehe unten). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spieleigenes Post-Processing-Volume. | nein |
| 14 | `CVRReserved2` | `CVRReserved3` | Spiegel in Welten, damit sie einander nicht reflektieren. | nein |
| 15 | `CVRReserved3` | `UIInternal` | Spielmenüs und andere interne Oberflächen. | nein |
| 16 bis 31 | `CVRContent1` bis `CVRContent16` | `CVRContent1` bis `CVRContent16` | Frei für Welten. Für sie lässt sich die benutzerdefinierte Kollisionsmatrix verwenden. | nein |

Das Verhalten von `PassPlayer` und `BlockPlayer` ergibt sich aus den Physikeinstellungen des Spiels und ist unabhängig von Komponenten. Da diese Einstellungen nicht Teil des Spielcodes sind, gelten hier die Versionshinweise. Seit 2024r174 kollidiert `PassPlayer` auch mit `Ignore Raycast`. Die Spielmenüs kollidieren seitdem mit keinem der beiden Layer mehr, sodass Barrieren dort die Menüs nicht behindern. Die Third-Person-Kamera passiert sowohl `PassPlayer` als auch die Layer 2, 4 und 8 bis 14.

## Avatare [#avatars]

Für Avatare sind die Layer fest vorgegeben. Bei der Filterung einer Avatar-Kopie verschiebt das Spiel alle GameObjects auf `PlayerLocal` (8), wenn es sich um den lokalen Avatar handelt, oder auf `PlayerNetwork` (10), wenn der Avatar zu einem anderen Spieler gehört. Das gilt auch für den Ersatzavatar bei blockierten Avataren. Die Avatar-Vorschau im Menü liegt auf `Camera Only` (12). Ihre Kamera rendert nur diesen Layer.

## Props [#props]

Props dürfen nur die Layer 0, 1, 2, 4, 5, 6, 7, 11 und 12 verwenden (Maske `6391` in `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Beim Filtern eines Prop-Bundles verschiebt das Spiel Objekte auf allen anderen Layern nach `Default`. Dieser Vorgang läuft einmal am Prefab und erfasst alle darin enthaltenen Objekte.

`MirrorReflection` ist im aktuellen Spiel-Build zulässig, obwohl ältere Versionshinweise den Layer nicht aufführten.

## Welten [#worlds]

Welten dürfen alle Layer außer den vier internen Layern 9 (`PlayerClone`), 13, 14 und 15 verwenden. `CVRLayers.IsInternalLayer` liefert genau für diese `true`. Beim Laden einer Welt werden alle Objekte auf diesen Layern nach `Default` verschoben. Das gilt für die Szene, später von der Welt gespawnte Prefabs und Prototypen für Terrain-Bäume. Die Spiegelkomponente selbst legt Weltspiegel auf Layer 14 (siehe [CVR Mirror](/cck/components/cvr-mirror)).

Für Lua gilt zur Laufzeit dieselbe Regel. Wird `GameObject.layer` auf einen internen Layer gesetzt, löst das `InternalLayerUsedException` aus. Alle übrigen Layer lassen sich aus Lua setzen, auch an Props und Avataren, da deren Layer nur beim Laden geprüft werden.

## Kollisionsmatrix [#the-collision-matrix]

Das Spiel ändert nur Kollisionen, an denen mindestens ein Inhaltslayer (16 bis 31) beteiligt ist. Für Kollisionen innerhalb der Layer 0 bis 15 gelten immer die festen Physikeinstellungen des Spiels.

Ohne benutzerdefinierte Matrix kollidieren alle Layer außer `UI` (5) und `UIInternal` (15) mit den Layern 16 bis 31. Sind in [CVR World](/cck/components/cvr-world) **Use Advanced Settings** und **Use Custom Collision Matrix** aktiviert, verwendet das Spiel für diese Paare die `collisionMatrix` der Welt. Capture Collision Matrix übernimmt die Physikeinstellungen des Projekts in das CCK. Dazu wird die Matrix vor dem Upload in den Project Settings von Unity eingerichtet und anschließend übernommen.

| Zeile der Matrix | Wirkung im Spiel |
|------------|----------------|
| Beliebiger Layer gegen 16 bis 31 | `Physics.IgnoreLayerCollision` wird gemäß der Matrix gesetzt. |
| `PlayerLocal` (8) gegen 16 bis 31 | Legt auch fest, ob der lokale Spielercontroller und die Third-Person-Kamera mit dem jeweiligen Inhaltslayer kollidieren. |
| Paare innerhalb der Layer 0 bis 15 | Werden ignoriert. Die Spieleinstellungen gelten weiter. |

Die Matrix wird beim Laden der Welt gesetzt. Beim Laden einer Welt ohne erweiterte Einstellungen wird sie auf den Standard zurückgesetzt.

## Kameras und der Layer Camera Only [#cameras-and-the-camera-only-layer]

Das Spiel ignoriert die Culling Mask der Referenzkamera einer Welt. Die Spielerkamera rendert alle Layer außer 12 (`Camera Only`), 13 und 15. Ohne Referenzkamera verwendet sie die Standardmaske, ebenfalls ohne diese drei Layer. Beim Post-Processing berücksichtigt die Spielerkamera stets das spieleigene Volume auf Layer 13 und nie Volumes auf Layer 12.

Die tragbare Kamera übernimmt die Maske der Spielerkamera, fügt Layer 12 hinzu und entfernt Layer 15. Sie hat eigene Schalter für `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) und `PlayerNetwork` (10) und berücksichtigt Post-Processing-Volumes auf Layer 12. Auch die Pfadkamera fügt Layer 12 hinzu, entfernt aber die Layer 5 und 15.

Objekte auf `Camera Only` erscheinen somit nur in der tragbaren Kamera und ihrem Pfadmodus. Dazu eignen sich etwa ausgeblendete Hilfsobjekte, Fotohintergründe oder ein Post-Processing-Volume nur für Aufnahmen. Spiegel zeigen diesen Layer nur, wenn ihre Reflexionsmaske ihn enthält. In diesem Fall warnt das CCK.

## Verwandte Themen [#related]

[Inhaltsfilter](/cck/content-filtering) beschreibt, wie Objekte beim Laden zwischen Layern verschoben werden. [CVR Mirror](/cck/components/cvr-mirror) behandelt die Layer von Spiegeln.

## Quelle [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` und `ABI_RC.Systems.Camera.PortableCamera` in `Assembly-CSharp.dll`.
