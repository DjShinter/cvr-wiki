---
title: "OSC och OSCQuery"
description: "Alla OSC-adresser för mottagning och sändning i ChilloutVR: avatarparametrar, avatarbyten, insignaler, ChatBox, ansiktsspårning, portar och OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR har en liten OSC-server som låter program på samma dator styra avatarens parametrar, byta avatar, flytta spelaren och skriva i ChatBox. Spelet rapporterar samtidigt avatarens parametervärden tillbaka till programmen. Gränssnittet är relevant vid arbete med avatarer för OSC-verktyg, exempelvis ansiktsspårning, pulsmätning, musikvisualisering och styrprogram, samt vid utveckling av sådana verktyg. Parameternamnen och ansiktsblobben beskrivs närmare under [Ansiktsspårning via OSC](/avatars/osc-face-tracking/).

## Aktivering av OSC [#turning-osc-on]

Inställningen Settings > Implementation > OSC > Enable OSC (`ImplementationOSCServerEnabled`) är aktiverad som standard. Servern startas eller stoppas direkt när inställningen ändras, utan omstart av spelet. Startalternativet `--safe-mode` stänger av OSC och sparar det avstängda läget, så inställningen behöver aktiveras på nytt efter en session i felsäkert läge. När detta händer visas meddelandet `OSC has been disabled in the settings, this happens when starting the game in safe mode.` i loggen.

I samma avsnitt finns Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, av som standard). När funktionen är aktiverad visar spelloggen samtliga mottagna och skickade meddelanden, alla meddelanden som ingen del av servern godtog och orsaken till att ett värde avvisades. Aktivera först den här inställningen om ett verktyg verkar sakna effekt. Under [Testning av konfigurationen](#testing-your-setup) finns loggraderna att leta efter.

## Portar, värdadress och startargument [#ports-host-and-launch-arguments]

Spelet lyssnar efter UDP-trafik på alla nätverksgränssnitt och skickar från samma socket, så svaren kommer från lyssningsporten.

| Inställning | Standardvärde | Startargument | Godtagna värden |
| --- | --- | --- | --- |
| Lyssningsport (spelet tar emot) | `9000` | `--osc-listener-port=<port>` | `1` till `65535` |
| Mottagaradress (spelet skickar) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | En IP-adress eller ett värdnamn som slås upp en gång vid start (den första adressen används) |
| Mottagarport | `9001` | `--osc-sender-port=<port>` | `1` till `65535` |
| Prefix för OSCQuery-tjänstens namn | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Valfri text som inte är tom |

Ogiltiga värden och värden utanför det tillåtna intervallet loggas och ignoreras, så standardvärdet behålls. Om port 9000 redan används av ett annat program kan servern inte starta. Loggen anger då att en annan port behöver väljas med `--osc-listener-port=`. Startargument anges i Steam under spelets Properties > General > Launch Options, exempelvis `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

När OSC-servern startar sätter spelet också igång en OSCQuery-tjänst. Tjänstens namn består av prefixet följt av ett bindestreck och sex slumpmässiga hexadecimala siffror, exempelvis `ChilloutVR-GameClient-3FA91C`, och ändras vid varje serverstart. `--osc-query-prefix=` ersätter enbart prefixet. Det slumpmässiga suffixet läggs alltid till. Ett annat prefix kan hjälpa OSC-appar som letar efter ett visst tjänstenamn och inte känner igen ChilloutVR.

Spelet annonserar två tjänster via mDNS, `_oscjson._tcp` (HTTP-servern) och `_osc._udp` (OSC-lyssningsporten), båda på `127.0.0.1`. Tjänsteupptäckten är alltså avsedd för appar på samma dator. Vid start väljs en ledig TCP-port för HTTP som skrivs ut i loggen på raden som börjar med `Starting OSCQuery Server on`.

| HTTP-begäran | Svar |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (lyssningsporten), `OSC_TRANSPORT` (`UDP`) och de tillägg som stöds (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Hela adressträdet med noderna `avatar`, `input` och `chatbox` |
| `GET /avatar` och valfri underordnad nod | Den efterfrågade noden, exempelvis `/avatar/parameters/<name>` eller `/avatar/eyeheight` |
| `GET /input` och `/input/<name>` | Noden för insignaler eller en enskild insignal |

Varje nod har `FULL_PATH`, `ACCESS` (`0` ingen åtkomst, `1` bara läsning, `2` bara skrivning, `3` läsning och skrivning), `TYPE` (`f`, `i`, `T` eller `s`), `VALUE` och ibland `DESCRIPTION` och `RANGE`. Avatarnoden byggs om vid varje avatarinläsning, så `VALUE` innehåller de aktuella parametervärdena och `ACCESS` är `1` för parametrar som spelet inte tillåter skrivning till. `/avatar/profile/change` listar den aktuella avatarens profilnamn i `RANGE`.

Spelet letar också efter andra appar som annonserar `_oscjson._tcp`. För varje app läser spelet `?HOST_INFO` och hela adressträdet. Därefter skickas varje utgående meddelande till den vanliga mottagaradressen samt till appens `OSC_IP` och `OSC_PORT`. Meddelanden under `/avatar` skickas bara till appar med en `avatar`-nod i trädet. När appen försvinner från mDNS slutar spelet skicka meddelanden till den.

Tjänster med namn som börjar med `ChilloutVR-GameClient` (oavsett skiftläge) hoppas över eftersom de tillhör andra ChilloutVR-klienter, exempelvis en andra klient på samma dator. Spelet skickar inga meddelanden till dem och loggar `Ignoring the service <name> because it's another ChilloutVR client`. En klient som startats med ett annat `--osc-query-prefix=` matchar inte den kontrollen och behandlas som andra appar.

## Värdetyper [#value-types]

| OSC-typ | Typtagg | Användning i spelet |
| --- | --- | --- |
| 32-bitars flyttal | `f` | Flyttalsparametrar, axlar, ögonhöjd |
| 32-bitars heltal | `i` | Heltalsparametrar, emote- och växlingsvärden |
| Booleskt värde | `T` eller `F` | Booleska parametrar, knappar, ChatBox-flaggor |
| Sträng | `s` | Avatar-ID, profilnamn, ChatBox-text, avatarnamn |
| Blob | `b` | Ansiktsblobben |
| Inget argument | | `/avatar/parameters/<name>` utan argument skriver `1` |

OSC-paket godtas och packas upp till enskilda meddelanden. Adressprefix som `/avatar/parameters/` och `/input/` matchas oberoende av skiftläge. Spelet tillämpar mottagna meddelanden en gång per bildruta, en typ i taget. Meddelanden av samma typ (exempelvis skrivningar av flyttalsparametrar) tillämpas i den ordning de kom in, men varje typ behandlas som en egen grupp. Det går därför inte att förlita sig på ordningen mellan en skrivning av ett heltal och ett flyttal under samma bildruta. Om fler än 8192 parametermeddelanden av samma typ (1024 meddelanden av samma typ av insignal) kommer in under en bildruta kasseras de överskjutande meddelandena. Endast de första 128 flyttalen under varje bildruta skickas även vidare till ansiktsspårningen.

## Avataradresser [#avatar-addresses]

Dessa adresser påverkar endast den lokala spelarens egen avatar.

### Inkommande meddelanden [#received]

| Adress | Argument | Effekt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | ett `f`, `i` eller `T`/`F`, eller inget argument | Skriver till parametern `<name>`, se nedan. |
| `/avatar/change` | `s` med avatar-ID (ett GUID) | Byter till den angivna avataren och loggar `Received OSC command to change avatar to <id>. Changing...`. Ignoreras i 3 sekunder efter det senaste avatarbytet via OSC (loggen varnar för att väntetiden inte löpt ut) och om texten inte är ett GUID. |
| `/avatar/profile/change` | `s` med profilnamn | Läser in den angivna profilen för Advanced Avatar Settings. `default` läser in standardvärdena. Ett okänt namn ignoreras och loggen listar profilnamnen för den aktuella avataren. |
| `/avatar/eyeheight` | `f` i meter | Anger spelarens ögonhöjd, se [Skalning](#scaling). |

### Utgående meddelanden [#sent]

| Adress | Typ | Tidpunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` eller `T`/`F`, enligt parameterns typ | Varje gång parametern får ett nytt värde, se nedan. |
| `/avatar/change` | `s` | När en avatar har lästs in och när den aktiva modulen för ögon- eller munspårning ändras. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Direkt efter varje `/avatar/change`. |
| `/avatar/profile/change` | `s` | Vid avatarinläsning och varje profilbyte. Om ingen profil är aktiv skickas `default`. |
| `/avatar/eyeheight` | `f` | Vid avatarinläsning och när spelarens ögonhöjd ändras. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Vid avatarinläsning och när spelaren lämnar en värld. De rapporterar alltid `0.2` respektive `5`, intervallet för reglaget i spelet, eftersom världar inte kan ange egna intervall i den aktuella spelbuilden. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Samma tidpunkter som ovan. Alltid `true` i den aktuella spelbuilden. |

### Adresser för enbart OSCQuery [#oscquery-only]

`/avatar/name` är en skrivskyddad sträng med namnet på den aktuella avataren. Spelet skickar aldrig värdet som meddelande. Det läses via OSCQuery, som uppdaterar det när avatarnoden byggs om. Även `/avatar/avatarfullfacetracking` går att läsa där.

### Parametrar [#parameters]

Texten efter `/avatar/parameters/` är Animator-parameterns exakta namn, inklusive eventuella snedstreck (`/avatar/parameters/v2/JawOpen` avser en parameter med namnet `v2/JawOpen`) och skiftläge. Spelet söker efter namnet i avatarens Animator. Om avataren saknar parametern kasseras meddelandet utan fel, även om utförlig loggning är aktiverad. Ett flyttal skickas ändå vidare till modulerna för ansiktsspårning. Därför fungerar ansiktsspårning via OSC även på avatarer som inte deklarerar alla uttryck (se [Ansiktsspårning via OSC](/avatars/osc-face-tracking/)). Meddelanden med fler än ett argument eller med ett strängargument avvisas.

Värdet konverteras till den typ som deklarerats för parametern.

| Parametertyp | Värde som OSC skriver |
| --- | --- |
| Float | Talet används oförändrat. `T` blir `1` och `F` blir `0` |
| Int | Talet avrundas till närmaste heltal |
| Bool | `true` när värdet är minst `0.5` |
| Trigger | Utlöses när värdet är minst `0.5`, återställs annars |

Vid skrivning via OSC används samma funktion för parameterskrivning som i menyn för Advanced Avatar Settings, vilket gör att menyerna också uppdateras (se [Skrivning till parametrar](/avatars/parameter-setters/)). Parametern avgör om ändringen når andra spelare, oavsett om OSC används.

| Parameter | Skrivning via OSC | Syns för andra spelare |
| --- | --- | --- |
| Vanligt namn på en avatar med Advanced Avatar Settings aktiverat, inom synkbudgeten | tillämpas | ja |
| Namn som börjar med `#` | tillämpas | nej, bara lokalt |
| Trigger | tillämpas | nej, utlösarparametrar synkroniseras aldrig |
| Parametern överskrider synkbudgeten eller avataren har Advanced Avatar Settings avstängt | tillämpas | nej |
| En av kärnparametrarna (`GestureLeft`, `Grounded` och så vidare) eller en parameter som styrs av en animationskurva | ignoreras | |

Tabellen följer reglerna under [Animator-parametrar](/avatars/animator-parameters/) och [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/). Värden som skrivs via OSC sparas aldrig automatiskt i en profil. När en profil sparas lagras de värden som menyposterna då har.

Spelet rapporterar deklarerade parametrar varje gång deras värden faktiskt ändras via spelets egen funktion för parameterskrivning. Det gäller kärnparametrar som `GestureLeft` och `MovementY`, menyändringar, Animator-drivare, parameterströmmar, utlösarparametrar, Lua och inkommande OSC-skrivningar som skickas tillbaka. Skrivningar som bara upprepar föregående värde rapporteras inte. Detsamma gäller skrivningar direkt till Unitys `Animator`. Varje parameter skickas endast när värdet skiljer sig från det senast skickade. Vid avatarbyte rensas minnet av de tidigare värdena så att den nya avataren rapporterar varje värde på nytt när det skrivs.

## Skalning [#scaling]

`/avatar/eyeheight` begär en viss ögonhöjd i meter. Om talet inte är ändligt ignoreras det, annars begränsas det till intervallet `0.01` till `10000` meter. Intervallet är bredare än de `0.2` till `5` meter som reglaget i spelet tillåter och som `/avatar/eyeheightmin` och `/avatar/eyeheightmax` rapporterar. Världar kan inte begränsa något av intervallen ytterligare i den aktuella spelbuilden (se [Intervall](/avatars/scaling-and-culling/#range)). Under [Skalning och synlighetsgallring](/avatars/scaling-and-culling/) beskrivs hur ögonhöjden räknas om till avatarens skala.

## Ansiktsspårning [#face-tracking]

`/tracking/face/v1` tar en blob på exakt 102 byte som enda argument, en byte per uttryck i Unified Expressions. Andra format ignoreras och endast den senaste blobben under varje bildruta används. OSC-modulerna för ögon- och munspårning läser den. Flyttal för ansiktsspårning kan även tas emot via `/avatar/parameters/`.

Spelet skickar `/avatar/avatarfullfacetracking` som `true` när den aktuella avataren har en [CVR Face Tracking](/cck/components/cvr-face-tracking)-komponent, ingen av dess synkroniserade parametrar har ett namn som börjar med `v2/` (eller innehåller `/v2/`) och en OSC-modul för ögon- eller munspårning körs. Ett sändande program kan läsa flaggan för att välja mellan blobben och enskilda parametrar. Byteordningen i blobben, parameternamnen och de extra poster med `v2/` som OSCQuery listar beskrivs under [Ansiktsspårning via OSC](/avatars/osc-face-tracking/).

## Adresser för insignaler [#input-addresses]

`/input/<name>` skickar värden till en källa för insignaler som fungerar parallellt med tangentbordet och handkontrollerna. Namn matchas oberoende av skiftläge. Varje värde behålls tills ett nytt skickas, så en knapp förblir nedtryckt tills `F` eller `0` skickas.

### Axlar [#axes]

En axel tar ett flyttal, ett heltal eller en numerisk sträng. Värdet begränsas till intervallet `-1` till `1`.

| Namn | Effekt |
| --- | --- |
| `Horizontal` | Förflyttning åt vänster (negativt) och höger (positivt). |
| `Vertical` | Förflyttning bakåt (negativt) och framåt (positivt). Styr även insignalerna för gas och broms. |
| `LookHorizontal` | Vrider spelaren åt vänster och höger. Endast i skrivbordsläge. |
| `LookVertical` | Riktar blicken nedåt och uppåt. Endast i skrivbordsläge. Skalas efter spelarens muskänslighet. |
| `MoveHoldFB` | Rullningsvärde som för hållna objekt längre bort eller närmare. |
| `GripLeftValue`, `GripRightValue` | Analogt grepp, begränsas ytterligare till intervallet `0` till `1`. |

### Knappar [#buttons]

En knapp tar `T`/`F`, heltalet `0` eller `1`, flyttalet `0` eller `1` eller strängarna `0`, `1`, `true` eller `false`. Alla andra värden avvisas. De flesta knappar reagerar vid nedtryckning (när tillståndet växlar från av till på).

| Namn | Effekt |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Förflyttning medan knappen hålls nedtryckt, adderas till axlarnas värden. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Vrider spelaren medan knappen hålls nedtryckt. Endast i skrivbordsläge. |
| `Jump` | Spelaren hoppar medan knappen hålls nedtryckt. Spelaren stiger även i flygläge. |
| `Run` | Spelaren springer medan knappen hålls nedtryckt. |
| `Crouch`, `Prone` | Växlar hukande respektive liggande läge vid knapptryckning. I flygläge sjunker även spelaren medan `Crouch` hålls nedtryckt. |
| `UseLeft`, `UseRight` | Interagerar (avtryckaren) med respektive hand. |
| `GrabLeft`, `GrabRight` | Greppar med respektive hand. `GrabLeft` fungerar bara i VR. |
| `DropLeft`, `DropRight` | Tvingar spelaren att släppa det gripbara objekt som hålls. I skrivbordsläge släpper båda knapparna samma objekt. |
| `QuickMenuToggleLeft` | Öppnar eller stänger snabbmenyn. |
| `QuickMenuToggleRight` | Öppnar eller stänger huvudmenyn. |
| `Voice` | Fungerar som röstknappen. Både knapptryckningen och det nedtryckta tillståndet skickas vidare, så både tryck för att tala och av/på-växling fungerar. |
| `IndependentHeadTurn` | Fristående huvudvridning medan knappen hålls nedtryckt. Två snabba tryck växlar läget. |
| `Zoom` | Zoomar medan knappen hålls nedtryckt. |
| `Reload` | Läser in menyerna och HUD på nytt. |
| `ToggleNameplates`, `ToggleHUD` | Visar eller döljer namnskyltar respektive HUD. |
| `SwitchMode` | Godtas, men ingen funktion i den aktuella spelbuilden reagerar på knappen. |
| `ToggleFlightMode` | Växlar flygläget. |
| `Respawn` | Spelaren spawnar igen. |
| `ToggleCamera` | Slår på eller av den portabla kameran. |
| `ToggleSeated` | Växlar sittande spelläge. |
| `PanicButton` | Döljer alla andra spelares avatarer och tar bort alla props. En ny anslutning kan behövas för att få tillbaka dem. |
| `QuitGame` | Avslutar spelet. |

### Värdebaserade insignaler [#values]

En värdebaserad insignal tar ett flyttal, ett heltal eller en numerisk sträng och tillämpas endast när värdet skiljer sig från föregående skickade värde.

| Namn | OSCQuery-typ | Effekt |
| --- | --- | --- |
| `Emote` | `i` | Spelar upp en emote med angivet nummer (startvärdet är `-1`, så även det första värdet `0` räknas som en ändring). |
| `Toggle` | `i` | Ställer in växlingsläget. |
| `GestureLeft`, `GestureRight` | `f` | Ställer in respektive hands gestvärde enligt skalan som beskrivs under [Handgester](/avatars/hand-gestures/). |

Alla 44 insignalsnamn listas under `/input` i OSCQuery som noder med enbart skrivåtkomst.

## ChatBox [#chatbox]

ChatBox har två adresser. Båda kräver att ChatBox är aktiverat och att Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, på som standard) är aktiverat. Spelare som stänger av inställningen ser inte heller OSC-meddelanden från andra, såvida de inte gör ett undantag för respektive användare.

| Adress | Argument | Effekt |
| --- | --- | --- |
| `/chatbox/input` | `s` med meddelandet, `T`/`F` för att skicka direkt, sedan valfria `T`/`F` för ljudavisering (av som standard), `T`/`F` för visning i ChatBox-bubblan (på som standard), `T`/`F` för visning i historikfönstret (av som standard) | När flaggan för att skicka direkt är falsk öppnas spelarens tangentbord med texten ifylld. När flaggan är sann skickas meddelandet direkt. |
| `/chatbox/typing` | `T`/`F` för skrivstatus, sedan valfri `T`/`F` för ljudavisering (av som standard) | Visar eller döljer skrivindikatorn ovanför spelaren. |

Flaggorna måste vara booleska värden. Heltal avvisas. Ett ChatBox-meddelande med fel antal argument eller fel argumenttyp ger en varning i loggen som börjar med `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` eller `Attempted to set ChatBox typing notify value` och anger vilket argument som är fel, även när utförlig loggning är avstängd. Meddelanden som skickas på detta sätt följer de vanliga gränserna för ChatBox: högst 256 tecken, högst 1300 byte efter kodning (ett tecken utanför ASCII kan ta upp till 4 byte) och högst 4 meddelanden under varje period på 10 sekunder (överskjutande meddelanden kasseras utan avisering). Andra styrtecken än radbrytningar och tabbar tas bort, och andra spelare ser OSC-meddelanden i en turkos bubbla.

## Ett enkelt verktyg [#a-minimal-tool]

Det här Python-exemplet använder paketet `python-osc`. Det ställer in ett flyttal och en boolesk parameter på avataren och skickar ett ChatBox-meddelande. `HairColor-r` och `HatOn` står för parametrar som avataren har deklarerat.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

För att läsa de värden som spelet rapporterar tillbaka behöver verktyget lyssna på spelets sändningsport.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Testning av konfigurationen [#testing-your-setup]

Öppna spelloggen (se [Spelloggar](/logs/) för filens plats) och leta efter följande rader.

| Loggrad | Betydelse |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (så står det i loggen) | Servern startar med dessa portar och detta tjänstenamn. |
| `OSC Server started successfully` | Servern lyssnar efter meddelanden. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Ett annat program använder porten. Stäng programmet eller använd `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery hittade en app som nu tar emot spelets utgående meddelanden. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery hittade en annan ChilloutVR-klient och skickar inga meddelanden till den. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Endast vid utförlig loggning. Meddelandet godtogs. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Endast vid utförlig loggning. Fel adress, fel antal argument eller fel argumenttyp. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Endast vid utförlig loggning. Spelet rapporterade ett värde. |

En parameterskrivning som spelet godtar men där parametern saknas på avataren ger ändå raden `[Receiving] Found handler`, och sedan händer inget mer. Om en godtagen skrivning till en deklarerad parameter inte följs av en rad med `[Sending]` för samma parameter är parametern skrivskyddad (en kärnparameter eller en parameter som styrs av en animationskurva) eller så ändrades inte värdet. Kontrollera vad andra spelare ser genom att betrakta avataren från en andra klient. En andra klient på samma dator behöver ett eget `--osc-listener-port=` eftersom den första använder port 9000. Med standardprefixet för tjänstenamnet tar den inte emot den första klientens OSC-meddelanden via OSCQuery.
