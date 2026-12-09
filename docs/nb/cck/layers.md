---
title: "Lag"
description: "Unity-lagene ChilloutVR reserverer, lagene propper kan bruke, håndtering av reserverte lag ved innlasting, kollisjonsmatrisen og laget Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR har satt av de fleste av Unitys 32 lag til bestemte formål. Spillet flytter objekter fra lag innholdet ikke kan bruke. Ta hensyn til lagene når du bygger kollisjoner i en verden, sperrer som bare skal stoppe spillere, propper som skal beholde et bestemt lag, eller objekter som bare skal vises i det bærbare kameraet.

## Lagoversikt [#the-layer-table]

CCK skriver lagnavnene til prosjektets Tag Manager. CCK gjenoppretter alltid navnene sine på lag 6 til 15, mens lag 16 til 31 beholder navnene du gir dem. Konstantene i spillets `ABI_RC.Core.CVRLayers` bruker andre navn for lag 13 til 15, så tabellen viser begge navnene.

| Indeks | Navn i et CCK-prosjekt | Spillkonstant | Bruk | Tillatt på propper |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Vanlig geometri. Spillet flytter objekter på lag de ikke kan bruke, hit. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Innebygd lag i Unity. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Strålekast treffer ikke laget. Her ligger utløserne til [Gravity Zone](/cck/components/gravity-zone). Partikler på avatarer og propper kolliderer aldri med laget. | ja |
| 3 | (tomt) | `Layer3` | Spillet bruker ikke laget. | nei |
| 4 | `Water` | `Water` | Her ligger utløserne til [Fluid Volume](/cck/components/fluid-volume). | ja |
| 5 | `UI` | `UI` | Grensesnitt i verdener og på propper. Det bærbare kameraet har et eget vekslevalg for laget. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Stopper `Default`, men lar spillere passere. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Stopper spillere, men lar `Default` passere. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Din egen avatar og den lokale spillerens kollisjon. | nei |
| 9 | `PlayerClone` | `PlayerClone` | Reservert av spillet. | nei |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Andre spilleres avatarer. | nei |
| 11 | `MirrorReflection` | `MirrorReflection` | Inngår i speilets forhåndsinnstilling **Reflect Players**. Spillerkameraet gjengir også laget. | ja |
| 12 | `Camera Only` | `CameraOnly` | Synlig i det bærbare kameraet, men ikke for spillerens øyne (se nedenfor). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spillets eget etterbehandlingsvolum. | nei |
| 14 | `CVRReserved2` | `CVRReserved3` | Speil i verdener, slik at de ikke speiler hverandre. | nei |
| 15 | `CVRReserved3` | `UIInternal` | Spillets menyer og øvrige interne grensesnitt. | nei |
| 16 til 31 | `CVRContent1` til `CVRContent16` | `CVRContent1` til `CVRContent16` | Til fri bruk i verdener og omfattet av den egendefinerte kollisjonsmatrisen. | nei |

Fysikkinnstillingene i spillet styrer `PassPlayer` og `BlockPlayer`. Siden de innstillingene ligger utenfor spillkoden, følger denne beskrivelsen versjonsmerknadene. Fra 2024r174 kolliderer `PassPlayer` også med `Ignore Raycast`, og spillmenyene kolliderer ikke lenger med noen av de to lagene PassPlayer og BlockPlayer. En sperre på disse lagene kommer dermed ikke i veien for menyene. Tredjepersonskameraet passerer gjennom `PassPlayer` og lag 2, 4 og 8 til 14.

## Avatarer [#avatars]

Avatarer har ingen valgfrie lag. Når spillet filtrerer en avatarkopi, flytter det alle GameObjects i kopien til `PlayerLocal` (8) hvis avataren er din, og til `PlayerNetwork` (10) hvis den tilhører en annen. Reserveavataren for blokkerte avatarer følger samme regler. Spillet legger avatarforhåndsvisningen i menyene på `Camera Only` (12), og forhåndsvisningskameraet gjengir bare det laget.

## Propper [#props]

Propper kan bare bruke lag 0, 1, 2, 4, 5, 6, 7, 11 og 12 (masken `6391` i `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Når spillet filtrerer en proppakke, flytter det alle objekter på andre lag til `Default`. Det skjer én gang på selve prefaben og gjelder dermed alt proppen inneholder.

Gjeldende spillbuild har `MirrorReflection` på listen, selv om eldre versjonsmerknader utelot laget.

## Verdener [#worlds]

Verdener kan bruke alle lag unntatt de fire spillet regner som interne. Det er lag 9 (`PlayerClone`), 13, 14 og 15. `CVRLayers.IsInternalLayer` returnerer `true` for akkurat disse lagene. Ved innlasting flytter spillet alle objekter på slike lag til `Default`, både i scenen, i prefaber verdenen setter ut senere, og i prototypene for terrengtrær. Speilkomponenten plasserer selv verdensspeil på lag 14 (se [CVR Mirror](/cck/components/cvr-mirror)).

Lua følger samme regel under kjøring. Når et skript setter `GameObject.layer` til et internt lag, kaster spillet `InternalLayerUsedException`. Lua kan sette alle andre lag, også på propper og avatarer, fordi de egne lagkontrollene for propper og avatarer bare kjører ved innlasting.

## Kollisjonsmatrisen [#the-collision-matrix]

Spillet endrer bare kollisjoner der minst ett lag er et innholdslag (16 til 31). Kollisjoner mellom lag 0 til 15 følger alltid spillets egne fysikkinnstillinger og kan ikke endres.

Uten en egendefinert matrise kolliderer alle lag med lag 16 til 31, unntatt `UI` (5) og `UIInternal` (15). Når både **Use Advanced Settings** og **Use Custom Collision Matrix** er på i [CVR World](/cck/components/cvr-world), bruker spillet `collisionMatrix` for disse lagparene. CCK fyller den fra Physics-innstillingene i prosjektet med Capture Collision Matrix. Sett derfor opp matrisen under Project Settings i Unity og hent den inn før du laster opp.

| Matriserad | Virkning i spillet |
|------------|----------------|
| Vilkårlig lag mot 16 til 31 | Spillet setter `Physics.IgnoreLayerCollision` ut fra matrisen. |
| `PlayerLocal` (8) mot 16 til 31 | Avgjør også om den lokale spillerkontrolleren og tredjepersonskameraet kolliderer med innholdslaget. |
| Par mellom lag 0 til 15 | Spillet ignorerer oppføringene og beholder sine egne innstillinger. |

Spillet setter matrisen ved innlasting av verdenen og gjenoppretter standardmatrisen når du laster inn en verden uten avanserte innstillinger.

## Kameraer og laget Camera Only [#cameras-and-the-camera-only-layer]

Når verdenen har et referansekamera, ignorerer spillet kameraets culling mask. Spillerkameraet gjengir alle lag unntatt 12 (`Camera Only`), 13 og 15. Uten referansekamera bruker spillet standardmasken, som også utelater disse tre lagene. Spillerkameraet bruker alltid spillets eget etterbehandlingsvolum på lag 13 og leser aldri volumer på lag 12.

Det bærbare kameraet tar utgangspunkt i masken til spillerkameraet, legger til lag 12 og fjerner lag 15. Det har egne vekslevalg for `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) og `PlayerNetwork` (10), og leser etterbehandlingsvolumer på lag 12. Banekameraet legger også til lag 12 og fjerner lag 5 og 15.

Objekter på `Camera Only` vises dermed bare i det bærbare kameraet og i banemodus. Det kan være skjulte hjelpeobjekter, en bakgrunn for bilder eller et etterbehandlingsvolum som bare skal gjelde bilder. Speil gjengir laget bare hvis refleksjonsmasken omfatter det. CCK varsler hvis et speil har laget i masken.

## Relaterte emner [#related]

[Innholdsfiltrering](/cck/content-filtering) beskriver rundene med innlastingsfiltrering som flytter objekter mellom lag. [CVR Mirror](/cck/components/cvr-mirror) beskriver hvordan speil håndterer lag.

## Kilde [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` og `ABI_RC.Systems.Camera.PortableCamera` i `Assembly-CSharp.dll`.
