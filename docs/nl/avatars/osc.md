---
title: "OSC en OSCQuery"
description: "Alle OSC-adressen waarop ChilloutVR berichten ontvangt en verzendt, met avatarparameters, avatar- en profielwisselingen, ooghoogte, invoer, ChatBox, gezichtstracking, poorten, startargumenten en OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

Via de OSC-server van ChilloutVR kunnen programma’s op dezelfde computer avatarparameters instellen, van avatar wisselen, de speler bewegen en tekst in de ChatBox invoeren. Het spel stuurt de parameterwaarden van de avatar terug. De interface is bruikbaar voor onder meer gezichtstracking, hartslagmeters, muziekvisualisaties en controllerapps. De pagina [Gezichtstracking via OSC](/avatars/osc-face-tracking/) behandelt de parameternamen en de blob voor gezichtstracking in detail.

## OSC-instelling [#turning-osc-on]

De schakelaar **Settings > Implementation > OSC > Enable OSC** (instelling `ImplementationOSCServerEnabled`) staat standaard aan. Omschakelen start of stopt de server direct, zonder het spel opnieuw te starten. Met `--safe-mode` zet het spel de instelling uit en slaat het die zo op. Schakel OSC na een sessie in de veilige modus weer in.

In dezelfde sectie staat **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`, standaard uit). Hiermee registreert het spellogboek alle ontvangen en verzonden berichten, berichten die geen enkele module accepteert en de reden waarom een waarde is afgewezen. Schakel dit als eerste in wanneer een OSC-programma geen effect lijkt te hebben.

## Poorten, host en startargumenten [#ports-host-and-launch-arguments]

Het spel luistert op alle netwerkinterfaces naar UDP en verzendt via dezelfde socket, zodat antwoorden vanaf de luisterpoort komen.

| Onderdeel | Standaard | Startargument | Toegestane waarden |
| --- | --- | --- | --- |
| Luisterpoort (ontvangst door het spel) | `9000` | `--osc-listener-port=<port>` | `1` tot `65535` |
| Verzendadres (verzending door het spel) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Een IP-adres of een hostnaam die het spel bij de start eenmaal opzoekt. Het eerste adres telt. |
| Verzendpoort | `9001` | `--osc-sender-port=<port>` | `1` tot `65535` |
| Voorvoegsel voor de OSCQuery-servicenaam | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Tekst die niet leeg is |

Bij een ongeldige waarde of een waarde buiten bereik schrijft het spel een logmelding en behoudt het de standaardwaarde. Als een ander programma poort 9000 gebruikt, start de server niet en vermeldt het logboek dat via `--osc-listener-port=` een andere poort kan worden gekozen. Voeg de startargumenten in Steam toe onder **Properties > General > Launch Options** van het spel, bijvoorbeeld `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Samen met de server start het spel een OSCQuery-service (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` in `OSCQuery.dll`). De naam bestaat uit het voorvoegsel, een koppelteken en zes willekeurige hexadecimale cijfers, bijvoorbeeld `ChilloutVR-GameClient-3FA91C`. Bij elke start verandert de naam. `--osc-query-prefix=` vervangt alleen het voorvoegsel. Het willekeurige achtervoegsel blijft. Een aangepast voorvoegsel helpt bij OSC-apps die een bepaalde servicenaam verwachten en ChilloutVR niet herkennen.

Het spel kondigt via mDNS twee services aan, `_oscjson._tcp` (de HTTP-server) en `_osc._udp` (de OSC-luisterpoort), beide op `127.0.0.1`. De aankondiging is dus bedoeld voor apps op dezelfde computer. Het spel kiest bij het starten een vrije TCP-poort voor HTTP en schrijft die naar het logboek op de regel die begint met `Starting OSCQuery Server on`.

| HTTP-verzoek | Antwoord |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (de luisterpoort), `OSC_TRANSPORT` (`UDP`) en de ondersteunde uitbreidingen (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | De volledige adresboom, met de knooppunten `avatar`, `input` en `chatbox` |
| `GET /avatar` en elk onderliggend knooppunt | Het betreffende knooppunt, bijvoorbeeld `/avatar/parameters/<name>` of `/avatar/eyeheight` |
| `GET /input` en `/input/<name>` | Het invoerknooppunt of één invoer |

Elk knooppunt heeft `FULL_PATH`, `ACCESS` (`0` geen toegang, `1` alleen lezen, `2` alleen schrijven, `3` lezen en schrijven), `TYPE` (`f`, `i`, `T` of `s`) en `VALUE`, soms met `DESCRIPTION` en `RANGE`. Het spel bouwt het avatarknooppunt bij elke nieuwe avatar opnieuw op. `VALUE` bevat de actuele parameterwaarden en `ACCESS` is `1` voor parameters die niet mogen worden gewijzigd.

Het spel zoekt ook naar andere apps die `_oscjson._tcp` aankondigen. Per app leest het `?HOST_INFO` en de adresboom. Vervolgens verzendt het uitgaande berichten ook naar `OSC_IP` en `OSC_PORT` van die app. Berichten onder `/avatar` gaan alleen naar apps met een knooppunt `avatar` in de boom. Zodra de app niet meer via mDNS wordt aangekondigd, stopt de verzending naar die app.

## Waardetypen [#value-types]

| OSC-type | Tag | Gebruik in het spel |
| --- | --- | --- |
| 32-bits float | `f` | Floatparameters, assen en ooghoogte |
| 32-bits int | `i` | Intparameters, emotes en schakelstanden |
| Boolean | `T` of `F` | Boolparameters, knoppen en ChatBox-vlaggen |
| Tekenreeks | `s` | Avatar-ID, profielnaam, ChatBox-tekst en avatarnaam |
| Blob | `b` | Blob voor gezichtstracking |
| Geen argument | | `/avatar/parameters/<name>` schrijft zonder argument `1` |

Het spel accepteert bundels en verwerkt de berichten daarin afzonderlijk. Bij adresvoorvoegsels zoals `/avatar/parameters/` en `/input/` maakt hoofdlettergebruik geen verschil. De netwerkthread zet de berichten in een wachtrij en de hoofdthread verwerkt die eenmaal per frame. Een volle wachtrij laat extra berichten vallen. Het maximum is 8192 berichten per parametertype en 1024 per invoertype.

## Avataradressen [#avatar-addresses]

`ABI_RC.Systems.OSC.Modules.OSCAvatarModule` verwerkt deze adressen. Ze hebben uitsluitend effect op de lokale avatar.

### Ontvangen berichten [#received]

| Adres | Argumenten | Effect |
| --- | --- | --- |
| `/avatar/parameters/<name>` | één `f`, `i` of `T`/`F`, of geen | Schrijft de parameter `<name>`, zoals hieronder beschreven. |
| `/avatar/change` | `s` met een avatar-ID (een GUID) | Wisselt naar die avatar. Het spel negeert dit bericht binnen 3 seconden na de vorige OSC-avatarwisseling en als de tekst geen GUID is. |
| `/avatar/profile/change` | `s` met een profielnaam | Laadt het betreffende profiel voor Advanced Avatar Settings. `default` laadt de standaardwaarden. Bij een onbekende naam schrijft het spel een logmelding en doet het verder niets. |
| `/avatar/eyeheight` | `f` in meters | Stelt de ooghoogte in. Zie [Schaling](#scaling). |

### Verzonden berichten [#sent]

| Adres | Type | Moment |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` of `T`/`F`, afhankelijk van de parameter | Wanneer de parameter een nieuwe waarde krijgt, zoals hieronder beschreven. |
| `/avatar/change` | `s` | Zodra een avatar klaar is met laden of de actieve module voor oog- of mondtracking verandert. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Direct na elke `/avatar/change`. |
| `/avatar/profile/change` | `s` | Bij het laden van een avatar en bij elke profielwijziging, met `default` als er geen profiel actief is. |
| `/avatar/eyeheight` | `f` | Bij het laden van een avatar en bij wijziging van de ooghoogte. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Bij het laden van een avatar en bij wijziging van de schaalregels van de wereld. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Op dezelfde momenten als de minimum- en maximumhoogte. |

### Alleen via OSCQuery [#oscquery-only]

`/avatar/name` is een alleen-lezen tekenreeks met de naam van de huidige avatar. Het spel verstuurt die naam nooit als bericht. Lees de naam uit via OSCQuery, dat de waarde ververst als het avatarknooppunt opnieuw wordt opgebouwd. `/avatar/avatarfullfacetracking` kan daar ook worden uitgelezen.

### Parameters [#parameters]

De tekst na `/avatar/parameters/` is de exacte naam van de Animator-parameter, inclusief hoofdletters en eventuele schuine strepen (`/avatar/parameters/v2/JawOpen` verwijst naar de parameter `v2/JawOpen`). Het spel zoekt de naam op in de Animator van de lokale avatar. Als de avatar de parameter niet declareert, vervalt het bericht zonder foutmelding, ook bij uitgebreide logregistratie. Het spel geeft een float in dat geval nog wel door aan de modules voor gezichtstracking. Zo werkt gezichtstracking via OSC ook op avatars die niet alle expressies declareren (zie [Gezichtstracking via OSC](/avatars/osc-face-tracking/)). Een bericht met meer dan één argument of met een tekenreeks als argument wordt afgewezen.

Het spel zet de waarde om naar het gedeclareerde parametertype.

| Parametertype | Waarde die OSC schrijft |
| --- | --- |
| Float | Het getal zoals ontvangen. `T` wordt `1` en `F` wordt `0`. |
| Int | Het getal afgerond op het dichtstbijzijnde gehele getal. |
| Bool | `true` vanaf `0.5`. |
| Trigger | Gaat af vanaf `0.5` en wordt anders teruggezet. |

Elke schrijfactie loopt via `PlayerSetup.ChangeAnimatorParam` met `OSC` als bron, langs dezelfde route als het menu voor Advanced Avatar Settings. De menu’s worden daardoor ook bijgewerkt (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/)). De eigenschappen van de parameter bepalen of andere spelers de wijziging ontvangen.

| Parameter | Schrijfactie via OSC | Zichtbaar voor andere spelers |
| --- | --- | --- |
| Gebruikelijke naam op een avatar met Advanced Avatar Settings ingeschakeld, binnen het synchronisatiebudget | toegepast | ja |
| Naam begint met `#` | toegepast | nee, alleen lokaal |
| Trigger | toegepast | nee, triggers worden nooit gesynchroniseerd |
| Buiten het synchronisatiebudget of Advanced Avatar Settings uitgeschakeld | toegepast | nee |
| Kernparameter (zoals `GestureLeft` of `Grounded`) of parameter die door een animatiecurve wordt aangestuurd | genegeerd | |

De tabel volgt [Animator-parameters](/avatars/animator-parameters/) en [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/). Waarden die via OSC worden geschreven, komen nooit in een profiel terecht.

Uitgaande parameterberichten komen voort uit de wijzigingsgebeurtenissen van de Animator-manager. Het spel meldt elke gedeclareerde parameter die op die manier een nieuwe waarde krijgt. Dat omvat kernparameters zoals `GestureLeft` of `MovementY`, menuwijzigingen, Animator-drivers, parameterstreams, Lua en teruggestuurde eigen OSC-wijzigingen. Schrijfacties rechtstreeks naar de Unity-`Animator`, zoals via contacten, sensoren en WASM, worden niet gemeld. Een parameter wordt alleen verzonden wanneer de waarde afwijkt van de laatst verzonden waarde. Bij een avatarwisseling wist het spel die gegevens, zodat elke waarde opnieuw wordt gemeld zodra de nieuwe avatar die schrijft.

## Schaling [#scaling]

`/avatar/eyeheight` vraagt via `ABI_RC.Systems.AvatarScaling.UniversalScaling` een ooghoogte in meters aan met `External` als bron. Het spel negeert het verzoek als `/avatar/eyeheightscalingallowed` onwaar is (de wereld heeft handmatige schaling uitgezet) of als het getal niet eindig is. Anders begrenst het spel de hoogte tot het minimum en maximum van de wereld, of tot `0.01` à `10000` meter wanneer de wereld geen grenzen instelt. Dat is ruimer dan de `0.2` tot `5` meter van de schuifregelaar in het spel. Zonder wereldlimieten geven `/avatar/eyeheightmin` en `/avatar/eyeheightmax` de grenzen van de schuifregelaar terug.

## Gezichtstracking [#face-tracking]

`/tracking/face/v1` accepteert één blobargument van exact 102 bytes, met één byte per expressie uit Unified Expressions. Andere berichten worden genegeerd en per frame telt alleen de nieuwste blob. De OSC-modules voor oog- en mondtracking lezen de blob. Floats voor gezichtstracking kunnen ook via `/avatar/parameters/` binnenkomen.

Het spel verzendt `/avatar/avatarfullfacetracking` als `true` wanneer de huidige avatar gezichtstracking heeft, geen gesynchroniseerde parameter met het voorvoegsel `v2/` of met `/v2/` in de naam heeft, en een OSC-module voor oog- of mondtracking actief is. Een verzendende app kan uit de vlag afleiden of een blob of losse parameters geschikt zijn. De volgorde van de expressies, parameternamen en extra `v2/`-adressen in OSCQuery staan op [Gezichtstracking via OSC](/avatars/osc-face-tracking/).

## Invoeradressen [#input-addresses]

`/input/<name>` levert waarden aan `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, een invoermodule die naast het toetsenbord en de controllers werkt. Namen worden zonder onderscheid tussen hoofdletters en kleine letters vergeleken. Elke waarde blijft gelden totdat een nieuwe binnenkomt. Een knop blijft dus ingedrukt tot `F` of `0` wordt verzonden.

### Assen [#axes]

Een as accepteert een float, int of numerieke tekenreeks. Het spel begrenst de waarde tot `-1` à `1`.

| Naam | Effect |
| --- | --- |
| `Horizontal` | Beweegt naar links (negatief) of rechts (positief). |
| `Vertical` | Beweegt achteruit (negatief) of vooruit (positief). Stuurt ook de invoer voor versnellen en remmen aan. |
| `LookHorizontal` | Draait naar links of rechts. Alleen in Desktop-modus. |
| `LookVertical` | Kijkt omlaag of omhoog. Alleen in Desktop-modus. De muisgevoeligheid schaalt de waarde. |
| `MoveHoldFB` | Scrollwaarde om vastgehouden objecten weg te duwen of dichterbij te trekken. |
| `GripLeftValue`, `GripRightValue` | Analoge greepinvoer, verder begrensd tot `0` à `1`. |

### Knoppen [#buttons]

Een knop accepteert `T`/`F`, een int `0` of `1`, een float `0` of `1`, of de tekenreeksen `0`, `1`, `true` of `false`. Het spel wijst andere waarden af. De meeste knoppen reageren bij het indrukken, dus op de overgang van uit naar aan.

| Naam | Effect |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Beweegt zolang de knop ingedrukt is. De waarde wordt bij de assen opgeteld. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Draait zolang de knop ingedrukt is. Alleen in Desktop-modus. |
| `Jump` | Springt zolang de knop ingedrukt is en stijgt in vliegmodus. |
| `Run` | Sprint zolang de knop ingedrukt is. |
| `Crouch`, `Prone` | Schakelt hurken of platliggen bij het indrukken. `Crouch` daalt in vliegmodus zolang de knop ingedrukt is. |
| `UseLeft`, `UseRight` | Voert interactie uit met de betreffende hand (trekker). |
| `GrabLeft`, `GrabRight` | Grijpt met de betreffende hand. `GrabLeft` werkt alleen in VR. |
| `DropLeft`, `DropRight` | Laat de vastgehouden pickup los. In Desktop-modus laten beide knoppen hetzelfde vastgehouden object los. |
| `QuickMenuToggleLeft` | Opent of sluit het Quick Menu. |
| `QuickMenuToggleRight` | Opent of sluit het Main Menu. |
| `Voice` | Werkt als de spraaktoets. Zowel indrukken als vasthouden wordt doorgegeven, voor push-to-talk en de schakelmodus. |
| `IndependentHeadTurn` | Draait het hoofd onafhankelijk zolang de knop ingedrukt blijft. Druk tweemaal kort na elkaar om de modus aan of uit te zetten. |
| `Zoom` | Zoomt zolang de knop ingedrukt is. |
| `Reload` | Laadt de menu’s en HUD opnieuw. |
| `ToggleNameplates`, `ToggleHUD` | Schakelt naamplaatjes of de HUD aan of uit. |
| `SwitchMode` | Wordt geaccepteerd, maar heeft in de huidige spelbuild geen effect. |
| `ToggleFlightMode` | Schakelt vliegen aan of uit. |
| `Respawn` | Laat de speler opnieuw spawnen. |
| `ToggleCamera` | Schakelt de draagbare camera aan of uit. |
| `ToggleSeated` | Schakelt zittend spelen aan of uit. |
| `PanicButton` | Verbergt alle avatars van andere spelers en verwijdert alle props. Soms is het nodig opnieuw deel te nemen aan de instantie om ze terug te krijgen. |
| `QuitGame` | Sluit het spel af. |

### Waarden [#values]

Een waarde kan een float, int of numerieke tekenreeks zijn. Het spel past die alleen toe als de waarde afwijkt van de vorige verzonden waarde.

| Naam | OSCQuery-type | Effect |
| --- | --- | --- |
| `Emote` | `i` | Speelt het opgegeven emotenummer af. De beginwaarde is `-1`, zodat de eerste `0` ook als wijziging geldt. |
| `Toggle` | `i` | Stelt de schakelstand in. |
| `GestureLeft`, `GestureRight` | `f` | Stelt de gebaarwaarde voor de betreffende hand in volgens de schaal op [Handgebaren](/avatars/hand-gestures/). |

OSCQuery vermeldt alle 44 invoernamen onder `/input` als knooppunten die alleen schrijfbaar zijn.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` verwerkt twee adressen. Voor beide moeten de ChatBox en **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, standaard aan) ingeschakeld zijn. Spelers die de instelling uitzetten, zien ook de OSC-berichten van anderen niet, tenzij ze voor een specifieke speler een uitzondering instellen.

| Adres | Argumenten | Effect |
| --- | --- | --- |
| `/chatbox/input` | `s` met het bericht, `T`/`F` voor direct verzenden en als optionele argumenten `T`/`F` voor een geluidsmelding (standaard uit), `T`/`F` voor weergave in de ChatBox-ballon (standaard aan) en `T`/`F` voor weergave in het geschiedenisvenster (standaard uit) | Met direct verzenden uit opent het toetsenbord met de tekst al ingevuld. Met direct verzenden aan wordt het bericht meteen verzonden. |
| `/chatbox/typing` | `T`/`F` voor de typstatus, gevolgd door optioneel `T`/`F` voor een geluidsmelding (standaard uit) | Toont of verbergt de typindicator boven de speler. |

De vlaggen moeten booleans zijn. Het spel weigert ints. Berichten volgen de gebruikelijke ChatBox-limieten in `ABI_RC.Systems.ChatBox.ChatBoxNetwork`. Het maximum is 256 tekens, 1300 bytes na codering en vier berichten per 10 seconden. Extra berichten vervallen zonder melding. Het spel verwijdert stuurtekens behalve regeleinden en tabs. Andere spelers zien OSC-berichten in een blauwgroene ballon.
