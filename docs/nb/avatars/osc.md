---
title: "OSC og OSCQuery"
description: "Alle OSC-adresser ChilloutVR mottar og sender på: avatarparametere, avatarbytte, inndata, ChatBox og ansiktssporing, samt porter og OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR kjører en liten OSC-server slik at programmer på PC-en kan styre avatarparameterne, bytte avatar, styre bevegelsene dine og skrive i ChatBox. Spillet rapporterer samtidig avatarens parameterverdier tilbake til programmene. Bruk denne oversikten når du lager en avatar for OSC-verktøy, for eksempel til ansiktssporing, pulsmåling, musikkvisualisering eller styring, eller når du skriver et slikt verktøy selv. [OSC-ansiktssporing](/avatars/osc-face-tracking/) beskriver parameternavnene og den binære datablokken for ansiktssporing i detalj.

## Aktivering av OSC [#turning-osc-on]

Bryteren Settings > Implementation > OSC > Enable OSC (innstillingen `ImplementationOSCServerEnabled`) er på som standard. Når du endrer innstillingen, starter eller stopper serveren med en gang, uten omstart. Hvis du starter spillet med `--safe-mode`, slår spillet av innstillingen og lagrer den som av. Slå den på igjen etter en økt i sikker modus. Når dette skjer, står det `OSC has been disabled in the settings, this happens when starting the game in safe mode.` i loggen.

I samme seksjon finnes Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, av som standard). Når innstillingen er på, viser spilloggen alle mottatte og sendte meldinger, alle meldinger som ingen del av serveren godtok, og årsaken til at en verdi ble avvist. Slå på denne innstillingen først hvis et verktøy tilsynelatende ikke gjør noe. Se [Testing av oppsettet](#testing-your-setup) for logglinjene du skal se etter.

## Porter, vert og oppstartsalternativer [#ports-host-and-launch-arguments]

Spillet lytter etter UDP på alle nettverksgrensesnitt og sender fra samme socket, slik at svarene kommer fra lytteporten.

| Innstilling | Standardverdi | Oppstartsalternativ | Gyldige verdier |
| --- | --- | --- | --- |
| Lytteport (spillet mottar) | `9000` | `--osc-listener-port=<port>` | `1` til `65535` |
| Senderadresse (spillet sender) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | En IP-adresse eller et vertsnavn som slås opp én gang ved oppstart (den første adressen brukes) |
| Senderport | `9001` | `--osc-sender-port=<port>` | `1` til `65535` |
| Prefiks for tjenestenavnet i OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Vilkårlig tekst som ikke er tom |

Spillet logger og ignorerer ugyldige verdier og verdier utenfor intervallet, og beholder standardverdien. Hvis et annet program allerede bruker port 9000, starter ikke serveren. Loggen ber deg da velge en annen port med `--osc-listener-port=`. Legg til oppstartsalternativer i Steam under spillets Egenskaper > Generelt > Oppstartsalternativer, for eksempel `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Når serveren starter, starter spillet også en OSCQuery-tjeneste. Navnet består av prefikset etterfulgt av en bindestrek og seks tilfeldige heksadesimale sifre, for eksempel `ChilloutVR-GameClient-3FA91C`. Navnet endres hver gang serveren starter. `--osc-query-prefix=` erstatter bare prefikset. Det tilfeldige suffikset legges alltid til. Et annet prefiks kan hjelpe hvis en OSC-app leter etter et bestemt tjenestenavn og ikke gjenkjenner ChilloutVR.

Spillet annonserer to tjenester via mDNS, `_oscjson._tcp` (HTTP-serveren) og `_osc._udp` (OSC-lytteporten), begge på `127.0.0.1`. Tjenesteoppdagelsen er dermed beregnet på apper på samme PC. Spillet velger en ledig TCP-port til HTTP ved oppstart og skriver den til loggen på linjen som begynner med `Starting OSCQuery Server on`.

| HTTP-forespørsel | Svar |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (lytteporten), `OSC_TRANSPORT` (`UDP`) og de støttede utvidelsene (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Hele adressetreet med nodene `avatar`, `input` og `chatbox` |
| `GET /avatar` og alle noder under den | Den aktuelle noden, for eksempel `/avatar/parameters/<name>` eller `/avatar/eyeheight` |
| `GET /input` og `/input/<name>` | Inndatanoden eller noden for én bestemt inngang |

Hver node har `FULL_PATH`, `ACCESS` (`0` ingen tilgang, `1` bare lesing, `2` bare skriving, `3` lesing og skriving), `TYPE` (`f`, `i`, `T` eller `s`), `VALUE` og iblant `DESCRIPTION` og `RANGE`. Spillet bygger avatarnoden på nytt hver gang du laster inn en avatar. Dermed inneholder `VALUE` de gjeldende parameterverdiene, og `ACCESS` er `1` for parametere spillet ikke lar deg skrive til. `/avatar/profile/change` viser profilnavnene for gjeldende avatar i `RANGE`.

Spillet leter også etter andre apper som annonserer `_oscjson._tcp`. For hver app leser spillet `?HOST_INFO` og hele adressetreet, og sender deretter alle utgående meldinger til appens `OSC_IP` og `OSC_PORT` i tillegg til den vanlige senderadressen. Meldinger under `/avatar` går bare til apper med en `avatar`-node i adressetreet. Når appen forsvinner fra mDNS, slutter spillet å sende til den.

Spillet hopper over tjenester med navn som begynner med `ChilloutVR-GameClient`, uavhengig av store og små bokstaver, fordi de tilhører andre ChilloutVR-klienter, for eksempel en ekstra klient på samme PC. Spillet sender ingenting til dem og logger `Ignoring the service <name> because it's another ChilloutVR client`. En klient som startes med et annet `--osc-query-prefix=`, faller utenfor denne sjekken og behandles som andre apper.

## Verdityper [#value-types]

| OSC-type | Typekode | Bruk i spillet |
| --- | --- | --- |
| 32-biters flyttall | `f` | Flyttallsparametere, akser, øyehøyde |
| 32-biters heltall | `i` | Heltallsparametere, emote- og veksleverdier |
| Boolsk verdi | `T` eller `F` | Boolske parametere, knapper, ChatBox-flagg |
| Streng | `s` | Avatar-ID, profilnavn, ChatBox-tekst, avatarnavn |
| Binær datablokk (blob) | `b` | Binær datablokk for ansiktssporing |
| Uten argument | | `/avatar/parameters/<name>` uten argument skriver `1` |

Spillet tar imot OSC-bunter og pakker ut de enkelte meldingene. Ved sammenligning av adresseprefikser som `/avatar/parameters/` og `/input/` skiller spillet ikke mellom store og små bokstaver. Spillet behandler mottatte meldinger én gang per bilde, én type om gangen. Meldinger av samme type, for eksempel skriving til flyttallsparametere, behandles i mottaksrekkefølge, men hver type behandles samlet for seg. Du kan derfor ikke regne med en bestemt rekkefølge mellom skriving av heltall og flyttall i samme bilde. Hvis det kommer mer enn 8192 parametermeldinger av én type (1024 av én inndatatype) i løpet av ett bilde, forkaster spillet de overskytende meldingene. Bare de første 128 flyttallene per bilde videresendes også til ansiktssporingen.

## Avataradresser [#avatar-addresses]

Disse adressene påvirker bare din egen avatar.

### Mottatte meldinger [#received]

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/avatar/parameters/<name>` | én `f`, `i` eller `T`/`F`, eller ingen argumenter | Skriver til parameteren `<name>`, se nedenfor. |
| `/avatar/change` | `s` med avatar-ID (en GUID) | Bytter til den angitte avataren og logger `Received OSC command to change avatar to <id>. Changing...`. Spillet ignorerer meldingen i 3 sekunder etter forrige avatarbytte via OSC (loggen varsler om at ventetiden ikke er utløpt), og hvis teksten ikke er en GUID. |
| `/avatar/profile/change` | `s` med profilnavn | Laster inn den angitte profilen i Advanced Avatar Settings. `default` laster inn standardverdiene. Spillet ignorerer ukjente navn og viser profilnavnene for gjeldende avatar i loggen. |
| `/avatar/eyeheight` | `f` i meter | Setter øyehøyden. Se [Skalering](#scaling). |

### Sendte meldinger [#sent]

| Adresse | Type | Tidspunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` eller `T`/`F`, etter parametertypen | Hver gang parameteren får en ny verdi, se nedenfor. |
| `/avatar/change` | `s` | Når en avatar er ferdig lastet inn, og når den aktive modulen for øye- eller munnsporing endres. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Rett etter hver `/avatar/change`. |
| `/avatar/profile/change` | `s` | Ved innlasting av avatar og hvert profilbytte. `default` når ingen profil er aktiv. |
| `/avatar/eyeheight` | `f` | Ved innlasting av avatar og når øyehøyden din endres. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Ved innlasting av avatar og når du forlater en verden. De rapporterer alltid `0.2` og `5`, grensene på glidebryteren i spillet, fordi verdener ikke kan angi egne grenser i gjeldende spillbuild. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Samme som ovenfor. Alltid `true` i gjeldende spillbuild. |

### Verdier bare i OSCQuery [#oscquery-only]

`/avatar/name` er en skrivebeskyttet streng med navnet på gjeldende avatar. Spillet sender den aldri som melding. Les den via OSCQuery, som oppdaterer verdien når avatarnoden bygges på nytt. `/avatar/avatarfullfacetracking` kan også leses der.

### Parametere [#parameters]

Teksten etter `/avatar/parameters/` må samsvare nøyaktig med navnet på Animator-parameteren, inkludert eventuelle skråstreker (`/avatar/parameters/v2/JawOpen` viser til parameteren `v2/JawOpen`) og store og små bokstaver. Spillet slår opp navnet i avatarens Animator. Hvis avataren ikke deklarerer parameteren, forkaster spillet meldingen uten feilmelding, også med detaljert logging på. Et flyttall sendes likevel videre til modulene for ansiktssporing, slik at OSC-ansiktssporing fungerer også på avatarer som ikke deklarerer alle formene (se [OSC-ansiktssporing](/avatars/osc-face-tracking/)). Spillet avviser meldinger med flere argumenter eller et strengargument.

Spillet konverterer verdien til parameterens deklarerte type:

| Parametertype | Verdi OSC skriver |
| --- | --- |
| Float | Tallet uendret. `T` gir `1` og `F` gir `0`. |
| Int | Tallet avrundet til nærmeste heltall |
| Bool | `true` når verdien er minst `0.5` |
| Trigger | Utløses når verdien er minst `0.5`, og tilbakestilles ellers |

Ved skriving via OSC bruker spillet samme metode som menyen for Advanced Avatar Settings til å angi parameterverdier, slik at menyene også oppdateres ([Parametersettere](/avatars/parameter-setters/) beskriver dette nærmere). Selve parameteren avgjør om endringen når andre spillere, uavhengig av OSC:

| Parameter | Skriving via OSC | Synlig for andre spillere |
| --- | --- | --- |
| Vanlig navn på en avatar med Advanced Avatar Settings på og plass i synkroniseringsbudsjettet | brukes | ja |
| Navn som begynner med `#` | brukes | nei, bare lokalt |
| Trigger | brukes | nei, triggere synkroniseres aldri |
| Over synkroniseringsbudsjettet, eller Advanced Avatar Settings er av | brukes | nei |
| En kjerneparameter (`GestureLeft`, `Grounded` og lignende) eller en parameter som styres av en animasjonskurve | ignoreres | |

Tabellen følger [Animator-parametere](/avatars/animator-parameters/) og [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/). Verdier skrevet via OSC lagres aldri automatisk i en profil. En profil lagrer verdiene menyoppføringene har når du lagrer den.

Spillet rapporterer en deklarert parameter hver gang verdien faktisk endres via spillets egen metode for å angi parameterverdier. Det omfatter kjerneparametere som `GestureLeft` eller `MovementY`, menyendringer, Animator-drivere, parameterstrømmer, triggere, Lua og verdier du selv skriver via OSC, som sendes tilbake til avsenderen. Spillet rapporterer verken skriving av samme verdi som sist eller verdier som skrives direkte til `Animator` i Unity. Hver parameter sendes bare når verdien avviker fra den sist sendte. Ved avatarbytte glemmer spillet de tidligere verdiene, slik at den nye avataren rapporterer hver verdi på nytt etter hvert som den skrives.

## Skalering [#scaling]

`/avatar/eyeheight` ber om en øyehøyde i meter. Spillet ignorerer forespørselen hvis tallet ikke er endelig, og begrenser ellers verdien til intervallet fra `0.01` til `10000` meter. Det er et større intervall enn grensen fra `0.2` til `5` meter på glidebryteren i spillet, som `/avatar/eyeheightmin` og `/avatar/eyeheightmax` rapporterer. Verdener kan ikke begrense noen av intervallene ytterligere i gjeldende spillbuild (se [Høydeintervall](/avatars/scaling-and-culling/#range)). [Skalering og skjuling](/avatars/scaling-and-culling/) beskriver hvordan øyehøyden bestemmer avatarens skalering.

## Ansiktssporing [#face-tracking]

`/tracking/face/v1` tar imot ett argument med en binær datablokk på nøyaktig 102 byte, én byte per form i Unified Expressions. Spillet ignorerer alt annet og bruker bare den nyeste datablokken i hvert bilde. OSC-modulene for øye- og munnsporing leser den. Flyttall for ansiktssporing kan også komme via `/avatar/parameters/`.

Spillet sender `/avatar/avatarfullfacetracking` som `true` når gjeldende avatar har en [CVR Face Tracking](/cck/components/cvr-face-tracking)-komponent, ingen av de synkroniserte parameterne har navn med prefikset `v2/` (eller inneholder `/v2/`), og en OSC-modul for øye- eller munnsporing kjører. En avsender kan lese flagget for å velge mellom datablokken og enkeltparametere. [OSC-ansiktssporing](/avatars/osc-face-tracking/) viser rekkefølgen på bytene i datablokken, parameternavnene og de ekstra `v2/`-oppføringene i OSCQuery.

## Inndataadresser [#input-addresses]

`/input/<name>` sender inndata til en kilde som fungerer sammen med tastaturet og kontrollerne dine. Spillet skiller ikke mellom store og små bokstaver i navnene. Hver verdi gjelder til du sender en ny, slik at en knapp forblir trykket inn til du sender `F` eller `0`.

### Akser [#axes]

En akse tar imot et flyttall, et heltall eller en numerisk streng. Spillet begrenser verdien til intervallet fra `-1` til `1`.

| Navn | Virkning |
| --- | --- |
| `Horizontal` | Bevegelse mot venstre (negativ verdi) og høyre (positiv verdi). |
| `Vertical` | Bevegelse bakover (negativ verdi) og framover (positiv verdi). Gir også inndata for gass og brems. |
| `LookHorizontal` | Dreiing mot venstre og høyre. Bare i skrivebordsmodus. |
| `LookVertical` | Blikk ned og opp. Bare i skrivebordsmodus. Verdien skaleres etter musefølsomheten din. |
| `MoveHoldFB` | Rulleverdi som skyver eller trekker objekter du holder. |
| `GripLeftValue`, `GripRightValue` | Analog grepverdi, ytterligere begrenset til intervallet fra `0` til `1`. |

### Knapper [#buttons]

En knapp tar imot `T`/`F`, heltallet `0` eller `1`, flyttallet `0` eller `1`, eller strengene `0`, `1`, `true` eller `false`. Spillet avviser alle andre verdier. De fleste knappene virker ved trykk, altså ved overgang fra av til på.

| Navn | Virkning |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Bevegelse mens knappen holdes inne. Legges til akseverdiene. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Dreiing mens knappen holdes inne. Bare i skrivebordsmodus. |
| `Jump` | Hopp mens knappen holdes inne. I flymodus stiger spilleren også. |
| `Run` | Sprint mens knappen holdes inne. |
| `Crouch`, `Prone` | Slår hukstilling eller liggende stilling av eller på ved trykk. `Crouch` får også spilleren til å fly nedover mens knappen holdes inne. |
| `UseLeft`, `UseRight` | Samhandling (avtrekker) med den aktuelle hånden. |
| `GrabLeft`, `GrabRight` | Grep med den aktuelle hånden. `GrabLeft` virker bare i VR. |
| `DropLeft`, `DropRight` | Tvinger hånden til å slippe objektet den holder. I skrivebordsmodus slipper begge knappene det ene objektet spilleren holder. |
| `QuickMenuToggleLeft` | Åpner eller lukker hurtigmenyen. |
| `QuickMenuToggleRight` | Åpner eller lukker hovedmenyen. |
| `Voice` | Virker som taletasten. Spillet videresender både trykket og om knappen holdes inne, slik at den fungerer både med trykk for å snakke og av/på-veksling. |
| `IndependentHeadTurn` | Uavhengig dreining av hodet mens knappen holdes inne. To raske trykk veksler tilstanden. |
| `Zoom` | Zoom mens knappen holdes inne. |
| `Reload` | Laster menyene og HUD-en på nytt. |
| `ToggleNameplates`, `ToggleHUD` | Slår navneskilt eller HUD av eller på. |
| `SwitchMode` | Spillet godtar knappen, men gjeldende spillbuild har ingen funksjon knyttet til den. |
| `ToggleFlightMode` | Slår flymodus av eller på. |
| `Respawn` | Plasserer spilleren på nytt. |
| `ToggleCamera` | Slår det bærbare kameraet av eller på. |
| `ToggleSeated` | Slår sittende spill av eller på. |
| `PanicButton` | Skjuler alle andre spilleres avatarer og fjerner alle propper. Du må kanskje gå inn i instansen på nytt for å få dem tilbake. |
| `QuitGame` | Avslutter spillet. |

### Verdier [#values]

En verdi kan være et flyttall, et heltall eller en numerisk streng. Spillet bruker den bare hvis den avviker fra forrige verdi du sendte.

| Navn | OSCQuery-type | Virkning |
| --- | --- | --- |
| `Emote` | `i` | Spiller av emoten med det angitte nummeret (verdien starter på `-1`, så den første `0` teller også som en endring). |
| `Toggle` | `i` | Angir tilstandsvalget. |
| `GestureLeft`, `GestureRight` | `f` | Angir verdien for håndbevegelsen for den aktuelle hånden på skalaen i [Håndbevegelser](/avatars/hand-gestures/). |

OSCQuery viser alle de 44 inndatanavnene under `/input` som noder med bare skrivetilgang.

## ChatBox [#chatbox]

ChatBox har to adresser. Begge krever at ChatBox er aktivert og at Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, på som standard) er på. Spillere som slår av denne innstillingen, ser heller ikke OSC-meldinger fra andre med mindre de overstyrer innstillingen for den enkelte spilleren.

| Adresse | Argumenter | Virkning |
| --- | --- | --- |
| `/chatbox/input` | `s` med melding, `T`/`F` for sending med en gang, deretter valgfrie `T`/`F` for lydvarsel (standard av), `T`/`F` for visning i ChatBox-boblen (standard på), `T`/`F` for visning i historikkvinduet (standard av) | Når flagget for sending med en gang er usant, åpner spillet tastaturet med ferdig utfylt tekst. Når flagget er sant, sender spillet meldingen med en gang. |
| `/chatbox/typing` | `T`/`F` for skriving, deretter valgfritt `T`/`F` for lydvarsel (standard av) | Viser eller skjuler skriveindikatoren over deg. |

Flaggene må være boolske verdier. Spillet avviser heltall. Hvis en ChatBox-melding har feil antall eller type argumenter, logger spillet en advarsel som begynner med `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` eller `Attempted to set ChatBox typing notify value`. Advarselen angir hvilket argument som er feil, også når detaljert logging er av. Meldingene følger de vanlige ChatBox-grensene på høyst 256 tegn, høyst 1300 byte etter koding (et tegn utenfor ASCII krever opptil 4 byte), og høyst 4 meldinger i løpet av et hvilket som helst tidsrom på 10 sekunder (spillet forkaster overskytende meldinger uten varsel). Spillet fjerner kontrolltegn unntatt linjeskift og tabulatorer, og andre spillere ser OSC-meldinger i en blågrønn boble.

## Et enkelt verktøy [#a-minimal-tool]

Dette Python-eksemplet bruker pakken `python-osc`. Det setter en flyttallsparameter og en boolsk parameter på avataren og sender en ChatBox-melding. `HairColor-r` og `HatOn` står for parametere avataren deklarerer.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Lytt på senderporten for å lese verdiene spillet rapporterer tilbake:

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Testing av oppsettet [#testing-your-setup]

Åpne spilloggen ([Spillogger](/logs/) beskriver hvor den ligger) og se etter disse linjene.

| Logglinje | Betydning |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | Serveren starter med disse portene og dette tjenestenavnet. |
| `OSC Server started successfully` | Serveren lytter. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Et annet program bruker porten. Lukk programmet eller bruk `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery fant en app som nå mottar de utgående meldingene dine. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery fant en annen ChilloutVR-klient og sender ingenting til den. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Bare med detaljert logging. Spillet godtok meldingen. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Bare med detaljert logging. Feil adresse, antall argumenter eller argumenttype. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Bare med detaljert logging. Spillet rapporterte en verdi. |

Når spillet godtar en melding om skriving til en parameter som avataren ikke deklarerer, vises logglinjen `[Receiving] Found handler`, uten at noe skjer etterpå. Hvis en godtatt skriving til en deklarert parameter ikke etterfølges av en `[Sending]`-linje for samme parameter, er parameteren skrivebeskyttet (en kjerneparameter eller styrt av en animasjonskurve), eller verdien er uendret. Bruk en ekstra klient for å se hvordan avataren ser ut for andre spillere. En ekstra klient på samme PC trenger sitt eget `--osc-listener-port=`, fordi den første bruker port 9000. Med standardprefikset for tjenestenavnet mottar den heller ikke OSC-meldinger fra den første klienten via OSCQuery.
