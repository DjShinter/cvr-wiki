---
title: "OSC en OSCQuery"
description: "Alle OSC-adressen voor ontvangst en verzending in ChilloutVR: avatarparameters, avatarwissels, invoer, ChatBox, gezichtstracking, poorten en OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

Via de OSC-server van ChilloutVR kunnen programma's op dezelfde computer avatarparameters instellen, van avatar wisselen, de speler bewegen en tekst in de ChatBox invoeren. Het spel stuurt de parameterwaarden van de avatar terug. Deze interface is van belang bij het maken van avatars voor OSC-tools (gezichtstracking, hartslagmeting, muziekvisualisaties, controllerapps) en bij het ontwikkelen van zulke tools. De pagina [Gezichtstracking via OSC](/avatars/osc-face-tracking/) behandelt de parameternamen en de blob voor gezichtstracking in detail.

## Activering van OSC [#turning-osc-on]

De schakelaar Settings > Implementation > OSC > Enable OSC (instelling `ImplementationOSCServerEnabled`) staat standaard aan. Omschakelen start of stopt de server direct, zonder het spel opnieuw te starten. Met `--safe-mode` zet het spel de instelling uit en slaat die zo op. Zet OSC na een sessie in de veilige modus weer aan. In dat geval staat in het logbestand `OSC has been disabled in the settings, this happens when starting the game in safe mode.`

In dezelfde sectie staat Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, standaard uit). Hiermee registreert het spel alle ontvangen en verzonden berichten, alle berichten die geen enkel onderdeel van de server accepteert en de reden waarom een waarde is afgewezen. Schakel deze optie als eerste in wanneer een tool geen effect lijkt te hebben. Zie [Configuratie testen](#testing-your-setup) voor de relevante logregels.

## Poorten, host en startopties [#ports-host-and-launch-arguments]

Het spel luistert op alle netwerkinterfaces naar UDP en verzendt via dezelfde socket, zodat antwoorden vanaf de luisterpoort komen.

| Onderdeel | Standaard | Startoptie | Toegestane waarden |
| --- | --- | --- | --- |
| Luisterpoort (ontvangst door het spel) | `9000` | `--osc-listener-port=<port>` | `1` tot `65535` |
| Verzendadres (verzending door het spel) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Een IP-adres of een hostnaam die het spel bij de start eenmaal opzoekt (het eerste adres wordt gebruikt) |
| Verzendpoort | `9001` | `--osc-sender-port=<port>` | `1` tot `65535` |
| Voorvoegsel van de OSCQuery-servicenaam | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Elke niet-lege tekst |

Bij een ongeldige waarde of een waarde buiten het bereik vermeldt het spel dit in het logbestand, negeert het de waarde en behoudt het de standaardwaarde. Als een ander programma poort 9000 al gebruikt, start de server niet en vermeldt het logbestand dat met `--osc-listener-port=` een andere poort moet worden gekozen. Voeg startopties in Steam toe onder Eigenschappen > Algemeen > Startopties van het spel, bijvoorbeeld `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Samen met de server start het spel een OSCQuery-service. De naam bestaat uit het voorvoegsel, een koppelteken en zes willekeurige hexadecimale cijfers, bijvoorbeeld `ChilloutVR-GameClient-3FA91C`. Bij elke start van de server verandert de naam. `--osc-query-prefix=` vervangt alleen het voorvoegsel. Het willekeurige achtervoegsel wordt altijd toegevoegd. Een aangepast voorvoegsel helpt bij OSC-apps die naar een specifieke servicenaam zoeken en ChilloutVR niet herkennen.

Het spel kondigt via mDNS twee services aan, `_oscjson._tcp` (de HTTP-server) en `_osc._udp` (de OSC-luisterpoort), beide op `127.0.0.1`. Het ontdekken van services is dus bedoeld voor apps op dezelfde computer. Het spel kiest bij het starten een vrije TCP-poort voor HTTP en schrijft die naar het logbestand op de regel die begint met `Starting OSCQuery Server on`.

| HTTP-verzoek | Antwoord |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (de luisterpoort), `OSC_TRANSPORT` (`UDP`) en de ondersteunde uitbreidingen (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | De volledige adresboom, met de knooppunten `avatar`, `input` en `chatbox` |
| `GET /avatar` en elk onderliggend knooppunt | Het betreffende knooppunt, bijvoorbeeld `/avatar/parameters/<name>` of `/avatar/eyeheight` |
| `GET /input` en `/input/<name>` | Het invoerknooppunt of één invoer |

Elk knooppunt heeft `FULL_PATH`, `ACCESS` (`0` geen toegang, `1` alleen lezen, `2` alleen schrijven, `3` lezen en schrijven), `TYPE` (`f`, `i`, `T` of `s`), `VALUE` en soms `DESCRIPTION` en `RANGE`. Het spel bouwt het avatarknooppunt telkens opnieuw op wanneer een avatar wordt geladen. `VALUE` bevat daardoor de actuele parameterwaarden en `ACCESS` is `1` voor parameters die het spel niet laat wijzigen. `/avatar/profile/change` vermeldt in `RANGE` de profielnamen van de huidige avatar.

Het spel zoekt ook naar andere apps die `_oscjson._tcp` aankondigen. Per app leest het `?HOST_INFO` en de volledige adresboom uit. Vervolgens verzendt het elk uitgaand bericht naar `OSC_IP` en `OSC_PORT` van die app, naast het gebruikelijke verzendadres. Berichten onder `/avatar` gaan alleen naar apps met een knooppunt `avatar` in de boom. Zodra de app niet meer via mDNS wordt aangekondigd, stopt de verzending naar die app.

Het spel slaat services over waarvan de naam begint met `ChilloutVR-GameClient`, ongeacht het hoofdlettergebruik. Het gaat daarbij om andere ChilloutVR-clients, bijvoorbeeld een tweede client op dezelfde computer. Het spel stuurt er geen berichten naartoe en schrijft `Ignoring the service <name> because it's another ChilloutVR client` naar het logbestand. Een client die met een ander `--osc-query-prefix=` is gestart, valt buiten die controle en wordt als elke andere app behandeld.

## Waardetypen [#value-types]

| OSC-type | Tag | Gebruik in het spel |
| --- | --- | --- |
| 32-bits float | `f` | Floatparameters, assen en ooghoogte |
| 32-bits int | `i` | Intparameters, waarden voor emotes en schakelstanden |
| Boolean | `T` of `F` | Boolparameters, knoppen en ChatBox-vlaggen |
| Tekenreeks | `s` | Avatar-ID, profielnaam, ChatBox-tekst en avatarnaam |
| Blob | `b` | Blob voor gezichtstracking |
| Geen argument | | `/avatar/parameters/<name>` schrijft zonder argument `1` |

Het spel accepteert bundels en haalt de afzonderlijke berichten eruit. Bij adresvoorvoegsels zoals `/avatar/parameters/` en `/input/` maakt hoofdlettergebruik geen verschil. Het spel verwerkt ontvangen berichten eenmaal per frame, per type. Berichten van hetzelfde type (bijvoorbeeld schrijfacties naar floatparameters) worden in volgorde van ontvangst toegepast. Elk type wordt echter als afzonderlijke groep verwerkt. De volgorde tussen een schrijfopdracht met een int en een schrijfopdracht met een float in hetzelfde frame is dus niet gegarandeerd. Als binnen één frame meer dan 8192 parameterberichten van hetzelfde type (of 1024 berichten van hetzelfde invoertype) binnenkomen, verwerpt het spel de extra berichten. Alleen de eerste 128 floats van een frame gaan ook naar de gezichtstracking.

## Avataradressen [#avatar-addresses]

Deze adressen hebben uitsluitend effect op de lokale avatar.

### Ontvangen berichten [#received]

| Adres | Argumenten | Effect |
| --- | --- | --- |
| `/avatar/parameters/<name>` | één `f`, `i` of `T`/`F`, of geen | Stelt de parameter `<name>` in, zoals hieronder beschreven. |
| `/avatar/change` | `s` met een avatar-ID (een GUID) | Wisselt naar die avatar en schrijft `Received OSC command to change avatar to <id>. Changing...` naar het logbestand. Het spel negeert het bericht gedurende 3 seconden na de laatste OSC-avatarwisseling (het logbestand vermeldt dat de wachttijd nog niet is verstreken) en als de tekst geen GUID is. |
| `/avatar/profile/change` | `s` met een profielnaam | Laadt het betreffende profiel voor Advanced Avatar Settings. `default` laadt de standaardwaarden. Het spel negeert een onbekende naam en vermeldt de profielnamen van de huidige avatar in het logbestand. |
| `/avatar/eyeheight` | `f` in meters | Stelt de ooghoogte in, zie [Schaling](#scaling). |

### Verzonden berichten [#sent]

| Adres | Type | Moment |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` of `T`/`F`, afhankelijk van de parameter | Wanneer de parameter een nieuwe waarde krijgt, zoals hieronder beschreven. |
| `/avatar/change` | `s` | Zodra een avatar klaar is met laden en wanneer de actieve module voor oog- of mondtracking verandert. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Direct na elke `/avatar/change`. |
| `/avatar/profile/change` | `s` | Bij het laden van een avatar en bij elke profielwijziging. `default` als er geen profiel actief is. |
| `/avatar/eyeheight` | `f` | Bij het laden van een avatar en bij wijziging van de ooghoogte. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Bij het laden van een avatar en bij het verlaten van een wereld. De adressen geven altijd `0.2` en `5` terug, het bereik van de schuifregelaar in het spel, omdat werelden in de huidige build geen eigen bereik kunnen instellen. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Op dezelfde momenten als hierboven. In de huidige build altijd `true`. |

### Alleen via OSCQuery [#oscquery-only]

`/avatar/name` is een alleen-lezen tekenreeks met de naam van de huidige avatar. Het spel verstuurt die naam nooit als bericht. Lees de naam uit via OSCQuery, dat de waarde ververst als het avatarknooppunt opnieuw wordt opgebouwd. `/avatar/avatarfullfacetracking` kan daar ook worden uitgelezen.

### Parameters [#parameters]

De tekst na `/avatar/parameters/` is de exacte naam van de Animator-parameter, inclusief eventuele schuine strepen (`/avatar/parameters/v2/JawOpen` verwijst naar een parameter met de naam `v2/JawOpen`) en hoofdlettergebruik. Het spel zoekt de naam op in de Animator van de lokale avatar. Als de avatar de parameter niet declareert, verwerpt het spel het bericht zonder foutmelding, ook bij uitgebreide logregistratie. Een float gaat in dat geval nog wel naar de modules voor gezichtstracking. Zo werkt gezichtstracking via OSC ook op avatars die niet elke expressie declareren (zie [Gezichtstracking via OSC](/avatars/osc-face-tracking/)). Het spel wijst berichten met meer dan één argument of met een tekenreeks als argument af.

Het spel zet de waarde om naar het gedeclareerde parametertype.

| Parametertype | Waarde die OSC schrijft |
| --- | --- |
| Float | Het getal ongewijzigd. `T` wordt `1` en `F` wordt `0` |
| Int | Het getal afgerond op het dichtstbijzijnde gehele getal |
| Bool | `true` vanaf `0.5` |
| Trigger | Gaat af vanaf `0.5` en wordt anders teruggezet |

Een schrijfactie via OSC stelt de parameter in via dezelfde route als het menu voor Advanced Avatar Settings, zodat de menu's ook worden bijgewerkt (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/)). Of de wijziging andere spelers bereikt, hangt af van de parameter zelf en staat los van OSC.

| Parameter | Schrijfactie via OSC | Zichtbaar voor andere spelers |
| --- | --- | --- |
| Gewone naam op een avatar met Advanced Avatar Settings ingeschakeld, binnen het synchronisatiebudget | toegepast | ja |
| Naam begint met `#` | toegepast | nee, alleen lokaal |
| Trigger | toegepast | nee, triggers worden nooit gesynchroniseerd |
| Buiten het synchronisatiebudget of Advanced Avatar Settings uitgeschakeld op de avatar | toegepast | nee |
| Kernparameter (zoals `GestureLeft` of `Grounded`) of parameter die door een animatiecurve wordt aangestuurd | genegeerd | |

De tabel volgt [Animator-parameters](/avatars/animator-parameters/) en [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/). Via OSC ingestelde waarden worden nooit uit zichzelf in een profiel opgeslagen. Bij het opslaan van een profiel worden de actuele waarden van de menu-items vastgelegd.

Het spel meldt een gedeclareerde parameter zodra de waarde daadwerkelijk verandert via de eigen schrijfroute van het spel. Dat geldt voor kernparameters zoals `GestureLeft` of `MovementY`, menuwijzigingen, Animator-drivers, parameterstreams, triggers, Lua en de eigen schrijfacties via OSC die het spel terugstuurt. Het spel meldt geen schrijfacties die alleen de vorige waarde herhalen, en evenmin wijzigingen die rechtstreeks in de Unity-`Animator` worden ingesteld. Elke parameter wordt alleen verzonden als de waarde afwijkt van de laatst verzonden waarde. Bij een avatarwisseling wist het spel de opgeslagen vorige waarden, zodat de nieuwe avatar elke waarde opnieuw meldt zodra die wordt ingesteld.

## Schaling [#scaling]

`/avatar/eyeheight` vraagt een ooghoogte in meters aan. Het spel negeert een niet-eindig getal en begrenst de hoogte anders tot het bereik van `0.01` tot `10000` meter. Dat is ruimer dan de `0.2` tot `5` meter die de schuifregelaar in het spel toestaat, de waarden die `/avatar/eyeheightmin` en `/avatar/eyeheightmax` teruggeven. Werelden kunnen in de huidige build geen van beide bereiken beperken (zie [Bereik](/avatars/scaling-and-culling/#range)). [Schaling en culling](/avatars/scaling-and-culling/) legt uit hoe de hoogte wordt omgezet naar de schaal van de avatar.

## Gezichtstracking [#face-tracking]

`/tracking/face/v1` accepteert één blobargument van exact 102 bytes, één byte per expressie uit Unified Expressions. Het spel negeert alle andere invoer en gebruikt alleen de nieuwste blob per frame. De OSC-modules voor oog- en mondtracking lezen de blob uit. Floats voor gezichtstracking kunnen ook via `/avatar/parameters/` binnenkomen.

Het spel verzendt `/avatar/avatarfullfacetracking` als `true` wanneer de huidige avatar een component [CVR Face Tracking](/cck/components/cvr-face-tracking) heeft, geen van de gesynchroniseerde parameters het voorvoegsel `v2/` heeft (of `/v2/` bevat) en er een OSC-module voor oog- of mondtracking draait. Een verzendende app kan die vlag uitlezen om te kiezen tussen de blob en afzonderlijke parameters. De bytevolgorde van de blob, de parameternamen en de extra vermeldingen met `v2/` in OSCQuery staan op [Gezichtstracking via OSC](/avatars/osc-face-tracking/).

## Invoeradressen [#input-addresses]

`/input/<name>` stuurt een invoerbron aan die naast het toetsenbord en de controllers werkt. Bij de namen maakt hoofdlettergebruik geen verschil. Elke waarde blijft gelden tot er een nieuwe binnenkomt. Een knop blijft dus ingedrukt totdat `F` of `0` binnenkomt.

### Assen [#axes]

Een as accepteert een float, int of numerieke tekenreeks. Het spel begrenst de waarde tot het bereik van `-1` tot `1`.

| Naam | Effect |
| --- | --- |
| `Horizontal` | Naar links (negatief) of rechts (positief) bewegen. |
| `Vertical` | Achteruit (negatief) of vooruit (positief) bewegen. Stuurt ook de invoer voor versnellen en remmen aan. |
| `LookHorizontal` | Naar links en rechts draaien. Alleen in desktopmodus. |
| `LookVertical` | Omlaag en omhoog kijken. Alleen in desktopmodus. De muisgevoeligheid bepaalt de schaling van de waarde. |
| `MoveHoldFB` | Scrollwaarde om vastgehouden objecten weg te duwen of dichterbij te trekken. |
| `GripLeftValue`, `GripRightValue` | Analoge greepinvoer, verder begrensd tot `0` tot `1`. |

### Knoppen [#buttons]

Een knop accepteert `T`/`F`, een int `0` of `1`, een float `0` of `1`, of de tekenreeksen `0`, `1`, `true` of `false`. Het spel wijst andere waarden af. De meeste knoppen reageren bij het indrukken, dus op de overgang van uit naar aan.

| Naam | Effect |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Bewegen zolang de knop ingedrukt is. De waarde wordt bij de assen opgeteld. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Draaien zolang de knop ingedrukt is. Alleen in desktopmodus. |
| `Jump` | Springen zolang de knop ingedrukt is, of stijgen in vliegmodus. |
| `Run` | Sprinten zolang de knop ingedrukt is. |
| `Crouch`, `Prone` | Bij het indrukken hurken of platliggen aan- of uitzetten. Met `Crouch` daalt de speler in vliegmodus zolang de knop ingedrukt is. |
| `UseLeft`, `UseRight` | Interactie uitvoeren met de betreffende hand (trekker). |
| `GrabLeft`, `GrabRight` | Grijpen met de betreffende hand. `GrabLeft` werkt alleen in VR. |
| `DropLeft`, `DropRight` | Het vastgehouden pickupobject gedwongen loslaten. In desktopmodus laten beide knoppen hetzelfde vastgehouden object los. |
| `QuickMenuToggleLeft` | Het Quick Menu openen of sluiten. |
| `QuickMenuToggleRight` | Het Main Menu openen of sluiten. |
| `Voice` | Werkt als de spraaktoets. Zowel het indrukken als de ingedrukte toestand wordt doorgegeven, voor push-to-talk en de schakelmodus. |
| `IndependentHeadTurn` | Het hoofd onafhankelijk draaien zolang de knop ingedrukt is. Druk tweemaal kort na elkaar om de modus aan of uit te zetten. |
| `Zoom` | Zoomen zolang de knop ingedrukt is. |
| `Reload` | De menu's en HUD herladen. |
| `ToggleNameplates`, `ToggleHUD` | Naamplaatjes of de HUD aan- of uitzetten. |
| `SwitchMode` | Wordt geaccepteerd, maar heeft in de huidige build van het spel geen effect. |
| `ToggleFlightMode` | Vliegen aan- of uitzetten. |
| `Respawn` | Respawnen. |
| `ToggleCamera` | De draagbare camera aan- of uitzetten. |
| `ToggleSeated` | Zittend spelen aan- of uitzetten. |
| `PanicButton` | Alle avatars van andere spelers verbergen en alle props verwijderen. Soms is het nodig opnieuw deel te nemen aan de instantie om ze terug te krijgen. |
| `QuitGame` | Het spel afsluiten. |

### Waarden [#values]

Een waarde kan een float, int of numerieke tekenreeks zijn. Het spel past die alleen toe als de waarde afwijkt van de vorige ontvangen waarde.

| Naam | OSCQuery-type | Effect |
| --- | --- | --- |
| `Emote` | `i` | Speelt het opgegeven emotenummer af (de beginwaarde is `-1`, zodat de eerste `0` ook als wijziging geldt). |
| `Toggle` | `i` | Stelt de schakelstand in. |
| `GestureLeft`, `GestureRight` | `f` | Stelt de gebaarwaarde voor de betreffende hand in volgens de schaal op [Handgebaren](/avatars/hand-gestures/). |

OSCQuery vermeldt alle 44 invoernamen onder `/input` als knooppunten die alleen schrijfbaar zijn.

## ChatBox [#chatbox]

De ChatBox heeft twee adressen. Voor beide moeten de ChatBox en Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, standaard aan) ingeschakeld zijn. Spelers die deze instelling uitzetten, zien ook de OSC-berichten van anderen niet, tenzij ze voor een specifieke speler een uitzondering instellen.

| Adres | Argumenten | Effect |
| --- | --- | --- |
| `/chatbox/input` | `s` met het bericht, `T`/`F` voor direct verzenden en vervolgens optioneel `T`/`F` voor een geluidsmelding (standaard uit), `T`/`F` voor weergave in de ChatBox-ballon (standaard aan), `T`/`F` voor weergave in het geschiedenisvenster (standaard uit) | Als direct verzenden uitstaat, opent het toetsenbord met de tekst al ingevuld. Als direct verzenden aanstaat, wordt het bericht meteen verzonden. |
| `/chatbox/typing` | `T`/`F` voor de typstatus, gevolgd door optioneel `T`/`F` voor een geluidsmelding (standaard uit) | Toont of verbergt de typindicator boven de speler. |

De vlaggen moeten echte booleans zijn. Het spel wijst ints af. Bij een ChatBox-bericht met een onjuist aantal argumenten of een onjuist argumenttype schrijft het spel een waarschuwing die begint met `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` of `Attempted to set ChatBox typing notify value` en het ongeldige argument noemt, ook als uitgebreide logregistratie uitstaat. De gebruikelijke ChatBox-limieten gelden voor berichten die op deze manier worden verzonden. Het maximum is 256 tekens, 1300 bytes na codering (een teken buiten ASCII kost maximaal 4 bytes) en vier berichten per periode van 10 seconden. Extra berichten worden zonder melding verworpen. Stuurtekens behalve regeleinden en tabs worden verwijderd. Andere spelers zien OSC-berichten in een blauwgroene ballon.

## Eenvoudige OSC-tool [#a-minimal-tool]

Dit korte Python-voorbeeld gebruikt het pakket `python-osc`. Het stelt een floatparameter en een boolparameter op de avatar in en verstuurt een ChatBox-bericht. `HairColor-r` en `HatOn` staan voor parameters die de avatar declareert.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Luister op de verzendpoort om de gegevens uit te lezen die het spel terugstuurt.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Configuratie testen [#testing-your-setup]

Open het logbestand van het spel (zie [Logbestanden van het spel](/logs/) voor de locatie) en zoek naar de volgende regels.

| Logregel | Betekenis |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | De server start met deze poorten en servicenaam. |
| `OSC Server started successfully` | De server luistert. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Een ander programma gebruikt de poort. Sluit dat programma of gebruik `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery heeft een app gevonden, die nu de uitgaande berichten ontvangt. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery heeft een andere ChilloutVR-client gevonden en stuurt er geen berichten naartoe. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Alleen bij uitgebreide logregistratie. Het bericht is geaccepteerd. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Alleen bij uitgebreide logregistratie. Onjuist adres, aantal argumenten of argumenttype. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Alleen bij uitgebreide logregistratie. Het spel heeft een waarde gemeld. |

Bij een geaccepteerde schrijfactie naar een parameter die de avatar niet declareert, verschijnt wel de regel `[Receiving] Found handler`, maar verder gebeurt er niets. Als na een geaccepteerde schrijfactie naar een gedeclareerde parameter geen regel met `[Sending]` voor dezelfde parameter volgt, is de parameter alleen-lezen (een kernparameter of aangestuurd door een curve) of is de waarde niet veranderd. Bekijk de avatar vanaf een tweede client om te controleren wat andere spelers zien. Een tweede client op dezelfde computer heeft een eigen `--osc-listener-port=` nodig, omdat de eerste client poort 9000 gebruikt. Met het standaardvoorvoegsel van de servicenaam ontvangt de tweede client de OSC-berichten van de eerste client niet via OSCQuery.
