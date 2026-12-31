---
title: "Test og ydeevne"
description: "Spillets værktøjer til test og optimering af indhold, herunder Shader Performance Viewer, reservetilstanden uden SPI, MockHMD, gizmoer under kørsel, logfiler, lokalt testindhold, forhåndsvisning af Lookalikes, offlineprops og nyttige startparametre."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR har flere værktøjer til at kontrollere indhold direkte i spillet ud over de værktøjer, der findes i Unity-editoren. Her finder du værktøjernes placering, hvad de viser, hvilke logbeskeder der forklarer, hvad der er sket med dit indhold, og hvad andre spillere ser under en test.

De fleste værktøjer til rendering ligger i Quick Menu på fanen Toolbox under Developer Tools. Her findes Toggle MockHMD, Force Multi-Pass og siden Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer viser shaderbelastningen som et varmekort direkte i synsfeltet, både på desktop og i VR. Åbn Quick Menu, vælg Toolbox og derefter Developer Tools, og åbn siden Shader Performance Viewer. Brug den store kontakt øverst til at slå visningen til eller fra.

Spillet genindlæser den aktuelle verden, når visningen slås til eller fra, og kontakten er låst i 5 sekunder efter hvert tryk. Første gang visningen aktiveres i en session, klargør spillet alle shadere før indlæsning af verdenen. Denne genindlæsning kan derfor tage mærkbart længere tid. Spillet skriver tidsforbruget i loggen på en linje, der begynder med `Shader warmup completed in`.

Værktøjet har fire visninger. Kun én kan være aktiv ad gangen, og knappen til den aktive visning er nedtonet. Instructions er standardvisningen.

| Visning | Værdi pr. pixel | Varmekortets standardinterval |
| --- | --- | --- |
| Instruction Visualizer | Det samlede antal shaderinstruktioner, der blev udført for pixlen, summeret over alle renderkald, som berørte den. | 8192 |
| Texture Fetch Visualizer | Antal teksturopslag, shaderne udførte for pixlen. | 256 |
| Overdraw Visualizer | Antal gange, der blev skrevet til pixlen. | 128 |
| Surface Instruction Visualizer | Antal shaderinstruktioner i det sidste renderkald, der skrev til pixlen. Det viser belastningen fra den synlige overflades shader uden bidrag fra alt det bagvedliggende. | 2048 |

Skyderen Heatmap Range bestemmer, hvilken værdi der svarer til varmekortets øvre grænse. Skalaen er eksponentiel efter formlen `2^(16 × slider)` og går fra 16 ved laveste indstilling til 65536 ved højeste. Teksten over skyderen viser den aktuelle værdi. Alle værdier over grænsen vises med cyan. Når en visning vælges, sættes skyderen til visningens standardværdi fra tabellen.

En typisk test bruger visningerne i følgende rækkefølge.

1. Indlæs din avatar eller verden, og stil dig, hvorfra du normalt ser indholdet.
2. Aktivér visningen, og vent på, at spillet genindlæser verdenen.
3. Start med Surface Instruction for at finde det mest krævende enkeltmateriale, og skift derefter til Instructions for at se den samlede belastning fra gennemsigtige effekter i flere lag.
4. Kontrollér partikler, hårflader, pelslag og gennemsigtige flader oven på hinanden med Overdraw. De er typiske årsager til, at der skrives til samme pixel mange gange.
5. Slå visningen fra efter testen. Spillet genindlæser verdenen igen.

## Indhold uden single pass instanced-understøttelse [#content-without-single-pass-instanced-support]

Spillet bruger single pass instanced-stereo (SPI) til rendering i VR. Ældre indhold, der er bygget før overgangen til SPI, kan se forkert ud i VR, f.eks. ved kun at blive vist for det ene øje. API'et kan stadig markere en upload som uden SPI-understøttelse, men spillet advarer ikke længere om disse uploads og udskifter ikke deres shadere. Ifølge udgivelsesnoterne for 2026.6.0 tilpasser ChilloutVRs servere nu sådant indhold, så det kan renderes med SPI (se [Indholdsfiltrering](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Markeringen stammer fra uploaden. Spillet undersøger ikke dine shadere.

| Situation | Virkning |
| --- | --- |
| Verden uden SPI-understøttelse i VR | Spillet bruger sin manuelle reservetilstand med flere rendergennemløb. Ved skift til VR i verdenen beder spillet ikke længere om bekræftelse. |
| Desktop | Spillet foretager ingen tilpasning. |

Indstillingen Force Multi-Pass under Developer Tools tvinger spillet til at bruge den manuelle reservetilstand i alle verdener, som om de manglede SPI-understøttelse. Den virker kun i VR og fordobler arbejdet med rendering. Spillet beder om bekræftelse første gang, indstillingen slås til. Brug den til at sammenligne indholdets udseende med og uden reservetilstanden.

## MockHMD [#mockhmd]

MockHMD simulerer VR-rendering i stereo med venstre og højre øje på desktop, så du kan kontrollere, om dine shadere virker i stereo, uden at tage et headset på. Tryk på Toggle MockHMD under Developer Tools. Spillet beder om bekræftelse og spørger igen, hvis du er i VR på det tidspunkt, da skiftet afslutter VR. Tryk igen for at vende tilbage til almindelig desktoptilstand.

Når MockHMD er aktiv, behandler spillet dig stadig som desktopspiller, så styring og menuer fungerer som på desktop. Spillet bruger ingen af tilpasningerne for manglende SPI-understøttelse fra forrige afsnit, så du ser præcis, hvordan indholdets egne shadere renderes i stereo. Det er formålet med funktionen, men det betyder også, at ældre indhold fra andre skabere kan se forkert ud under brugen.

Spillet kan også startes direkte i MockHMD med startparameteren `--xrloader=mockhmd`. Typen `CVRCameraRenderingMode`, som CCK viser i Unity, med værdien `MockHMD`, findes ikke i det API, WASM-scripts bygges mod. Et script, der bruger typen, kan derfor ikke bygges (se [CVR Camera](/wasm/api/cvr-camera)).

## Gizmoer under kørsel [#runtime-gizmos]

Gizmoer under kørsel viser formen og tilstanden af flere CCK-komponenter direkte i spillet, f.eks. triggerzoner, pointerformer, grebsområder, interaktionsafstande, bevægelsesforældre, fysikpåvirkere og skadesstråler. De er slået fra som standard. Aktivér dem i Settings på fanen Experimental under Runtime Gizmos, hvor hver gizmotype også har sin egen kontakt.

| Indstilling | Standard | Virkning |
| --- | --- | --- |
| Enable Gizmos | Fra | Hovedkontakt. Spillet tegner ingen gizmoer, når den er slået fra. |
| Render on Top | Fra | Tegner gizmoer foran geometrien, så den ikke skjuler dem. |
| Show Text | Til | Viser de tekstetiketter, som nogle gizmoer tilføjer, f.eks. tags for pointere og triggere. |
| Show Own Gizmos | Til | Tegner gizmoer for objekter på din egen avatar. Slå indstillingen fra, hvis dine egne triggere og pointere står i vejen for det, du vil se. |

Alle kontakter til de enkelte gizmotyper er slået til som standard.

| Indstilling for gizmotype | Omfang |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Alle pointere, herunder dem spillet tilføjer på spillere (se [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Triggere, der tilhører en avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Triggere, der tilhører en prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) samt skadetal på [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) og [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Lua-scripts, der tegner deres egne gizmoer. Se [DebugAPI](/lua/api/debug-api) |

Spillet tegner kun gizmoer for pointere og triggere inden for 15 meter af dit kamera. Triggergizmoer tegnes for triggere på avatarer og props og ikke for triggere, der er en del af en verden.

Show Own Gizmos filtrerer efter lag. Når indstillingen er slået fra, springer spillet gizmoer på den lokale spillers lag over (lag 8, som din egen avatar befinder sig på).

### Skjulning af et objekts gizmoer [#hiding-one-objects-gizmo]

Sæt `[NoGizmo]` et vilkårligt sted i navnet på et GameObject for at forhindre spillet i at tegne gizmoer under kørsel for objektets komponenter. Spillet skelner mellem store og små bogstaver og kontrollerer kun navnet, første gang komponenten aktiveres. En navneændring under kørsel har derfor ingen virkning. Det gælder interaktive objekter, gribbare objekter, bevægelsesforældre, fysikpåvirkere, kraftkomponenter, skadesstråler, ben, hjul og Lua-scriptkomponenter. Gizmoer for pointere og triggere læser ikke navnet, så `[NoGizmo]` skjuler dem ikke.

## Logbeskeder om manglende indhold [#logs-that-explain-missing-content]

Yderligere to indstillinger på fanen Experimental skriver ekstra linjer i `Player.log` (se [Spillets log](/logs/) for filens placering). Begge skriver mange logbeskeder i en instans med stor aktivitet. Slå dem derfor fra efter testen.

| Indstilling | Loggens indhold |
| --- | --- |
| Content Filter, Enable Verbose Logging | Alle komponenter, spillet fjerner fra en avatar, prop eller verden, og alle Unity Event-kald, det deaktiverer, med begrundelse. Desuden tidsforbruget ved kontrol af indholdet ved hver indlæsning. [Identifikation af fjernede komponenter](/cck/allowed-components#finding-out-what-was-removed) viser loglinjerne. |
| Synced Objects, Enable Verbose Logging | Linjer, der begynder med `[sync]`, om synkroniserede props og objekter i verdener. De viser, hvem der ejer og overtager objekterne, manglende opdateringer (`missed 1 relay(s), asking for a resync`) og tilfælde, hvor en synkroniseret værdi afviger fra dens Animator-parameter. Sidstnævnte linje slutter med "so something is writing the parameter without going through the spawnable". |

Andre linjer skrives altid til loggen. Søg efter dem, hvis en avatar eller dens Lookalike ikke vises.

| Loglinje | Betydning |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Dine filtre blokerede hentningen af en avatar. Årsagerne angives med navne som `Visibility`, `Explicit`, `MaxDownloadSize` eller `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Serveren meddelte, hvilken avatar en spiller bruger. Linjen slutter med `, failed job <id>`, hvis serverbehandlingen mislykkedes. |
| `Lookalike for avatar <id> could not be read: <reason>` | En hentet Lookalike-fil kunne ikke læses (hvis hentningen mislykkes, skriver spillet i stedet `Unable to finish download job for lookalike/<id>`). Hvis det sker ved første indlæsning, viser din klient reservefiguren for den pågældende spiller. |
| `Lookalike for avatar <id> could not be created: <reason>` | En Lookalike-fil blev læst, men et detaljeniveau kunne ikke oprettes. Samme regel for visning gælder. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (eller `its rig could not be built`) | Wear Lookalike mislykkedes. |

[Lookalikes](/avatars/lookalikes#log-lines) viser årsagerne, og [Serverbehandling](/cck/content-filtering#server-processing) viser loglinjerne for uploads, hvor behandlingen mislykkedes.

## Test af lokale builds [#testing-local-builds]

Knappen Build & Test i CCK bygger indholdet og sender indholdspakken til det kørende spil via et `chilloutvr://test/...`-link, så indholdet kan testes uden upload. Funktionen virker til avatarer og verdener, og HUD viser "Loading local test avatar" eller "Loading local test world". Funktionen til props virker ikke i det aktuelle spilbuild. HUD viser "Loading local test prop", men proppen spawnes aldrig, og andre spillere modtager intet. Upload derfor proppen, og spawn den derefter (det virker også offline, se [Spawning af props offline](#spawning-props-offline)).

Når en lokal testverden indlæses, afbryder spillet først forbindelsen til din instans. Du er derefter alene i en lokal testinstans, hvor detaljesiden for instansen kun meddeler, at ingen oplysninger er tilgængelige.

### Lokale testavatarer og andre spillere [#local-test-avatars-and-other-players]

Hvis du indlæser en lokal testavatar i en onlineinstans, melder spillet avatarskiftet til serveren som en lokal test og sender ikke indholdspakken. Andre spillere henter aldrig dit testbuild. Deres klienter viser reservefiguren i dine spillerfarver i stedet for dig (din Lookalike vises kun, hvis serveren sender en) med status Incompatible under dit navneskilt.

Spillet sender ingen Advanced Avatar Settings, mens du bruger en lokal testavatar, så ingen andre modtager dine parameterværdier. Spillet begrænser hyppigheden af avatarskift. Hvis du bygger og tester for hurtigt, viser HUD "Switching avatar too fast" og "Others still see your previous avatar".

Ved genindlæsning af en lokal testavatar bruger spillet samme fil på disken frem for at hente den senest uploadede avatar. Hvis filen er væk, fordi CCK sletter den forrige testpakke, når en ny oprettes, genindlæser spillet intet og skriver det i loggen. Spillet skelner mellem lokale testpakker ud fra filnavn, størrelse og tidspunkt for seneste skrivning. Et nyt build med samme filstørrelse indlæses derfor stadig som en ny pakke.

### Forhåndsvisning af din Lookalike [#previewing-your-lookalike]

Wear Lookalike i Lookalike-panelet på detaljesiden for en af dine uploadede avatarer lader dig bruge avatarens Lookalike på din egen klient (se [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Hos andre spillere tæller det som en lokal test. De ser reservefiguren med status Incompatible, og spillet sender ingen af dine avatarindstillinger. Reload Avatar afslutter forhåndsvisningen ved at indlæse avataren, du brugte før. Et avatarskift afslutter også forhåndsvisningen.

## Spawning af props offline [#spawning-props-offline]

Du kan spawne dine uploadede props, når du ikke er forbundet til en instans, f.eks. i en lokal testverden. Når du spawner en prop uden forbindelse, henter spillet oplysningerne om proppen fra API'et og spawner den kun lokalt. Intet synkroniseres, og du regnes som spilleren, der spawnede proppen, så logik, der er forbeholdt ejeren, kører for dig.

Hvis ChilloutVRs servere stadig behandler proppen, viser HUD Prop is being processed, og proppen spawnes, når behandlingen er færdig, så længe du stadig er i samme verden. Hvis behandlingen er mislykket eller sat på pause, viser HUD Cannot spawn prop med en begrundelse (se [Serverbehandling](/cck/content-filtering#server-processing)).

De normale betingelser gælder fortsat. Verdenen skal tillade props, props skal være aktiveret i dit indholdsfilter, og verdenen må ikke skjule props for dig. Offlineprops tæller også med i din grænse for antal props pr. spiller.

Spillet holder offlineprops og instansprops adskilt. Spillet fjerner props, du har spawnet offline, så snart du opretter forbindelse til en instans, og fjerner props spawnet i en instans, når du afbryder forbindelsen til den.

## Startparametre til test [#launch-options-for-testing]

Angiv startparametrene under spillets egenskaber i Steam. [ChilloutVR på Linux](/linux) viser startparametrene til video og VR.

| Startparameter | Virkning |
| --- | --- |
| `--xrloader=mockhmd` | Starter spillet i MockHMD-tilstand. |
| `--safe-mode` | Indlæser standardavataren og standardhjemmeverdenen i stedet for dine egne og deaktiverer indstillingen for OSC-serveren. Brug parameteren, hvis din avatar eller hjemmeverden får spillet til at gå ned. Hold Left Ctrl, Left Shift og S nede, mens spillet går ind i verdenen efter login, for at indlæse standardavataren og standardverdenen uden startparameteren. |
| `--profile=<name>` | Gemmer loginoplysningerne i en separat fil for det pågældende profilnavn, så du kan forblive logget ind på en testkonto ved siden af din hovedkonto. Spillet fjerner tegn, der ikke er tilladt i filnavne. |
| `--videoplayer-debug` | Aktiverer detaljerede logbeskeder fra VLC-videobackenden. Det er nyttigt, hvis videoafspilleren i en verden ikke virker som forventet. |
