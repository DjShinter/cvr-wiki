---
title: "Verktøy for testing og ytelse"
description: "Verktøy i spillet for testing og optimalisering av innhold, med Shader Performance Viewer, reservemodus for innhold uten SPI-støtte, MockHMD, gizmoer under kjøring, logger, lokalt testinnhold, forhåndsvisning av Lookalike, propper uten tilkobling og nyttige oppstartsalternativer."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR har flere verktøy for å undersøke innhold direkte i spillet, i tillegg til verktøyene i Unity. Her finner du hvor verktøyene ligger, hva de viser, hvilke logger som forteller hva som har skjedd med innholdet ditt, og hva andre spillere ser mens du tester.

De fleste verktøyene for gjengivelse ligger på fanen Toolbox i hurtigmenyen, under Developer Tools. Der finner du Toggle MockHMD, Force Multi-Pass og siden Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer legger et varmekart over synsfeltet som viser hvor ressurskrevende shaderne er, både i skrivebordsmodus og i VR. Åpne hurtigmenyen, velg Toolbox og deretter Developer Tools, og åpne siden Shader Performance Viewer. Verktøyet aktiveres og deaktiveres med den store bryteren øverst.

Når du slår visningen av eller på, laster spillet inn gjeldende verden på nytt og låser bryteren i fem sekunder etter hvert trykk. Første gang du aktiverer visningen i løpet av en økt, klargjør spillet samtlige shadere før innlasting av verdenen, så den første innlastingen kan ta merkbart lengre tid. Spillet oppgir tidsbruken på en logglinje som begynner med `Shader warmup completed in`.

Det finnes fire visninger. Du kan bruke én om gangen, og knappen for visningen som er aktiv, er nedtonet. Instructions er valgt som standard.

| Visning | Verdi per piksel | Standardområde for varmekartet |
| --- | --- | --- |
| Instruction Visualizer | Totalt antall shaderinstruksjoner som ble kjørt for pikselen, summert for alle tegnekall som berørte den. | 8192 |
| Texture Fetch Visualizer | Antall operasjoner der shaderne hentet teksturprøver for pikselen. | 256 |
| Overdraw Visualizer | Antall ganger det ble skrevet til pikselen. | 128 |
| Surface Instruction Visualizer | Antall instruksjoner fra bare det siste tegnekallet som skrev til pikselen. Dermed ser du kostnaden for shaderen på den synlige overflaten, uten bidragene fra det som ligger bak. | 2048 |

Med glidebryteren Heatmap Range angir du verdien som svarer til toppen av varmekartets skala. Skalaen er eksponentiell med området `2^(16 × slider)`, fra 16 på laveste innstilling til 65536 på høyeste. Teksten over glidebryteren viser gjeldende verdi. Verdier over grensen vises i cyan. Når du velger en visning, settes glidebryteren tilbake til standardverdien i tabellen for den visningen.

En praktisk fremgangsmåte for bruk av verktøyet er følgende.

1. Last inn avataren eller verdenen din og still deg der du vanligvis ville sett på innholdet.
2. Aktiver visningen og vent til verdenen er lastet inn på nytt.
3. Begynn med Surface Instruction for å finne det ene materialet som er mest ressurskrevende, og gå deretter over til Instructions for å se den samlede kostnaden av gjennomsiktige effekter i flere lag.
4. Undersøk partikler, hårflater, pelslag og gjennomsiktige flater oppå hverandre med Overdraw. Dette er vanlige årsaker til at en piksel skrives til mange ganger.
5. Deaktiver verktøyet når du er ferdig. Da lastes verdenen inn på nytt igjen.

## Innhold uten støtte for Single Pass Instanced [#content-without-single-pass-instanced-support]

Spillet gjengir VR i stereo med Single Pass Instanced (SPI). Innhold som ble bygd før overgangen til SPI, kan få gjengivelsesfeil i VR og for eksempel bare vises i det ene øyet. API-et kan fortsatt merke en opplasting som innhold uten SPI-støtte, men spillet varsler ikke lenger om slike opplastinger eller erstatter shaderne. Ifølge utgivelsesnotatene for 2026.6.0 tilpasser ChilloutVRs servere nå slikt innhold slik at det kan gjengis med SPI (se [Innholdsfiltrering](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Flagget kommer fra opplastingen, uten at spillet undersøker shaderne dine.

| Situasjon | Virkemåte |
| --- | --- |
| Verden uten SPI-støtte i VR | Spillet bruker manuell gjengivelse med flere pass som reservemodus. Spillet ber ikke lenger om bekreftelse ved overgang til VR i en slik verden. |
| Skrivebordsmodus | Spillet bruker ingen kompatibilitetstiltak. |

Med innstillingen Force Multi-Pass under Developer Tools bruker spillet den manuelle gjengivelsen med flere pass i alle verdener, som om de manglet SPI-støtte. Innstillingen har bare virkning i VR og dobler gjengivelsesarbeidet. Første gang du aktiverer den, ber spillet om en bekreftelse. Bruk innstillingen til å sammenligne utseendet på innholdet med og uten reservemodus.

## MockHMD [#mockhmd]

MockHMD simulerer VR-gjengivelse i stereo med et venstre og et høyre øye i skrivebordsmodus. Det lar deg finne ut om shaderne fungerer i stereo uten å ta på VR-hodesettet. Trykk på Toggle MockHMD under Developer Tools. Spillet ber om bekreftelse, og hvis du allerede er i VR, spør det på nytt fordi overgangen avslutter VR-modus. Trykk på knappen på nytt for å gå tilbake til vanlig skrivebordsmodus.

Når MockHMD er aktiv, regner spillet deg fortsatt som en spiller i skrivebordsmodus, med samme kontroller og menyer. Kompatibilitetstiltakene for innhold uten SPI-støtte fra forrige avsnitt brukes ikke. Formålet er å vise hvordan innholdets egne shadere faktisk gjengis i stereo, men det innebærer også at eldre innhold fra andre skapere kan vises feil mens du bruker verktøyet.

Spillet kan også startes direkte i MockHMD med oppstartsalternativet `--xrloader=mockhmd`. Typen `CVRCameraRenderingMode` som CCK viser i Unity, med verdien `MockHMD`, finnes ikke i API-et som WASM-skript bygges mot. Skript som bruker typen, får derfor byggefeil (se [CVR Camera](/wasm/api/cvr-camera)).

## Gizmoer under kjøring [#runtime-gizmos]

Gizmoer viser formen og tilstanden til en rekke CCK-komponenter mens spillet kjører, blant annet triggervolumer, pekerformer, gripeområder, rekkevidde for interaktive objekter, bevegelsesforeldre, Physics Influencer og skadestråler. Som standard er de av. Aktiver dem under Runtime Gizmos på fanen Experimental i Settings. Der har også alle gizmotyper sin egen av/på-bryter.

| Innstilling | Standard | Virkning |
| --- | --- | --- |
| Enable Gizmos | av | Hovedbryter. Så lenge den er av, tegner spillet ingen gizmoer. |
| Render on Top | av | Gjengir gizmoene foran geometrien, slik at de alltid er synlige gjennom den. |
| Show Text | på | Viser teksten som enkelte gizmoer har, for eksempel tagger på pekere og utløsere. |
| Show Own Gizmos | på | Viser gizmoer for objekter på egen avatar. Slå av innstillingen hvis dine egne utløsere og pekere hindrer sikten. |

De separate bryterne for hver type er alle på som standard.

| Innstilling for gizmotype | Omfang |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Alle pekere, også de spillet legger til på spillere (se [CVR Pointer](/cck/components/cvr-pointer)). |
| Advanced Avatar Trigger | Utløsere på avatarer ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Utløsere på propper ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), samt skadetall på [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) og [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Lua-skript som selv tegner gizmoer, se [DebugAPI](/lua/api/debug-api) |

Spillet tegner bare gizmoer for pekere og utløsere i en avstand på opptil 15 meter fra kameraet ditt. Det viser gizmoer for utløsere på avatarer og propper, men ikke for utløsere som tilhører verdenen.

«Show Own Gizmos» styrer visningen etter lag. Med innstillingen av hopper spillet over gizmoer på laget til den lokale spilleren (lag 8, der din egen avatar ligger).

### Skjuling av gizmoer på enkeltobjekter [#hiding-one-objects-gizmo]

Sett inn `[NoGizmo]` et sted i navnet på et GameObject hvis spillet ikke skal tegne gizmoer for komponentene på objektet under kjøring. Spillet sjekker navnet bare første gang komponenten aktiveres, og skiller mellom store og små bokstaver. Det hjelper derfor ikke å endre objektnavnet under kjøring. Dette gjelder interaktive objekter, objekter som kan gripes, bevegelsesforeldre, Physics Influencer, Force Applicator, Damage Raycaster, bein, hjul og Lua-komponenter. Gizmoene for pekere og utløsere er uavhengige av objektnavnet, så `[NoGizmo]` skjuler dem ikke.

## Logger om innhold som mangler [#logs-that-explain-missing-content]

To andre brytere på fanen Experimental gir ekstra logglinjer i `Player.log` (se [Spillogger](/logs/) for loggplasseringen). Begge kan føre til mye logging i en aktiv instans med mange spillere, så slå dem av igjen når du er ferdig.

| Innstilling | Innhold i loggen |
| --- | --- |
| Content Filter, Enable Verbose Logging | Alle komponenter spillet fjerner fra en avatar, prop eller verden, og alle Unity Event-kall spillet deaktiverer, med årsaken til hver endring. Loggen viser også hvor lenge kontrollen ved hver innlasting tok. [Oversikt over hva som ble fjernet](/cck/allowed-components#finding-out-what-was-removed) viser logglinjene. |
| Synced Objects, Enable Verbose Logging | Linjer som begynner med `[sync]` for synkroniserte propper og verdensobjekter. De viser hvem som eier dem og overtar eierskapet, tapte oppdateringer (`missed 1 relay(s), asking for a resync`) og tilfeller der en synkronisert verdi avviker fra verdien i Animator-parameteren. Den siste typen logglinje slutter med «so something is writing the parameter without going through the spawnable». |

Andre meldinger logges alltid. Søk etter dem når en avatar eller dens Lookalike ikke vises.

| Logglinje | Betydning |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Filtrene dine hindret nedlasting av en avatar. Årsakene oppgis med navn som `Visibility`, `Explicit`, `MaxDownloadSize` eller `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Serveren meldte fra om en spillers avatar. Linjen slutter med `, failed job <id>` dersom behandlingen på tjeneren mislyktes. |
| `Lookalike for avatar <id> could not be read: <reason>` | Spillet klarte ikke å lese en nedlastet Lookalike-fil (hvis selve nedlastingen mislykkes, logger spillet i stedet `Unable to finish download job for lookalike/<id>`). Hvis dette skjer ved første innlasting, viser klienten din reservefiguren for den spilleren. |
| `Lookalike for avatar <id> could not be created: <reason>` | Spillet leste Lookalike-filen, men klarte ikke å klargjøre et detaljnivå. Samme regel gjelder her. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (eller `its rig could not be built`) | Wear Lookalike mislyktes. |

[Lookalikes](/avatars/lookalikes#log-lines) viser årsakene, og [Behandling på tjeneren](/cck/content-filtering#server-processing) viser logglinjene ved mislykket behandling av opplastinger.

## Testing av lokale builds [#testing-local-builds]

Med knappen Build & Test i CCK bygges innholdet og pakken overføres til spillet som kjører, via en `chilloutvr://test/...`-lenke. Dermed kan du teste uten å laste opp innholdet. Funksjonen virker for avatarer og verdener, og HUD-en viser «Loading local test avatar» eller «Loading local test world». Propper fungerer ikke i gjeldende spillbuild. HUD-en viser «Loading local test prop», men proppen settes aldri ut, og andre spillere mottar ingenting. Last i stedet opp proppen og sett den ut (dette virker også uten tilkobling, se [Utsetting av propper uten tilkobling](#spawning-props-offline)).

Ved innlasting av en lokal testverden kobler spillet deg først fra instansen. Du blir alene i en lokal testinstans, og detaljsiden for instansen viser bare at ingen detaljer er tilgjengelige.

### Lokale testavatarer og andre spillere [#local-test-avatars-and-other-players]

Hvis du laster inn en lokal testavatar mens du er i en tilkoblet instans, melder spillet byttet til serveren som en lokal test uten å sende pakken. Andre spillere får aldri lastet ned testbuilden din. Klientene deres viser reservefiguren i spillerfargene dine (Lookaliken din vises bare hvis serveren sender den), med statusen Incompatible under navneskiltet ditt.

Så lenge du bruker en lokal testavatar, sender spillet ingen Advanced Avatar Settings, og ingen andre mottar parameterverdiene dine. Spillet har en grense for hvor ofte du kan bytte avatar. Bygger og tester du for raskt, viser HUD-en «Switching avatar too fast» med teksten «Others still see your previous avatar».

Når du laster inn avataren på nytt mens du bruker en lokal testavatar, henter spillet den fra samme fil på disken, i stedet for å hente den sist opplastede avataren. Hvis filen er borte (CCK sletter den forrige testpakken når den lager en ny), laster spillet ikke inn avataren på nytt og skriver dette i loggen. Spillet skiller mellom lokale testpakker etter filnavn, filstørrelse og tidspunkt for siste skriving. En pakke som får samme størrelse når den bygges på nytt, lastes derfor likevel inn som en ny pakke.

### Forhåndsvisning av egen Lookalike [#previewing-your-lookalike]

Med Wear Lookalike i Lookalike-panelet på detaljsiden for en avatar du har lastet opp, tar du på deg avatarens Lookalike på din egen klient (se [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Hos andre spillere regnes dette som en lokal test. De ser reservefiguren med statusen Incompatible, og spillet sender ingen av avatarinnstillingene dine. Reload Avatar avslutter forhåndsvisningen ved å laste inn avataren du brukte før. Du kan også avslutte den ved å bytte avatar.

## Utsetting av propper uten tilkobling [#spawning-props-offline]

Du kan sette ut egne opplastede propper uten å være koblet til en instans, for eksempel i en lokal testverden. Da henter spillet opplysninger om proppen fra API-et og setter den kun ut lokalt. Ingen data synkroniseres, og du regnes som spilleren som satte ut proppen, slik at logikk som krever eierskap, kjører hos deg.

Hvis ChilloutVRs servere fortsatt behandler proppen, viser HUD-en Prop is being processed. Spillet setter ut proppen når behandlingen er ferdig, så lenge du fortsatt er i samme verden. Hvis behandlingen mislyktes eller er satt på pause, viser HUD-en Cannot spawn prop med en årsak (se [Behandling på tjeneren](/cck/content-filtering#server-processing)).

De samme kontrollene gjelder også uten tilkobling. Verdenen må tillate propper, propper må være aktivert i innholdsfilteret ditt, og verdenen må ikke skjule propper for deg. Propper satt ut uten tilkobling teller med i grensen for antall propper per spiller.

Propper satt ut uten tilkobling og propper satt ut i en instans holdes adskilt. Så snart du kobler til en instans, fjerner spillet proppene du satte ut uten tilkobling. Når du kobler fra instansen, fjerner det proppene som ble satt ut der.

## Oppstartsalternativer for testing [#launch-options-for-testing]

Angi oppstartsalternativene under Egenskaper for spillet i Steam. [ChilloutVR på Linux](/linux) har en oversikt over alternativene for video og VR.

| Oppstartsalternativ | Virkning |
| --- | --- |
| `--xrloader=mockhmd` | Starter spillet i MockHMD-modus. |
| `--safe-mode` | Laster standardavataren og standardhjemmeverdenen i stedet for dine egne, og deaktiverer innstillingen for OSC-serveren. Bruk alternativet hvis avataren eller hjemmeverdenen din får spillet til å krasje. Holder du inne Left Ctrl, Left Shift og S mens spillet går inn i verdenen etter innlogging, får du også standardavataren og standardverdenen uten oppstartsalternativet. |
| `--profile=<name>` | Lagrer påloggingsopplysningene i en separat fil for det angitte profilnavnet, slik at du kan forbli pålogget med en testkonto ved siden av hovedkontoen. Tegn som ikke er tillatt i filnavn, fjernes. |
| `--videoplayer-debug` | Aktiverer detaljert logging i VLC-avspillingsmotoren, nyttig ved feilsøking av en videospiller i en verden. |
