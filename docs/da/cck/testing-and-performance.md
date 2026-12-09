---
title: "Test og ydeevne"
description: "Spillets værktøjer til test og optimering af indhold, herunder Shader Performance Viewer, advarsler om manglende SPI-understøttelse, MockHMD, gizmoer, lokale testbuilds, offlineprops og startparametre."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR har værktøjer til at kontrollere indhold direkte i spillet. Her finder du værktøjernes placering, hvad de viser, og hvad andre spillere ser under en test.

De fleste renderingværktøjer ligger i Quick Menu på fanen Toolbox under Developer Tools. Det gælder Toggle MockHMD, Force Multi-Pass og siden Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer lægger et varmekort over spillerens synsfelt på desktop og i VR for at vise shaderbelastningen. Åbn Quick Menu, vælg Toolbox og derefter Developer Tools, og åbn Shader Performance Viewer. Den øverste kontakt slår visningen til eller fra.

Spillet genindlæser verdenen, når visningen slås til eller fra, og låser kontakten i 5 sekunder efter hvert tryk. Første gang du slår visningen til i en session, klargør spillet alle shadere før indlæsning. Den første genindlæsning kan derfor tage mærkbart længere tid. Loggen angiver tidsforbruget på en linje, der begynder med `Shader warmup completed in`.

Værktøjet har fire visninger og viser kun én ad gangen. Knappen til den aktive visning er nedtonet. Instructions er standard.

| Visning | Værdi pr. pixel | Varmekortets standardinterval |
| --- | --- | --- |
| Instruction Visualizer | Samlet antal shaderinstruktioner for pixlen på tværs af alle tegneoperationer, som berørte den. | 8192 |
| Texture Fetch Visualizer | Antal teksturopslag, som shaderne udførte for pixlen. | 256 |
| Overdraw Visualizer | Antal gange, der blev skrevet til pixlen. | 128 |
| Surface Instruction Visualizer | Antal instruktioner i den sidste tegneoperation, der skrev til pixlen. Det viser belastningen fra den synlige overflades shader uden lagene bagved. | 2048 |

Skyderen Heatmap Range angiver den højeste værdi i varmekortets skala. Skalaen er eksponentiel efter `2^(16 × slider)` og går fra 16 til 65536. Teksten over skyderen viser den aktuelle værdi. Værktøjet viser højere værdier med cyan. Når en visning vælges, gendanner værktøjet dens standardværdi fra tabellen.

Brug visningerne i denne rækkefølge ved en typisk test.

1. Indlæs din avatar eller verden, og stil dig, hvorfra du normalt vil se indholdet.
2. Slå visningen til, og vent på, at spillet genindlæser verdenen.
3. Start med Surface Instruction for at finde det mest krævende materiale. Skift derefter til Instructions for at se den samlede belastning fra gennemsigtige effekter i flere lag.
4. Kontrollér Overdraw for partikler, hårflader, pelslag og gennemsigtige flader i flere lag. De er typiske årsager til gentagne skrivninger til samme pixel.
5. Slå visningen fra, når testen er færdig. Spillet genindlæser verdenen igen.

## Indhold uden single pass instanced-understøttelse [#content-without-single-pass-instanced-support]

Spillet renderer VR med single pass instanced-stereo (SPI). Indhold bygget før skiftet kan blive vist forkert i VR, f.eks. kun i ét øje. API’et gemmer en kompatibilitetsversion for hver upload (`NotSpi`, `ShouldBeSpi` eller `Unity2022` i `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Spillet advarer om og tilpasser visningen af indhold mærket `NotSpi`. Flaget kommer fra uploaden, så spillet kontrollerer ikke de enkelte shadere for at vise advarslen.

| Situation | Virkning |
| --- | --- |
| Detaljesider for avatarer og props | Siden får besked om, at uploaden er `NotSpi`, så menuen kan advare, før spilleren tager avataren på eller spawner proppen. |
| Verdensdetaljer | Verdensdataene bærer samme flag. |
| Skift til VR i en `NotSpi`-verden | Dialogen »NonSpi World Detected« advarer om langsommere rendering med flere gennemløb, og om at spillet ikke udskifter shadere på avatarer og props i verdenen. |
| `NotSpi`-verden i VR | Spillet bruger sin manuelle reservetilstand med flere rendergennemløb. |
| `NotSpi`-avatarer og props i en SPI-verden i VR | Spillet forsøger at udskifte shaderne med egnede alternativer. Loggen markerer det med assetfilterlinjen `AF0010`, som er beskrevet under [Spillogfiler](/logs/). |
| Desktop | Spillet anvender ingen afhjælpning. |

Spillet filtrerer shadere på samme måde for materialer, der indsættes via animation, som for materialer, objektet har ved start. Spillet udskifter derfor også materialer, som en animation indsætter.

Force Multi-Pass under Developer Tools får spillet til at bruge den manuelle reservetilstand i alle verdener, som om de var `NotSpi`. Indstillingen virker kun i VR og fordobler renderingsarbejdet. Spillet beder om bekræftelse første gang, du slår den til. Brug den til at sammenligne visningen med og uden reservetilstanden.

## MockHMD [#mockhmd]

MockHMD simulerer stereorendering med venstre og højre øje på desktop, så du kan kontrollere shaderne uden et headset. Tryk på Toggle MockHMD under Developer Tools. Spillet beder om bekræftelse og spørger igen, hvis du er i VR, fordi skiftet afslutter VR. Tryk igen for at gå tilbage til almindelig Desktop-tilstand.

Når MockHMD er aktiv, bruger spillet fortsat desktopstyring og desktopmenuer. Spillet bruger ingen af afhjælpningerne for manglende SPI-understøttelse, så indholdets egne shadere vises som ved stereorendering. Ældre indhold fra andre skabere kan derfor se forkert ud under testen.

Brug startparameteren `--xrloader=mockhmd` for at starte spillet direkte i MockHMD. WASM-scripts kan genkende kameraets renderingstilstand via `CVRCameraRenderingMode.MockHMD`. Se [CVR Camera](/wasm/api/cvr-camera).

## Gizmoer under kørsel [#runtime-gizmos]

Gizmoer under kørsel viser bl.a. triggerzoner, pointerformer, grebsområder, interaktionsafstande, bevægelsesforældre, fysikpåvirkere og skadesstråler. Spillet slår visningen fra som standard. Slå den til under Experimental, hvor hver gizmotype også har en separat kontakt.

| Indstilling | Standard | Virkning |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | Fra | Hovedkontakt. Spillet tegner intet, når den er slået fra. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | Fra | Tegner gizmoer foran geometrien, så den ikke skjuler dem. |
| Show text (`ExperimentalGizmosShowText`) | Til | Tegner de tekstetiketter, som nogle gizmoer tilføjer. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | Til | Tegner gizmoer for objekter på din egen avatar. Slå indstillingen fra, hvis dine pointere og triggere dækker det, du vil se. |

Kontakterne for de enkelte typer er slået til som standard.

| Indstilling for gizmotype | Omfang |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pointere (alle kontaktsendere, se [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Triggere på avatarer ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Triggere på props ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) samt skadetal på [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) og [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Lua-scripts, der tegner deres egne gizmoer. Se [DebugAPI](/lua/api/debug-api). |

Kontaktsystemet tegner kun gizmoer for pointere og triggere inden for 15 m af dit kamera. Det tegner triggergizmoer på avatarer og props.

Show Own Gizmos filtrerer efter lag. Når indstillingen er slået fra, springer spillet gizmoer på den lokale spillers lag (lag 8, som din egen avatar bruger) over.

### Skjulning af et objekts gizmoer [#hiding-one-objects-gizmo]

Sæt `[NoGizmo]` et vilkårligt sted i GameObjects navn for at skjule runtime-gizmoer for objektets komponenter. Spillet skelner mellem store og små bogstaver og kontrollerer navnet én gang, første gang komponenten aktiveres. En navneændring under kørsel har derfor ingen virkning. Det gælder komponenter, der selv registrerer gizmoer, herunder interaktive objekter, pickups, bevægelsesforældre, fysikpåvirkere, kraftkomponenter, skadesstråler, ben, hjul og Lua-adfærd. Kontaktsystemet tegner pointer- og triggergizmoer uden at læse navnet.

## Test af lokale builds [#testing-local-builds]

Knappen Build & Test i CCK bygger indholdet og sender bundlet til det kørende spil via et `chilloutvr://test/...`-link, så du kan teste uden upload. Funktionen virker til avatarer, verdener og props. HUD viser »Loading local test avatar«, »Loading local test prop« eller »Loading local test world«.

Når du åbner en lokal testverden, afbryder spillet først forbindelsen til din instans. Spillet placerer dig alene i en lokal testinstans, hvis detaljeside kun viser, at der ikke er nogen oplysninger.

### Lokale testavatarer og andre spillere [#local-test-avatars-and-other-players]

Når en lokal testavatar indlæses i en onlineinstans, melder spillet skiftet til serveren som en lokal test uden at sende bundlet. Andre spillere downloader aldrig testbuildet. Deres klienter viser erstatningsavataren for indhold, der ikke kan indlæses, med mærket »Content Incompatible«.

Spillet sender ingen Advanced Avatar Settings, mens du bruger en lokal testavatar, så andre spillere ikke modtager parameterværdierne. Spillet begrænser hyppigheden af avatarskift. Hvis du bygger og tester for hurtigt, viser HUD »Switching avatar too fast« og »Others still see your previous avatar«.

Når du genindlæser en lokal testavatar, henter spillet den igen fra samme fil på disken. Det henter ikke din senest uploadede avatar. Hvis filen mangler, fordi CCK fjerner forrige testbundle, når det opretter et nyt, springer spillet genindlæsningen over og skriver det i loggen.

## Spawning af props offline [#spawning-props-offline]

Du kan spawne uploadede props uden forbindelse til en instans, f.eks. i en lokal testverden. Spillet henter proppens oplysninger fra API’et og spawner den kun lokalt. Spillet synkroniserer intet og regner dig som den, der spawnede proppen, så ejerbegrænset logik kører for dig.

De sædvanlige kontroller gælder stadig. Verdenen skal tillade props, indholdsfilteret skal have props slået til, og verdenen må ikke skjule dem for dig. Dine offlineprops tæller også med i spillerens propgrænse.

Spillet holder offlineprops og instansprops adskilt. Det fjerner props spawnet offline, så snart du opretter forbindelse til en instans, og fjerner props spawnet i instansen, når du afbryder forbindelsen.

## Startparametre til test [#launch-options-for-testing]

Angiv startparametre i spillets Properties i Steam. [ChilloutVR på Linux](/linux) viser indstillingerne til video og VR.

| Startparameter | Virkning |
| --- | --- |
| `--xrloader=mockhmd` | Starter spillet i MockHMD-tilstand. |
| `--safe-mode` | Indlæser standardavataren og standardhjemmeverdenen og slår OSC-serveren fra. Brug parameteren, hvis din avatar eller hjemmeverden får spillet til at gå ned. Hold Left Ctrl, Left Shift og S nede, mens spillet går ind i verdenen efter login, for at indlæse standardavataren og standardverdenen uden startparameteren. |
| `--profile=<name>` | Gemmer loginoplysningerne i en separat fil til profilnavnet, så du kan forblive logget ind på en testkonto ved siden af hovedkontoen. Spillet fjerner tegn, som filnavne ikke må indeholde. |
| `--videoplayer-debug` | Slår detaljeret logning til i VLC-videobagenden. Brug den, hvis en verdens videoafspiller ikke fungerer som forventet. |
