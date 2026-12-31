---
title: "Lag"
description: "Lagene i Unity som ChilloutVR reserverer, hvilke lag propper kan bruke, hva som skjer med reserverte lag når en verden lastes inn, verdens kollisjonsmatrise og laget Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR har gitt de fleste av Unitys 32 lag en fast funksjon, og spillet flytter objekter fra lag som innholdet ikke har lov til å bruke. Lagene er viktige når du setter opp kollisjoner i en verden, lager hindringer som bare stopper spillere, bygger propper som skal ligge på et bestemt lag, eller lager objekter som bare skal vises i det bærbare kameraet.

## Lagoversikt [#the-layer-table]

CCK skriver lagnavnene inn i Tag Manager i prosjektet. Lag 6 til 15 får alltid tilbake navnene fra CCK, mens lag 16 til 31 beholder navnene du gir dem. Skript henter lagnumrene fra `CVRLayers` (`CVR.CVRLayers` i Lua, `CVRLayers` i navnerommet `CVR` i WASM). For lag 13 til 15 avviker navnene fra dem i CCK, så tabellen viser begge.

| Indeks | Navn i CCK-prosjekt | `CVRLayers`-navn i skript | Funksjon | Tillatt på propper |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Vanlig geometri. Spillet flytter objekter på lag som ikke er tillatt, hit. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Innebygd lag i Unity. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Treff fra raycasts registreres ikke. Utløsere for [Gravity Zone](/cck/components/gravity-zone) ligger her. Partikler på avatarer og propper kolliderer aldri med laget. | ja |
| 3 | (tomt) | `Layer3` | Brukes ikke av spillet. | nei |
| 4 | `Water` | `Water` | Utløsere for [Fluid Volume](/cck/components/fluid-volume) ligger her. | ja |
| 5 | `UI` | `UI` | Grensesnitt i verdener og på propper. Det bærbare kameraet har et eget valg for å vise laget. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Stopper `Default`, men lar spillere passere. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Stopper spillere, men slipper gjennom `Default`. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Egen avatar og den lokale spillerens kollisjon. | nei |
| 9 | `PlayerClone` | `PlayerClone` | Reservert av spillet. | nei |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Andre spilleres avatarer. | nei |
| 11 | `MirrorReflection` | `MirrorReflection` | Inngår i speilets forhåndsinnstilling Reflect Players. Spillerkameraet gjengir også laget. | ja |
| 12 | `Camera Only` | `CameraOnly` | Synlig i det bærbare kameraet, men ikke direkte for spilleren (se nedenfor). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spillets eget etterbehandlingsvolum. | nei |
| 14 | `CVRReserved2` | `CVRReserved3` | Speil i verdenen, slik at de ikke speiler hverandre. | nei |
| 15 | `CVRReserved3` | `UIInternal` | Spillets menyer og øvrige interne grensesnitt. | nei |
| 16 til 31 | `CVRContent1` til `CVRContent16` | `CVRContent1` til `CVRContent16` | Fritt tilgjengelige for verdener og omfattet av den egendefinerte kollisjonsmatrisen. | nei |

Fysikkinnstillingene i spillet bestemmer hvordan `PassPlayer` og `BlockPlayer` fungerer, uten at det trengs en komponent. Tredjepersonskameraet passerer gjennom `PassPlayer` samt lag 2, 4 og 8 til 14.

## Avatarer [#avatars]

Du kan ikke velge lag for avatarer. Når spillet filtrerer en avatarkopi, flytter det alle GameObjects i kopien til `PlayerLocal` (8) hvis det er din avatar, og til `PlayerNetwork` (10) hvis avataren tilhører en annen spiller. En [Lookalike](/avatars/lookalikes) eller reservefiguren som vises i stedet for en avatar, bruker de samme lagene. Spillet bruker `PlayerLocal` (8) for figuren du selv bruker mens avataren din lastes inn eller mens du forhåndsviser Lookaliken din, og `PlayerNetwork` (10) for alle andres figurer. Spillet legger forhåndsvisningen av avataren i menyene på `Camera Only` (12), og forhåndsvisningskameraet gjengir bare dette laget. Forhåndsvisningen av Lookaliken i detaljvisningen for avataren fungerer på samme måte.

## Propper [#props]

Propper kan bare bruke lag 0, 1, 2, 4, 5, 6, 7, 11 og 12. Ved innlasting av en prop flytter spillet alle objekter på øvrige lag til `Default`. Dette skjer én gang på proppen slik du bygde den, så lag som et skript setter senere, kontrolleres ikke på nytt.

I gjeldende spillbuild inngår `MirrorReflection` i listen, selv om det manglet i eldre versjonsmerknader.

## Verdener [#worlds]

Verdener kan bruke alle lag unntatt de fire som spillet regner som interne, nemlig 9 (`PlayerClone`), 13, 14 og 15. I skript returnerer `CVRLayers.IsInternalLayer(layer)` verdien `true` for akkurat disse lagene. Når verdenen lastes inn, flytter spillet alle objekter på disse lagene til `Default`, både i scenen, i prefaber som verdenen setter ut senere, og i prototyper for terrengtrær. Speilkomponenten plasserer selv verdensspeil på lag 14 (se [CVR Mirror](/cck/components/cvr-mirror)).

Lua følger samme regel under kjøring. Hvis et skript setter `GameObject.layer` til et internt lag, kastes unntaket `InternalLayerUsedException`. Lua kan sette alle andre lag, også på propper og avatarer, fordi kontrollene for propper og avatarer bare utføres ved innlasting. Setteren for `GameObject.layer` i et WASM-skript har ingen slik kontroll. I verdens- og propskript fungerer den på objekter i eget innhold og godtar alle lag, så sjekk med `CVRLayers.IsInternalLayer` før du setter laget. I avatarskript kaster setteren et unntak, i likhet med alle kall med tilgangskontroll (se [Tillatelser](/wasm/permissions#avatar-scripts)).

## Kollisjonsmatrisen [#the-collision-matrix]

Spillet endrer bare kollisjoner som involverer minst ett innholdslag (16 til 31). Kollisjoner mellom lagene 0 til 15 følger alltid spillets egne fysikkinnstillinger og kan ikke endres.

Uten en egendefinert matrise kolliderer alle lag med lagene 16 til 31, unntatt `UI` (5) og `UIInternal` (15). Når Use Advanced Settings og Use Custom Collision Matrix er på i [CVR World](/cck/components/cvr-world), bruker spillet din `collisionMatrix` for disse lagparene. CCK fyller matrisen med Physics-innstillingene i prosjektet ved hjelp av Capture Collision Matrix. Sett først opp matrisen i Project Settings i Unity, og hent den inn før du laster opp.

| Matriserad | Virkning i spillet |
|------------|----------------|
| Vilkårlig lag mot lag 16 til 31 | Kollisjoner følger innstillingene i matrisen. |
| `PlayerLocal` (8) mot lag 16 til 31 | Avgjør også om den lokale spillerkontrolleren og tredjepersonskameraet kolliderer med innholdslaget. |
| Par mellom lagene 0 til 15 | Spillet ignorerer oppføringene og beholder sine egne innstillinger. |

Spillet setter matrisen når verdenen lastes inn, og gjenoppretter standardmatrisen når du går inn i en verden uten avanserte innstillinger.

## Kameraer og laget Camera Only [#cameras-and-the-camera-only-layer]

Når verdenen har et referansekamera, ignorerer spillet kameraets culling-maske. Spillerkameraet gjengir alle lag unntatt 12 (`Camera Only`), 13 og 15. Uten referansekamera bruker spillet standardmasken, som utelater de samme tre lagene. Etterbehandlingen for spillerkameraet omfatter alltid spillets volum på lag 13, og kameraet leser aldri volumer på lag 12.

Det bærbare kameraet tar utgangspunkt i masken for spillerkameraet, legger til lag 12 og fjerner lag 15. Kameraet har egne vekslevalg for `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) og `PlayerNetwork` (10), og leser etterbehandlingsvolumer på lag 12. Banekameraet legger også til lag 12 og fjerner lag 5 og 15.

Innhold på `Camera Only` er dermed bare synlig i det bærbare kameraet og banemodusen. Dette kan være skjulte hjelpeobjekter, en bakgrunn for bilder eller et etterbehandlingsvolum som bare gjelder bilder. Speil gjengir innholdet bare hvis laget inngår i refleksjonsmasken, og CCK varsler når et speil har laget i masken.

## Relaterte emner [#related]

[Innholdsfiltrering](/cck/content-filtering) beskriver filtreringen ved innlasting som flytter objekter mellom lag. [CVR Mirror](/cck/components/cvr-mirror) beskriver hvordan speil håndterer lagene.
