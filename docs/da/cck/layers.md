---
title: "Lag"
description: "Unity-lag reserveret af ChilloutVR, tilladte lag for props, håndtering af reserverede lag ved indlæsning, verdens kollisionsmatrix og laget Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR giver de fleste af Unitys 32 lag en fast funktion og flytter objekter væk fra lag, som indholdet ikke må bruge. Lagene har betydning for kollisioner i verdener, barrierer, der kun stopper spillere, props, der skal blive på et bestemt lag, og objekter, der kun skal vises i det bærbare kamera.

## Oversigt over lag [#the-layer-table]

CCK skriver lagnavnene til Tag Manager i projektet. CCK gendanner altid sine egne navne på lag 6 til 15, mens lag 16 til 31 bevarer de navne, du angiver. Spillets konstanter i `ABI_RC.Core.CVRLayers` har lidt andre navne for lag 13 til 15, så tabellen viser begge.

| Indeks | Navn i et CCK-projekt | Konstant i spillet | Funktion | Tilladt på props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Almindelig geometri. Spillet flytter objekter på ikke-tilladte lag hertil. | Ja |
| 1 | `TransparentFX` | `TransparentFX` | Indbygget lag i Unity. | Ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Raycasts rammer ikke laget. Triggere fra [Gravity Zone](/cck/components/gravity-zone) bruger det. Partikler på avatarer og props kolliderer aldrig med laget. | Ja |
| 3 | (tomt) | `Layer3` | Spillet bruger ikke laget. | Nej |
| 4 | `Water` | `Water` | Triggere fra [Fluid Volume](/cck/components/fluid-volume) bruger laget. | Ja |
| 5 | `UI` | `UI` | Brugerflader på props og i verdener. Det bærbare kamera har sin egen kontakt til laget. | Ja |
| 6 | `PassPlayer` | `PassPlayer` | Blokerer `Default`, men lader spillere passere. | Ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Blokerer spillere, men lader `Default` passere. | Ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Din egen avatar og den lokale spillers kollisioner. | Nej |
| 9 | `PlayerClone` | `PlayerClone` | Spillet reserverer laget. | Nej |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Andre spilleres avatarer. | Nej |
| 11 | `MirrorReflection` | `MirrorReflection` | Indgår i spejlets forudindstilling **Reflect Players**. Spillerkameraet renderer også laget. | Ja |
| 12 | `Camera Only` | `CameraOnly` | Vises i det bærbare kamera, men ikke i spillerens synsfelt som beskrevet nedenfor. | Ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spillets eget post-process-volumen. | Nej |
| 14 | `CVRReserved2` | `CVRReserved3` | Spejle i verdener, så de ikke afspejler hinanden. | Nej |
| 15 | `CVRReserved3` | `UIInternal` | Spillets menuer og øvrige interne brugerflade. | Nej |
| 16 til 31 | `CVRContent1` til `CVRContent16` | `CVRContent1` til `CVRContent16` | Frie til brug i verdener. Omfattet af den brugerdefinerede kollisionsmatrix. | Nej |

Spillets fysikindstillinger styrer adfærden for `PassPlayer` og `BlockPlayer`. Indstillingerne ligger uden for spilkoden, så oplysningerne her følger udgivelsesnoterne. Siden 2024r174 kolliderer `PassPlayer` også med `Ignore Raycast`, og spillets menuer kolliderer ikke længere med nogen af de to lag. Barrierer på lagene kommer derfor ikke i vejen for menuerne. Tredjepersonskameraet passerer gennem `PassPlayer` samt lag 2, 4 og 8 til 14.

## Avatarer [#avatars]

Spillet vælger altid lag for avatarer. Når det filtrerer en avatarkopi, flytter det hvert GameObject til `PlayerLocal` (8), hvis avataren er din egen, og ellers til `PlayerNetwork` (10). Det bruger de samme lag til erstatningsavatarer for blokerede avatarer. Avatarforhåndsvisningen i menuerne ligger på `Camera Only` (12), som er det eneste lag, forhåndsvisningskameraet renderer.

## Props [#props]

Props må kun bruge lag 0, 1, 2, 4, 5, 6, 7, 11 og 12 (masken `6391` i `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Når spillet filtrerer en props bundle, flytter det alle objekter på øvrige lag til `Default`. Det gør spillet én gang på prefabben, så reglen omfatter alle dens objekter.

Det aktuelle spilbuild tillader `MirrorReflection` på props, selv om ældre udgivelsesnoter udelod laget.

## Verdener [#worlds]

Verdener må bruge alle lag undtagen de fire interne lag 9 (`PlayerClone`), 13, 14 og 15. `CVRLayers.IsInternalLayer` returnerer kun `true` for disse lag. Når en verden indlæses, flytter spillet objekter fra disse lag til `Default` i scenen, i prefabs, som verdenen spawner senere, og i terrænets træprototyper. Spejlkomponenten placerer selv verdensspejle på lag 14. Se [CVR Mirror](/cck/components/cvr-mirror).

Lua følger samme regel under kørsel. En skrivning til `GameObject.layer` med et internt lag kaster `InternalLayerUsedException`. Lua kan sætte alle øvrige lag, også på props og avatarer, fordi spillet kun kontrollerer deres lag ved indlæsning.

## Kollisionsmatrix [#the-collision-matrix]

Spillet ændrer kun kollisioner, der omfatter mindst ét indholdslag (16 til 31). Spillets egne fysikindstillinger styrer altid kollisioner mellem lag 0 til 15, og indhold kan ikke ændre dem.

Uden en brugerdefineret matrix kolliderer alle lag med lag 16 til 31 undtagen `UI` (5) og `UIInternal` (15). Når **Use Advanced Settings** og **Use Custom Collision Matrix** er slået til i [CVR World](/cck/components/cvr-world), bruger spillet din `collisionMatrix` for disse par. Indstil først matrixen under Physics i Unitys Project Settings, og brug Capture Collision Matrix før upload, så CCK kopierer indstillingerne.

| Matrixrække | Virkning i spillet |
|------------|----------------|
| Et vilkårligt lag mod lag 16 til 31 | Spillet sætter `Physics.IgnoreLayerCollision` ud fra tabellen. |
| `PlayerLocal` (8) mod lag 16 til 31 | Afgør også, om den lokale spillercontroller og tredjepersonskameraet kolliderer med indholdslaget. |
| Par mellem lag 0 til 15 | Spillet ignorerer rækken og beholder egne indstillinger. |

Spillet anvender matrixen ved indlæsning af verdenen og gendanner standardmatrixen, når det indlæser en verden uden avancerede indstillinger.

## Kameraer og laget Camera Only [#cameras-and-the-camera-only-layer]

Spillet ignorerer referencekameraets culling mask. Spillerkameraet renderer alle lag undtagen 12 (`Camera Only`), 13 og 15. Uden referencekamera bruger spillet standardmasken, som også udelader de tre lag. Spillerkameraets efterbehandling medtager altid spillets volumen på lag 13 og læser aldrig volumener på lag 12.

Det bærbare kamera tager udgangspunkt i spillerkameraets maske, tilføjer lag 12 og fjerner lag 15. Kameraet har egne kontakter til `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) og `PlayerNetwork` (10) og læser post-process-volumener på lag 12. Banekameraet tilføjer også lag 12 og fjerner 5 og 15.

Kun det bærbare kamera og dets banetilstand viser objekter på `Camera Only`, f.eks. skjulte hjælpeobjekter, fotobaggrunde eller et post-process-volumen, der kun skal påvirke billeder. Spejle viser kun laget, hvis deres refleksionsmaske omfatter det, og CCK advarer i så fald.

## Relaterede sider [#related]

[Indholdsfiltrering](/cck/content-filtering) beskriver de trin ved indlæsning, der flytter objekter mellem lag. [CVR Mirror](/cck/components/cvr-mirror) beskriver spejlets håndtering af lag.

## Kilde [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` og `ABI_RC.Systems.Camera.PortableCamera` i `Assembly-CSharp.dll`.
