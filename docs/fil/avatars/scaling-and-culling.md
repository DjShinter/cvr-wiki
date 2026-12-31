---
title: "Pag-scale at Culling"
description: "Universal avatar scaling sa ChilloutVR (range, generic na avatar, lumang scaling, OSC), culling, pagpapakita ng Lookalike, pag-unload ng remote na avatar."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "b5d2b85bf110"
---

Puwedeng baguhin sa laro ang laki ng anumang avatar, kahit walang scaling menu na ginawa ang creator. Puwede ring itago ang anumang remote na avatar, palitan ito ng Lookalike o bawasan ang network data nito kapag hindi ito kailangan ng manlalarong tumitingin. Nakabatay sa dalawang prosesong ito ang root scale, pag-andar ng Animator at galaw ng mukha ng avatar sa screen ng ibang manlalaro.

## Universal scaling [#universal-scaling]

Sa universal scaling, maaaring pumili ng taas ang gumagamit ng anumang avatar. Taas ng mata ng avatar sa metro ang tinutukoy rito. Sa pag-upload at pag-load ng avatar, ginagamit ng laro ang Y ng View Position ng [CVR Avatar](/cck/components/cvr-avatar) bilang natural na taas ng mata ng avatar. Dito ibinabatay ang bawat scale.

### Range [#range]

Depende sa pinagmulan ng kahilingan ang lawak ng range na pinapayagan.

| Pinagmulan | Range | Gamit |
|--------|-------|---------|
| Manlalaro | `0.2` m hanggang `5` m | Avatar Height slider sa Main Menu (nagsisimula sa `0.25` m), reset button nito, galaw ng kamay para sa pag-scale at Copy Height button sa pahina ng manlalaro |
| OSC | `0.01` m hanggang `10000` m | `/avatar/eyeheight`, tingnan ang [OSC at OSCQuery](/avatars/osc/) |

Hindi malilimitahan ng mga world ang pag-scale sa kasalukuyang build. May nakalaang range ng taas para sa world at opsyon upang i-disable ang manual scaling. Iniuulat ang mga ito ng OSC bilang `/avatar/eyeheightmin`, `/avatar/eyeheightmax` at `/avatar/eyeheightscalingallowed`, pero walang paraan sa CCK, Lua o WASM para itakda ang mga ito, kaya palaging `0.2`, `5` at `true` ang mababasang value. Mababasa ng mga script ang taas pero hindi ito maitatakda. Sa Lua, gamitin ang `Avatar` `GetHeight`. Sa WASM, gamitin ang `GetInitialHeight()` at `GetCurrentHeight()` sa isang `CVR.Player`, halimbawa, `LocalPlayer.PlayerObject.GetCurrentHeight()` (tingnan ang [Mga binding ng CVR](/wasm/api/cvr-bindings)).

Sa VR, gawin ang grip gamit ang dalawang kamay (magkuyom ng kamao) at ilapit ang mga ito sa isa't isa o paglayuin para mag-scale. Kapag naka-off ang Invert Scale Gesture, tumataas ang avatar sa paglapit ng dalawang kamay at bumababa sa paglayo ng mga ito. Baligtad ang paglalarawan nito sa tooltip ng setting sa menu. Kapag Grip + Trigger ang napili sa Avatar Scale Gesture, pindutin din ang dalawang trigger. Habang ginagawa ang gesture, ipinapakita ng laro ang taas sa pagitan ng mga kamay at eksaktong itinatapat ang taas sa natural na taas ng avatar kapag nalampasan ito.

### Paglalapat ng scale [#how-the-scale-is-applied]

Sa client ng gumagamit ng avatar, itinatakda ng laro kada frame ang scale ng root ng avatar sa lahat ng tatlong axis. Ang value nito ay ang Y ng root scale noong na-upload ang avatar, na minumultiply sa napiling taas na hinati sa natural na taas ng mata. Y lamang ng root scale ang ginagamit, kaya nagiging pare-pareho ang scale sa lahat ng axis habang aktibo ang universal scaling kahit dati itong magkakaiba. Pagkatapos magbago ang scale, ina-adjust ng laro ang laki ng character collider (hindi bababa sa `0.05`), play space, portable camera, mga menu at mga ray ng controller.

Taas ng mata ang ipinapadala sa ibang manlalaro. Inilalapat ito ng kanilang mga client sa kopya ng avatar sa parehong paraan, batay sa taas ng mata at root scale ng kopya. Ina-adjust din ang player capsule upang magkaroon ng taas na hindi bababa sa `0.5` m at radius na `height / 6` (hindi bababa sa `0.05` m).

Kasama rito ang mga generic na avatar. Bawat client ng ibang manlalaro ay nag-scale sa root ng generic na avatar batay sa taas ng mata ng gumagamit at sa taas ng View Position ng avatar, pero kung higit lamang sa zero ang taas ng View Position. Kailangan pa rin ng humanoid na avatar para sa pag-pose gamit ang network IK. Kung hindi ma-set up ng laro ang IK para sa avatar sa client ng gumagamit (sa praktika, kapag walang humanoid na Avatar ang `Animator`), ipinapadala ng client ang avatar sa iba bilang generic. Walang network IK ang kopya sa kanilang client, at sa mga sitwasyong karaniwang nagre-render ang client ng humanoid na Lookalike o fallback na pigura bilang kapalit nito, generic na pamalit na modelo ng laro ang ipinapakita (tingnan ang [Mga Lookalike](/avatars/lookalikes)).

Nasa Settings > Interactions > Avatar Scaling ang mga sumusunod na setting ng manlalaro:

| Setting (key) | Default | Kahulugan |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | naka-on | Hinahayaang manaig ang sariling scaling animation ng avatar, tingnan ang seksiyon sa ibaba. |
| Persistent Height (`AvatarScalingPersistHeight`) | naka-off | Pinapanatili ang napiling taas kapag nagpapalit ng avatar at nagre-restart ng laro. Kapag naka-off, nagsisimula ang bawat avatar sa sarili nitong taas ng mata. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | naka-off | Binabaligtad ang direksiyon ng galaw upang tumaas ang avatar kapag pinaglayo ang mga kamay. |
| Smooth Scaling (`AvatarScalingSmooth`) | naka-off | Unti-unting lumilipat sa bagong taas sa halip na biglang magbago. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip o Grip + Trigger. |

Naka-save bilang `AvatarHeight` ang huling napiling taas (`0` kapag walang naka-save).

### Mga lumang scaling animation [#legacy-scaling-animations]

May mga lumang avatar na nagbabago ng sariling laki sa pag-animate ng root scale gamit ang toggle o slider sa menu. Sinasalungat ito ng universal scaling, kaya sinusubaybayan ng laro ang mga pagbabago sa root scale. Kapag naka-on ang Detect Legacy Scaling at may pagbabago sa root scale na hindi isinulat ng laro, mahigit isang segundo pagkatapos ng huling pagbabago sa universal scale, lumilipat ang laro sa legacy mode. Humihinto ang laro sa pag-override ng root scale, hinahayaang gumana ang animation at itinatakda ang naka-save na taas ayon dito. Dahil iyon ang taas na natatanggap ng ibang manlalaro, nakikita rin nila ang laki ng avatar ayon sa animation.

Sa susunod na paggamit ng slider, gesture o OSC, muling umiiral ang universal scaling at ino-override nito ang animation. Kapag naka-off ang Detect Legacy Scaling, tuloy-tuloy ang universal scaling at walang epekto ang mga animation ng root scale. Hindi rin gumagana ang detection sa unang segundo matapos ma-load ang avatar, kaya mao-override ang anumang root scale na itinakda ng default na state.

### Mga OSC endpoint [#osc-endpoints]

Puwedeng gamitin ang OSC para ma-access ang scale. Nakalista rin sa OSCQuery ang mga read-only na value. Nasa [OSC at OSCQuery](/avatars/osc/) ang iba pang saklaw ng OSC.

| Address | Direksiyon | Uri | Kahulugan |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | papasok at palabas | float | Kasalukuyang taas ng mata sa metro. Itinatakda ang taas sa pagpapadala ng isang float. Ipinapadala ito ng laro tuwing nagbabago ang taas at matapos magpalit ng avatar. |
| `/avatar/eyeheightmin` | palabas | float | Pinakamababang taas na maaaring piliin ng manlalaro. |
| `/avatar/eyeheightmax` | palabas | float | Pinakamataas na taas na maaaring piliin ng manlalaro. |
| `/avatar/eyeheightscalingallowed` | palabas | bool | Kung pinapayagan ang manual scaling. Palaging `true` sa kasalukuyang build, tingnan ang [Range](#range). |

### Pag-set up ng scaling sa avatar [#what-to-do-as-a-creator]

1. Itakda ang View Position sa [CVR Avatar](/cck/components/cvr-avatar) sa tapat ng mga mata. Ito ang taas ng mata na batayan ng bawat scale, kaya magiging masyadong maliit ang avatar sa anumang napiling taas kung masyadong mataas ang viewpoint. Mahalaga rin ito sa mga generic na avatar, dahil ang mga generic na avatar lamang na may taas ng View Position na higit sa zero ang sine-scale ng mga client ng ibang manlalaro.
2. Alisin ang mga toggle at slider para sa laki na nag-a-animate ng root scale. Gumagana ang universal scaling para sa lahat ng manlalaro, at hindi kailanman makikita ng mga manlalarong naka-off ang Detect Legacy Scaling ang naturang animation.
3. Kung kailangan ng effect na nagbabago sa laki ng isang bahagi ng avatar, i-animate ang isang child object sa halip na ang root. Root lamang ang ino-override. Gawin din ito para sa position at rotation. Ibinabalik ng laro ang local position at rotation ng root matapos tumakbo ang `Animator`, sa client ng gumagamit ng avatar at sa client ng lahat ng iba pang manlalaro (tingnan ang [Mga Override Slot at Layer](/avatars/override-slots-and-layers)), kaya child lamang gaya ng armature ang maigalaw gamit ang animation.

Para subukan ito, igalaw ang Avatar Height slider at obserbahan ang avatar sa salamin. Suriin din gamit ang pangalawang client kung pareho ang laki na nakikita ng ibang manlalaro.

## Culling ng remote na avatar [#remote-avatar-culling]

Para sa bawat remote na manlalaro, nagpapasya ang bawat client kung ire-render ang avatar at kung gaano karaming network data ang hihingin nito.

### Mga camera na isinasaalang-alang [#cameras-that-count]

Sinusuri ng laro ang bawat remote na manlalaro ayon sa view ng lokal na manlalaro at sa portable camera at path mode nito habang ginagamit ang mga ito. Kaya itinuturing na nasa screen ang mga manlalarong kinukunan ng mga ito kahit nakatingin sa ibang direksiyon ang lokal na manlalaro. Walang iba pang camera na kasama sa pagsusuri, kabilang ang mga salamin at ang mga camera sa mga world o prop. Kapag naka-on ang Cull Avatars by View, nakatago rin sa salamin o sa screen ng camera sa world ang isang manlalarong nasa labas ng view ng lokal na manlalaro (tingnan sa ibaba).

Nasa view ang isang manlalaro kapag nasa loob ng `3` m ng alinman sa mga camera na iyon ang root nito, o kapag mas mababa sa humigit-kumulang 101 digri ang anggulo mula sa direksiyon ng tingin ng isang camera (dot product na hindi bababa sa `-0.2`). Malawak na cone ang sinusuri rito sa halip na frustum. Sa lahat ng paliwanag sa ibaba, sinusukat ang distansya mula sa pinakamalapit na camera na kasama sa pagsusuri.

### Bakit naka-cull ang avatar? [#why-an-avatar-gets-culled]

May setting para sa bawat dahilan sa ibaba sa Settings > Content Filters > Avatar Distance Disabling ng manlalarong tumitingin. Kapag naka-off ang tatlo, walang avatar na itinatago dahil sa culling, pero naka-on na ang pagtatago batay sa distansya sa mga default na setting. Sa bago o ni-reset na settings file, naka-on ang Disable Avatars at Distance sa `25` m at naka-on ang Filter Friends. Sine-save ng laro ang lahat ng setting, kabilang ang mga default, kaya nananatili ang mga naka-save na value ng mga manlalarong mayroon nang settings file bago ang 2026.6.0. Kung hindi nila binago ang mga setting na ito, nananatili ang dating default, naka-off ang pagtatago batay sa distansya sa `10` m at hindi saklaw ang mga kaibigan. Ang nasa ibaba ay ang mga default sa kasalukuyang build ng laro.

| Dahilan | Setting (key) | Default | Tuntunin |
|--------|---------------|---------|------|
| Distansya | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), na may distansyang itinakda sa Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` hanggang `50` m) | naka-on, `25` m | Itinatago ang avatar kapag lumampas sa takdang distansya. Muling ipinapakita ang nakatagong avatar kapag nasa `0.5` m na ito sa loob ng limitasyon. |
| View | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | naka-off | Itinatago habang wala sa view. |
| Rank | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), na may bilang na itinakda sa Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5` hanggang `50`) | naka-off, `10` | Pinakamalalapit na avatar lamang hanggang sa takdang bilang ang ipinapakita. May `1.5` m na bentahe ang mga avatar na ipinapakita na upang hindi paulit-ulit na lumitaw at mawala sa hangganan. |

Naka-on bilang default ang Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`), kaya saklaw din ng distance at rank culling ang mga kaibigan gaya ng ibang manlalaro. Kapag in-off ito ng manlalarong tumitingin, hindi na saklaw ng distance at rank culling ang mga kaibigan at hindi sila kasama sa bilang ng rank. Wala na ang dating opsyon na magpakita ng placeholder na avatar sa malayo. Lookalike na ngayon ang ipinapakita bilang kapalit ng nakatagong avatar.

Hiwalay ang culling ng mga nameplate. Ipinapakita ang nameplate habang nasa view at nasa loob ng `25` m ang manlalaro.

### Mga yugto ng culling ng avatar [#what-happens-when-an-avatar-is-culled]

Habang nakatago ang avatar dahil sa distansya o rank, nire-render ng client ng manlalarong tumitingin ang [Lookalike](/avatars/lookalikes) o fallback na pigura bilang kapalit ng avatar. Nakabatay sa network IK ang pose nito, basta nasa view ang manlalaro o naka-off ang Cull Avatars by View. Walang nire-render para sa manlalarong itinago dahil sa Cull Avatars by View.

1. Sa frame na na-cull ang avatar, itinatakda ng laro ang core parameter na `IsAnimatorEnabled` sa `false` at minsan pang nag-evaluate ang Animator gamit ang value na iyon. Gamitin ito upang ilagay ang avatar sa isang state na angkop na manatiling nakapirmi (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters)).
2. Sa susunod na frame, dini-deactivate ang root GameObject ng avatar at lumilitaw ang Lookalike bilang kapalit nito. Pinananatili ng Animator ang state nito habang naka-disable.
3. Habang nakatago ang avatar, humihinto ang client sa paglalapat ng mga core parameter mula sa data ng galaw ng manlalaro at sa pagtanggap ng mga value ng [Advanced Avatar Settings](/avatars/aas-bookkeeping) nito.
4. Kapag muling ipinakita ang avatar, bumabalik ito sa dulo ng frame matapos maisulat dito ang pose para sa frame na iyon mula sa network. Kasabay nito ang pagkawala ng Lookalike. Ina-activate ulit ang root, bumabalik ang `IsAnimatorEnabled` sa `true`, inilalapat ang pinakabagong mga value ng Advanced Avatar Settings, muling isinusulat ang lahat ng core value at sapilitang ino-on ang `CancelEmote` nang isang frame.

Dahil inactive ang root, humihinto ang lahat ng nasa avatar, kabilang ang Animator, Dynamic Bones at Magica Cloth (tingnan ang [Dynamics](/avatars/dynamics)), mga constraint ng Unity, particle, audio source, ilaw, Lua script at pag-update ng Custom Render Texture, pati ang anumang tumatakbo lamang habang aktibo ang GameObject nito. Ang mga nasa labas ng avatar ang patuloy na gumagana, kabilang ang boses ng manlalaro, player capsule collider (na ina-adjust pa rin ang laki batay sa taas ng manlalaro), nameplate, posisyon ng root, Lookalike na ipinapakita bilang kapalit ng avatar at network data (tingnan ang [Interest sa Network IK](#network-ik-interest)).

Kung nanatiling nakatago ang avatar dahil sa distansya o rank nang mas matagal sa itinakda sa Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, default na `60`, itakda sa `0` upang manatiling naka-load ang mga avatar), ganap itong ina-unload ng laro at muling dina-download at binubuo kapag bumalik sa saklaw. Hindi nag-u-unload ng avatar ang view culling. Nananatili ang Lookalike habang naka-unload ang avatar. Kapag bumalik sa saklaw ang manlalaro, ipinapakita sa nameplate nito ang status na Queued, Downloading N% at Loading hanggang bumalik ang avatar. Muling nagsisimula sa unang state ang ni-reload na avatar at muling sine-set up ang mga component nito. Habang nakatago ang manlalaro dahil sa alinman sa tatlong dahilan, ipinagpapaliban ang pag-download ng avatar nito, kaya Lookalike muna ang makikita para sa manlalarong sumali nang malayo hanggang makapasok ito sa saklaw.

Patuloy na gumagana ang mga animation ng remote na avatar na hindi nakatago kahit wala sa screen ang lahat ng renderer nito. Itinatakda ng laro sa Always Animate ang `Animator` ng bawat avatar, sa lokal na avatar at sa mga kopya ng ibang manlalaro, kaya patuloy na tumatakbo ang state machine at patuloy na ina-update ang mga bone. Tanging ang distance, view at rank culling ng laro ang nagpapahinto rito sa pag-deactivate ng buong avatar.

Kapag naka-on ang Dehumanize Remote Avatars (nasa parehong seksiyon, naka-off bilang default), inaalis ng client ng manlalarong tumitingin ang humanoid rig sa mga avatar ng ibang manlalaro na may hanggang 256 layer at 1024 parameter habang kinokontrol ng network IK ang mga ito. Ibinabalik ang rig habang nagpe-play ang mga ito ng emote at pinananatili ang state ng Animator. Nagbababala ang menu na maaaring pansamantalang matigil ang emote at ma-reset ang mga transition na kasalukuyang nagpe-play.

## Interest sa Network IK [#network-ik-interest]

Bukod sa pagtatago ng avatar, mas kaunting tracking data ng isang manlalaro ang natatanggap ng client ng manlalarong tumitingin habang mas malayo ito sa mga camera na kasama sa pagsusuri. Mas nababawasan pa ang data habang nakatago ang avatar o wala ito sa view. Ang server ang nagtatakda ng eksaktong mga range ng distansya.

Para lamang sa mga manlalarong nasa view hinihingi ang data ng face tracking, eye tracking at mga daliri. Habang bumababa ang interest, unang inaalis ang face at eye tracking, kasunod ang data ng mga daliri. Sa pinakamababang level, halos data na lamang ng root ang ipinapadala, at nililimitahan ang dalas ng mga update ng katawan. Para sa nakatagong manlalarong ipinapakita bilang Lookalike, nananatili sa normal na dalas para sa distansya nito ang pagtanggap ng mga update ng katawan, pero walang data ng mukha, mata o daliri. Sa mga nakatagong manlalaro na walang anumang nire-render (nasa labas ng view habang naka-on ang Cull Avatars by View) lamang inilalapat ang mas mababang interest para sa nakatagong avatar.

Kapag hindi na kasama ang data ng mukha sa interest ng isang remote na avatar, dini-disable ng laro ang lip sync at galaw ng mata nito. Humihinto ang pag-update ng mga viseme, pagkurap, galaw ng mata at mga value ng [face tracking gamit ang OSC](/avatars/osc-face-tracking) sa kopyang iyon hanggang muling lumapit at mapunta sa view ang manlalaro. Isaalang-alang ito sa paggawa ng mga effect na umaasa sa mga parameter ng face tracking, dahil hindi makikita ng mga manlalarong nasa malayo o ng mga manlalarong nakatalikod sa avatar ang galaw ng mga ito.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Parameter ng Animator](/avatars/animator-parameters) ang `IsAnimatorEnabled` at iba pang core parameter. Tinatalakay sa [Mga Lookalike](/avatars/lookalikes) ang nakikita ng ibang manlalaro bilang kapalit ng nakatagong avatar, at nasa [OSC at OSCQuery](/avatars/osc) ang iba pang saklaw ng OSC. Sa [CVR Avatar](/cck/components/cvr-avatar) itinatakda ang View Position.
