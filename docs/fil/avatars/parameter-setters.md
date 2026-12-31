---
title: "Mga Setter ng Parameter"
description: "Mga paraan ng pagbabago ng parameter ng Animator ng avatar sa runtime: Advanced Settings, OSC, trigger, stream, Lua at WASM, at kung alin ang nagsi-sync."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "d9a181474632"
---

Maraming paraan para baguhin ang mga parameter ng Animator ng avatar, gaya ng Advanced Settings menu, mga OSC app, mga CCK component sa avatar at mga script. Depende sa paraang ginamit at sa mismong parameter kung makikita rin ng ibang manlalaro ang pagbabago. Makatutulong ang pahinang ito kapag nagbabago ang value sa screen ng gumagamit ng avatar pero walang pagbabago sa screen ng ibang manlalaro, o kapag tila walang epekto ang pagsulat ng value.

## Mga paraan ng pagbabago ng parameter [#who-can-change-a-parameter]

| Paraan | Kailangang i-set up | Nakikita ng ibang manlalaro |
| --- | --- | --- |
| Advanced Settings menu, sa Quick Menu o Main Menu | Isang entry sa listahan ng Advanced Settings sa [CVR Avatar](/cck/components/cvr-avatar) | Oo |
| Mga profile at default na value ng menu | Wala. Ang manlalaro ang nagse-save ng mga profile at sa mga entry ng menu nagmumula ang mga default na value | Oo |
| OSC `/avatar/parameters/<name>` | Isang OSC app sa PC ng gumagamit ng avatar, tingnan ang [OSC](/avatars/osc/) | Oo |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Isang trigger area sa avatar na pinapasok ng mga pointer | Oo |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), na nakatakda ang Output sa Avatar Animator | Isang stream entry sa avatar, tingnan ang [Mga Parameter Stream](/avatars/parameter-streams/) | Oo |
| CVR Parameter Stream, na nakatakda ang Output sa Sub Animator | Isang stream entry na nakatutok sa ibang `Animator` sa loob ng avatar | Hindi |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) na nakatutok sa sariling `Animator` ng avatar | Isang driver na ang mga value ng slot ay binabago ng mga animation | Oo |
| State behaviour na [Animator Driver](/cck/state-behaviours/animator-driver) sa controller ng avatar | Mga task sa pagpasok at paglabas sa isang state | Oo, kapag tumatakbo ito sa client ng gumagamit ng avatar |
| Lua `SetParameter` | Isang Lua script, tingnan ang [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Oo para sa sariling avatar ng lokal na manlalaro, hindi para sa avatar ng iba |
| WASM | Hindi posible sa kasalukuyang scripting build, tingnan ang [Mga script na WASM](#wasm-scripts) | |

Ang "Oo" ay nangangahulugang isinusulat ang value sa client ng gumagamit ng avatar at nakakarating ito sa lahat ng iba pang manlalaro sa pamamagitan ng pag-sync ng Advanced Avatar Settings. Nangyayari lamang ito para sa parameter na may slot para sa pag-sync. Kailangang naka-check ang Advanced Settings sa CVR Avatar, hindi nagsisimula sa `#` ang pangalan ng parameter, hindi ito trigger, at pasok ito sa budget na 3200 bit ([Pagsubaybay sa mga parameter ng AAS](/avatars/aas-bookkeeping/)). Anumang paraan ng pagsulat ang gamitin, sa screen lamang ng gumagamit ng avatar nagbabago ang parameter na walang slot.

Sa sariling kopya lamang ng gumagamit ng avatar tumatakbo ang Parameter Stream at Advanced Avatar Settings Trigger. Tinatanggal ng laro ang dalawang component sa mga kopya ng avatar ng ibang manlalaro kapag nilo-load ang mga ito, kaya sa screen lamang ng gumagamit ng avatar nababago ng Sub Animator stream entry ang `Animator` na iyon.

Tumatakbo rin ang state behaviour na Animator Driver sa mga kopya ng avatar ng ibang manlalaro, kung saan sa sarili nilang kopya lamang nagkakaroon ng pagbabago, maliban kung naka-check ang Local Only. Saklaw ng talahanayan ng [Mga patakaran sa pag-sync](/cck/state-behaviours/animator-driver#sync-rules) ang bawat uri ng animator. Gayundin, ang CVR Animator Driver na nakatutok sa sariling `Animator` ng avatar ay nagsusulat sa parameter na iyon sa kopya ng bawat manlalarong nakakakita sa avatar tuwing binabago ng animation sa kopyang iyon ang slot.

## Mga patakarang sinusunod sa lahat ng paraan [#rules-every-path-shares]

Iisang paraan ng pagsulat ng parameter sa laro ang ginagamit ng menu, mga profile, OSC, trigger, Avatar Animator output ng stream, state behaviour na Animator Driver at Lua. Dito rin dumadaan ang CVR Animator Driver na nakatutok sa sariling `Animator` ng avatar, pero sa client lamang ng gumagamit ng avatar. Ipinapatupad ng laro ang mga sumusunod na patakaran sa pagsulat.

1. Kailangang eksaktong tumugma ang pangalan sa parameter ng `Animator` ng avatar, kasama ang paggamit ng malalaki at maliliit na titik. Hindi pinapansin ang pagsulat sa pangalang wala sa controller at walang lumalabas na mensahe.
2. Read-only ang 25 [core parameter](/avatars/animator-parameters/), gaya ng `GestureLeft` o `Grounded`, at anumang parameter na kontrolado ng animation curve. Hindi pinapansin ang pagsulat sa mga ito.
3. Kino-convert ang value sa nakatakdang type ng parameter. Direktang tinatanggap ng Float ang value, sa Int ay nira-round ito sa pinakamalapit na buong numero, nagiging `true` ang Bool sa `0.5` o mas mataas, at sine-set ang Trigger sa `0.5` o mas mataas at nire-reset kung mas mababa rito.
4. Nilalaktawan ang pagsulat ng float, int o bool kung inuulit nito ang huling value na isinulat ng laro, tingnan ang [Paglaktaw sa paulit-ulit na value](#repeated-values-are-skipped).
5. Nakakarating lamang sa ibang manlalaro ang isinulat na value kung sa client mismo ng gumagamit ng avatar ito isinulat at kung may slot para sa pag-sync ang parameter. Hindi kailanman nagsi-sync ang mga trigger.

May dalawang component na lumalaktaw sa ilan sa mga patakarang ito. Ginagawang `true` ng CVR Animator Driver ang Bool slot kapag higit lamang sa `0.5` ang value, at direktang nagti-trigger ang Trigger slot sa `Animator` tuwing nagbabago ang value nito sa anumang value na higit sa `0.5`, nang hindi dumadaan sa mga pagsusuri sa itaas. Direktang nagsusulat ang Sub Animator output ng Parameter Stream sa `Animator` nito. Tinatanggal ang decimal na bahagi ng mga Int value sa halip na i-round ang mga ito, nagiging `true` ang Bool sa `0.5` o mas mataas, hindi kailanman sinusulatan ang mga Trigger parameter at nilalaktawan ang mga parameter na kontrolado ng animation curve. Sa mga kopya ng avatar ng ibang manlalaro, direktang nagsusulat ang CVR Animator Driver sa kanilang `Animator`. Ang mga Float at Int slot ay lumalaktaw lamang sa mga parameter na kontrolado ng animation curve, habang walang nilalaktawang parameter ang mga Bool at Trigger slot. Kaya sa mga kopyang iyon, maaari ring baguhin ng driver slot ang core parameter gaya ng `Grounded` o ang bool na kontrolado ng animation curve.

## Paglaktaw sa paulit-ulit na value [#repeated-values-are-skipped]

Tinatandaan ng laro ang huling float, int at bool na value na isinulat nito sa bawat parameter at nilalaktawan ang pagsulat kung pareho ang value, nang hindi sinusuri ang kasalukuyang value sa `Animator`. Hindi ipinapadala ang nilaktawang value sa ibang manlalaro at hindi rin ito iniuulat sa OSC. Hindi saklaw ng patakarang ito ang mga trigger, na nagti-trigger sa bawat pagsulat.

Nagiging problema lamang ito kapag direktang binabago ng ibang mekanismo ang `Animator` nang hindi nalalaman ng laro, halimbawa, kapag direktang tinatawag ng Lua script ang mga setter ng `Animator` ng Unity. Pagkatapos nito, walang epekto ang muling pagsulat ng naunang value gamit ang alinmang paraan sa pahinang ito hanggang sa mag-iba ang value na isinusulat. Iwasang pagsamahin ang dalawang paraan ng pagsulat sa iisang parameter. Nakakalimutan ng laro ang mga naitalang value tuwing binubuo nitong muli ang controller, gaya ng kapag pinapalitan ng animation para sa pag-upo o pagkamatay ang laman ng isang [override slot](/avatars/override-slots-and-layers/), kapag muling ipinapakita ang nakatagong remote na avatar, at kapag tinatanggal o ibinabalik ng client ng manlalarong nakakakita sa avatar ang humanoid rig ng remote na avatar (Dehumanize Remote Avatars). Bago ang 2026.4.0, umaabot sa `Animator` ang bawat pagsulat ng value.

## Mga value na ipinapakita sa menu [#what-the-menus-show]

Sumusunod ang mga kontrol ng Advanced Settings sa Quick Menu at Main Menu sa mga pagbabagong ginawa mula sa mismong mga menu, OSC, trigger, Avatar Animator output ng stream, state behaviour na Animator Driver at Lua. Binabago ng CVR Animator Driver ang parameter nang hindi inaabisuhan ang mga menu, kaya maaaring lumang value ang ipakita ng entry sa menu kung sinusulatan din ng driver ang parameter nito.

Sa pahina ng mga setting ng avatar sa Main Menu, may toggle na Auto Apply Changes sa tabi ng button na Apply Changes (setting na `AvatarSettingsAutoApply`, naka-on bilang default). Kapag naka-off ito, sa preview na avatar lamang ng pahina makikita ang pagbabagong ginawa roon hanggang sa pindutin ng manlalaro ang Apply Changes. Saka lamang makakarating ang pagbabago sa aktuwal na avatar at sa ibang manlalaro.

## Mga script na WASM [#wasm-scripts]

Sa kasalukuyang scripting build (public-scripting, build 27800895), hindi maaaring magsulat ang WASM script sa mga parameter ng avatar. Sa script ng avatar, naglalabas ng exception ang bawat setter ng `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) dahil walang ibinibigay ang laro na context ng may-ari o sariling content sa mga script ng avatar. `WasmAccessDeniedException` ang tawag sa error sa log ng laro, pero `WasmScripting.WasmRemoteException` ang natatanggap ng script kasama ang mensahe mula sa laro, gaya ng `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`, kaya saluhin ito bilang `Exception` (tingnan ang [Mga exception sa script](/wasm/errors-and-debugging#exceptions-in-your-script)). Sa mga animator lamang sa loob ng sariling world o prop maaaring tawagin ng world o prop script ang mga setter na iyon, kaya hindi rin nito mababago ang avatar ng sinumang manlalaro. Gumamit ng Advanced Settings entry o Lua, na tumatakbo rin sa scripting build lamang. Gumagana ang pagbabasa ng mga parameter mula sa mga script ng world at prop, tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/#scripting-view).

## Pagsubok [#testing]

Para malaman kung aling mga pagsulat ang nagkakaroon ng epekto, i-on ang Settings > Implementation > OSC > Enable Verbose Logging. Itinatala ng laro ang bawat parameter ng avatar na ipinapadala nito sa OSC, at nagpapadala lamang ng parameter kapag aktuwal na nabago ang value nito sa pagsulat. Kaya walang entry sa log para sa pagsulat na nilaktawan o hindi pinansin (tingnan ang [OSC](/avatars/osc/)). Para masuri kung ano ang nakikita ng ibang manlalaro, sumali sa parehong instance gamit ang pangalawang client o magpatulong sa isang kaibigan (gamitin ang na-upload na avatar, dahil walang ipinapadalang mga value ng parameter ang Build & Test na avatar at lumalabas itong Incompatible sa ibang manlalaro). Mga value lamang na na-sync ang makikita sa kanilang kopya ng avatar, at wala sa mga value na nanatiling lokal.
