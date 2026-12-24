---
title: "OSC at OSCQuery"
description: "Mga OSC address na ginagamit ng ChilloutVR sa pagtanggap at pagpapadala ng mga parameter ng avatar, pagpapalit ng avatar at profile, taas ng mata, input, ChatBox at face tracking, kasama ang mga port, argument sa paglunsad at OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

May maliit na OSC server ang ChilloutVR. Sa pamamagitan nito, maaaring kontrolin ng mga program sa PC ang mga parameter ng avatar, magpalit ng avatar, magpadala ng input sa paggalaw at mag-type sa ChatBox. Ipinapadala naman ng laro sa mga program ang mga value ng parameter ng avatar. Magagamit ito sa pagbuo ng avatar para sa mga OSC tool gaya ng face tracking, pagsukat ng tibok ng puso, music visualizer at controller app, o sa paggawa ng mismong tool. Nasa [Face tracking gamit ang OSC](/avatars/osc-face-tracking/) ang mga pangalan ng parameter ng face tracking at ang detalye ng blob.

## Pag-enable ng OSC [#turning-osc-on]

Nasa **Settings > Implementation > OSC > Enable OSC** ang switch (setting na `ImplementationOSCServerEnabled`), at naka-on ito bilang default. Agad na nagsisimula o humihinto ang server kapag binago ito, kaya hindi kailangan ng restart. Ino-off at sine-save ng paglunsad gamit ang `--safe-mode` ang setting na ito. I-on muli pagkatapos ng safe mode session.

Nasa parehong seksiyon ang **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`, naka-off bilang default). Kapag naka-on ito, nakatala sa log ang bawat natanggap at ipinadalang message, ang mga message na walang module na tumanggap, at ang dahilan kung bakit tinanggihan ang isang value. Ito ang unang setting na dapat i-on kapag tila walang epekto ang isang tool.

## Mga port, host at argument sa paglunsad [#ports-host-and-launch-arguments]

Nakikinig ang laro para sa UDP sa bawat network interface at nagpapadala mula sa parehong socket, kaya mula sa listening port din ang mga sagot.

| Gamit | Default | Argument sa paglunsad | Mga tinatanggap na value |
| --- | --- | --- | --- |
| Listening port (tumatanggap ang laro) | `9000` | `--osc-listener-port=<port>` | `1` hanggang `65535` |
| Sending address (nagpapadala ang laro) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP address o hostname na minsang nire-resolve sa paglunsad. Unang address ang ginagamit. |
| Sending port | `9001` | `--osc-sender-port=<port>` | `1` hanggang `65535` |
| Prefix ng pangalan ng OSCQuery service | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Anumang text na may laman |

Itinatala sa log at nilalaktawan ang invalid na value o value na labas sa range, at nananatili ang default. Kung ginagamit na ng ibang program ang port 9000, mabibigo ang pagsisimula ng server at magpapakita ang log ng tagubiling pumili ng ibang port gamit ang `--osc-listener-port=`. Idagdag ang mga argument sa **Properties > General > Launch Options** ng laro sa Steam, gaya ng `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Kasabay ng server, sinisimulan din ng laro ang OSCQuery service (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` sa `OSCQuery.dll`). Binubuo ang pangalan nito ng prefix, gitling at anim na random na hex digit, gaya ng `ChilloutVR-GameClient-3FA91C`. Nagbabago ito sa bawat pagsisimula ng server. Prefix lamang ang pinapalitan ng `--osc-query-prefix=` at laging idinaragdag ang random na suffix. Magagamit ang ibang prefix sa mga OSC app na naghahanap ng partikular na pangalan ng service at hindi nakakakilala sa ChilloutVR.

Ina-advertise ng laro sa mDNS ang dalawang service, `_oscjson._tcp` (HTTP server) at `_osc._udp` (OSC listening port), parehong nasa `127.0.0.1`. Kaya para sa mga app sa parehong PC ang discovery. Pumipili ng bakanteng TCP port para sa HTTP sa pagsisimula at itinatala ito sa linyang nagsisimula sa `Starting OSCQuery Server on`.

| HTTP request | Ibinabalik |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (listening port), `OSC_TRANSPORT` (`UDP`) at mga sinusuportahang extension (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Buong address tree, na may mga node na `avatar`, `input` at `chatbox` |
| `GET /avatar` at anumang node sa ilalim nito | Ang hinihinging node, gaya ng `/avatar/parameters/<name>` o `/avatar/eyeheight` |
| `GET /input` at `/input/<name>` | Input node o isang input |

May `FULL_PATH`, `ACCESS` (`0` wala, `1` read-only, `2` write-only, `3` pagbabasa at pagsulat), `TYPE` (`f`, `i`, `T` o `s`) at `VALUE` ang bawat node, at kung minsan ay may `DESCRIPTION` at `RANGE` din. Muling binubuo ang avatar node sa bawat pag-load ng avatar. Kaya ang mga aktuwal na value ng parameter ang nasa `VALUE` at `1` ang `ACCESS` para sa mga parameter na hindi pinapayagang sulatan.

Naghahanap din ang laro ng ibang app na nag-a-advertise ng `_oscjson._tcp`. Binabasa nito ang `?HOST_INFO` at root tree ng bawat isa, at ipinapadala ang lahat ng palabas na message sa `OSC_IP` at `OSC_PORT` ng app bukod sa karaniwang sending address. Ang mga message sa ilalim ng `/avatar` ay ipinapadala lamang kung may `avatar` node ang tree ng app. Humihinto ang pagpapadala rito kapag umalis ang app sa mDNS.

## Mga uri ng value [#value-types]

| Uri ng OSC | Tag | Gamit sa laro |
| --- | --- | --- |
| 32-bit na float | `f` | Mga float na parameter, mga axis at taas ng mata |
| 32-bit na int | `i` | Mga int na parameter at value ng emote at toggle |
| Boolean | `T` o `F` | Mga bool na parameter, button at ChatBox flag |
| String | `s` | ID ng avatar, pangalan ng profile, text ng ChatBox at pangalan ng avatar |
| Blob | `b` | Blob ng face tracking |
| Walang argument | | Nagsusulat ng `1` ang `/avatar/parameters/<name>` kapag walang argument |

Tinatanggap ang mga bundle at hinihiwalay ang mga message sa loob ng mga ito. Walang pagkakaiba ang malaki at maliit na titik sa pagtutugma ng mga prefix na gaya ng `/avatar/parameters/` at `/input/`. Inilalagay sa queue ang mga message sa network thread at minsan bawat frame inilalapat sa main thread. Kapag puno ang queue (8192 message bawat uri ng parameter at 1024 bawat uri ng input), nilalaktawan ang mga sobra.

## Mga address ng avatar [#avatar-addresses]

Pinoproseso ng `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` ang mga address na ito at sa lokal na avatar lamang ang epekto.

### Mga natatanggap na message [#received]

| Address | Mga argument | Epekto |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Isang `f`, `i` o `T`/`F`, o wala | Sinusulatan ang parameter na `<name>`, gaya ng inilalarawan sa ibaba. |
| `/avatar/change` | `s` na ID ng avatar (GUID) | Lumilipat sa avatar na iyon. Nilalaktawan sa loob ng 3 segundo mula sa huling pagpapalit ng avatar sa OSC o kapag hindi GUID ang text. |
| `/avatar/profile/change` | `s` na pangalan ng profile | Nilo-load ang profile ng Advanced Avatar Settings. Nilo-load ng `default` ang mga default. Itinatala sa log at nilalaktawan ang hindi kilalang pangalan. |
| `/avatar/eyeheight` | `f` na metro | Itinatakda ang taas ng mata. Tingnan ang [Pag-scale](#scaling). |

### Mga ipinapadalang message [#sent]

| Address | Uri | Kailan |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` o `T`/`F`, ayon sa parameter | Sa tuwing may bagong value ang parameter, gaya ng nasa ibaba. |
| `/avatar/change` | `s` | Kapag natapos mag-load ang avatar, at kapag nagbago ang aktibong module ng eye o mouth tracking. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Pagkatapos mismo ng bawat `/avatar/change`. |
| `/avatar/profile/change` | `s` | Sa pag-load ng avatar at sa bawat pagbabago ng profile. `default` kapag walang aktibong profile. |
| `/avatar/eyeheight` | `f` | Sa pag-load ng avatar at kapag nagbago ang taas ng mata. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Sa pag-load ng avatar at kapag nagbago ang mga tuntunin sa scaling ng world. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Kapareho ng nasa itaas. |

### Para lamang sa OSCQuery [#oscquery-only]

Read-only na string ang `/avatar/name` na may pangalan ng kasalukuyang avatar. Mababasa ito sa OSCQuery, na nagre-refresh nito kapag muling binuo ang avatar node. Hindi ito ipinapadala ng laro bilang message. Mababasa rin sa OSCQuery ang `/avatar/avatarfullfacetracking`.

### Mga parameter [#parameters]

Eksaktong pangalan ng parameter ng Animator ang text pagkatapos ng `/avatar/parameters/`, kasama ang mga slash at laki ng titik. Halimbawa, sa address na `/avatar/parameters/v2/JawOpen` isinusulat ang value ng parameter na `v2/JawOpen`. Hinahanap ng laro ang pangalan sa Animator ng lokal na avatar. Kung hindi ito naka-declare, nilalaktawan ang message nang walang error kahit naka-on ang verbose logging. Naipapasa pa rin ang float sa mga module ng face tracking. Kaya gumagana ang OSC face tracking sa mga avatar na hindi nagde-declare ng bawat shape (tingnan ang [Face tracking gamit ang OSC](/avatars/osc-face-tracking/)). Tinatanggihan ang message na may higit sa isang argument o may string na argument.

Kino-convert ang value sa naka-declare na type ng parameter.

| Uri ng parameter | Isinusulat ng OSC |
| --- | --- |
| Float | Ang mismong numero. `1` para sa `T` at `0` para sa `F`. |
| Int | Ang numero na ni-round sa pinakamalapit na buong numero. |
| Bool | `true` kung `0.5` o higit pa ang value. |
| Trigger | Gumagana kung `0.5` o higit pa ang value. Nire-reset kung mas mababa. |

Dumaraan ang bawat pagsulat sa `PlayerSetup.ChangeAnimatorParam` na may source na `OSC`, gaya ng ginagamit ng menu ng Advanced Avatar Settings. Dahil dito, nag-a-update rin ang mga menu (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/)). Sa parameter nakabatay kung makararating ang pagbabago sa ibang manlalaro.

| Parameter | Pagsulat mula sa OSC | Nakikita ng ibang manlalaro |
| --- | --- | --- |
| Karaniwang pangalan sa avatar na naka-enable ang Advanced Avatar Settings at pasok sa sync budget | Inilalapat | Oo |
| Pangalang nagsisimula sa `#` | Inilalapat | Hindi, lokal lamang |
| Trigger | Inilalapat | Hindi, walang sync ang trigger |
| Lampas sa sync budget o naka-off ang Advanced Avatar Settings ng avatar | Inilalapat | Hindi |
| Isa sa mga core parameter (`GestureLeft`, `Grounded` at iba pa) o parameter na kontrolado ng animation curve | Nilalaktawan | |

Batay ang talahanayan sa [Mga Parameter ng Animator](/avatars/animator-parameters/) at [Pamamahala ng AAS](/avatars/aas-bookkeeping/). Hindi sine-save sa profile ang mga value na isinulat sa OSC.

Mula sa mga change event ng Animator manager ang mga palabas na message ng parameter. Iniuulat ng laro ang mga bagong value ng naka-declare na parameter na dumaan sa manager, kabilang ang mga core parameter gaya ng `GestureLeft` o `MovementY`, mga pagbabago mula sa menu, animator driver, parameter stream, Lua at mga pagsulat sa OSC na ibinabalik sa nagpadala. Hindi iniuulat ang direktang sumusulat sa `Animator` ng Unity, gaya ng mga contact, sensor at WASM. Ipinapadala lamang ang value ng parameter kung iba ito sa huling ipinadala. Nire-reset ang talaang iyon sa pagpapalit ng avatar, kaya iniuulat muli ang bawat value kapag isinulat sa bagong avatar.

## Pag-scale [#scaling]

Humihiling ang `/avatar/eyeheight` ng taas ng mata sa metro sa pamamagitan ng `ABI_RC.Systems.AvatarScaling.UniversalScaling`, na may source na `External`. Nilalaktawan ang request kapag false ang `/avatar/eyeheightscalingallowed` dahil ini-off ng world ang manual scaling, o kung hindi finite ang numero. Kung hindi, nililimitahan ito sa minimum at maximum na itinakda ng world, o sa `0.01` hanggang `10000` metro kung walang itinakda. Mas malawak ito kaysa sa `0.2` hanggang `5` metro na pinapayagan ng slider sa laro at iniuulat ng `/avatar/eyeheightmin` at `/avatar/eyeheightmax` kapag walang limitasyon mula sa world.

## Face tracking [#face-tracking]

Tumatanggap ang `/tracking/face/v1` ng iisang blob argument na eksaktong 102 byte, tig-iisang byte bawat shape ng Unified Expressions. Nilalaktawan ang ibang format at pinakabagong blob lamang ang ginagamit bawat frame. Binabasa ito ng mga OSC module para sa eye at mouth tracking. Maaari ring dumating ang mga float ng face tracking sa `/avatar/parameters/`.

Ipinapadala ng laro ang `/avatar/avatarfullfacetracking` bilang `true` kapag may face tracking ang kasalukuyang avatar, wala itong naka-sync na parameter na nagsisimula sa `v2/` o naglalaman ng `/v2/` sa pangalan, at tumatakbo ang OSC module para sa eye o mouth tracking. Mababasa ng nagpapadalang app ang flag upang pumili sa blob o mga indibidwal na parameter. Nasa [Face tracking gamit ang OSC](/avatars/osc-face-tracking/) ang pagkakasunod ng mga shape, mga pangalan ng parameter at karagdagang mga entry na `v2/` sa OSCQuery.

## Mga address ng input [#input-addresses]

Nagpapasa ang `/input/<name>` sa `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, isang input module na gumagana kasabay ng keyboard at mga controller. Walang pagkakaiba ang laki ng titik sa pagtutugma ng mga pangalan. Nananatili ang bawat value hanggang may bagong ipinadala, kaya mananatiling nakapindot ang button hanggang magpadala ng `F` o `0`.

### Mga axis [#axes]

Tumatanggap ang axis ng float, int o numeric string at nililimitahan ang value sa `-1` hanggang `1`.

| Pangalan | Epekto |
| --- | --- |
| `Horizontal` | Paggalaw pakaliwa (negative) at pakanan (positive). |
| `Vertical` | Paggalaw paatras (negative) at pasulong (positive). Ipinapasa rin sa input ng accelerate at brake. |
| `LookHorizontal` | Pagliko pakaliwa at pakanan. Sa Desktop mode lamang. |
| `LookVertical` | Pagtingin pababa at pataas. Sa Desktop mode lamang. Batay ang scale sa mouse sensitivity ng manlalaro. |
| `MoveHoldFB` | Value ng scroll na ginagamit sa pagtulak at paghila ng mga hawak na object. |
| `GripLeftValue`, `GripRightValue` | Analog grip na muling nililimitahan sa `0` hanggang `1`. |

### Mga button [#buttons]

Tumatanggap ang button ng `T`/`F`, int na `0` o `1`, float na `0` o `1`, o string na `0`, `1`, `true` o `false`. Tinatanggihan ang ibang value. Karamihan sa mga button ay kumikilos sa pagpindot, kapag nagbago ang state mula off patungong on.

| Pangalan | Epekto |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Gumagalaw habang nakapindot at idinaragdag sa mga axis. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Lumiliko habang nakapindot. Sa Desktop mode lamang. |
| `Jump` | Tumatalon habang nakapindot at lumilipad paitaas sa flight mode. |
| `Run` | Tumatakbo nang mabilis habang nakapindot. |
| `Crouch`, `Prone` | Nagto-toggle ng pagyuko o pagdapa sa pagpindot. Nagpapalipad din pababa ang `Crouch` habang nakapindot. |
| `UseLeft`, `UseRight` | Nag-i-interact (trigger) gamit ang kamay na iyon. |
| `GrabLeft`, `GrabRight` | Kumakapit gamit ang kamay na iyon. Sa VR lamang gumagana ang `GrabLeft`. |
| `DropLeft`, `DropRight` | Sapilitang binibitawan ang hawak na pickup. Sa desktop mode, parehong binibitawan ng dalawa ang iisang hawak na object. |
| `QuickMenuToggleLeft` | Binubuksan o isinasara ang Quick Menu. |
| `QuickMenuToggleRight` | Binubuksan o isinasara ang Main Menu. |
| `Voice` | Kumikilos bilang voice key. Parehong ipinapasa ang pagpindot at ang patuloy na paghawak, kaya gumagana sa push-to-talk at toggle. |
| `IndependentHeadTurn` | Malayang paglingon ng ulo habang nakapindot. Pindutin nang dalawang beses nang mabilis upang i-toggle. |
| `Zoom` | Nagzo-zoom habang nakapindot. |
| `Reload` | Nire-reload ang mga menu at HUD. |
| `ToggleNameplates`, `ToggleHUD` | Nagto-toggle ng mga nameplate o HUD. |
| `SwitchMode` | Tinatanggap, pero walang kumikilos batay rito sa kasalukuyang build ng laro. |
| `ToggleFlightMode` | Nagto-toggle ng flight. |
| `Respawn` | Nagre-respawn. |
| `ToggleCamera` | Nagto-toggle ng portable camera. |
| `ToggleSeated` | Nagto-toggle ng seated play. |
| `PanicButton` | Itinatago ang avatar ng lahat ng ibang manlalaro at inaalis ang lahat ng prop. Maaaring kailangang pumasok muli sa instance upang maibalik ang mga ito. |
| `QuitGame` | Isinasara ang laro. |

### Mga value [#values]

Tumatanggap ng float, int o numeric string ang value. Inilalapat lamang ito kapag iba sa naunang ipinadala.

| Pangalan | Uri sa OSCQuery | Epekto |
| --- | --- | --- |
| `Emote` | `i` | Pine-play ang emote na may numerong iyon. Nagsisimula sa `-1`, kaya itinuturing ding pagbabago ang unang `0`. |
| `Toggle` | `i` | Itinatakda ang toggle state. |
| `GestureLeft`, `GestureRight` | `f` | Itinatakda ang value ng gesture ng kamay na iyon ayon sa scale sa [Mga Galaw ng Kamay](/avatars/hand-gestures/). |

Nakalista ang lahat ng 44 na pangalan ng input sa ilalim ng `/input` sa OSCQuery bilang mga write-only na node.

## ChatBox [#chatbox]

Dalawang address ang pinoproseso ng `ABI_RC.Systems.OSC.Modules.OSCChatBoxModule`. Kailangang naka-enable ang ChatBox at naka-on ang **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, naka-on bilang default). Kapag naka-off ang setting na ito, hindi rin makikita ng manlalaro ang mga OSC message mula sa iba maliban kung may override para sa partikular na user.

| Address | Mga argument | Epekto |
| --- | --- | --- |
| `/chatbox/input` | `s` na message, `T`/`F` para ipadala agad, at mga opsyonal na `T`/`F` para sa tunog ng abiso (default na off), `T`/`F` para ipakita sa ChatBox bubble (default na on) at `T`/`F` para ipakita sa history window (default na off) | Kapag false ang flag sa agarang pagpapadala, binubuksan ang keyboard ng manlalaro na nakalagay na ang text. Kapag true, ipinapadala agad ang message. |
| `/chatbox/typing` | `T`/`F` para sa pagta-type, at opsyonal na `T`/`F` para sa tunog ng abiso (default na off) | Ipinapakita o itinatago ang typing indicator sa itaas ng manlalaro. |

Kailangang boolean ang mga flag. Tinatanggihan ang mga int. Sumusunod ang mga ipinadalang message sa karaniwang limitasyon ng ChatBox sa `ABI_RC.Systems.ChatBox.ChatBoxNetwork`, na hanggang 256 character, 1300 byte kapag na-encode at 4 na message sa anumang 10 segundo. Nilalaktawan nang walang abiso ang mga sobra. Inaalis ang mga control character maliban sa line break at tab. Nakikita ng ibang manlalaro ang mga OSC message sa teal na bubble.
