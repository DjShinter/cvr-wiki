---
title: "OSC og OSCQuery"
description: "OSC-adresser, som det aktuelle ChilloutVR-build modtager og sender på, herunder avatarparametre, avatar- og profilskift, øjenhøjde, input, ChatBox og ansigtssporing, samt porte, startparametre og OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR kører en OSC-server, så programmer på din computer kan styre avatarens parametre, skifte avatar, sende bevægelsesinput og skrive i ChatBox, mens spillet sender avatarens parameterværdier tilbage. Det kan bruges til at bygge avatarer til OSC-værktøjer som ansigtssporing, pulsmålere, musikvisualisering og controllerapps eller til at udvikle selve værktøjerne. [Ansigtssporing via OSC](/avatars/osc-face-tracking/) gennemgår parameternavne og blobben til ansigtssporing.

## Aktivering af OSC [#turning-osc-on]

**Settings > Implementation > OSC > Enable OSC** (indstillingen `ImplementationOSCServerEnabled`) er som standard slået til. Spillet starter eller stopper serveren straks, når indstillingen ændres. Startparameteren `--safe-mode` slår indstillingen fra og gemmer den, så slå den til igen efter en session i sikker tilstand.

Samme afsnit indeholder **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`), som er slået fra som standard. Når indstillingen er slået til, logger spillet alle modtagne og sendte beskeder, alle beskeder, som ingen moduler accepterede, og årsagen til hver afvist værdi. Slå først indstillingen til, hvis et værktøj ikke reagerer.

## Porte, vært og startparametre [#ports-host-and-launch-arguments]

Spillet lytter efter UDP på alle netværksgrænseflader og sender fra samme socket, så svarene kommer fra den port, spillet lytter på.

| Indstilling | Standard | Startparameter | Tilladte værdier |
| --- | --- | --- | --- |
| Modtagerport (spillet modtager) | `9000` | `--osc-listener-port=<port>` | `1` til `65535` |
| Afsenderadresse (spillet sender) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | En IP-adresse eller et værtsnavn, som spillet slår op én gang ved start og bruger den første adresse fra |
| Afsenderport | `9001` | `--osc-sender-port=<port>` | `1` til `65535` |
| Præfiks for OSCQuery-tjenestens navn | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | En vilkårlig streng, der ikke er tom |

Spillet logger og ignorerer ugyldige værdier og værdier uden for intervallet og beholder standardværdien. Hvis et andet program bruger port 9000, starter serveren ikke, og loggen beder om en anden port via `--osc-listener-port=`. Tilføj startparametre i Steam under spillets **Properties > General > Launch Options**, f.eks. `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Når serveren starter, starter spillet også en OSCQuery-tjeneste (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` i `OSCQuery.dll`). Navnet består af præfikset, en bindestreg og seks tilfældige hexadecimale cifre, f.eks. `ChilloutVR-GameClient-3FA91C`, og skifter ved hver serverstart. `--osc-query-prefix=` ændrer kun præfikset. Spillet tilføjer stadig det tilfældige suffiks. Skift præfiks, hvis en OSC-app leder efter et bestemt tjenestenavn og ikke genkender ChilloutVR.

Spillet annoncerer to tjenester via mDNS, `_oscjson._tcp` (HTTP-serveren) og `_osc._udp` (OSC-modtagerporten). Begge bruger `127.0.0.1`, så opslaget er beregnet til apps på samme computer. Ved start vælger spillet en ledig TCP-port til HTTP og skriver den på loglinjen, der begynder med `Starting OSCQuery Server on`.

| HTTP-anmodning | Svar |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (modtagerporten), `OSC_TRANSPORT` (`UDP`) og de understøttede udvidelser (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Hele adressetræet med noderne `avatar`, `input` og `chatbox` |
| `GET /avatar` og enhver underordnet node | Den angivne node, f.eks. `/avatar/parameters/<name>` eller `/avatar/eyeheight` |
| `GET /input` og `/input/<name>` | Inputnoden eller et enkelt input |

Hver node har `FULL_PATH`, `ACCESS` (`0` ingen adgang, `1` kun læsning, `2` kun skrivning, `3` læsning og skrivning), `TYPE` (`f`, `i`, `T` eller `s`), `VALUE` og i nogle tilfælde `DESCRIPTION` og `RANGE`. Spillet bygger avatarnoden igen, hver gang en avatar indlæses, så `VALUE` indeholder de aktuelle parameterværdier, og `ACCESS` er `1` for skrivebeskyttede parametre.

Spillet søger også efter apps, der annoncerer `_oscjson._tcp`. For hver app læser det `?HOST_INFO` og træets rod og sender udgående beskeder til appens `OSC_IP` og `OSC_PORT` ud over den almindelige modtageradresse. Spillet sender kun beskeder under `/avatar` til apps med en `avatar`-node i træet og holder op med at sende til en app, når den ikke længere annonceres via mDNS.

## Værdityper [#value-types]

| OSC-type | Mærke | Anvendelse |
| --- | --- | --- |
| 32-bit float | `f` | Float-parametre, akser, øjenhøjde |
| 32-bit int | `i` | Int-parametre, emote- og skifteværdier |
| Boolesk værdi | `T` eller `F` | Bool-parametre, knapper, ChatBox-flag |
| Streng | `s` | Avatar-id, profilnavn, ChatBox-tekst, avatarnavn |
| Blob | `b` | Blob til ansigtssporing |
| Intet argument |  | `/avatar/parameters/<name>` uden argument skriver `1` |

Spillet accepterer bundter og pakker deres beskeder ud. Præfikser som `/avatar/parameters/` og `/input/` skelner ikke mellem store og små bogstaver. Netværkstråden sætter beskederne i kø, og hovedtråden anvender dem én gang pr. billede. Hvis køen er fuld, kasserer spillet overskydende beskeder (8192 beskeder pr. parametertype og 1024 pr. inputtype).

## Avataradresser [#avatar-addresses]

`ABI_RC.Systems.OSC.Modules.OSCAvatarModule` håndterer adresserne, som kun påvirker din egen avatar.

### Modtagne beskeder [#received]

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Én `f`, `i` eller `T`/`F`, eller intet argument | Skriver til parameteren `<name>` som beskrevet nedenfor. |
| `/avatar/change` | Avatar-id som `s` (en GUID) | Skifter til den angivne avatar. Spillet ignorerer beskeden i 3 sekunder efter seneste avatarskift via OSC, eller hvis teksten ikke er en GUID. |
| `/avatar/profile/change` | Profilnavn som `s` | Indlæser den angivne profil i Advanced Avatar Settings. `default` indlæser standardværdierne. Spillet logger og ignorerer ukendte navne. |
| `/avatar/eyeheight` | Meter som `f` | Angiver øjenhøjden. Se [Skalering](#scaling). |

### Sendte beskeder [#sent]

| Adresse | Type | Tidspunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` eller `T`/`F` efter parameterens type | Når parameteren får en ny værdi som beskrevet nedenfor. |
| `/avatar/change` | `s` | Når avataren er færdig med at indlæse, og når det aktive modul til øjen- eller mundsporing skifter. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Umiddelbart efter hver `/avatar/change`. |
| `/avatar/profile/change` | `s` | Ved indlæsning af en avatar og ved hvert profilskift. Værdien er `default`, når ingen profil er aktiv. |
| `/avatar/eyeheight` | `f` | Ved indlæsning af avataren, og når øjenhøjden ændres. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Ved indlæsning af avataren, og når verdens skaleringsregler ændres. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Samme tidspunkter som ovenfor. |

### Adgang kun via OSCQuery [#oscquery-only]

`/avatar/name` er en skrivebeskyttet streng med den aktuelle avatars navn. Spillet sender aldrig adressen som en besked. Læs værdien via OSCQuery, som opdaterer den, når spillet bygger avatarnoden igen. `/avatar/avatarfullfacetracking` kan også læses via OSCQuery.

### Parametre [#parameters]

Teksten efter `/avatar/parameters/` er Animator-parameterens nøjagtige navn med samme store og små bogstaver og eventuelle skråstreger. `/avatar/parameters/v2/JawOpen` peger f.eks. på parameteren `v2/JawOpen`. Spillet slår navnet op i avatarens Animator og ignorerer beskeden uden en fejl, hvis avataren ikke deklarerer parameteren, også med detaljeret logning slået til. Spillet sender stadig float-værdier videre til modulerne til ansigtssporing, så [ansigtssporing via OSC](/avatars/osc-face-tracking/) virker på avatarer, der ikke deklarerer alle udtryk. Spillet afviser beskeder med mere end ét argument eller med et strengargument.

Spillet konverterer værdien til parameterens deklarerede type.

| Parametertype | Værdi, som OSC skriver |
| --- | --- |
| Float | Tallet uden ændringer. `T` bliver til `1`, og `F` bliver til `0`. |
| Int | Tallet afrundet til nærmeste heltal. |
| Bool | `true`, når værdien er `0.5` eller højere. |
| Trigger | Udløser triggeren ved `0.5` eller højere og nulstiller den ellers. |

Alle skrivninger går via `PlayerSetup.ChangeAnimatorParam` med kilden `OSC`. Advanced Avatar Settings-menuen bruger samme metode, så spillet opdaterer også menuerne. Se [Ændring af avatarparametre](/avatars/parameter-setters/). Parameteren afgør, om andre spillere får ændringen.

| Parameter | Skrivning fra OSC | Synlig for andre spillere |
| --- | --- | --- |
| Almindeligt navn på en avatar med Advanced Avatar Settings slået til og plads i synkroniseringsbudgettet | Anvendes | Ja |
| Navn, der begynder med `#` | Anvendes | Nej, kun lokalt |
| Trigger | Anvendes | Nej, spillet synkroniserer aldrig triggere |
| Over synkroniseringsbudgettet eller Advanced Avatar Settings er slået fra på avataren | Anvendes | Nej |
| En kerneparameter (`GestureLeft`, `Grounded` osv.) eller en parameter styret af en animationskurve | Ignoreres |  |

Tabellen følger [Animator-parametre](/avatars/animator-parameters/) og [AAS-synkronisering og profiler](/avatars/aas-bookkeeping/). Spillet gemmer aldrig værdier fra OSC i en profil.

Spillet sender parameterbeskeder via Animator-administratorens ændringshændelser og rapporterer derfor alle deklarerede parametre, som får en ny værdi ad den vej. Det omfatter kerneparametre som `GestureLeft` og `MovementY`, menuændringer, Animator-drivere, parameterstrømme, Lua og OSC-skrivninger, som spillet sender tilbage til afsenderen. Spillet rapporterer ingen skrivninger direkte til Unitys `Animator` fra kontakter, sensorer eller WASM. Spillet sender kun en parameter, når værdien afviger fra den sidst sendte værdi, og glemmer den huskede værdi ved avatarskift. Det sender derfor værdierne for den nye avatar, efterhånden som de skrives.

## Skalering [#scaling]

`/avatar/eyeheight` anmoder om en øjenhøjde i meter via `ABI_RC.Systems.AvatarScaling.UniversalScaling` med kilden `External`. Spillet ignorerer anmodningen, hvis `/avatar/eyeheightscalingallowed` er falsk, fordi verdenen har slået manuel skalering fra, eller hvis tallet ikke er endeligt. Ellers begrænser spillet værdien til verdens minimum og maksimum, hvis de er angivet, og til `0.01` til `10000` m, hvis de ikke er det. Det er et bredere interval end de `0.2` til `5` m, som skyderen i spillet tillader, og som `/avatar/eyeheightmin` og `/avatar/eyeheightmax` rapporterer uden verdensgrænser.

## Ansigtssporing [#face-tracking]

`/tracking/face/v1` tager ét blobargument på præcis 102 bytes med én byte pr. udtryk i Unified Expressions. Spillet ignorerer andre argumenter og bruger kun den nyeste blob for hvert billede. OSC-modulerne til øjen- og mundsporing læser blobben. De kan også modtage float-værdier via `/avatar/parameters/`.

Spillet sender `/avatar/avatarfullfacetracking` som `true`, hvis avataren har ansigtssporing, ingen synkroniserede parameternavne begynder med `v2/` eller indeholder `/v2/`, og et OSC-modul til øjen- eller mundsporing kører. Afsenderen kan læse flaget for at vælge mellem blobben og individuelle parametre. [Ansigtssporing via OSC](/avatars/osc-face-tracking/) viser rækkefølgen af udtryk, parametrenes navne og de ekstra `v2/`-poster i OSCQuery.

## Inputadresser [#input-addresses]

`/input/<name>` sender input til `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, som fungerer sammen med tastatur og controllere. Navne skelner ikke mellem store og små bogstaver. Modulet bevarer værdien, indtil du sender en ny, så en knap forbliver trykket ned, indtil du sender `F` eller `0`.

### Akser [#axes]

En akse tager en float, en int eller en streng med et tal. Spillet begrænser værdien til `-1` til `1`.

| Navn | Virkning |
| --- | --- |
| `Horizontal` | Bevægelse til venstre (negativ) og højre (positiv). |
| `Vertical` | Bevægelse bagud (negativ) og fremad (positiv). Leverer også input til acceleration og bremsning. |
| `LookHorizontal` | Drejning til venstre og højre. Kun i Desktop-tilstand. |
| `LookVertical` | Blik nedad og opad. Kun i Desktop-tilstand. Spillet skalerer værdien efter musens følsomhed. |
| `MoveHoldFB` | Rulleværdi, som skubber eller trækker objekter, spilleren holder. |
| `GripLeftValue`, `GripRightValue` | Analogt greb. Spillet begrænser værdien yderligere til `0` til `1`. |

### Knapper [#buttons]

En knap accepterer `T`/`F`, heltallene `0` eller `1`, float-værdierne `0` eller `1` og strengene `0`, `1`, `true` eller `false`. Spillet afviser alle andre værdier. De fleste knapper reagerer, når de går fra sluppet til trykket ned.

| Navn | Virkning |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Bevæger spilleren, mens knappen holdes nede, og lægger bevægelsen til aksernes input. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Drejer spilleren, mens knappen holdes nede. Kun i Desktop-tilstand. |
| `Jump` | Hopper, mens knappen holdes nede. Stiger i flyvetilstand. |
| `Run` | Sprinter, mens knappen holdes nede. |
| `Crouch`, `Prone` | Skifter mellem stående og hugsiddende eller liggende stilling ved tryk. `Crouch` sænker også spilleren i flyvetilstand, mens knappen holdes nede. |
| `UseLeft`, `UseRight` | Interagerer (bruger udløserknappen) med den pågældende hånd. |
| `GrabLeft`, `GrabRight` | Griber med den pågældende hånd. `GrabLeft` virker kun i VR. |
| `DropLeft`, `DropRight` | Slipper det objekt, spilleren holder. I Desktop-tilstand slipper begge knapper det samme objekt. |
| `QuickMenuToggleLeft` | Åbner eller lukker hurtigmenuen. |
| `QuickMenuToggleRight` | Åbner eller lukker hovedmenuen. |
| `Voice` | Fungerer som stemmeknappen. Spillet videresender både trykket og tilstanden, mens knappen holdes nede, så både tryk for at tale og skiftetilstand virker. |
| `IndependentHeadTurn` | Drejer hovedet uafhængigt, mens knappen holdes nede. To hurtige tryk slår tilstanden til eller fra. |
| `Zoom` | Zoomer, mens knappen holdes nede. |
| `Reload` | Genindlæser menuerne og HUD. |
| `ToggleNameplates`, `ToggleHUD` | Slår navneskiltene eller HUD til eller fra. |
| `SwitchMode` | Spillet accepterer værdien, men det aktuelle spilbuild reagerer ikke på den. |
| `ToggleFlightMode` | Slår flyvetilstand til eller fra. |
| `Respawn` | Respawner spilleren. |
| `ToggleCamera` | Slår det bærbare kamera til eller fra. |
| `ToggleSeated` | Slår siddende spil til eller fra. |
| `PanicButton` | Skjuler alle andre spilleres avatarer og fjerner alle props. Det kan være nødvendigt at gå ind i instansen igen for at få dem tilbage. |
| `QuitGame` | Afslutter spillet. |

### Værdier [#values]

Et værdiinput tager en float, en int eller en streng med et tal. Spillet anvender kun værdien, hvis den afviger fra den senest sendte.

| Navn | OSCQuery-type | Virkning |
| --- | --- | --- |
| `Emote` | `i` | Afspiller den angivne emote. Startværdien er `-1`, så den første `0` også tæller som en ændring. |
| `Toggle` | `i` | Angiver skiftetilstanden. |
| `GestureLeft`, `GestureRight` | `f` | Angiver gestusværdien for den pågældende hånd på skalaen i [Håndgestusser](/avatars/hand-gestures/). |

OSCQuery viser alle 44 inputnavne under `/input` som noder, der kun kan skrives til.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` håndterer to adresser. Begge kræver, at ChatBox og **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`) er slået til. Indstillingen er slået til som standard. Spillere, der slår den fra, ser heller ikke andres OSC-beskeder, medmindre de angiver en undtagelse for den enkelte bruger.

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/chatbox/input` | Besked som `s`, send straks som `T`/`F`, derefter valgfrie `T`/`F` for lydnotifikation (fra som standard), `T`/`F` for visning i ChatBox-boblen (til som standard) og `T`/`F` for visning i historikvinduet (fra som standard) | Hvis send straks er slået fra, åbner spillet tastaturet med teksten udfyldt. Ellers sender spillet beskeden med det samme. |
| `/chatbox/typing` | Skrivetilstand som `T`/`F`, derefter valgfri lydnotifikation som `T`/`F` (fra som standard) | Viser eller skjuler skriveindikatoren over spilleren. |

Flagene skal være booleske værdier. Spillet afviser heltal. Beskederne følger de almindelige ChatBox-grænser i `ABI_RC.Systems.ChatBox.ChatBoxNetwork`. Spillet tillader højst 256 tegn, højst 1300 bytes efter kodning og højst 4 beskeder inden for 10 sekunder og kasserer overskydende beskeder uden advarsel. Spillet fjerner kontroltegn bortset fra linjeskift og tabulatorer og viser OSC-beskeder for andre spillere i en blågrøn boble.
