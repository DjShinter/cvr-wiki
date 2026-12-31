---
title: "Lag"
description: "Unity-lag, som ChilloutVR reserverer, tilladte lag for props, håndtering af reserverede lag ved indlæsning af verdener, verdens kollisionsmatrix og laget Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR har afsat de fleste af Unitys 32 lag til bestemte formål. Spillet flytter objekter fra de lag, som indholdet ikke må bruge. Det har betydning, når du opbygger kollisioner i en verden, laver barrierer, der kun stopper spillere, placerer props på særlige lag eller laver objekter, som kun skal kunne ses gennem det bærbare kamera.

## Lagoversigt [#the-layer-table]

CCK skriver lagnavnene i projektets Tag Manager. Lag 6 til 15 får altid CCK's navne igen, mens lag 16 til 31 beholder de navne, du giver dem. Scripts henter lagnumrene fra `CVRLayers` (`CVR.CVRLayers` i Lua, `CVRLayers` i navnerummet `CVR` i WASM). Navnene på lag 13 til 15 afviger fra CCK's, så begge navne fremgår af tabellen.

| Indeks | Navn i CCK-projektet | Navn i `CVRLayers` i scripts | Formål | Tilladt på props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Almindelig geometri. Spillet flytter objekter fra ikke-tilladte lag hertil. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Unitys indbyggede lag. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Raycasts rammer ikke laget. Triggere til [Gravity Zone](/cck/components/gravity-zone) ligger her. Partikler på avatarer og props kolliderer aldrig med det. | ja |
| 3 | (tomt) | `Layer3` | Spillet bruger ikke laget. | nej |
| 4 | `Water` | `Water` | Triggere til [Fluid Volume](/cck/components/fluid-volume) ligger her. | ja |
| 5 | `UI` | `UI` | Brugerflader i verdener og på props. Det bærbare kamera har en særskilt indstilling til laget. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Stopper objekter på `Default`, men lader spillere gå igennem. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Stopper spillere, men lader objekter på `Default` passere. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Din egen avatar og den lokale spillers kollision. | nej |
| 9 | `PlayerClone` | `PlayerClone` | Reserveret af spillet. | nej |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Alle andre spilleres avatarer. | nej |
| 11 | `MirrorReflection` | `MirrorReflection` | Indgår i spejlets forudindstilling Reflect Players. Spillerkameraet renderer også laget. | ja |
| 12 | `Camera Only` | `CameraOnly` | Synligt gennem det bærbare kamera, men usynligt for spilleren selv (se nedenfor). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spillets eget volumen til efterbehandling. | nej |
| 14 | `CVRReserved2` | `CVRReserved3` | Spejle i verdener, så de ikke afspejler hinanden. | nej |
| 15 | `CVRReserved3` | `UIInternal` | Spillets menuer og øvrige interne brugerflade. | nej |
| 16 til 31 | `CVRContent1` til `CVRContent16` | `CVRContent1` til `CVRContent16` | Frit til brug i verdener og omfattet af den brugerdefinerede kollisionsmatrix. | nej |

Spillets egne fysikindstillinger bestemmer adfærden for `PassPlayer` og `BlockPlayer` uden brug af en komponent. Tredjepersonskameraet passerer gennem `PassPlayer` og lag 2, 4 og 8 til 14.

## Avatarer [#avatars]

På avatarer vælger spillet alle lag. Når spillet filtrerer en kopi af din egen avatar, flytter det hvert GameObject til `PlayerLocal` (8). På andre spilleres avatarer flytter det objekterne til `PlayerNetwork` (10). En [Lookalike](/avatars/lookalikes) eller reservefiguren, som vises i stedet for en avatar, bruger de samme lag. `PlayerLocal` (8) bruges til den figur, du selv bærer, mens din avatar indlæses, eller når du forhåndsviser din Lookalike. `PlayerNetwork` (10) bruges til de øvrige spilleres figurer. Forhåndsvisningen af avataren i menuerne ligger på `Camera Only` (12), og forhåndsvisningskameraet renderer kun dette lag. Det samme gælder forhåndsvisningen af Lookalike under avatarens oplysninger.

## Props [#props]

Props må kun bruge lag 0, 1, 2, 4, 5, 6, 7, 11 og 12. Ved indlæsning af en prop flytter spillet alle objekter på øvrige lag til `Default`. Det sker én gang på proppen, som den blev bygget, så spillet kontrollerer ikke lag, som et script efterfølgende sætter.

`MirrorReflection` er tilladt i det aktuelle spilbuild, selv om laget manglede i tidligere udgivelsesnoter.

## Verdener [#worlds]

Verdener må bruge alle lag undtagen de fire, som spillet behandler som interne: 9 (`PlayerClone`), 13, 14 og 15. I scripts returnerer `CVRLayers.IsInternalLayer(layer)` kun `true` for netop disse lag. Ved indlæsning af en verden flytter spillet alle objekter på disse lag til `Default`, både i scenen, i prefabs, som verdenen senere spawner, og i terrænets træprototyper. Spejlkomponenten placerer selv verdensspejle på lag 14 (se [CVR Mirror](/cck/components/cvr-mirror)).

Lua følger samme regel under kørsel. Hvis et script sætter `GameObject.layer` til et internt lag, kaster det undtagelsen `InternalLayerUsedException`. Lua kan sætte alle øvrige lag, også på props og avatarer, fordi spillet kun kontrollerer deres lag under indlæsning. I WASM har skrivemetoden til `GameObject.layer` ingen tilsvarende kontrol. I verdensscripts og propscripts virker den på objekter i dit eget indhold og accepterer alle lag, så kontrollér laget med `CVRLayers.IsInternalLayer`, før du sætter det. I avatarscripts kaster skrivemetoden en undtagelse ligesom alle andre kald med adgangskontrol (se [Tilladelser](/wasm/permissions#avatar-scripts)).

## Kollisionsmatrix [#the-collision-matrix]

Spillet ændrer kun kollisioner, der omfatter mindst ét indholdslag (16 til 31). Spillets egne fysikindstillinger bestemmer altid kollisionerne mellem lag 0 til 15, og du kan ikke ændre dem.

Uden en brugerdefineret matrix kolliderer alle lag med lag 16 til 31, bortset fra `UI` (5) og `UIInternal` (15). Når Use Advanced Settings og Use Custom Collision Matrix er slået til i [CVR World](/cck/components/cvr-world), bruger spillet din `collisionMatrix` til disse lagpar. CCK henter matrixen fra projektets Physics-indstillinger med Capture Collision Matrix. Indstil derfor matrixen under Project Settings i Unity, og hent den med Capture Collision Matrix inden upload.

| Række i matrixen | Virkning i spillet |
|------------|----------------|
| Vilkårligt lag mod lag 16 til 31 | Kollisionen følger indstillingen i tabellen. |
| `PlayerLocal` (8) mod lag 16 til 31 | Bestemmer også, om den lokale spillercontroller og tredjepersonskameraet kolliderer med det pågældende indholdslag. |
| Lagpar mellem 0 og 15 | Spillet ignorerer rækken og beholder sine egne indstillinger. |

Spillet anvender matrixen ved indlæsning af verdenen og gendanner standardmatrixen, når du indlæser en verden uden avancerede indstillinger.

## Kameraer og laget Camera Only [#cameras-and-the-camera-only-layer]

Når verdenen har et referencekamera, ignorerer spillet kameraets culling mask. Spillerkameraet renderer alle lag undtagen 12 (`Camera Only`), 13 og 15. Uden et referencekamera bruger spillet standardmasken, som også udelader de tre lag. Spillerkameraets efterbehandling omfatter altid spillets volumen på lag 13 og læser aldrig volumener på lag 12.

Det bærbare kamera bruger spillerkameraets maske som udgangspunkt, tilføjer lag 12 og fjerner lag 15. Kameraet har særskilte indstillinger til `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) og `PlayerNetwork` (10) og læser volumener til efterbehandling på lag 12. Banekameraet tilføjer også lag 12 og fjerner lag 5 og 15.

Objekter på `Camera Only` er derfor kun synlige gennem det bærbare kamera og dets banetilstand. Det kan f.eks. være skjulte hjælpeobjekter, en baggrund til fotos eller et volumen til efterbehandling, der kun skal påvirke billederne. Spejle afspejler kun laget, hvis deres refleksionsmaske omfatter det. CCK advarer, når et spejl gør det.

## Relaterede sider [#related]

[Indholdsfiltrering](/cck/content-filtering) beskriver de trin under indlæsning, hvor spillet flytter objekter mellem lag. [CVR Mirror](/cck/components/cvr-mirror) beskriver håndteringen af spejllag.
