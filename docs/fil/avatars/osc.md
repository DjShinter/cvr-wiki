---
title: "OSC at OSCQuery"
description: "Lahat ng OSC address na ginagamit ng ChilloutVR sa pagtanggap at pagpapadala sa kasalukuyang build ng laro, kabilang ang mga parameter ng avatar, pagpapalit ng avatar at profile, taas ng mata, input, ChatBox at face tracking, kasama ang mga port, argument sa paglunsad, OSCQuery, mga linya ng log at isang maikling halimbawa."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "8b183c152b8c"
---

May maliit na OSC server ang ChilloutVR upang makontrol ng mga program sa PC ang mga parameter ng avatar, makapagpalit ng avatar, makontrol ang paggalaw ng lokal na manlalaro at makapag-type sa ChatBox. Ipinapadala naman ng laro sa mga program ang mga value ng parameter ng avatar. Magagamit ang pahinang ito sa paggawa ng avatar para sa mga OSC tool (face tracking, pagsukat ng tibok ng puso, music visualizer, controller app) o sa paggawa ng mismong tool. Detalyadong tinalakay sa [Face tracking gamit ang OSC](/avatars/osc-face-tracking/) ang mga pangalan ng parameter ng face tracking at ang face blob.

## Pag-enable ng OSC [#turning-osc-on]

Nasa Settings > Implementation > OSC > Enable OSC ang switch (setting na `ImplementationOSCServerEnabled`), at naka-on ito bilang default. Agad na nagsisimula o humihinto ang server kapag binago ang setting, kaya hindi kailangang i-restart ang laro. Ino-off at sine-save ang setting kapag inilunsad ang laro gamit ang `--safe-mode`, kaya i-on ito muli pagkatapos ng safe mode session. Nakalagay sa log ang `OSC has been disabled in the settings, this happens when starting the game in safe mode.` kapag nangyari ito.

Nasa parehong seksiyon ang Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, naka-off bilang default). Kapag naka-on ito, makikita sa log ng laro ang bawat natatanggap at ipinapadalang mensahe, bawat mensaheng hindi tinanggap ng anumang bahagi ng server, at ang dahilan kung bakit tinanggihan ang isang value. Ito ang unang setting na dapat i-on kapag tila walang ginagawa ang isang tool. Nakalista sa [Pagsubok ng setup](#testing-your-setup) ang mga linyang dapat hanapin.

## Mga port, host at argument sa paglunsad [#ports-host-and-launch-arguments]

Nakikinig ang laro para sa UDP sa bawat network interface at nagpapadala mula sa parehong socket, kaya mula sa listening port din nagmumula ang mga sagot.

| Gamit | Default | Argument sa paglunsad | Mga tinatanggap na value |
| --- | --- | --- | --- |
| Listening port (tumatanggap ang laro) | `9000` | `--osc-listener-port=<port>` | `1` hanggang `65535` |
| Sending address (nagpapadala ang laro) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP address o hostname na minsang nire-resolve sa paglunsad (ang unang address ang ginagamit) |
| Sending port | `9001` | `--osc-sender-port=<port>` | `1` hanggang `65535` |
| Prefix ng pangalan ng OSCQuery service | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Anumang text na may laman |

Itinatala sa log at nilalaktawan ang invalid na value o value na labas sa range, kaya nananatili ang default. Kung ginagamit na ng ibang program ang port 9000, hindi makapagsisimula ang server at magbibigay ang log ng tagubiling pumili ng ibang port gamit ang `--osc-listener-port=`. Idagdag ang mga argument sa Properties > General > Launch Options ng laro sa Steam, halimbawa `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery

Kasabay ng pagsisimula ng server, sinisimulan din ng laro ang OSCQuery service. Binubuo ang pangalan nito ng prefix, gitling at anim na random na hex digit, gaya ng `ChilloutVR-GameClient-3FA91C`. Nagbabago ang pangalan sa bawat pagsisimula ng server. Prefix lamang ang pinapalitan ng `--osc-query-prefix=` at palaging idinaragdag ang random na suffix. Makakatulong ang pagpapalit ng prefix sa mga OSC app na naghahanap ng partikular na pangalan ng service at hindi nakakakilala sa ChilloutVR.

Ina-advertise ng laro sa mDNS ang dalawang service, `_oscjson._tcp` (HTTP server) at `_osc._udp` (OSC listening port), na parehong nasa `127.0.0.1`. Kaya para sa mga app sa parehong PC ang pagtuklas ng mga service. Pumipili ng bakanteng TCP port para sa HTTP sa pagsisimula at itinatala ito sa linyang nagsisimula sa `Starting OSCQuery Server on`.

| Kahilingan sa HTTP | Ibinabalik |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (listening port), `OSC_TRANSPORT` (`UDP`) at mga sinusuportahang extension (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Buong address tree, na may mga node na `avatar`, `input` at `chatbox` |
| `GET /avatar` at anumang node sa ilalim nito | Ang hinihinging node, gaya ng `/avatar/parameters/<name>` o `/avatar/eyeheight` |
| `GET /input` at `/input/<name>` | Ang input node o isang input |

May `FULL_PATH`, `ACCESS` (`0` wala, `1` read-only, `2` write-only, `3` pagbabasa at pagsulat), `TYPE` (`f`, `i`, `T` o `s`) at `VALUE` ang bawat node, at kung minsan ay may `DESCRIPTION` at `RANGE` din. Muling binubuo ang avatar node sa tuwing naglo-load ng avatar, kaya ang mga kasalukuyang value ng parameter ang nasa `VALUE` at ang `ACCESS` ay `1` para sa mga parameter na hindi pinapayagang sulatan ng laro. Inililista ng `/avatar/profile/change` sa `RANGE` nito ang mga pangalan ng profile ng kasalukuyang avatar.

Naghahanap din ang laro ng ibang app na nag-a-advertise ng `_oscjson._tcp`. Binabasa nito ang `?HOST_INFO` at root tree ng bawat app, saka ipinapadala ang bawat palabas na mensahe sa `OSC_IP` at `OSC_PORT` ng app bukod sa karaniwang sending address. Ipinapadala lamang ang mga mensahe sa ilalim ng `/avatar` sa app na may node na `avatar` sa tree nito. Humihinto ang pagpapadala sa app kapag umalis ito sa mDNS.

Nilalaktawan ang mga service na nagsisimula sa `ChilloutVR-GameClient` ang pangalan (anumang laki ng titik), dahil mga client iyon ng ChilloutVR, gaya ng pangalawang client sa parehong PC. Walang ipinapadala ang laro sa mga ito at itinatala sa log ang `Ignoring the service <name> because it's another ChilloutVR client`. Kung inilunsad ang isang client gamit ang ibang `--osc-query-prefix=`, hindi ito tutugma sa pagsusuring iyon at ituturing itong gaya ng ibang app.

## Mga uri ng value [#value-types]

| Uri ng OSC | Tag | Gamit sa laro |
| --- | --- | --- |
| 32-bit na float | `f` | Mga float na parameter, mga axis at taas ng mata |
| 32-bit na int | `i` | Mga int na parameter at value ng emote at toggle |
| Boolean | `T` o `F` | Mga bool na parameter, button at flag ng ChatBox |
| String | `s` | ID ng avatar, pangalan ng profile, text ng ChatBox at pangalan ng avatar |
| Blob | `b` | Blob ng face tracking |
| Walang argument | | Nagsusulat ang `/avatar/parameters/<name>` ng `1` kapag walang argument |

Tinatanggap ang mga bundle at inihihiwalay ang mga mensahe sa loob ng mga ito. Hindi isinasaalang-alang ang laki ng titik sa pagtutugma ng mga prefix ng address gaya ng `/avatar/parameters/` at `/input/`. Minsan bawat frame inilalapat ng laro ang mga natanggap na mensahe, paisa-isang uri. Sinusunod ang pagkakasunod-sunod ng pagdating ng mga mensahe sa iisang uri (halimbawa, pagsulat ng mga float na parameter), ngunit hiwalay na batch ang bawat uri. Kaya hindi maaasahan ang pagkakasunod-sunod ng pagsulat ng int at float sa iisang frame. Kapag higit sa 8192 mensahe para sa iisang uri ng parameter (1024 para sa iisang uri ng input) ang dumating sa loob ng isang frame, itinatapon ang mga sobra. Tanging unang 128 float sa bawat frame ang ipinapasa rin sa face tracking.

## Mga address ng avatar [#avatar-addresses]

Sa lokal na avatar lamang palaging may epekto ang mga address na ito.

### Mga natatanggap na mensahe [#received]

| Address | Mga argument | Epekto |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Isang `f`, `i` o `T`/`F`, o wala | Isinusulat ang value sa parameter na `<name>`, gaya ng ipinaliwanag sa ibaba. |
| `/avatar/change` | `s` na ID ng avatar (GUID) | Pinapalitan ang avatar ng lokal na manlalaro at itinatala sa log ang `Received OSC command to change avatar to <id>. Changing...`. Nilalaktawan sa loob ng 3 segundo mula sa huling pagpapalit ng avatar gamit ang OSC (may warning sa log na nasa cooldown pa ito) o kung hindi GUID ang text. |
| `/avatar/profile/change` | `s` na pangalan ng profile | Nilo-load ang profile ng Advanced Avatar Settings na iyon. Nilo-load ng `default` ang mga default. Nilalaktawan ang hindi kilalang pangalan at inililista sa log ang mga pangalan ng profile ng kasalukuyang avatar. |
| `/avatar/eyeheight` | `f` na metro | Itinatakda ang taas ng mata ng lokal na manlalaro, tingnan ang [Pag-scale](#scaling). |

### Mga ipinapadalang mensahe [#sent]

| Address | Uri | Kailan |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` o `T`/`F`, ayon sa parameter | Sa tuwing may bagong value ang parameter, gaya ng ipinaliwanag sa ibaba. |
| `/avatar/change` | `s` | Kapag natapos mag-load ang avatar at kapag nagbago ang aktibong module para sa eye o mouth tracking. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Pagkatapos mismo ng bawat `/avatar/change`. |
| `/avatar/profile/change` | `s` | Sa pag-load ng avatar at sa bawat pagbabago ng profile. `default` kapag walang aktibong profile. |
| `/avatar/eyeheight` | `f` | Sa pag-load ng avatar at kapag nagbago ang taas ng mata. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Sa pag-load ng avatar at pag-alis sa isang world. Palaging `0.2` at `5` ang iniuulat, na siyang range ng slider sa laro, dahil hindi puwedeng magtakda ng sariling range ang mga world sa kasalukuyang build. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Kapareho ng nasa itaas. Palaging `true` sa kasalukuyang build. |

### Para lamang sa OSCQuery [#oscquery-only]

Read-only na string ang `/avatar/name` na naglalaman ng pangalan ng kasalukuyang avatar. Hindi ito kailanman ipinapadala ng laro bilang mensahe. Basahin ito sa OSCQuery, na nagre-refresh nito kapag muling binuo ang avatar node. Mababasa rin dito ang `/avatar/avatarfullfacetracking`.

### Mga parameter [#parameters]

Eksaktong pangalan ng parameter ng Animator ang text pagkatapos ng `/avatar/parameters/`, kasama ang mga slash (tumutukoy ang `/avatar/parameters/v2/JawOpen` sa parameter na `v2/JawOpen` ang pangalan) at laki ng titik. Hinahanap ng laro ang pangalan sa Animator ng lokal na avatar. Kung hindi naka-declare ang parameter sa avatar, itinatapon ang mensahe nang walang error kahit naka-on ang verbose logging. Ipinapasa pa rin ang float sa mga module ng face tracking sa ganitong kaso, kaya gumagana ang OSC face tracking sa mga avatar na hindi nagde-declare ng bawat shape (tingnan ang [Face tracking gamit ang OSC](/avatars/osc-face-tracking/)). Tinatanggihan ang mensaheng may higit sa isang argument o may string na argument.

Kino-convert ang value sa naka-declare na type ng parameter.

| Uri ng parameter | Isinusulat ng OSC |
| --- | --- |
| Float | Ang mismong numero. Ang `T` ay `1` at ang `F` ay `0` |
| Int | Ang numero na ni-round sa pinakamalapit na buong numero |
| Bool | `true` kapag `0.5` o higit pa ang value |
| Trigger | Nagti-trigger kapag `0.5` o higit pa ang value, at nire-reset kapag mas mababa rito |

Dumaraan ang pagsulat mula sa OSC sa parehong setter ng parameter na ginagamit ng menu ng Advanced Avatar Settings, kaya nag-a-update rin ang mga menu (tingnan ang detalye sa [Mga Setter ng Parameter](/avatars/parameter-setters/)). Sa parameter nakasalalay kung maipapasa ang pagbabago sa ibang manlalaro, gaya ng makikita sa talahanayan.

| Parameter | Pagsulat mula sa OSC | Nakikita ng ibang manlalaro |
| --- | --- | --- |
| Karaniwang pangalan sa avatar na naka-enable ang Advanced Avatar Settings at pasok sa budget sa pag-sync | Inilalapat | Oo |
| Pangalang nagsisimula sa `#` | Inilalapat | Hindi, lokal lamang |
| Trigger | Inilalapat | Hindi, hindi nagsi-sync ang mga trigger |
| Lampas sa budget sa pag-sync o naka-off ang Advanced Avatar Settings ng avatar | Inilalapat | Hindi |
| Isa sa mga core parameter (`GestureLeft`, `Grounded` at iba pa) o parameter na kontrolado ng animation curve | Nilalaktawan | |

Batay ang talahanayan sa [Mga Parameter ng Animator](/avatars/animator-parameters/) at [Pagsubaybay sa mga parameter ng AAS](/avatars/aas-bookkeeping/). Hindi awtomatikong sine-save sa profile ang mga value na isinulat gamit ang OSC. Kung ano ang mga value ng mga entry sa menu sa oras ng pag-save ng profile, iyon ang nase-save.

Iniuulat ng laro ang isang naka-declare na parameter sa tuwing aktuwal na nagbabago ang value nito gamit ang sariling setter ng parameter ng laro. Kabilang dito ang mga core parameter gaya ng `GestureLeft` o `MovementY`, mga pagbabago mula sa menu, animator driver, parameter stream, trigger, Lua at mga pagsulat mula sa OSC na iniuulat pabalik sa nagpadala. Hindi iniuulat ang pagsulat na inuulit lamang ang huling value o anumang direktang nagtatakda ng value sa `Animator` ng Unity. Ipinapadala lamang ang bawat parameter kapag naiiba ang value nito sa huling ipinadala. Nire-reset ang talaang iyon kapag nagpapalit ng avatar, kaya iniuulat muli ang bawat value kapag isinulat sa bagong avatar.

## Pag-scale [#scaling]

Humihiling ang `/avatar/eyeheight` ng taas ng mata sa metro. Nilalaktawan ang kahilingan kung hindi finite ang numero. Kung finite ito, nililimitahan ang value sa `0.01` hanggang `10000` metro. Mas malawak ito kaysa sa `0.2` hanggang `5` metro na pinapayagan ng slider sa laro, na siya ring mga value na iniuulat ng `/avatar/eyeheightmin` at `/avatar/eyeheightmax`. Hindi maaaring paliitin ng mga world ang alinman sa dalawang range sa kasalukuyang build (tingnan ang [Range](/avatars/scaling-and-culling/#range)). Ipinaliliwanag sa [Pag-scale at Culling](/avatars/scaling-and-culling/) kung paano nagiging scale ng avatar ang taas na ito.

## Face tracking [#face-tracking]

Tumatanggap ang `/tracking/face/v1` ng iisang blob argument na eksaktong 102 byte, tig-iisang byte bawat shape ng Unified Expressions. Nilalaktawan ang ibang format at pinakabagong blob lamang sa bawat frame ang ginagamit. Binabasa ito ng mga OSC module para sa eye at mouth tracking. Puwede ring dumating ang mga float ng face tracking sa `/avatar/parameters/`.

Ipinapadala ng laro ang `/avatar/avatarfullfacetracking` bilang `true` kapag may component na [CVR Face Tracking](/cck/components/cvr-face-tracking) ang kasalukuyang avatar, wala itong naka-sync na parameter na may prefix na `v2/` (o naglalaman ng `/v2/`), at tumatakbo ang OSC module para sa eye o mouth tracking. Mababasa ng nagpapadalang app ang flag na ito upang pumili sa blob at sa magkakahiwalay na parameter. Nasa [Face tracking gamit ang OSC](/avatars/osc-face-tracking/) ang pagkakasunod-sunod ng mga byte sa blob, mga pangalan ng parameter at mga karagdagang entry na `v2/` na inililista ng OSCQuery.

## Mga address ng input [#input-addresses]

Nagpapasa ang `/input/<name>` sa isang source ng input na gumagana kasabay ng keyboard at mga controller. Tinutugma ang mga pangalan anuman ang laki ng titik. Nananatili ang bawat value hanggang may bagong ipinadala, kaya mananatiling nakapindot ang button hanggang magpadala ng `F` o `0`.

### Mga axis [#axes]

Tumatanggap ang axis ng float, int o numeric na string. Nililimitahan ang value sa `-1` hanggang `1`.

| Pangalan | Epekto |
| --- | --- |
| `Horizontal` | Paggalaw pakaliwa (negatibong value) at pakanan (positibong value). |
| `Vertical` | Paggalaw paatras (negatibong value) at pasulong (positibong value). Ipinapasa rin sa input para sa pag-arangkada at pagpreno. |
| `LookHorizontal` | Pagliko pakaliwa at pakanan. Sa desktop mode lamang. |
| `LookVertical` | Pagtingin pababa at pataas. Sa desktop mode lamang. Inaayon ang scale sa mouse sensitivity ng manlalaro. |
| `MoveHoldFB` | Value ng scroll na ginagamit sa pagtulak at paghila ng mga hawak na object. |
| `GripLeftValue`, `GripRightValue` | Analog grip, na muling nililimitahan sa `0` hanggang `1`. |

### Mga button [#buttons]

Tumatanggap ang button ng `T`/`F`, int na `0` o `1`, float na `0` o `1`, o mga string na `0`, `1`, `true` o `false`. Tinatanggihan ang ibang value. Karamihan sa mga button ay kumikilos sa pagpindot (pagbabago mula off patungong on).

| Pangalan | Epekto |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Gumagalaw habang nakapindot, idinaragdag ang paggalaw sa mga axis. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Lumiliko habang nakapindot. Sa desktop mode lamang. |
| `Jump` | Tumatalon habang nakapindot. Nagpapalipad din paitaas sa flight mode. |
| `Run` | Tumatakbo nang mabilis habang nakapindot. |
| `Crouch`, `Prone` | Nagto-toggle ng pagyuko o pagdapa sa pagpindot. Nagpapalipad din pababa ang `Crouch` habang nakapindot. |
| `UseLeft`, `UseRight` | Nag-i-interact (trigger) gamit ang kamay na iyon. |
| `GrabLeft`, `GrabRight` | Kumakapit gamit ang kamay na iyon. Sa VR lamang gumagana ang `GrabLeft`. |
| `DropLeft`, `DropRight` | Sapilitang binibitawan ang hawak na pickup. Sa desktop mode, parehong binibitawan ng dalawa ang iisang hawak na object. |
| `QuickMenuToggleLeft` | Binubuksan o isinasara ang Quick Menu. |
| `QuickMenuToggleRight` | Binubuksan o isinasara ang Main Menu. |
| `Voice` | Kumikilos bilang voice key. Parehong ipinapasa ang pagpindot at ang state habang nakapindot, kaya gumagana sa push-to-talk at toggle. |
| `IndependentHeadTurn` | Malayang paglingon ng ulo habang nakapindot. Pindutin nang dalawang beses nang mabilis upang i-toggle ito. |
| `Zoom` | Nagzo-zoom habang nakapindot. |
| `Reload` | Nire-reload ang mga menu at HUD. |
| `ToggleNameplates`, `ToggleHUD` | Nagto-toggle ng mga nameplate o HUD. |
| `SwitchMode` | Tinatanggap, ngunit walang kumikilos batay rito sa kasalukuyang build ng laro. |
| `ToggleFlightMode` | Nagto-toggle ng flight. |
| `Respawn` | Nagre-respawn. |
| `ToggleCamera` | Nagto-toggle ng portable camera. |
| `ToggleSeated` | Nagto-toggle ng seated play. |
| `PanicButton` | Itinatago ang avatar ng lahat ng ibang manlalaro at inaalis ang lahat ng prop. Maaaring kailangang sumali muli sa instance upang maibalik ang mga ito. |
| `QuitGame` | Isinasara ang laro. |

### Mga value [#values]

Tumatanggap ng float, int o numeric na string ang value. Inilalapat lamang ito kapag iba sa naunang ipinadala.

| Pangalan | Uri sa OSCQuery | Epekto |
| --- | --- | --- |
| `Emote` | `i` | Pine-play ang emote na may numerong iyon (nagsisimula sa `-1`, kaya itinuturing ding pagbabago ang unang `0`). |
| `Toggle` | `i` | Itinatakda ang toggle state. |
| `GestureLeft`, `GestureRight` | `f` | Itinatakda ang value ng galaw ng kamay na iyon ayon sa scale na ipinaliwanag sa [Mga Galaw ng Kamay](/avatars/hand-gestures/). |

Nakalista ang lahat ng 44 na pangalan ng input sa ilalim ng `/input` sa OSCQuery bilang mga write-only na node.

## ChatBox

May dalawang address ang ChatBox. Parehong kailangang naka-enable ang ChatBox at naka-on ang Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, naka-on bilang default) upang magamit ang mga ito. Kapag naka-off ang setting na ito, hindi rin nakikita ng manlalaro ang mga mensahe mula sa OSC ng iba, maliban kung may itinakdang override para sa partikular na user.

| Address | Mga argument | Epekto |
| --- | --- | --- |
| `/chatbox/input` | `s` na mensahe, `T`/`F` para ipadala agad, kasunod ang mga opsyonal na `T`/`F` para sa tunog ng abiso (default na off), `T`/`F` para ipakita sa ChatBox bubble (default na on), `T`/`F` para ipakita sa history window (default na off) | Kapag false ang flag para sa agarang pagpapadala, binubuksan ang keyboard ng manlalaro na nakalagay na ang text. Kapag true, ipinapadala agad ang mensahe. |
| `/chatbox/typing` | `T`/`F` para sa pagta-type, kasunod ang opsyonal na `T`/`F` para sa tunog ng abiso (default na off) | Ipinapakita o itinatago ang typing indicator sa itaas ng manlalaro. |

Kailangang boolean talaga ang mga flag. Tinatanggihan ang mga int. Kapag mali ang bilang o type ng mga argument ng mensahe sa ChatBox, may warning sa log na nagsisimula sa `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` o `Attempted to set ChatBox typing notify value` at tinutukoy ang maling argument kahit naka-off ang verbose logging. Sumusunod ang mga mensaheng ipinadala sa paraang ito sa mga karaniwang limitasyon ng ChatBox. Hanggang 256 character, hanggang 1300 byte kapag na-encode (hanggang 4 na byte ang bawat character na wala sa ASCII), at hanggang 4 na mensahe sa anumang 10 segundo (itinatapon ang mga sobra nang walang abiso). Inaalis ang mga control character maliban sa mga line break at tab, at nakikita ng ibang manlalaro ang mga mensahe mula sa OSC sa kulay teal na bubble.

## Halimbawa ng simpleng tool [#a-minimal-tool]

Ginagamit ng maikling halimbawang ito sa Python ang package na `python-osc`. Nagtatakda ito ng float at bool na parameter sa avatar at nagpapadala ng mensahe sa ChatBox. Kumakatawan ang `HairColor-r` at `HatOn` sa mga parameter na naka-declare sa avatar.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Upang mabasa ang mga iniuulat ng laro, makinig sa sending port.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Pagsubok ng setup [#testing-your-setup]

Buksan ang log ng laro (nasa [Mga log ng laro](/logs/) ang lokasyon nito) at hanapin ang mga sumusunod na linya.

| Linya sa log | Kahulugan |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | Nagsisimula ang server gamit ang mga port at pangalan ng service na ito. |
| `OSC Server started successfully` | Nakikinig na ang server. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Ginagamit ng ibang program ang port. Isara ito o gumamit ng `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | May nahanap na app ang OSCQuery, na nakatatanggap na ngayon ng mga palabas na mensahe. |
| `Ignoring the service <name> because it's another ChilloutVR client` | May nahanap na ibang ChilloutVR client ang OSCQuery at wala itong ipinapadalang mensahe rito. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Sa verbose logging lamang. Tinanggap ang mensahe. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Sa verbose logging lamang. Mali ang address, o mali ang bilang o type ng mga argument. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Sa verbose logging lamang. Nag-ulat ng value ang laro. |

Kapag tinanggap ng laro ang pagsulat sa parameter na hindi naka-declare sa avatar, lumalabas pa rin ang linyang `[Receiving] Found handler` ngunit wala nang kasunod na nangyayari. Kung pagkatapos tanggapin ang pagsulat sa naka-declare na parameter ay walang kasunod na linyang `[Sending]` para sa parehong parameter, read-only ang parameter (core parameter o kontrolado ng curve) o hindi nagbago ang value. Upang masuri kung ano ang nakikita ng ibang manlalaro, tingnan ang avatar mula sa pangalawang client. Kung nasa parehong PC ang pangalawang client, kailangan nito ng sariling `--osc-listener-port=` dahil ginagamit na ng unang client ang port 9000. Kapag default na prefix ng pangalan ng service ang gamit, hindi nito natatanggap ang mga mensahe mula sa OSC ng unang client gamit ang OSCQuery.
