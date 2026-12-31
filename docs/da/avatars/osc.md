---
title: "OSC og OSCQuery"
description: "Alle OSC-adresser, ChilloutVR lytter og sender på: avatarparametre, avatarskift, input, ChatBox og ansigtssporing samt porte og OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR har en lille OSC-server, så programmer på din computer kan styre din avatars parametre, skifte avatar, styre dine bevægelser og skrive i ChatBox. Spillet sender avatarens parameterværdier tilbage til programmerne. Funktionen er relevant, når du bygger avatarer til OSC-værktøjer (ansigtssporing, pulsmåling, musikvisualisering eller controllerapps) eller udvikler sådan et værktøj selv. [Ansigtssporing via OSC](/avatars/osc-face-tracking/) gennemgår parameternavne og blobben til ansigtssporing i detaljer.

## Aktivering af OSC [#turning-osc-on]

Indstillingen Settings > Implementation > OSC > Enable OSC (`ImplementationOSCServerEnabled`) er slået til som standard. Når indstillingen ændres, starter eller stopper serveren med det samme uden genstart af spillet. Hvis du starter spillet med `--safe-mode`, slår spillet indstillingen fra og gemmer ændringen. Slå derfor indstillingen til igen efter en session i sikker tilstand. Når det sker, står der `OSC has been disabled in the settings, this happens when starting the game in safe mode.` i loggen.

Samme afsnit indeholder Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, slået fra som standard). Når den er slået til, viser spillets log alle modtagne og sendte beskeder, alle beskeder, som ingen del af serveren accepterede, og årsagen til afviste værdier. Slå først den indstilling til, hvis et værktøj tilsyneladende ikke reagerer. [Afprøvning af opsætningen](#testing-your-setup) viser, hvilke loglinjer du skal søge efter.

## Porte, vært og startparametre [#ports-host-and-launch-arguments]

Spillet lytter efter UDP på alle netværksgrænseflader og sender fra samme socket, så svarene kommer fra modtagerporten.

| Indstilling | Standard | Startparameter | Tilladte værdier |
| --- | --- | --- | --- |
| Modtagerport (spillet modtager) | `9000` | `--osc-listener-port=<port>` | `1` til `65535` |
| Afsenderadresse (spillet sender) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | En IP-adresse eller et værtsnavn, som spillet slår op én gang ved start (den første adresse bruges) |
| Afsenderport | `9001` | `--osc-sender-port=<port>` | `1` til `65535` |
| Præfiks for OSCQuery-tjenestens navn | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Vilkårlig tekst, som ikke er tom |

Spillet skriver ugyldige værdier og værdier uden for intervallet til loggen, ignorerer dem og beholder standardværdien. Hvis et andet program allerede bruger port 9000, kan serveren ikke starte, og loggen beder dig vælge en anden port med `--osc-listener-port=`. Tilføj startparametre i Steam under spillets Properties > General > Launch Options, f.eks. `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Når serveren starter, starter spillet også en OSCQuery-tjeneste. Navnet består af præfikset, en bindestreg og seks tilfældige hexadecimale cifre, f.eks. `ChilloutVR-GameClient-3FA91C`. Navnet ændres, hver gang serveren starter. `--osc-query-prefix=` erstatter kun præfikset. Spillet tilføjer altid det tilfældige suffiks. Et andet præfiks kan hjælpe, hvis en OSC-app leder efter et bestemt tjenestenavn og ikke genkender ChilloutVR.

Spillet annoncerer to tjenester via mDNS, `_oscjson._tcp` (HTTP-serveren) og `_osc._udp` (OSC-modtagerporten), begge på `127.0.0.1`. Tjenestesøgningen er derfor beregnet til apps på samme computer. Ved start vælger spillet en ledig TCP-port til HTTP og skriver den på loglinjen, der begynder med `Starting OSCQuery Server on`.

| HTTP-anmodning | Svar |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (modtagerporten), `OSC_TRANSPORT` (`UDP`) og de understøttede udvidelser (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Hele adressetræet med noderne `avatar`, `input` og `chatbox` |
| `GET /avatar` og enhver underordnet node | Den pågældende node, f.eks. `/avatar/parameters/<name>` eller `/avatar/eyeheight` |
| `GET /input` og `/input/<name>` | Inputnoden eller et enkelt input |

Hver node har `FULL_PATH`, `ACCESS` (`0` ingen adgang, `1` kun læsning, `2` kun skrivning, `3` læsning og skrivning), `TYPE` (`f`, `i`, `T` eller `s`), `VALUE` og i nogle tilfælde `DESCRIPTION` og `RANGE`. Spillet opbygger avatarnoden på ny, hver gang du indlæser en avatar, så `VALUE` indeholder de aktuelle parameterværdier, og `ACCESS` er `1` for parametre, som spillet ikke tillader, at du skriver til. `/avatar/profile/change` indeholder navnene på den aktuelle avatars profiler i `RANGE`.

Spillet søger også efter andre apps, som annoncerer `_oscjson._tcp`. For hver app læser spillet `?HOST_INFO` og adressetræet fra roden og sender derefter alle udgående beskeder til appens `OSC_IP` og `OSC_PORT` ud over den almindelige afsenderadresse. Beskeder under `/avatar` sendes kun til apps, hvis adressetræ har en `avatar`-node. Spillet holder op med at sende til en app, når den ikke længere annonceres via mDNS.

Spillet springer tjenester over, hvis navn begynder med `ChilloutVR-GameClient` (uanset store og små bogstaver), fordi de tilhører andre ChilloutVR-klienter, f.eks. en ekstra klient på samme computer. Spillet sender ingen beskeder til dem og skriver `Ignoring the service <name> because it's another ChilloutVR client` i loggen. En klient, der startes med et andet `--osc-query-prefix=`, genkendes ikke af kontrollen og behandles som enhver anden app.

## Værdityper [#value-types]

| OSC-type | Mærke | Anvendelse |
| --- | --- | --- |
| 32-bit float | `f` | Float-parametre, akser, øjenhøjde |
| 32-bit int | `i` | Int-parametre, værdier for emotes og skiftetilstande |
| Boolesk værdi | `T` eller `F` | Bool-parametre, knapper, ChatBox-flag |
| Streng | `s` | Avatar-id, profilnavn, ChatBox-tekst, avatarnavn |
| Blob | `b` | Blobben til ansigtssporing |
| Intet argument | | `/avatar/parameters/<name>` uden argument skriver `1` |

Spillet accepterer bundter og pakker de enkelte beskeder ud. Adressepræfikser som `/avatar/parameters/` og `/input/` skelner ikke mellem store og små bogstaver. Spillet anvender modtagne beskeder én gang pr. billede, grupperet efter type. Beskeder af samme type (f.eks. skrivning af float-parametre) anvendes i modtagelsesrækkefølge, men hver type behandles samlet. Regn derfor ikke med en bestemt rækkefølge mellem skrivning af en int- og en float-værdi inden for samme billede. Hvis der kommer mere end 8192 parameterbeskeder af samme type (1024 af samme inputtype) inden for et billede, kasserer spillet de overskydende beskeder. Kun de første 128 float-værdier pr. billede sendes også videre til ansigtssporing.

## Avataradresser [#avatar-addresses]

Disse adresser påvirker kun din egen avatar.

### Modtagne beskeder [#received]

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Én `f`, `i` eller `T`/`F`, eller intet argument | Skriver til parameteren `<name>`, se nedenfor. |
| `/avatar/change` | Avatar-id som `s` (en GUID) | Skifter til den pågældende avatar og skriver `Received OSC command to change avatar to <id>. Changing...` i loggen. Spillet ignorerer beskeden i 3 sekunder efter seneste avatarskift via OSC (loggen advarer om, at ventetiden endnu ikke er udløbet), og hvis teksten ikke er en GUID. |
| `/avatar/profile/change` | Profilnavn som `s` | Indlæser den angivne profil i Advanced Avatar Settings. `default` indlæser standardværdierne. Spillet ignorerer ukendte navne og viser den aktuelle avatars profilnavne i loggen. |
| `/avatar/eyeheight` | Meter som `f` | Angiver din øjenhøjde, se [Skalering](#scaling). |

### Sendte beskeder [#sent]

| Adresse | Type | Tidspunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` eller `T`/`F` efter parameterens type | Hver gang parameteren får en ny værdi, se nedenfor. |
| `/avatar/change` | `s` | Når en avatar er færdig med at indlæse, og når det aktive modul til øjen- eller mundsporing skiftes. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Umiddelbart efter hver `/avatar/change`. |
| `/avatar/profile/change` | `s` | Ved indlæsning af en avatar og ved hvert profilskift. Værdien er `default`, hvis ingen profil er aktiv. |
| `/avatar/eyeheight` | `f` | Ved indlæsning af en avatar, og når din øjenhøjde ændres. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Ved indlæsning af en avatar, og når du forlader en verden. De angiver altid `0.2` og `5`, intervallet på spillets skyder, fordi verdener ikke kan angive deres eget interval i det aktuelle klientbuild. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Samme tidspunkter som ovenfor. Altid `true` i det aktuelle klientbuild. |

### Adgang kun via OSCQuery [#oscquery-only]

`/avatar/name` er en skrivebeskyttet streng med den aktuelle avatars navn. Spillet sender aldrig adressen som en besked. Læs værdien via OSCQuery, som opdaterer den, når avatarnoden opbygges på ny. `/avatar/avatarfullfacetracking` kan også læses der.

### Parametre [#parameters]

Teksten efter `/avatar/parameters/` er Animator-parameterens nøjagtige navn med eventuelle skråstreger (`/avatar/parameters/v2/JawOpen` peger på en parameter med navnet `v2/JawOpen`) og samme store og små bogstaver. Spillet slår navnet op i avatarens Animator. Hvis avataren ikke deklarerer parameteren, kasserer spillet beskeden uden at melde fejl, også med detaljeret logning slået til. Spillet sender stadig en float-værdi videre til modulerne til ansigtssporing i det tilfælde, så ansigtssporing via OSC virker på avatarer, der ikke deklarerer alle udtryk (se [Ansigtssporing via OSC](/avatars/osc-face-tracking/)). Spillet afviser beskeder med mere end ét argument eller med et strengargument.

Spillet konverterer værdien til parameterens deklarerede type.

| Parametertype | Værdi, som OSC skriver |
| --- | --- |
| Float | Tallet uden ændringer. `T` bliver til `1`, og `F` bliver til `0` |
| Int | Tallet afrundet til nærmeste heltal |
| Bool | `true`, når værdien er `0.5` eller højere |
| Trigger | Udløser triggeren ved `0.5` eller højere og nulstiller den ellers |

OSC skriver parameterværdier via samme metode som menuen Advanced Avatar Settings, så menuerne også opdateres (se [Ændring af avatarparametre](/avatars/parameter-setters/) for detaljer). Parameteren afgør, om ændringen når frem til andre spillere, uanset om den kommer fra OSC.

| Parameter | Skrivning fra OSC | Synlig for andre spillere |
| --- | --- | --- |
| Almindeligt navn på en avatar med Advanced Avatar Settings slået til og plads i synkroniseringsbudgettet | Anvendes | Ja |
| Navn, der begynder med `#` | Anvendes | Nej, kun lokalt |
| Trigger | Anvendes | Nej, triggere synkroniseres aldrig |
| Over synkroniseringsbudgettet eller Advanced Avatar Settings er slået fra på avataren | Anvendes | Nej |
| En kerneparameter (`GestureLeft`, `Grounded` osv.) eller en parameter, som styres af en animationskurve | Ignoreres | |

Tabellen følger [Animator-parametre](/avatars/animator-parameters/) og [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/). Spillet gemmer aldrig værdier skrevet via OSC automatisk i en profil. Når du gemmer en profil, gemmer den de værdier, menupunkterne har på det tidspunkt.

Spillet sender værdien for en deklareret parameter, hver gang den faktisk ændres via spillets egen metode til at skrive parameterværdier. Det omfatter kerneparametre som `GestureLeft` og `MovementY`, menuændringer, Animator-drivere, parameterstrømme, triggere, Lua og dine egne ændringer via OSC, som sendes tilbage til dig. Spillet rapporterer hverken skrivninger, der blot gentager den seneste værdi, eller ændringer foretaget direkte på Unitys `Animator`. Spillet sender kun en parameter, når værdien afviger fra den senest sendte værdi. Ved avatarskift nulstiller spillet sin registrering af de sendte værdier, så den nye avatar rapporterer hver værdi igen, efterhånden som den skrives.

## Skalering [#scaling]

`/avatar/eyeheight` anmoder om en øjenhøjde i meter. Spillet ignorerer tallet, hvis det ikke er endeligt, og begrænser ellers værdien til intervallet fra `0.01` til `10000` meter. Det er bredere end intervallet fra `0.2` til `5` meter på spillets skyder, som rapporteres af `/avatar/eyeheightmin` og `/avatar/eyeheightmax`. Verdener kan ikke indsnævre nogen af intervallerne i det aktuelle klientbuild (se [Interval](/avatars/scaling-and-culling/#range)). [Skalering og frasortering](/avatars/scaling-and-culling/) forklarer, hvordan højden omsættes til avatarens størrelse.

## Ansigtssporing [#face-tracking]

`/tracking/face/v1` modtager ét blobargument på præcis 102 bytes, én byte pr. udtryk i Unified Expressions. Spillet ignorerer alt andet og bruger kun den nyeste blob pr. billede. OSC-modulerne til øjen- og mundsporing læser den. Float-værdier til ansigtssporing kan også komme via `/avatar/parameters/`.

Spillet sender `/avatar/avatarfullfacetracking` som `true`, når den aktuelle avatar har en [CVR Face Tracking](/cck/components/cvr-face-tracking)-komponent, ingen af dens synkroniserede parametre har et navn, der begynder med `v2/` (eller indeholder `/v2/`), og et OSC-modul til øjen- eller mundsporing kører. En afsender kan læse flaget for at vælge mellem blobben og enkelte parametre. Rækkefølgen af bytes i blobben, parameternavnene og de ekstra `v2/`-poster i OSCQuery findes på siden [Ansigtssporing via OSC](/avatars/osc-face-tracking/).

## Inputadresser [#input-addresses]

`/input/<name>` sender værdier til en inputkilde, der fungerer sammen med dit tastatur og dine controllere. Navnene skelner ikke mellem store og små bogstaver. Hver værdi bevares, indtil du sender en ny, så en knap forbliver trykket ned, indtil du sender `F` eller `0`.

### Akser [#axes]

En akse accepterer en float, en int eller en streng med et tal. Spillet begrænser værdien til intervallet fra `-1` til `1`.

| Navn | Virkning |
| --- | --- |
| `Horizontal` | Bevægelse mod venstre (negativ) og højre (positiv). |
| `Vertical` | Bevægelse bagud (negativ) og fremad (positiv). Styrer også input til acceleration og bremsning. |
| `LookHorizontal` | Drejning mod venstre og højre. Kun i Desktop-tilstand. |
| `LookVertical` | Blik nedad og opad. Kun i Desktop-tilstand. Værdien skaleres efter musens følsomhed. |
| `MoveHoldFB` | Rulleværdi til at skubbe eller trække objekter, spilleren holder. |
| `GripLeftValue`, `GripRightValue` | Analogt greb. Værdien begrænses yderligere til intervallet fra `0` til `1`. |

### Knapper [#buttons]

En knap accepterer `T`/`F`, en int med værdien `0` eller `1`, en float med værdien `0` eller `1` eller strengene `0`, `1`, `true` eller `false`. Spillet afviser andre værdier. De fleste knapper reagerer ved trykket (overgangen fra sluppet til trykket ned).

| Navn | Virkning |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Bevæger spilleren, mens knappen holdes nede. Bevægelsen lægges til aksernes input. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Drejer spilleren, mens knappen holdes nede. Kun i Desktop-tilstand. |
| `Jump` | Hopper, mens knappen holdes nede. Stiger også i flyvetilstand. |
| `Run` | Sprinter, mens knappen holdes nede. |
| `Crouch`, `Prone` | Slår hugsiddende eller liggende stilling til eller fra ved tryk. `Crouch` får også spilleren til at synke i flyvetilstand, mens knappen holdes nede. |
| `UseLeft`, `UseRight` | Interagerer (bruger aftrækkeren) med den pågældende hånd. |
| `GrabLeft`, `GrabRight` | Griber med den pågældende hånd. `GrabLeft` fungerer kun i VR. |
| `DropLeft`, `DropRight` | Tvinger spilleren til at slippe det gribare objekt. I Desktop-tilstand slipper begge knapper det samme objekt, som spilleren holder. |
| `QuickMenuToggleLeft` | Åbner eller lukker hurtigmenuen. |
| `QuickMenuToggleRight` | Åbner eller lukker hovedmenuen. |
| `Voice` | Fungerer som stemmeknappen. Spillet registrerer både trykket og tilstanden, mens knappen holdes nede, så både tryk for at tale og skiftetilstand virker. |
| `IndependentHeadTurn` | Drejer hovedet uafhængigt, mens knappen holdes nede. To hurtige tryk slår tilstanden til eller fra. |
| `Zoom` | Zoomer, mens knappen holdes nede. |
| `Reload` | Genindlæser menuerne og HUD. |
| `ToggleNameplates`, `ToggleHUD` | Slår navneskilte eller HUD til eller fra. |
| `SwitchMode` | Spillet accepterer værdien, men intet i det aktuelle klientbuild reagerer på den. |
| `ToggleFlightMode` | Slår flyvetilstand til eller fra. |
| `Respawn` | Respawner spilleren. |
| `ToggleCamera` | Slår det bærbare kamera til eller fra. |
| `ToggleSeated` | Slår siddende spil til eller fra. |
| `PanicButton` | Skjuler alle andre spilleres avatarer og fjerner alle props. Det kan være nødvendigt at gå ind i instansen igen for at få dem tilbage. |
| `QuitGame` | Afslutter spillet. |

### Værdier [#values]

Et værdiinput accepterer en float, en int eller en streng med et tal. Spillet anvender kun værdien, når den afviger fra den senest sendte værdi.

| Navn | OSCQuery-type | Virkning |
| --- | --- | --- |
| `Emote` | `i` | Afspiller emoten med det angivne nummer (startværdien er `-1`, så den første `0` også tæller som en ændring). |
| `Toggle` | `i` | Angiver skiftetilstanden. |
| `GestureLeft`, `GestureRight` | `f` | Angiver gestusværdien for den pågældende hånd på den skala, der er beskrevet i [Håndgestusser](/avatars/hand-gestures/). |

OSCQuery viser alle 44 inputnavne under `/input` som noder, der kun kan skrives til.

## ChatBox [#chatbox]

ChatBox har to adresser. Begge kræver, at ChatBox og Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, slået til som standard) er slået til. Spillere, der slår indstillingen fra, ser heller ikke andres OSC-beskeder, medmindre de angiver en undtagelse for den enkelte bruger.

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/chatbox/input` | Besked som `s`, send straks som `T`/`F`, derefter valgfrie flag: lydnotifikation som `T`/`F` (fra som standard), visning i ChatBox-boblen som `T`/`F` (til som standard), visning i historikvinduet som `T`/`F` (fra som standard) | Hvis send straks er slået fra, åbner spillet tastaturet med teksten udfyldt. Hvis send straks er slået til, sender spillet beskeden med det samme. |
| `/chatbox/typing` | Skrivetilstand som `T`/`F`, derefter valgfri lydnotifikation som `T`/`F` (fra som standard) | Viser eller skjuler skriveindikatoren over dig. |

Flagene skal være egentlige booleske værdier. Spillet afviser heltal. Hvis der er et forkert antal argumenter eller en forkert argumenttype i en ChatBox-besked, skriver spillet en advarsel, der begynder med `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` eller `Attempted to set ChatBox typing notify value` og angiver det ugyldige argument, også med detaljeret logning slået fra. Beskeder sendt på denne måde følger de almindelige grænser for ChatBox. Højst 256 tegn, højst 1300 bytes efter kodning (et tegn uden for ASCII fylder op til 4 bytes) og højst 4 beskeder inden for 10 sekunder (overskydende beskeder kasseres uden advarsel). Spillet fjerner kontroltegn bortset fra linjeskift og tabulatorer. Andre spillere ser OSC-beskeder i en blågrøn boble.

## Eksempel på et enkelt værktøj [#a-minimal-tool]

Dette Python-eksempel bruger pakken `python-osc`. Det angiver en float-parameter og en bool-parameter på din avatar og sender en ChatBox-besked. `HairColor-r` og `HatOn` repræsenterer parametre, som avataren deklarerer.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Lyt på afsenderporten for at læse de værdier, spillet sender tilbage.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Afprøvning af opsætningen [#testing-your-setup]

Åbn spillets log (se placeringen på siden [Spillets log](/logs/)), og søg efter disse linjer.

| Loglinje | Betydning |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | Serveren starter med disse porte og dette tjenestenavn. |
| `OSC Server started successfully` | Serveren lytter. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Et andet program bruger porten. Luk programmet, eller brug `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery har fundet en app, som nu modtager dine udgående beskeder. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery har fundet en anden ChilloutVR-klient og sender intet til den. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Kun ved detaljeret logning. Beskeden blev accepteret. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Kun ved detaljeret logning. Forkert adresse, antal argumenter eller argumenttype. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Kun ved detaljeret logning. Spillet har sendt en værdi. |

Når spillet accepterer en skrivning til en parameter, som avataren ikke deklarerer, vises linjen `[Receiving] Found handler` stadig, men derefter sker der intet. Hvis en accepteret skrivning til en deklareret parameter ikke efterfølges af en `[Sending]`-linje for samme parameter, er parameteren skrivebeskyttet (en kerneparameter eller styret af en animationskurve), eller værdien har ikke ændret sig. Se din avatar fra en ekstra klient for at kontrollere, hvad andre spillere ser. En ekstra klient på samme computer skal have sin egen `--osc-listener-port=`, fordi den første bruger 9000. Med standardpræfikset for tjenestenavnet modtager den ekstra klient ingen OSC-beskeder fra den første via OSCQuery.
