---
title: "Verktøy for testing og ytelse"
description: "Verktøy i spillet for testing og optimalisering av innhold, med Shader Performance Viewer, varsler om manglende SPI-støtte, MockHMD, gizmoer, lokale testbygg, propper i frakoblet modus og oppstartsalternativer."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR har verktøy for å teste innhold direkte i spillet. Her finner du verktøyene, hva de viser, og hva andre spillere ser mens du tester.

De fleste gjengivelsesverktøyene ligger i hurtigmenyen under Toolbox, i kategorien Developer Tools. Der finner du Toggle MockHMD, Force Multi-Pass og siden Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer viser hvor krevende shaderne er som et varmekart over synsfeltet, både i Desktop-modus og i VR. Åpne hurtigmenyen, gå til Toolbox og deretter Developer Tools, og åpne Shader Performance Viewer. Den store bryteren øverst slår visningen av og på.

Spillet laster inn gjeldende verden på nytt når du slår visningen av eller på, og låser bryteren i fem sekunder etter hvert trykk. Første gang du slår på visningen i en økt, klargjør spillet alle shaderne før det laster inn verdenen. Den første innlastingen kan derfor ta merkbart lengre tid. Du finner tidsbruken i loggen på linjen som starter med `Shader warmup completed in`.

Verktøyet har fire visninger. Bare én er aktiv om gangen, og knappen for den aktive visningen er nedtonet. Instructions er standardvisningen.

| Visning | Verdi per piksel | Standardområde for varmekartet |
| --- | --- | --- |
| Instruction Visualizer | Antall shaderinstruksjoner som kjørte for pikselen, summert over alle tegnekall som berørte den. | 8192 |
| Texture Fetch Visualizer | Antall ganger shaderne samplet en tekstur for pikselen. | 256 |
| Overdraw Visualizer | Antall ganger et tegnekall skrev til pikselen. | 128 |
| Surface Instruction Visualizer | Antall instruksjoner i det siste tegnekallet som skrev til pikselen. Viser kostnaden for shaderen på den synlige overflaten alene. | 2048 |

Glidebryteren Heatmap Range setter verdien som tilsvarer toppen av varmekartet. Skalaen er eksponentiell, `2^(16 × slider)`, fra 16 på laveste innstilling til 65536 på høyeste. Teksten over glidebryteren viser gjeldende verdi. Verdier over området vises i cyan. Når du velger en visning, går glidebryteren tilbake til standardverdien for den visningen.

Slik kan du undersøke hvor gjengivelsen bruker mest ressurser.

1. Last inn avataren eller verdenen og still deg der du vanligvis ser på innholdet.
2. Slå på visningen og vent til verdenen er lastet inn på nytt.
3. Start med Surface Instruction for å finne materialet som krever mest, og bytt deretter til Instructions for å se samlet belastning fra gjennomsiktige effekter i flere lag.
4. Sjekk Overdraw for partikler, hårflater, pelslag og stablede gjennomsiktige flater. Disse fører ofte til at tegnekall skriver til samme piksel flere ganger.
5. Slå av visningen når du er ferdig. Spillet laster da inn verdenen på nytt.

## Innhold uten støtte for Single Pass Instanced [#content-without-single-pass-instanced-support]

Spillet gjengir VR i stereo med Single Pass Instanced (SPI). Eldre innhold som ble bygd før overgangen, kan vises feil i VR, for eksempel bare i ett øye. API-et lagrer en kompatibilitetsversjon for hver opplasting (`NotSpi`, `ShouldBeSpi` eller `Unity2022`, i `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Spillet varsler om innhold merket `NotSpi` og tilpasser gjengivelsen. Varselet bygger på flagget for opplastingen og sjekker ikke hver shader.

| Situasjon | Virkemåte |
| --- | --- |
| Detaljsider for avatarer og propper | Siden mottar `NotSpi`-flagget for opplastingen, slik at menyen kan varsle før du tar avataren på eller setter ut proppen. |
| Verdensdetaljer | Verdensdataene har samme flagg. |
| Overgang til VR i en `NotSpi`-verden | Dialogen «NonSpi World Detected» varsler om at spillet bruker langsommere gjengivelse med flere pass og lar shadere på avatarer og propper stå urørt i verdenen. |
| `NotSpi`-verden i VR | Spillet bruker sin manuelle reservegjengivelse med flere pass. |
| `NotSpi`-avatarer og propper i en SPI-verden i VR | Spillet forsøker å erstatte shaderne med kompatible varianter. I loggen vises dette som innholdsfiltermeldingen `AF0010` som er beskrevet under [Spillogger](/logs/). |
| Desktop | Spillet bruker ingen kompatibilitetstiltak. |

Animerte materialbytter går gjennom samme shaderfiltrering som materialene objektet har fra starten. Spillet erstatter derfor også shadere i materialer animasjonen setter inn.

Force Multi-Pass under Developer Tools lar alle verdener bruke den manuelle reservegjengivelsen med flere pass, som om de var `NotSpi`-verdener. Innstillingen virker bare i VR og dobler gjengivelsesarbeidet. Spillet ber om bekreftelse første gang du slår den på. Bruk den til å sammenligne hvordan innholdet ser ut med og uten reservemodusen.

## MockHMD [#mockhmd]

MockHMD simulerer stereogjengivelse i Desktop-modus med et venstre og et høyre øye, så du kan sjekke om shaderne virker i stereo uten å ta på et VR-hodesett. Trykk på Toggle MockHMD under Developer Tools. Spillet ber om bekreftelse. Hvis du er i VR, spør det på nytt fordi byttet avslutter VR-modus. Trykk igjen for å gå tilbake til vanlig Desktop-modus.

Med MockHMD aktiv behandler spillet deg fortsatt som en spiller i Desktop-modus, med de samme kontrollene og menyene. Spillet bruker ingen av kompatibilitetstiltakene for innhold uten SPI-støtte i denne modusen. Dermed ser du hvordan shaderne i innholdet faktisk gjengis i stereo, men eldre innhold fra andre skapere kan se feil ut mens du tester.

Du kan også starte spillet direkte i MockHMD med oppstartsalternativet `--xrloader=mockhmd`. WASM-skript kan se at kameraet gjengir i denne modusen via `CVRCameraRenderingMode.MockHMD`. Se [CVR Camera](/wasm/api/cvr-camera).

## Gizmoer under kjøring [#runtime-gizmos]

Gizmoene viser formen og tilstanden til flere CCK-komponenter mens spillet kjører. Det omfatter blant annet triggervolumer, pekerformer, grepsområder, interaksjonsrekkevidde, bevegelsesforeldre, Physics Influencer og skadestråler. Gizmoene er av som standard. Slå dem på under Experimental. Der har også hver gizmotype et eget vekslevalg.

| Innstilling | Standard | Virkning |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | av | Hovedbryter. Spillet tegner ingen gizmoer mens den er av. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | av | Tegner gizmoer foran geometrien, slik at den ikke skjuler dem. |
| Show text (`ExperimentalGizmosShowText`) | på | Tegner tekstetikettene som enkelte gizmoer legger til. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | på | Tegner gizmoer for objekter på din egen avatar. Slå av hvis dine egne utløsere og pekere kommer i veien for det du ser på. |

Vekslevalgene for de enkelte typene er alle på som standard.

| Innstilling for gizmotype | Omfang |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pekere (alle kontaktsendere, se [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Utløsere som tilhører en avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Utløsere som tilhører en prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) og skadetall på [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) og [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Lua-skript som tegner sine egne gizmoer, se [DebugAPI](/lua/api/debug-api) |

Kontaktsystemet tegner gizmoer for pekere og utløsere bare når kontaktene ligger innenfor 15 meter fra kameraet. Det tegner utløsergizmoer på både avatarer og propper.

Show Own Gizmos følger lagene. Når innstillingen er av, hopper spillet over gizmoer på det lokale spillerlaget (lag 8, der avataren din ligger).

### Skjuling av gizmoer på enkeltobjekter [#hiding-one-objects-gizmo]

Legg `[NoGizmo]` hvor som helst i navnet på et GameObject for å hindre spillet i å tegne gizmoer under kjøring for komponentene på objektet. Spillet skiller mellom store og små bokstaver og sjekker navnet bare første gang komponenten aktiveres. Navneendringer under kjøring får derfor ingen virkning. Dette gjelder komponenter som registrerer egne gizmoer under kjøring, som interaktive komponenter, gripeobjekter, bevegelsesforeldre, Physics Influencer, Force Applicator, skadestråler, CVR Leg, hjul og Lua-komponenter. Kontaktsystemet tegner gizmoer for pekere og utløsere uten å lese objektnavnet.

## Testing av lokale bygg [#testing-local-builds]

Knappen Build & Test i CCK bygger innholdet og sender pakken til spillet via en `chilloutvr://test/...`-lenke, slik at du kan prøve innholdet uten opplasting. Funksjonen virker for avatarer, verdener og propper. HUD-en viser «Loading local test avatar», «Loading local test prop» eller «Loading local test world».

Når du åpner en lokal testverden, kobler spillet deg først fra instansen. Du kommer alene inn i en lokal testinstans, og detaljsiden for instansen opplyser bare at ingen detaljer er tilgjengelige.

### Lokale testavatarer og andre spillere [#local-test-avatars-and-other-players]

Hvis du laster inn en lokal testavatar mens du er i en nettinstans, melder spillet byttet til serveren som en lokal test. Andre spillere laster aldri ned testbygget ditt. Klientene deres viser reserveavataren for innhold de ikke kan laste inn, merket «Content Incompatible».

Spillet sender ikke Advanced Avatar Settings mens du bruker en lokal testavatar, så andre mottar ingen av parameterverdiene dine. Spillet begrenser hvor ofte du kan bytte avatar. Hvis du bygger og tester for raskt, viser HUD-en «Switching avatar too fast» med «Others still see your previous avatar».

Når du laster inn en lokal testavatar på nytt, leser spillet samme fil fra disken. Det henter ikke den sist opplastede avataren. Hvis filen mangler, skjer det ingen ny innlasting, og spillet skriver det i loggen. CCK sletter forrige testpakke når den bygger en ny.

## Utsetting av propper uten tilkobling [#spawning-props-offline]

Du kan sette ut propper du har lastet opp selv mens du ikke er koblet til en instans, for eksempel i en lokal testverden. Spillet henter proppens detaljer fra API-et og setter den ut lokalt uten synkronisering. Du regnes som spilleren som satte den ut, så logikk for eieren kjører for deg.

De vanlige sjekkene gjelder fortsatt. Verdenen må tillate propper og kan ikke skjule dem for deg, og propper må være aktivert i innholdsfilteret ditt. Propper du setter ut uten tilkobling, teller også mot grensen per spiller.

Spillet holder propper satt ut uten tilkobling atskilt fra propper i instanser. Det fjerner de frakoblede proppene så snart du kobler til en instans, og fjerner proppene fra instansen når du kobler fra.

## Oppstartsalternativer for testing [#launch-options-for-testing]

Legg oppstartsalternativene inn under Properties for spillet i Steam. [ChilloutVR på Linux](/linux) viser alternativene for video og VR.

| Oppstartsalternativ | Virkning |
| --- | --- |
| `--xrloader=mockhmd` | Starter spillet i MockHMD-modus. |
| `--safe-mode` | Laster standardavataren og standardhjemmeverdenen og slår av OSC-serverinnstillingen. Bruk alternativet hvis avataren eller hjemmeverdenen får spillet til å krasje. Hold inne Left Ctrl, Left Shift og S mens spillet går inn i verdenen etter innlogging for å laste standardavataren og standardverdenen uten oppstartsalternativet. |
| `--profile=<name>` | Lagrer påloggingen i en egen fil for profilnavnet, slik at du kan være pålogget med en testkonto ved siden av hovedkontoen. Spillet fjerner tegn som ikke er tillatt i filnavn. |
| `--videoplayer-debug` | Slår på detaljert logging i VLC-dekoderen når du feilsøker en videospiller i en verden. |
