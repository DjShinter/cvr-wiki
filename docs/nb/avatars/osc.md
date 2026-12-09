---
title: "OSC og OSCQuery"
description: "OSC-adressene ChilloutVR mottar og sender på i gjeldende spillbuild, for avatarparametere, bytte av avatar og profil, øyehøyde, inndata, ChatBox og ansiktssporing, samt porter, oppstartsalternativer og OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR har en OSC-server som lar programmer på PC-en styre avatarparametere, bytte avatar, sende bevegelsesinndata og skrive i ChatBox. Spillet sender avatarens parameterverdier tilbake. Bruk denne oversikten når du bygger en avatar for OSC-verktøy, for eksempel til ansiktssporing, pulsmåling, musikkvisualisering eller styring, eller når du skriver et slikt verktøy selv. [OSC-ansiktssporing](/avatars/osc-face-tracking/) beskriver parameternavnene for ansiktssporing og blob-formatet.

## Aktivering av OSC [#turning-osc-on]

**Settings > Implementation > OSC > Enable OSC** (`ImplementationOSCServerEnabled`) er på som standard. Endringer starter eller stopper serveren med en gang, uten omstart. Hvis du starter spillet med `--safe-mode`, slår spillet av innstillingen og lagrer den som av. Slå den på igjen etter en økt i sikker modus.

Samme seksjon har **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`), som er av som standard. Når innstillingen er på, viser spilloggen hver mottatte og sendte melding, meldinger ingen modul tok imot, og hvorfor en verdi ble avvist. Slå den på først hvis et verktøy tilsynelatende ikke gjør noe.

## Porter, vert og oppstartsalternativer [#ports-host-and-launch-arguments]

Spillet lytter etter UDP på alle nettverksgrensesnitt og sender fra samme socket. Svarene kommer derfor fra lytteporten.

| Innstilling | Standardverdi | Oppstartsalternativ | Gyldige verdier |
| --- | --- | --- | --- |
| Lytteport (mottak) | `9000` | `--osc-listener-port=<port>` | `1` til `65535` |
| Senderadresse | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | En IP-adresse eller et vertsnavn som spillet slår opp én gang ved oppstart. Spillet velger den første adressen. |
| Senderport | `9001` | `--osc-sender-port=<port>` | `1` til `65535` |
| Prefiks for tjenestenavnet i OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Vilkårlig tekst som ikke er tom |

Spillet logger ugyldige verdier og verdier utenfor intervallet, og beholder standardverdien. Hvis et annet program bruker port 9000, starter ikke serveren. Loggen ber deg da velge en annen port med `--osc-listener-port=`. Legg til oppstartsalternativene i Steam under spillets **Properties > General > Launch Options**, for eksempel `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Når serveren starter, starter spillet også en OSCQuery-tjeneste (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` i `OSCQuery.dll`). Navnet består av prefikset, en bindestrek og seks tilfeldige heksadesimale sifre, for eksempel `ChilloutVR-GameClient-3FA91C`. Navnet endres hver gang serveren starter. `--osc-query-prefix=` erstatter bare prefikset. Spillet legger alltid til det tilfeldige suffikset. Bytt prefiks hvis en OSC-app leter etter et bestemt tjenestenavn og ikke gjenkjenner ChilloutVR.

Spillet annonserer to tjenester over mDNS, `_oscjson._tcp` (HTTP-serveren) og `_osc._udp` (OSC-lytteporten), begge på `127.0.0.1`. Oppdagelsen er dermed beregnet på apper på samme PC. Spillet velger en ledig TCP-port til HTTP ved oppstart og skriver den til loggen på linjen som starter med `Starting OSCQuery Server on`.

| HTTP-forespørsel | Svar |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (lytteporten), `OSC_TRANSPORT` (`UDP`) og de støttede utvidelsene (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Hele adressetreet, med nodene `avatar`, `input` og `chatbox` |
| `GET /avatar` og alle noder under den | Den valgte noden, for eksempel `/avatar/parameters/<name>` eller `/avatar/eyeheight` |
| `GET /input` og `/input/<name>` | Inndatanoden eller noden for én bestemt inngang |

Hver node har `FULL_PATH`, `ACCESS` (`0` ingen tilgang, `1` bare lesing, `2` bare skriving, `3` lesing og skriving), `TYPE` (`f`, `i`, `T` eller `s`), `VALUE` og i noen tilfeller `DESCRIPTION` og `RANGE`. Spillet bygger avatarnoden på nytt hver gang du laster inn en avatar. `VALUE` inneholder de gjeldende parameterverdiene, og `ACCESS` er `1` for parametere du ikke kan skrive til.

Spillet ser også etter andre apper som annonserer `_oscjson._tcp`. For hver av dem leser det `?HOST_INFO` og adressetreet fra roten, og sender alle utgående meldinger til appens `OSC_IP` og `OSC_PORT` i tillegg til den vanlige senderadressen. Meldinger under `/avatar` går bare til apper som har en `avatar`-node i treet. Spillet slutter å sende til appen når den forsvinner fra mDNS.

## Verdityper [#value-types]

| OSC-type | Typekode | Bruk |
| --- | --- | --- |
| 32-biters flyttall | `f` | Flyttallsparametere, akser, øyehøyde |
| 32-biters heltall | `i` | Heltallsparametere, emote- og veksleverdier |
| Boolsk verdi | `T` eller `F` | Boolske parametere, knapper, ChatBox-flagg |
| Streng | `s` | Avatar-ID, profilnavn, ChatBox-tekst, avatarnavn |
| Blob | `b` | Ansiktssporingsdata i blob-format |
| Uten argument |  | `/avatar/parameters/<name>` uten argument skriver `1` |

Spillet tar imot OSC-bunter og pakker ut de enkelte meldingene. Ved sammenligning av adresseprefikser som `/avatar/parameters/` og `/input/` ser spillet bort fra forskjellen mellom store og små bokstaver. Nettverkstråden legger meldingene i kø, og hovedtråden behandler dem én gang per bilde. Når køen er full (8192 meldinger per parametertype, 1024 per inndatatype), forkaster spillet overskytende meldinger.

## Avataradresser [#avatar-addresses]

`ABI_RC.Systems.OSC.Modules.OSCAvatarModule` håndterer disse adressene, som bare påvirker din egen avatar.

### Mottatte meldinger [#received]

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/avatar/parameters/<name>` | én `f`, `i` eller `T`/`F`, eller ingen argumenter | Skriver til parameteren `<name>`, se nedenfor. |
| `/avatar/change` | `s` med avatar-ID (en GUID) | Bytter til den angitte avataren. Spillet ignorerer meldingen i tre sekunder etter forrige avatarbytte via OSC, eller hvis teksten ikke er en GUID. |
| `/avatar/profile/change` | `s` med profilnavn | Laster inn den angitte profilen i Advanced Avatar Settings. `default` laster inn standardverdiene. Spillet logger og ignorerer ukjente navn. |
| `/avatar/eyeheight` | `f` i meter | Setter øyehøyden. Se [Skalering](#scaling). |

### Sendte meldinger [#sent]

| Adresse | Type | Tidspunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` eller `T`/`F`, etter parametertypen | Hver gang parameteren får en ny verdi, se nedenfor. |
| `/avatar/change` | `s` | Når avataren er ferdig lastet inn, eller når den aktive sporingsmodulen for øyne eller munn endres. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Rett etter hver `/avatar/change`. |
| `/avatar/profile/change` | `s` | Ved innlasting av avatar og ved hvert profilbytte. `default` når ingen profil er aktiv. |
| `/avatar/eyeheight` | `f` | Ved innlasting av avatar og når øyehøyden din endres. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Ved innlasting av avatar og når verdens skaleringsregler endres. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Samme som ovenfor. |

### Verdier bare i OSCQuery [#oscquery-only]

`/avatar/name` er en skrivebeskyttet streng med navnet på gjeldende avatar. Spillet sender den aldri som melding. Les den via OSCQuery, som oppdaterer verdien når spillet bygger avatarnoden på nytt. Du kan også lese `/avatar/avatarfullfacetracking` der.

### Parametere [#parameters]

Teksten etter `/avatar/parameters/` må samsvare nøyaktig med navnet på Animator-parameteren, inkludert skråstreker og store og små bokstaver. `/avatar/parameters/v2/JawOpen` viser for eksempel til parameteren `v2/JawOpen`. Spillet slår opp navnet i avatarens Animator. Hvis avataren ikke deklarerer parameteren, forkaster spillet meldingen uten å logge en feil, også med detaljert logging på. Det sender likevel en eventuell flyttallsverdi videre til ansiktssporingsmodulene. Derfor virker OSC-ansiktssporing også på avatarer som ikke deklarerer alle formene (se [OSC-ansiktssporing](/avatars/osc-face-tracking/)). Spillet avviser meldinger med flere argumenter eller et strengargument.

Spillet konverterer verdien til typen parameteren deklarerer.

| Parametertype | Verdi OSC skriver |
| --- | --- |
| Float | Tallet uendret. `T` gir `1` og `F` gir `0`. |
| Int | Tallet avrundet til nærmeste heltall |
| Bool | `true` når verdien er minst `0.5` |
| Trigger | Utløses når verdien er minst `0.5`, og tilbakestilles ellers |

Spillet skriver via `PlayerSetup.ChangeAnimatorParam` med `OSC` som kilde. Menyen for Advanced Avatar Settings bruker samme metode, så menyene oppdateres også (se [Parametersettere](/avatars/parameter-setters/)). Parameteren avgjør om endringen når andre spillere.

| Parameter | Skriving via OSC | Synlig for andre spillere |
| --- | --- | --- |
| Vanlig navn på en avatar med Advanced Avatar Settings på og plass i synkroniseringsbudsjettet | brukes | ja |
| Navn som begynner med `#` | brukes | nei, bare lokalt |
| Trigger | brukes | nei, triggere synkroniseres aldri |
| Over synkroniseringsbudsjettet, eller Advanced Avatar Settings er av | brukes | nei |
| En kjerneparameter (`GestureLeft`, `Grounded` og lignende) eller en parameter som styres av en animasjonskurve | ignoreres |  |

Tabellen følger [Animator-parametere](/avatars/animator-parameters/) og [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/). Spillet lagrer aldri verdier skrevet over OSC i en profil.

Utgående meldinger kommer fra endringshendelsene i Animator Manager. Spillet rapporterer derfor alle deklarerte parametere som får en ny verdi via denne mekanismen, enten det er kjerneparametere som `GestureLeft` eller `MovementY`, endringer fra menyen, Animator-drivere, parameterstrømmer, Lua eller verdier du selv har skrevet via OSC. Spillet rapporterer ikke skriving som går direkte til `Animator` i Unity (kontakter, sensorer, WASM). Spillet sender en parameter bare når verdien avviker fra den sist sendte, og glemmer de lagrede verdiene ved avatarbytte, slik at den nye avataren rapporterer hver verdi når den skrives.

## Skalering [#scaling]

`/avatar/eyeheight` ber om en øyehøyde i meter via `ABI_RC.Systems.AvatarScaling.UniversalScaling` med kilden `External`. Spillet ignorerer forespørselen når `/avatar/eyeheightscalingallowed` er usann (verdenen har slått av manuell skalering), eller når tallet ikke er endelig. Ellers begrenser spillet verdien til verdens nedre og øvre grense hvis de er angitt, eller til `0.01` til `10000` meter. Det er et større intervall enn `0.2` til `5` meter på glidebryteren i spillet. Det er glidebryterens grenser `/avatar/eyeheightmin` og `/avatar/eyeheightmax` rapporterer når verdenen ikke angir egne grenser.

## Ansiktssporing [#face-tracking]

`/tracking/face/v1` tar imot ett blob-argument på nøyaktig 102 byte, én byte per form i Unified Expressions. Spillet ignorerer andre meldinger på adressen og bruker bare den nyeste bloben i hvert bilde. OSC-modulene for øye- og munnsporing leser den. Flyttallsverdier for ansiktssporing kan også komme via `/avatar/parameters/`.

Spillet sender `/avatar/avatarfullfacetracking` som `true` når gjeldende avatar har ansiktssporing, ingen av de synkroniserte parameterne har navn som begynner med `v2/` eller inneholder `/v2/`, og en OSC-modul for øye- eller munnsporing kjører. En app som sender data, kan lese flagget for å velge mellom blob-format og enkeltparametere. [OSC-ansiktssporing](/avatars/osc-face-tracking/) beskriver rekkefølgen på formene, parameternavnene og de ekstra `v2/`-oppføringene i OSCQuery.

## Inndataadresser [#input-addresses]

`/input/<name>` sender verdier til `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, en inndatamodul som virker sammen med tastatur og kontrollere. Spillet skiller ikke mellom store og små bokstaver i navnet. Hver verdi gjelder til du sender en ny, så en knapp forblir trykket inn til du sender `F` eller `0`.

### Akser [#axes]

En akse tar imot et flyttall, et heltall eller en numerisk streng. Spillet holder verdien innenfor `-1` til `1`.

| Navn | Virkning |
| --- | --- |
| `Horizontal` | Beveger spilleren mot venstre (negativ verdi) eller høyre (positiv verdi). |
| `Vertical` | Beveger spilleren bakover (negativ verdi) eller framover (positiv verdi). Gir også inndata for gass og brems. |
| `LookHorizontal` | Snur spilleren mot venstre eller høyre. Bare i Desktop-modus. |
| `LookVertical` | Retter blikket ned eller opp. Bare i Desktop-modus. Spillet skalerer med musefølsomheten din. |
| `MoveHoldFB` | Rulleverdi som skyver eller trekker objekter du holder. |
| `GripLeftValue`, `GripRightValue` | Analog grepverdi, begrenset videre til `0` til `1`. |

### Knapper [#buttons]

En knapp tar imot `T`/`F`, heltallet `0` eller `1`, flyttallet `0` eller `1`, eller strengene `0`, `1`, `true` eller `false`. Spillet avviser andre verdier. De fleste knapper virker når de trykkes inn, altså ved overgang fra av til på.

| Navn | Virkning |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Beveger spilleren mens knappen holdes inne. Verdien legges til akseverdiene. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Snur spilleren mens knappen holdes inne. Bare i Desktop-modus. |
| `Jump` | Hopper mens knappen holdes inne, eller flyr opp i flymodus. |
| `Run` | Sprinter mens knappen holdes inne. |
| `Crouch`, `Prone` | Veksler mellom stående og huk eller liggende ved trykk. `Crouch` flyr også ned mens knappen holdes inne. |
| `UseLeft`, `UseRight` | Samhandler med avtrekkeren på den aktuelle hånden. |
| `GrabLeft`, `GrabRight` | Griper med den aktuelle hånden. `GrabLeft` virker bare i VR. |
| `DropLeft`, `DropRight` | Tvinger hånden til å slippe objektet den holder. I Desktop-modus slipper begge knappene det ene objektet spilleren holder. |
| `QuickMenuToggleLeft` | Åpner eller lukker hurtigmenyen. |
| `QuickMenuToggleRight` | Åpner eller lukker hovedmenyen. |
| `Voice` | Virker som taletasten. Spillet videresender både trykket og om knappen holdes inne, slik at den virker både med trykk for å snakke og med av/på-veksling. |
| `IndependentHeadTurn` | Lar spilleren dreie hodet uavhengig mens knappen holdes inne. To raske trykk veksler tilstanden. |
| `Zoom` | Zoomer mens knappen holdes inne. |
| `Reload` | Laster menyene og HUD-en på nytt. |
| `ToggleNameplates`, `ToggleHUD` | Slår navneskilt eller HUD-en av eller på. |
| `SwitchMode` | Spillet godtar knappen, men gjeldende spillbuild har ingen funksjon knyttet til den. |
| `ToggleFlightMode` | Slår flymodus av eller på. |
| `Respawn` | Plasserer spilleren på nytt. |
| `ToggleCamera` | Slår det bærbare kameraet av eller på. |
| `ToggleSeated` | Slår sittende spill av eller på. |
| `PanicButton` | Skjuler alle andre spilleres avatarer og fjerner alle propper. Du må kanskje gå inn i instansen på nytt for å få dem tilbake. |
| `QuitGame` | Avslutter spillet. |

### Verdier [#values]

En verdi kan være et flyttall, et heltall eller en numerisk streng. Spillet bruker den bare når den er forskjellig fra den forrige verdien du sendte.

| Navn | OSCQuery-type | Virkning |
| --- | --- | --- |
| `Emote` | `i` | Spiller av emoten med det angitte nummeret. Verdien starter på `-1`, så den første `0` teller også som en endring. |
| `Toggle` | `i` | Setter tilstanden for vekslevalget. |
| `GestureLeft`, `GestureRight` | `f` | Setter håndbevegelsen for den aktuelle hånden på skalaen i [Håndbevegelser](/avatars/hand-gestures/). |

OSCQuery viser alle 44 inndatanavn under `/input` som noder med bare skrivetilgang.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` håndterer to adresser. Begge krever at ChatBox er aktivert, og at **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`) står på. Innstillingen er på som standard. Spillere som slår den av, ser heller ikke andres OSC-meldinger med mindre de overstyrer innstillingen for den aktuelle spilleren.

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/chatbox/input` | `s` med melding og `T`/`F` for å sende straks. Deretter valgfrie `T`/`F` for lydvarsel (standard av), `T`/`F` for visning i ChatBox-boblen (standard på) og `T`/`F` for visning i historikkvinduet (standard av). | Hvis flagget for å sende straks er usant, åpner spillet tastaturet med teksten ferdig utfylt. Hvis flagget er sant, sender spillet meldingen med en gang. |
| `/chatbox/typing` | `T`/`F` for skriving, deretter valgfritt `T`/`F` for lydvarsel (standard av). | Viser eller skjuler skriveindikatoren over deg. |

Flaggene må være boolske verdier. Spillet avviser heltall. Meldingene følger de vanlige ChatBox-grensene i `ABI_RC.Systems.ChatBox.ChatBoxNetwork`, med høyst 256 tegn, høyst 1300 byte etter koding og høyst fire meldinger i løpet av et hvilket som helst tidsrom på 10 sekunder. Spillet forkaster overskytende meldinger uten varsel og fjerner alle kontrolltegn unntatt linjeskift og tabulatorer. Andre spillere ser OSC-meldinger i en blågrønn boble.
