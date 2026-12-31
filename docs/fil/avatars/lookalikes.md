---
title: "Mga Lookalike"
description: "Kapag nakatago ang avatar, ito ang nakikita ng iba: Lookalike ng bawat na-upload na avatar at fallback na pigura. Mga setting at pagsubok ng Lookalike."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Ang Lookalike ay magaang kopya ng na-upload na avatar na ginagawa ng mga server ng ChilloutVR. Ipinapakita ito ng laro sa ibang manlalaro bilang kapalit ng avatar habang dina-download ito, kapag nakatago dahil sa distansiya, kapag bina-block ng kanilang mga filter, o kapag walang bersiyon para sa kanilang platform. Walang kailangang i-set up sa Unity, ngunit ang may-ari ang nagpapasiya kung matatanggap ito ng ibang manlalaro, kaya mahalagang malaman kung ano ang kayang ipakita ng Lookalike.

## Katangian ng Lookalike [#what-a-lookalike-is]

Walang component o setting para sa Lookalike sa CCK 4.0.3-Preview.2. Ginagawa ito ng mga server mula sa na-upload na avatar. Kapag gumamit ng avatar, dina-download ng client ng bawat manlalarong maaaring makakita ng Lookalike nito ang Lookalike gaya ng ibang content, upang handa ito kapag hindi ipinapakita ang avatar mismo. Dina-download pa rin ang Lookalike kahit lumampas ang avatar sa mga limitasyon sa laki na itinakda ng tumitinging manlalaro, dahil sa avatar lamang umiiral ang mga limitasyong iyon.

May hanggang tatlong antas ng detalye ang Lookalike. Bawat antas ay may isang mesh na may isang compressed na texture na hanggang 8192 × 8192 pixel ang sukat. Para sa humanoid na avatar, naka-skin ang mesh sa kopya ng armature ng avatar. Para sa generic na avatar, static na model ito. Nakaimbak din sa file ang viewpoint at voice point.

Sariling shader ng laro ang ginagamit sa pag-render ng Lookalike at hindi kailanman ang mga material ng avatar. Naiilawan ito ng mga light at light probe sa world. Hindi ginagamit ang mga reflection probe. Sa PC, may full shading ang antas na may pinakamaraming detalye at nakakagawa at nakakatanggap ito ng mga realtime na anino. Gumagamit ng lighting sa bawat vertex at walang anino ang dalawang mas simpleng antas at ang lahat ng antas sa Android. Nire-render ang mga Lookalike ng ibang manlalaro sa layer na `PlayerNetwork` (10), gaya ng kanilang mga avatar, kaya ipinapakita rin ang mga Lookalike sa mga salamin at camera na nagpapakita ng ibang manlalaro.

## Pagpapakita sa ibang manlalaro [#when-other-players-see-it]

Para sa bawat remote na manlalarong hindi nakikita ang avatar, pumipili ang bawat client ng isa sa tatlong katawan: Lookalike ng manlalaro, fallback na pigura o generic na pamalit. Built-in na pamalit ng laro ang fallback na pigura. Kinukulayan ito ayon sa primary at secondary na kulay ng manlalaro at gumagalaw gaya ng Lookalike.

| Sitwasyon sa client ng tumitinging manlalaro | Nakikita ng tumitinging manlalaro |
| --- | --- |
| Nasa queue, dina-download o inihahanda ang avatar, o naghihintay ang kopya nito sa client ng gumagamit ng avatar | Lookalike ng avatar |
| Itinatago ng Avatar Distance Disabling ang avatar (Disable Avatars at Distance o Max Shown Avatar Limit), pati pagkatapos itong i-unload ng Unload Hidden Avatars After | Lookalike ng avatar, habang nasa view nila ang gumagamit ng avatar o naka-off ang Cull Avatars by View |
| Itinatago ng Cull Avatars by View ang gumagamit ng avatar dahil wala ito sa view nila | Wala |
| Bina-block ng setting na Show Avatars for, limitasyon sa laki ng download o decompressed na data, o filter para sa tag na Flashing Effects, Screen Effects o Jumpscare ang avatar | Lookalike ng avatar |
| Walang magagamit na bersiyon para sa kanila (halimbawa, avatar para sa PC lamang na tinitingnan sa Android), hindi magagamit ng kanilang laro ang upload, o pinoproseso pa ito ng mga server | Lookalike ng avatar |
| Pinili nila ang Force Lookalike para sa manlalaro o sa avatar | Lookalike ng avatar |
| Walang available na Lookalike dahil walang ipinadala para sa avatar (halimbawa, dahil ini-off ito ng may-ari), o hindi na-download o nabasa ang file nito | Fallback na pigura |
| Hindi kasama ang gumagamit ng avatar sa kanilang setting na Show Lookalikes for | Fallback na pigura |
| Pinili nila ang Force Hide para sa avatar | Fallback na pigura |
| Bina-block nila ang avatar dahil sa mature content o sa tag na Explicit, Suggestive, Violence, Gore o Horror, at hindi minarkahan ng may-ari na wala sa bake ang alinman sa mga tag ng avatar | Fallback na pigura |
| Inalis ang avatar o naka-pause ang pagproseso nito sa server | Fallback na pigura |
| Gumagamit ang manlalaro ng avatar mula sa Build & Test o pini-preview ang sariling Lookalike | Fallback na pigura (Lookalike lamang kung may ipinadala ang server) |
| Nabigong mag-load ang kopya nila, nabigo ang pagproseso sa server, o iniulat ng client ng gumagamit ng avatar na hindi nito ma-load ang avatar | Fallback na pigura bilang pulang hologram |

Habang naglo-load pa ang avatar at walang Lookalike na ipinapakita bilang kapalit (hindi kasama ang gumagamit ng avatar sa setting, walang Lookalike para sa avatar, o naglo-load pa ang Lookalike mismo), hologram ang anyo ng fallback na pigura.

Kapag gumagamit ng generic na avatar o ng avatar na hindi ma-set up ng sariling client ang IK, pinapalitan sa mga client ng ibang manlalaro ang humanoid na Lookalike o fallback na pigura ng generic na pamalit na model ng laro, na naka-scale sa taas ng manlalaro (tingnan ang [Pag-scale at Culling](/avatars/scaling-and-culling)). Ginagamit nang walang pagbabago ang Lookalike na mula sa generic na avatar, at hindi kailanman pinapalitan ang pulang hologram na tanda ng pagkabigo.

Kung naging available lamang ang Lookalike habang ginagamit na ang avatar, ipapalit ito ng mga client ng ibang manlalaro sa sandaling maipadala ito ng server. Habang itinatago ng kanilang mga setting sa culling ang gumagamit ng avatar, ipinagpapaliban din ng kanilang laro ang pag-download ng avatar, kaya Lookalike pa rin ang nakikita hanggang sa muling pumasok sa saklaw ang manlalaro.

## Paggalaw [#how-it-moves]

Sa bawat frame, mula sa network IK ng gumagamit ng avatar ang pose ng Lookalike. Sumusunod ang mga humanoid na bone nito, kabilang ang mga daliri, sa pose na natatanggap ng laro ng tumitinging manlalaro. Sumusunod din ang balakang sa pose mula sa network, maliban sa maikling sandali pagkatapos magpalit ng katawan ang client ng gumagamit ng avatar, kung kailan nananatili ang balakang sa rest position. Nananatili sa rest pose ang mga bone sa labas ng humanoid rig (buhok, buntot, tainga, palda, accessory).

Walang blendshape ang Lookalike, kaya hindi ito nagpapakita ng mga ekspresyon ng mukha, viseme, pagkurap o galaw ng mata. Walang tumatakbong feature ng avatar dito, kabilang ang mga toggle, animation ng material, particle, light, audio, Dynamic Bones, Magica Cloth, constraint at script.

Kinokopya ng mga daliri nito ang pose ng mga daliri ng avatar mula sa network IK, kaya nakikita rito ang anumang epekto ng mga animation ng galaw o finger tracking sa mga daliri ng avatar, ngunit habang natatanggap lamang ng laro ng tumitinging manlalaro ang data ng mga daliri. Kailangang nasa view at sapat na malapit ang gumagamit ng avatar. Kapag Lookalike ang ipinapakita para sa isang manlalarong nakatago dahil sa distansiya o rank, data ng katawan lamang ang hinihingi ng laro ng tumitinging manlalaro, kaya hindi na sumusunod ang mga daliri. Tinatalakay ang mga galaw sa [Mga Galaw ng Kamay](/avatars/hand-gestures).

Nakabatay ang laki nito sa kasalukuyang taas ng mata ng gumagamit ng avatar, kaya umiiral dito ang universal scaling. Static na model na naka-scale sa taas ng manlalaro ang Lookalike na mula sa generic na avatar. Habang ipinapakita ang Lookalike, nasa itaas ng ulo nito ang nameplate ng manlalaro, at sumusunod sa ulo nito ang boses at viewpoint.

## Mga antas ng detalye [#detail-levels]

Nakabatay ang antas na nakikita ng tumitinging manlalaro sa taas ng Lookalike sa screen. Inihahambing ang buong taas nito sa taas ng screen ayon sa nakikita mula sa pinakamalapit na camera na isinasaalang-alang sa culling (tingnan ang [Mga camera na isinasaalang-alang](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Antas na may pinakamaraming detalye | Mula sa humigit-kumulang 6% ng taas ng screen | Mula sa humigit-kumulang 18% |
| Gitnang antas | Mula sa humigit-kumulang 2% | Mula sa humigit-kumulang 6% |
| Pinakasimpleng antas | Mas mababa roon | Mas mababa roon |
| Bilang ng mga Lookalike na sabay-sabay nasa antas na may pinakamaraming detalye | Walang limitasyon | 20 |
| Full shading at mga realtime na anino | Antas na may pinakamaraming detalye | Wala |
| Budget sa oras para sa pagbuo ng mga Lookalike, bawat frame | 2 ms | 1 ms |

Inuuna ng laro ang pag-load ng dalawang mas simpleng antas. Nilo-load lamang ang antas na may pinakamaraming detalye habang sapat ang laki ng Lookalike sa screen upang kailanganin ito, at ina-unload ito humigit-kumulang 10 segundo matapos itong huling kailanganin. Maaaring lumipas ang ilang sandali bago luminaw ang Lookalike kapag may lumapit dito, at sa mataong instance, maaaring ilang frame muna ang lumipas bago lumitaw ang mga bagong Lookalike.

## Mga tag at filter ng content [#content-tags-and-filters]

Ginagamit ng laro ng tumitinging manlalaro ang Lookalike kung ang lahat ng dahilan ng hindi pagpapakita ng avatar ay kabilang sa mga sumusunod. Naglo-load pa ang avatar o nakatago dahil sa Avatar Distance Disabling, sa setting na Show Avatars for, sa limitasyon sa laki ng download o decompressed na data, sa filter para sa tag na Flashing Effects, Screen Effects o Jumpscare, sa incompatible o pinoproseso pang upload, sa paggamit ng avatar mula sa Build & Test o pag-preview ng Lookalike, o sa Force Lookalike. Bukod dito, kailangang saklaw ng setting na Show Lookalikes for ng tumitinging manlalaro ang gumagamit ng avatar, maliban kung pinili ng tumitinging manlalaro ang Force Lookalike para rito.

Itinatago rin ng mature content (avatar na may tag na `Explicit` o `Gore` kapag naka-off ang mature content sa tumitinging manlalaro) at ng mga filter para sa tag na `Explicit`, `Suggestive`, `Violence`, `Gore` at `Horror` ang Lookalike, maliban kung minarkahan ng may-ari na walang tag ng avatar ang kasalukuyang bake. Kapag naka-on ang setting na iyon, pinapayagan ding ipakita ang Lookalike sa mga nabanggit na sitwasyon. Laging fallback na pigura ang matatanggap ng manlalarong pumili ng Force Hide para sa gumagamit ng avatar o nabigong i-load ang kopya ng avatar.

Ayon sa opisyal na pahina tungkol sa Lookalikes, natatago ang Lookalike kapag may naka-block na kahit anong tag ng content. Sa kasalukuyang build ng laro, totoo ito para sa Explicit, Suggestive, Violence, Gore at Horror, ngunit nakikita pa rin ang Lookalike ng manlalarong nagba-block ng Flashing Effects, Screen Effects o Jumpscare. Nasa [Pag-filter ng Content](/cck/content-filtering#mature-content-and-content-tags) ang buong pagkakasunod-sunod ng mga pagsusuri ng filter.

## Mga pagpipilian ng manlalaro [#what-players-choose]

| Pagpipilian | Lokasyon | Epekto |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (naka-save bilang `ContentFilterLookalikes`) | Nobody, Friends o Everyone (ang default). Sa Friends, kailangang kaibigan ng tumitinging manlalaro ang gumagamit ng avatar. Para sa sinumang hindi kasama, fallback na pigura ang ipinapakita sa halip na Lookalike. Agad na umiiral sa lahat ng nasa instance ang pagbabago sa setting o sa listahan ng mga kaibigan. |
| Avatar Visibility | Quick Menu, sa pahina ng manlalaro | Force Hide, Force Lookalike, Use Content Filter (ang default) o Force Show. |
| Pagpipilian sa self moderation para sa avatar | Setting ng self moderation ng avatar | May parehong pagpipilian para sa Lookalike, na umiiral sa lahat ng gumagamit ng naturang avatar. Nauuna ang pagpipilian para sa manlalaro kaysa sa itinakda para sa avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Ipinapakita bilang Lookalike ang mga avatar na itinatago nito. Para sa mga bagong setting, naka-on ito sa 25 m, kasama ang mga kaibigan (tingnan ang [Pag-scale at Culling](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Setting ng manlalaro (`GeneralPlayerHighlightCapsule`, naka-off bilang default, laging naka-on sa Android) | Kapag itinuro ang sinumang manlalaro, capsule ang naha-highlight sa halip ng avatar. Laging capsule ang naha-highlight para sa manlalarong ipinapakita bilang Lookalike o fallback na pigura. |

Laging ipinapakita ng Force Lookalike ang Lookalike ng naturang manlalaro, na may status na Lookalike, kahit hindi siya kasama sa Show Lookalikes for, at hindi kailanman dina-download ang kanyang avatar sa client ng tumitinging manlalaro. Ang tanging pagbubukod ay mature content. Kung may tag na `Explicit` o `Gore` ang avatar at naka-off ang mature content sa client ng tumitinging manlalaro, Mature ang status, at nakikita lamang ang Lookalike kung minarkahan ng may-ari na walang tag ng avatar ang bake at kasama sa Show Lookalikes for ang gumagamit ng avatar. Kung hindi, fallback na pigura ang ipinapakita. Sa Force Hide, fallback na pigura ang ipinapakita na may status na Self Moderation. Idinaragdag ng Force Show ang status na Shown kapag na-load na ang avatar.

## Status sa nameplate [#the-nameplate-status]

Makikita sa isang maikling linya ng status sa nameplate ang dahilan kung bakit hindi ipinapakita ang avatar ng manlalaro, pati ang progreso ng pag-load nito. Lumilitaw lamang ang linya habang nakikita ang nameplate mismo, kaya kailangang nasa view at nasa loob ng 25 m ang manlalaro. Walang status para sa manlalarong na-load na ang avatar ngunit nakatago dahil sa distansiya, maliban kung pinili ang Force Show para sa kanya (Shown) o naglo-load pa ang Lookalike na ipinapakita bilang kapalit (Loading). Ito ang eksaktong mga tekstong isinusulat ng laro:

| Status | Kundisyon |
| --- | --- |
| Queued | Naghihintay ng pagkakataong ma-download ang avatar, o naghihintay hanggang sa muling pumasok sa saklaw ang manlalaro. |
| Downloading N% | Dina-download ang avatar. |
| Loading | Na-download na ang avatar at inihahanda pa, o naglo-load pa ang Lookalike na ipinapakita bilang kapalit. |
| Waiting for wearer | Handa na ang kopya at naghihintay na ma-load ng client ng gumagamit ng avatar ang avatar at maipadala ang pose at mga setting nito (tingnan ang [Pagsubaybay sa mga parameter ng AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | Pinoproseso pa ng mga server ng ChilloutVR ang avatar. |
| Processing paused | Naka-pause ang pagproseso sa server para sa maintenance. |
| Failed to load | Hindi na-load ang bundle, nabigo ang paghahanda nito (halimbawa, hindi natapos ang pag-set up ng Lua o WASM script sa loob ng 30 segundo), nabigo ang pagproseso sa server, o iniulat ng client ng gumagamit ng avatar na hindi nito ma-load ang avatar. |
| Removed | Hindi na available ang avatar. |
| Incompatible | Walang magagamit na bersiyon para sa tumitinging manlalaro (maling platform, hindi suportadong bersiyon, walang valid na key), o gumagamit ang manlalaro ng avatar mula sa Build & Test o pini-preview ang sariling Lookalike. |
| Download size, Decompressed size | Lumampas ang avatar sa limitasyon ng tumitinging manlalaro sa laki ng download o decompressed na data. |
| Mature | May tag na `Explicit` o `Gore` ang avatar at naka-off ang mature content sa tumitinging manlalaro. |
| Lookalike | Pinili ng tumitinging manlalaro ang Force Lookalike. |
| Self Moderation | Pinili ng tumitinging manlalaro ang Force Hide para sa manlalaro o avatar. |
| Visibility | Itinatago ito ng setting na Show Avatars for ng tumitinging manlalaro. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Tag na bina-block ng filter ng tumitinging manlalaro. |
| Shown | Pinili ng tumitinging manlalaro ang Force Show at na-load na ang avatar. |
| Not logged in | Sariling nameplate sa login room. |

Kapag maraming dahilan, ipinapakita sa status ang unang dahilan sa pagkakasunod na Self Moderation, Visibility, at pagkatapos ay ang mga tag ayon sa pagkakasunod-sunod sa itaas, at idinaragdag ang ` +`, halimbawa `Visibility +`.

## Mga setting ng sariling Lookalike [#your-lookalike-settings]

May panel na Lookalike sa pahina ng mga detalye ng sariling na-upload na avatar. Wala nito para sa avatar ng ibang manlalaro. Ipinapakita ng panel ang Lookalike sa rest pose nito, sa antas na may pinakamaraming detalyeng na-load ng laro sa loob ng humigit-kumulang 5 segundo, at puwede itong paikutin sa pamamagitan ng pag-drag. May dalawang toggle ang panel, na nakaimbak sa mga server ng ChilloutVR para sa naturang avatar. Ang mga label sa ibaba ay ang mga ginagamit ng opisyal na dokumentasyon:

| Toggle | Epekto |
| --- | --- |
| Show my Lookalike to others | Tinutukoy kung matatanggap ng ibang manlalaro ang Lookalike. Kapag naka-off, wala silang matatanggap, kaya fallback na pigura ang ipinapakita sa halip na Lookalike. |
| My Lookalike has none of my avatar's tags | Pinapayagang makita ang Lookalike ng mga manlalarong makakakita sana ng fallback na pigura dahil sa mature content ng avatar o sa tag na Explicit, Suggestive, Violence, Gore o Horror. Para sa iisang bake ang toggle. |

Lumalabas ang isa sa mga mensaheng ito kapag nag-save:

| Mensahe | Kahulugan |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Na-save na ang mga setting. Matatanggap lamang ng mga manlalarong nasa parehong instance ang pagbabago pagkatapos magpalit ng avatar o muling sumali ang gumagamit ng avatar. |
| This lookalike was replaced. Check the new preview before confirming. | Pinalitan ng mas bagong bake ang tinitingnang bake. Ang bagong bake na ang ipinapakita ng panel. |
| Could not save lookalike settings. | Nabigong mag-save. |
| Unable to load your lookalike settings. Try again. | Hindi nakuha ng panel ang mga setting. |

Hindi maaaring humiling ng bagong bake mula sa laro mismo. Ipinaliliwanag sa opisyal na pahinang [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) kung paano nagbe-bake ng mga Lookalike ang mga server, kung paano humiling ng bagong bake sa Community Hub at kung aling mga material ang hindi maganda ang resulta kapag na-bake.

## Paggamit ng sariling Lookalike [#wearing-your-lookalike]

Sa pamamagitan ng Wear Lookalike sa panel, magagamit ang Lookalike ng avatar sa sariling client lamang, upang matingnan ito sa salamin at makagalaw gamit ito. Kailangang kasalukuyang ginagamit ang isang na-upload na avatar na tapos nang mag-load. Muling kinukuha ng laro ang mga setting, naghihintay nang hanggang 5 segundo para sa antas na may pinakamaraming detalye, saka pinapalitan ang avatar ng Lookalike sa humanoid rig na kinokontrol ng IK ng manlalaro (ginagamit bilang static na model ang Lookalike ng generic na avatar) at ipinapakita ang "Wearing lookalike locally".

| Mensahe | Kahulugan |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Walang na-upload na avatar na ginagamit, naglo-load pa ito, gumagamit ng avatar mula sa Build & Test, o may kasalukuyang preview. |
| No owner preview is available for this avatar on this platform. | Hindi nakuha ng laro ang mga setting ng Lookalike, o walang Lookalike ng avatar na ito para sa kasalukuyang platform. |
| The lookalike changed. Review the new bake first. | Nagbago ang bake mula nang buksan ang panel. Ang bago na ang ipinapakita ng panel. |
| Could not load the owner preview. | Nagkaroon ng error sa pagsisimula ng preview. |
| Failed to wear the lookalike. | Hindi na-load ang file o hindi nabuo ang rig. Sa ikalawang sitwasyon, muling nilo-load ang avatar. |

Habang nagpe-preview, nakikita ng ibang manlalaro ang gumagamit ng avatar bilang lokal na test. Fallback na pigura na may mga kulay ng manlalaro at status na Incompatible ang nakikita nila, at wala silang natatanggap na anumang setting ng avatar. Tinatapos ng Reload Avatar ang preview sa pamamagitan ng muling pag-load ng dating ginagamit na avatar. Natatapos din ang preview kapag nagpalit ng avatar.

## Sariling avatar habang naglo-load [#your-own-avatar-while-it-loads]

Habang dina-download at nilo-load ang sariling avatar, fallback na pigura na may mga kulay ng manlalaro ang ginagamit, na ipinapakita bilang hologram sa isang humanoid rig na kinokontrol ng sariling IK. Nananatili ang piniling taas sa pagpapalit ng katawan. Ipinapakita sa sariling nameplate ang status na Queued, Downloading N% at Loading. Kung hindi ma-load o naka-block ang avatar sa sariling client sa anumang dahilan maliban sa login room, pulang hologram na fallback na pigura ang ginagamit. Sa login room, ordinaryong fallback na pigura ang ginagamit, na may status na Not logged in. Hindi kailanman sinusuri ang sariling avatar ayon sa sariling mga limitasyon sa laki.

Sa desktop, nananatili ang offset ng view mula sa dating viewpoint habang ginagamit ang pigura para sa pag-load, at unti-unting lumilipat sa viewpoint ng bagong avatar kapag na-load na ito.

## Mga kayang ipakita ng bake [#what-a-bake-can-show]

Mula lamang sa bake ang hitsura ng Lookalike. May isang texture bawat antas na nire-render gamit ang shader ng laro. Hindi maaaring lumitaw dito ang anumang nangangailangan ng mga shader ng avatar habang tumatakbo ang laro, mga blendshape o animation nito, pati ang mga particle o anumang nire-render ng script. May Lookalike rin ang mga generic na avatar, at static ang mga ito.

Nakaimbak ang toggle para sa tag kada bake, kaya umiiral ito sa bake na nakita sa panel. Kapag nawawala, hindi available o sira ang Lookalike, fallback na pigura ang ipinapakita. Makikita pa rin ng isang manlalaro ang Lookalike ng avatar na walang bersiyon para sa kanyang platform kapag may available nito.

## Mga pointer, pag-highlight at script [#pointers-highlighting-and-scripts]

Kapag Lookalike o fallback na pigura ang ipinapakita para sa isang manlalaro sa client, wala roon ang alinman sa mga collider, pointer o contact ng kanyang avatar. Walang idinaragdag na ganoon ang laro sa pamalit na model. Player capsule lamang ang natitira, kaya hindi makakapag-trigger ng mga trigger o contact ang mga kamay at ulo ng manlalaro sa client na iyon hanggang sa ipakita ang avatar. Humanoid rig ang sariling ginagamit na fallback na pigura habang naglo-load ang avatar at nakakatanggap ito ng mga contact na ginagawa ng laro.

Walang nakikitang avatar ang mga script para sa manlalarong hindi naka-load ang avatar sa naturang client. Ibinabalik ng WASM na `Player.GetWornAvatar()` ang `null` habang naglo-load pa ang avatar, naghihintay sa gumagamit nito, naka-block o sinala ng filter, nakatakda sa Force Lookalike, o na-unload matapos maitago nang matagal. Para sa isang manlalarong Lookalike lamang ang ipinapakita dahil nakatago siya ayon sa distansiya o rank, ibinabalik pa rin nito ang avatar, na inactive ang root, hanggang sa ma-unload ang avatar (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters#scripting-view)). Nangyayari lamang ang mga event ng Lua para sa pag-load at pag-clear ng avatar kapag aktuwal na avatar ang ginagamit, at hindi kailanman para sa Lookalike o fallback na pigura. Sumusunod sa ulo ng Lookalike ang viewpoint at voice point ng remote na manlalaro (WASM na `Player.GetViewPoint()` at `GetVoicePoint()`) habang ipinapakita ito.

## Mga linya ng log [#log-lines]

Ipinaliliwanag ng mga linyang ito sa `Player.log` (tingnan ang [Mga log ng laro](/logs/)) kung bakit hindi lumitaw o hindi magamit ang Lookalike:

| Linya ng log | Kahulugan |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Hindi na-decrypt o nabasa ang na-download na file (kung nabigong mag-download ang Lookalike, `Unable to finish download job for lookalike/<id>` ang nakalagay sa log). Kabilang sa mga dahilan ang `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` at `Lookalike file ended early`. Kung nangyari ito sa unang pag-load ng Lookalike, fallback na pigura ang ipinapakita ng client na nagsulat ng log. Kung nangyari ito kalaunan para sa antas na may pinakamaraming detalye, nananatili ang Lookalike sa mas simple nitong mga antas. |
| `Lookalike for avatar <id> could not be created: <reason>` | Nabasa ang file, ngunit hindi na-set up ang isang antas. Umiiral ang parehong tuntunin. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (o `its rig could not be built`) | Nabigo ang Wear Lookalike. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Hindi nabuo ang rig para sa Wear Lookalike, halimbawa `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Nabigo ang preview sa panel ng Lookalike. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Nag-anunsiyo ang server ng avatar na nabigong iproseso. Isama ang job ID sa pag-uulat nito. |

## Pagsubok [#testing]

1. Buksan ang pahina ng mga detalye ng sariling na-upload na avatar, buksan ang panel ng Lookalike at paikutin ang preview upang suriin ang bake.
2. Pindutin ang Wear Lookalike at tumingin sa salamin habang gumagalaw upang makita kung paano bumabaluktot ang Lookalike.
3. I-reload ang avatar, pagkatapos ay sumali sa isang instance gamit ang pangalawang client o kasama ang isang kaibigan. Sa Quick Menu ng kabilang client, itakda sa Force Lookalike ang Avatar Visibility para sa gumagamit ng avatar at suriin kung nakikita roon ang Lookalike na may status na Lookalike. Gumawa ng mga galaw ng kamay malapit sa kabilang manlalaro. Sumusunod sa mga daliri ng avatar ang mga daliri ng Lookalike, ngunit hindi gumagalaw ang mukha nito.
4. Kung may mga tag ng content ang avatar, suriin mula sa account na nagba-block sa mga ito bago at pagkatapos baguhin ang toggle para sa tag. Tandaan na matatanggap lamang ng ibang manlalaro ang na-save na pagbabago pagkatapos magpalit ng avatar o muling sumali ang gumagamit ng avatar.
5. Ibalik ang Avatar Visibility sa Use Content Filter.

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Pag-scale at Culling](/avatars/scaling-and-culling) ang pagtatago ayon sa distansiya at mga generic na avatar, sa [Pag-filter ng Content](/cck/content-filtering) ang mga filter at pagkakasunod-sunod ng pagsusuri ng mga ito, at sa [Mga Tool sa Pagsusuri at Performance](/cck/testing-and-performance#local-test-avatars-and-other-players) ang nakikita ng ibang manlalaro habang nagsusubok.
