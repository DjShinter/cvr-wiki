---
title: "OSC och OSCQuery"
description: "OSC-adresser som ChilloutVR tar emot och skickar på i den aktuella spelbuilden, med avatarparametrar, avatar- och profilbyte, ögonhöjd, insignaler, ChatBox, ansiktsspårning, portar, startargument och OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR har en OSC-server som låter andra program styra den lokala spelarens avatarparametrar, byta avatar, flytta spelaren och skriva i ChatBox. Spelet rapporterar också avatarens parametervärden till programmen. Gränssnittet används till exempel för ansiktsspårning, pulsmätning, musikvisualisering och styrprogram. Parameternamn och binärdata för ansiktsspårning beskrivs under [ansiktsspårning via OSC](/avatars/osc-face-tracking/).

## Aktivering av OSC [#turning-osc-on]

OSC är på som standard och styrs med **Settings > Implementation > OSC > Enable OSC** (`ImplementationOSCServerEnabled`). Växeln startar eller stoppar servern direkt utan omstart. Startalternativet `--safe-mode` stänger av OSC och sparar inställningen, så den behöver aktiveras igen efter en session i felsäkert läge.

Samma avsnitt innehåller **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`, av som standard). När inställningen är på visar spelloggen alla mottagna och skickade meddelanden, vilka som inte togs emot av någon modul och varför värden avvisades. Det är den första inställningen att kontrollera när ett OSC-verktyg inte verkar ha någon effekt.

## Portar, värdadress och startargument [#ports-host-and-launch-arguments]

Spelet lyssnar efter UDP på alla nätverksgränssnitt och skickar från samma socket. Svaren kommer därför från porten som spelet lyssnar på.

| Inställning | Standardvärde | Startargument | Godtagna värden |
| --- | --- | --- | --- |
| Lyssningsport (spelet tar emot) | `9000` | `--osc-listener-port=<port>` | `1` till `65535` |
| Mottagaradress (spelet skickar) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | En IP-adress eller ett värdnamn som slås upp en gång vid start. Den första adressen används. |
| Mottagarport | `9001` | `--osc-sender-port=<port>` | `1` till `65535` |
| Prefix för OSCQuery-tjänstens namn | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Valfri text som inte är tom |

Ogiltiga värden och värden utanför intervallet loggas och ignoreras, så standardvärdet behålls. Om ett annat program redan använder port 9000 startar inte servern. Loggen anger då att en annan port kan väljas med `--osc-listener-port=`. Startargument anges i Steam under spelets **Properties > General > Launch Options**, till exempel `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

När servern startar skapar spelet också en OSCQuery-tjänst (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` i `OSCQuery.dll`). Namnet består av prefixet, ett bindestreck och sex slumpmässiga hexadecimala siffror, till exempel `ChilloutVR-GameClient-3FA91C`. Namnet ändras vid varje serverstart. `--osc-query-prefix=` ersätter bara prefixet. Det slumpmässiga suffixet läggs alltid till. Ett annat prefix kan behövas för OSC-appar som söker efter ett visst tjänstenamn och inte känner igen ChilloutVR.

Spelet annonserar två mDNS-tjänster på `127.0.0.1`, `_oscjson._tcp` för HTTP-servern och `_osc._udp` för OSC-lyssningsporten. Upptäckten är därför avsedd för appar på samma dator. En ledig TCP-port för HTTP väljs vid start och skrivs till loggen på raden som börjar med `Starting OSCQuery Server on`.

| HTTP-begäran | Svar |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (lyssningsporten), `OSC_TRANSPORT` (`UDP`) och de tillägg som stöds (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Hela adressträdet med noderna `avatar`, `input` och `chatbox` |
| `GET /avatar` och valfri underordnad nod | Den efterfrågade noden, exempelvis `/avatar/parameters/<name>` eller `/avatar/eyeheight` |
| `GET /input` och `/input/<name>` | Noden för insignaler eller en enskild insignal |

Varje nod har `FULL_PATH`, `ACCESS` (`0` ingen åtkomst, `1` bara läsning, `2` bara skrivning, `3` läsning och skrivning), `TYPE` (`f`, `i`, `T` eller `s`), `VALUE` och ibland `DESCRIPTION` och `RANGE`. Avatarnoden byggs om när en avatar läses in. `VALUE` innehåller de aktuella parametervärdena och `ACCESS` är `1` för skrivskyddade parametrar.

Spelet söker också efter andra appar som annonserar `_oscjson._tcp`. För varje app läser det `?HOST_INFO` och rotträdet. Alla utgående meddelanden skickas sedan både till den vanliga mottagaradressen och till appens `OSC_IP` och `OSC_PORT`. Meddelanden under `/avatar` skickas bara till appar som har en `avatar`-nod i trädet. När appen lämnar mDNS slutar spelet skicka till den.

## Värdetyper [#value-types]

| OSC-typ | Typtagg | Användning |
| --- | --- | --- |
| 32-bitars flyttal | `f` | Flyttalsparametrar, axlar, ögonhöjd |
| 32-bitars heltal | `i` | Heltalsparametrar, emote- och växlingsvärden |
| Booleskt värde | `T` eller `F` | Booleska parametrar, knappar, ChatBox-flaggor |
| Sträng | `s` | Avatar-ID, profilnamn, ChatBox-text, avatarnamn |
| Blob | `b` | Binärdata för ansiktsspårning |
| Inget argument | | `/avatar/parameters/<name>` utan argument skriver `1` |

Spelet godtar paket och packar upp de enskilda meddelandena. Adressprefix som `/avatar/parameters/` och `/input/` matchas utan hänsyn till skiftläge. Meddelanden köas på nätverkstråden och tillämpas en gång per bildruta på huvudtråden. När en kö är full kastas överskjutande meddelanden. Gränsen är 8192 meddelanden per parametertyp och 1024 per typ av insignal.

## Avataradresser [#avatar-addresses]

Adresserna hanteras av `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` och påverkar bara den lokala spelarens egen avatar.

### Inkommande meddelanden [#received]

| Adress | Argument | Effekt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | ett `f`, `i` eller `T`/`F`, eller inget argument | Skriver till parametern `<name>` enligt reglerna nedan. |
| `/avatar/change` | avatar-ID som `s` (ett GUID) | Byter till den angivna avataren. Ignoreras i tre sekunder efter det senaste avatarbytet via OSC och om texten inte är ett GUID. |
| `/avatar/profile/change` | profilnamn som `s` | Läser in angiven profil för Advanced Avatar Settings. `default` läser in standardvärdena. Okända namn loggas och ignoreras. |
| `/avatar/eyeheight` | meter som `f` | Anger spelarens ögonhöjd. Se [skalning](#scaling). |

### Utgående meddelanden [#sent]

| Adress | Typ | Tidpunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` eller `T`/`F`, enligt parameterns typ | När parametern får ett nytt värde enligt reglerna nedan. |
| `/avatar/change` | `s` | När en avatar har lästs in och när den aktiva modulen för ögon- eller munspårning ändras. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Direkt efter varje `/avatar/change`. |
| `/avatar/profile/change` | `s` | Vid avatarinläsning och varje profilbyte. Om ingen profil är aktiv skickas `default`. |
| `/avatar/eyeheight` | `f` | Vid avatarinläsning och när spelarens ögonhöjd ändras. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Vid avatarinläsning och när världens skalningsregler ändras. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Vid samma tillfällen som föregående rad. |

### Adresser för enbart OSCQuery [#oscquery-only]

`/avatar/name` är en skrivskyddad sträng med den aktuella avatarens namn. Spelet skickar aldrig adressen som meddelande. Värdet läses via OSCQuery, som uppdaterar det när avatarnoden byggs om. `/avatar/avatarfullfacetracking` kan också läsas där.

### Parametrar [#parameters]

Texten efter `/avatar/parameters/` måste matcha det exakta namnet på Animator-parametern, inklusive snedstreck och skiftläge. `/avatar/parameters/v2/JawOpen` avser till exempel parametern `v2/JawOpen`. Spelet slår upp namnet i den lokala avatarens Animator. Om parametern saknas ignoreras meddelandet utan fel, även med utförlig loggning. Ett flyttal skickas ändå till modulerna för ansiktsspårning, vilket gör att OSC-spårning fungerar även när avataren saknar parametrar för vissa uttryck. Se [ansiktsspårning via OSC](/avatars/osc-face-tracking/). Meddelanden med fler än ett argument eller med ett strängargument avvisas.

Värdet konverteras till den typ som deklarerats för parametern.

| Parametertyp | Värde som OSC skriver |
| --- | --- |
| Float | Talet används direkt. `T` blir `1` och `F` blir `0`. |
| Int | Talet avrundas till närmaste heltal. |
| Bool | `true` om värdet är minst `0.5`. |
| Trigger | Utlöses från `0.5` och återställs vid lägre värden. |

Varje skrivning går via `PlayerSetup.ChangeAnimatorParam` med källan `OSC`. Menyn för Advanced Avatar Settings använder samma väg och uppdateras därför också. Se [skrivning till parametrar](/avatars/parameter-setters/). Parameterns egna synkroniseringsregler avgör om ändringen når andra spelare.

| Parameter | Skrivning via OSC | Syns för andra spelare |
| --- | --- | --- |
| Vanligt namn på en avatar med Advanced Avatar Settings aktiverat, inom synkbudgeten | tillämpas | ja |
| Namn som börjar med `#` | tillämpas | nej, bara lokalt |
| Trigger | tillämpas | nej, utlösarparametrar synkroniseras aldrig |
| Parametern överskrider synkbudgeten eller avataren har Advanced Avatar Settings avstängt | tillämpas | nej |
| Kärnparameter (till exempel `GestureLeft` eller `Grounded`) eller parameter som styrs av en animationskurva | ignoreras | |

Tabellen följer reglerna under [Animator-parametrar](/avatars/animator-parameters/) och [synkronisering och profiler i AAS](/avatars/aas-bookkeeping/). Värden som skrivs via OSC sparas aldrig i en profil.

Utgående parametermeddelanden utgår från ändringshändelserna i Animator-hanteraren. Spelet rapporterar därför alla deklarerade parametrar som får ett nytt värde via hanteraren, exempelvis kärnparametrarna `GestureLeft` och `MovementY`, menyändringar, Animator-drivare, parameterströmmar, Lua och inkommande OSC-skrivningar som skickas tillbaka. Skrivningar direkt till Unitys `Animator` från kontakter, sensorer eller WASM rapporteras inte. Varje värde skickas först när det avviker från det senast skickade värdet. Vid avatarbyte nollställs minnet, så den nya avatarens värden rapporteras på nytt när de skrivs.

## Skalning [#scaling]

`/avatar/eyeheight` begär en ögonhöjd i meter via `ABI_RC.Systems.AvatarScaling.UniversalScaling` med källan `External`. Begäran ignoreras om `/avatar/eyeheightscalingallowed` är falskt, vilket innebär att världen har stängt av manuell skalning, eller om talet inte är ändligt. Annars begränsas värdet till världens minimi- och maximivärden om de angetts, eller till `0.01` till `10000` meter. Reglaget i spelet har det snävare intervallet `0.2` till `5` meter, vilket också är vad `/avatar/eyeheightmin` och `/avatar/eyeheightmax` rapporterar när världen inte anger några gränser.

## Ansiktsspårning [#face-tracking]

`/tracking/face/v1` tar ett blobargument på exakt 102 byte, en byte per uttryck i Unified Expressions. Andra format ignoreras, och bara den senast mottagna blobben i varje bildruta används. OSC-modulerna för ögon- och munspårning läser den. Flyttal för ansiktsspårning kan även komma via `/avatar/parameters/`.

Spelet skickar `/avatar/avatarfullfacetracking` som `true` när avataren har ansiktsspårning, ingen synkroniserad parameter börjar med `v2/` eller innehåller `/v2/` och en OSC-modul för ögon- eller munspårning körs. Avsändaren kan läsa flaggan för att välja mellan blobben och enskilda parametrar. Uttryckens ordning, parameternamnen och de extra poster med `v2/` som OSCQuery listar finns under [ansiktsspårning via OSC](/avatars/osc-face-tracking/).

## Adresser för insignaler [#input-addresses]

`/input/<name>` skickar värden till `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, en insignalmodul som fungerar parallellt med tangentbord och handkontroller. Namn matchas oberoende av skiftläge. Varje värde behålls tills ett nytt skickas. En knapp förblir därför nedtryckt tills `F` eller `0` skickas.

### Axlar [#axes]

En axel tar ett flyttal, ett heltal eller en numerisk sträng. Värdet begränsas till `-1` till `1`.

| Namn | Effekt |
| --- | --- |
| `Horizontal` | Förflyttning åt vänster (negativt) eller höger (positivt). |
| `Vertical` | Förflyttning bakåt (negativt) eller framåt (positivt). Styr också gas och broms. |
| `LookHorizontal` | Vrider åt vänster eller höger. Bara i skrivbordsläge. |
| `LookVertical` | Riktar blicken nedåt eller uppåt. Bara i skrivbordsläge. Skalas efter spelarens muskänslighet. |
| `MoveHoldFB` | Rullningsvärde som används för att föra hållna objekt närmare eller längre bort. |
| `GripLeftValue`, `GripRightValue` | Analogt grepp. Värdet begränsas ytterligare till `0` till `1`. |

### Knappar [#buttons]

En knapp tar `T`/`F`, heltalet `0` eller `1`, flyttalet `0` eller `1` eller en av strängarna `0`, `1`, `true` och `false`. Övriga värden avvisas. De flesta knappar reagerar vid nedtryckning, när värdet växlar från av till på.

| Namn | Effekt |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Förflyttning medan knappen hålls nere. Läggs till axlarnas värden. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Vrider medan knappen hålls nere. Bara i skrivbordsläge. |
| `Jump` | Hoppar medan knappen hålls nere. I flygläge stiger spelaren. |
| `Run` | Spelaren springer medan knappen hålls nere. |
| `Crouch`, `Prone` | Växlar hukande eller liggande läge vid tryck. I flygläge sjunker spelaren medan `Crouch` hålls nere. |
| `UseLeft`, `UseRight` | Interagerar med respektive hand via avtryckaren. |
| `GrabLeft`, `GrabRight` | Greppar med respektive hand. `GrabLeft` fungerar bara i VR. |
| `DropLeft`, `DropRight` | Släpper ett greppat objekt. I skrivbordsläge släpper båda knapparna samma objekt. |
| `QuickMenuToggleLeft` | Öppnar eller stänger snabbmenyn. |
| `QuickMenuToggleRight` | Öppnar eller stänger huvudmenyn. |
| `Voice` | Fungerar som röstknappen. Både nedtryckningen och det kvarstående tillståndet skickas vidare, så knappen fungerar både för tryck för att tala och som växel. |
| `IndependentHeadTurn` | Medger fristående huvudvridning medan knappen hålls nere. Två snabba tryck växlar läget. |
| `Zoom` | Zoomar medan knappen hålls nere. |
| `Reload` | Läser in menyer och HUD på nytt. |
| `ToggleNameplates`, `ToggleHUD` | Visar eller döljer namnskyltar eller HUD. |
| `SwitchMode` | Godtas, men används inte i den aktuella spelbuilden. |
| `ToggleFlightMode` | Växlar flygläget. |
| `Respawn` | Utlöser respawn. |
| `ToggleCamera` | Slår på eller av den portabla kameran. |
| `ToggleSeated` | Växlar sittande spelläge. |
| `PanicButton` | Döljer alla andra spelares avatarer och tar bort alla props. Det kan krävas en ny anslutning för att visa dem igen. |
| `QuitGame` | Avslutar spelet. |

### Värdebaserade insignaler [#values]

En värdebaserad insignal tar ett flyttal, ett heltal eller en numerisk sträng. Värdet tillämpas bara när det skiljer sig från det föregående som skickades.

| Namn | OSCQuery-typ | Effekt |
| --- | --- | --- |
| `Emote` | `i` | Spelar upp en emote med det angivna numret. Startvärdet är `-1`, så första gången `0` skickas räknas det som en ändring. |
| `Toggle` | `i` | Anger växlingsläget. |
| `GestureLeft`, `GestureRight` | `f` | Anger respektive hands gestvärde enligt skalan under [handgester](/avatars/hand-gestures/). |

Alla 44 insignalsnamn listas som skrivbara noder utan läsåtkomst under `/input` i OSCQuery.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` hanterar två adresser. Båda kräver att ChatBox är på och att **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, på som standard) är aktiverat. Spelare som stänger av inställningen ser inte heller OSC-meddelanden från andra om de inte gör ett undantag per användare.

| Adress | Argument | Effekt |
| --- | --- | --- |
| `/chatbox/input` | meddelande som `s`, skicka direkt som `T`/`F`, därefter valfri ljudavisering som `T`/`F` (av som standard), visa i ChatBox-bubblan som `T`/`F` (på som standard), visa i historikfönstret som `T`/`F` (av som standard) | Om skicka direkt är falskt öppnas spelarens tangentbord med texten ifylld. Om det är sant skickas meddelandet direkt. |
| `/chatbox/typing` | skrivstatus som `T`/`F`, därefter valfri ljudavisering som `T`/`F` (av som standard) | Visar eller döljer skrivindikatorn ovanför spelaren. |

Flaggorna måste vara booleska värden. Heltal avvisas. Meddelandena följer de vanliga ChatBox-gränserna i `ABI_RC.Systems.ChatBox.ChatBoxNetwork`. Högst 256 tecken och 1300 byte efter kodning tillåts, och högst fyra meddelanden får skickas under en period på tio sekunder. Överskjutande meddelanden kastas utan avisering. Andra styrtecken än radbrytningar och tabbar tas bort, och andra spelare ser OSC-meddelanden i en turkos bubbla.
