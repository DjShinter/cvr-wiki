---
title: "Pag-scale at Culling"
description: "Universal scaling ng avatar sa kasalukuyang build, kabilang ang range, paglalapat ng scale, mga lumang animation at mga OSC endpoint, pati ang culling at paglilimita ng network data ng remote na avatar."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Maaaring baguhin sa laro ang laki ng anumang avatar, may scaling menu man na ginawa ang creator o wala. Maaari ring itago ang remote na avatar o bawasan ang network data nito kapag hindi ito kailangan ng tumitinging manlalaro. Nakaaapekto ang dalawang prosesong ito sa root scale, Animator at galaw ng mukha ng avatar na nakikita ng ibang manlalaro.

## Universal scaling [#universal-scaling]

Sa universal scaling, maaaring pumili ang gumagamit ng taas para sa anumang avatar. Taas ito ng mata ng avatar sa metro. Sa pag-load, kinukuha ng laro ang Y ng View Position ng [CVR Avatar](/cck/components/cvr-avatar) bilang natural na taas ng mata at ibinabatay rito ang bawat scale. Nasa `ABI_RC.Systems.AvatarScaling.UniversalScaling` at `ABI_RC.Core.Player.PlayerSetup` sa `Assembly-CSharp.dll` ang scaling logic.

### Mga range [#range]

Ang pinagmulan ng request ang batayan ng pinapayagang range.

| Source | Range | Gumagamit |
|---|---|---|
| Manlalaro | `0.2` m hanggang `5` m, o ang mas makitid na range mula sa tuntunin ng world | Avatar Scale slider, scaling gesture, action sa pag-reset ng taas at button na Copy Height sa pahina ng manlalaro |
| Panlabas | `0.01` m hanggang `10000` m, o ang range na itinakda ng world | OSC `/avatar/eyeheight` at mga mod |
| World | `0.01` m hanggang `10000` m | Mga tuntunin ng world |

Maaaring ipagbawal ng tuntunin ng world ang manual scaling o paliitin ang range para sa manlalaro (parehong limitasyon ay nasa `0.2` hanggang `5` m). Nawawala ang mga tuntunin sa paglabas sa world. Kung world ang nagtakda ng taas, ibinabalik ang taas na huling pinili ng manlalaro. Sa kasalukuyang build, mga mod lamang ang makapagtatakda ng mga tuntuning ito. Wala ang kakayahang ito sa CCK, Lua o WASM. Habang hindi pinapayagan ang manual scaling, nilalaktawan ang mga request mula sa manlalaro at OSC. Mababasa ng mga script ang taas sa Lua `Avatar` `GetHeight`, WASM `GetInitialHeight` at `GetCurrentHeight` (tingnan ang [Mga binding ng CVR](/wasm/api/cvr-bindings)), pero hindi ito maitatakda mula sa script.

### Paglalapat ng scale [#how-the-scale-is-applied]

Sa lokal na client, isinusulat ng laro ang `localScale` ng root ng avatar kada frame.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

Ang `InitialScale` ay ang root scale noong na-upload ang avatar. Y lamang nito ang ginagamit, kaya nagiging pantay sa lahat ng axis ang dating hindi pantay na root scale habang aktibo ang universal scaling. Pagkatapos magbago ang scale, ina-adjust ng laro ang laki ng character collider (hindi bababa sa `0.05`), play space, portable camera, mga menu at mga ray ng controller.

Ipinapadala ang taas bilang taas ng mata sa network root data. Inilalapat ito ng ibang client sa kanilang kopya ng avatar sa parehong paraan, batay sa taas ng mata at root scale ng kopya. Ina-adjust din ang player capsule upang magkaroon ng taas na hindi bababa sa `0.5` m at radius na `height / 6` (hindi bababa sa `0.05` m). Sa humanoid na avatar lamang kinokontrol ang remote scale dahil nakasalalay ito sa network IK rig.

| Key ng setting | Default | Kahulugan |
|---|---|---|
| `AvatarHeight` | `0` (walang naka-save) | Huling piniling taas sa metro. |
| `AvatarScalingPersistHeight` | `false` | Pinapanatili ang taas sa pagpapalit ng avatar. Kapag naka-off, sa sariling taas ng mata nagsisimula ang bawat avatar. |
| `AvatarScalingSmooth` | `false` | Unti-unting lumilipat sa bagong taas. |
| `GestureAvatarScale` | `2` | Scaling gesture sa VR (`0` naka-disable, `1` grip, `2` grip at trigger). |
| `GestureAvatarScaleInvert` | `false` | Pinagpapalit ang galaw ng kamay na nagpapalaki at nagpapaliit. |
| `ControlScalingDetectLegacy` | `true` | Tinutukoy ang mga scaling animation na inilalarawan sa ibaba. |

### Mga lumang scaling animation [#legacy-scaling-animations]

Binabago ng mga lumang avatar ang sariling laki sa pag-animate ng `localScale` ng root gamit ang toggle o slider sa menu. Sinusubaybayan ito ng laro upang maiwasan ang salungatan sa universal scaling. Kapag naka-on ang legacy detection at nagkaroon ng pagbabago sa root scale na hindi isinulat ng laro, mahigit isang segundo matapos ang huling universal scale change, lumilipat ang laro sa legacy mode. Humihinto ito sa pag-override ng root scale, hinahayaang gumana ang animation at itinatakda ang naka-store na taas ayon dito (`initialEyeHeight * animatedScale.y / InitialScale.y`). Iyon ang taas na ipinapadala sa network, kaya nakikita rin ng ibang manlalaro ang laki mula sa animation.

Muling pumapalit ang universal scaling sa animation sa susunod na paggamit ng slider, gesture o OSC. Kapag naka-off ang legacy detection, laging umiiral ang universal scaling at walang epekto ang mga animation ng root scale. Hindi rin tumatakbo ang detection sa unang segundo pagkatapos mag-load ang avatar, kaya mao-override ang pagtatakda ng root scale sa isang default na state.

### Mga OSC endpoint [#osc-endpoints]

Inilalantad ng OSC avatar module ang scale. Nakalista rin sa OSCQuery ang mga read-only na value. Nasa [Face tracking gamit ang OSC](/avatars/osc-face-tracking) ang iba pang bahagi ng OSC.

| Address | Direksiyon | Uri | Kahulugan |
|---|---|---|---|
| `/avatar/eyeheight` | papasok at palabas | float | Kasalukuyang taas ng mata sa metro. Itinatakda ng ipinadalang float ang taas bilang external request. Ipinapadala ito ng laro kapag nagbago ang taas at pagkatapos magpalit ng avatar. |
| `/avatar/eyeheightmin` | palabas | float | Pinakamababang taas na mapipili ng manlalaro. |
| `/avatar/eyeheightmax` | palabas | float | Pinakamataas na taas na mapipili ng manlalaro. |
| `/avatar/eyeheightscalingallowed` | palabas | bool | `false` kapag ipinagbabawal ng tuntunin ng world ang scaling. Nilalaktawan ang pagsulat sa `/avatar/eyeheight` sa ganitong kaso. |

### Pag-set up ng scaling sa avatar [#what-to-do-as-a-creator]

1. Itakda ang View Position ng [CVR Avatar](/cck/components/cvr-avatar) sa mga mata. Ito ang taas ng mata na batayan ng bawat scale, kaya magiging napakaliit ng avatar sa anumang piniling taas kapag masyadong mataas ang viewpoint.
2. Alisin ang mga toggle at slider para sa laki na nag-a-animate ng root scale. Gumagana ang universal scaling para sa lahat, samantalang hindi nakikita ang scaling animation kapag naka-off ang legacy detection.
3. I-animate ang child object kung isang bahagi lamang ng avatar ang kailangang baguhin ang laki. Root lamang ang ino-override.

## Culling ng remote na avatar [#remote-avatar-culling]

Nagpapasya ang bawat client kung ire-render ang avatar ng bawat remote na manlalaro at kung gaano karaming network data ang hihingin. Nasa `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` at sa `CullingJob` nito ang code, kapwa sa `Assembly-CSharp.dll`.

### Mga camera na isinasaalang-alang [#cameras-that-count]

Sinusuri ng laro ang bawat remote na manlalaro laban sa view ng lokal na manlalaro (ang aktibong audio listener) at hanggang walong important camera. Nagrerehistro bilang important camera ang portable camera at path camera, kaya itinuturing na nasa view ang mga avatar na kinukunan ng mga ito kahit nakatingin sa ibang direksiyon ang lokal na manlalaro. Mga aktibo at naka-enable na camera lamang ang binibilang. Hindi kasama ang mirror.

Nasa view ang manlalaro kung nasa loob ng `3` m mula sa alinmang camera na iyon ang root nito, o kung wala pang humigit-kumulang 101 degree ang anggulo mula sa direksiyon ng tingin ng camera (dot product na hindi bababa sa `-0.2`). Malapad na cone ang saklaw ng pagsusuri. Ang distansiya sa mga susunod na seksiyon ay sinusukat mula sa pinakamalapit na camera na kasama sa pagsusuri.

### Bakit naka-cull ang avatar? [#why-an-avatar-gets-culled]

Pinipili ng tumitinging manlalaro kung itatago ang mga avatar. May setting sa content filter para sa bawat dahilan sa ibaba. Walang itinatagong avatar sa pamamagitan ng culling kapag naka-off ang tatlo.

| Dahilan | Key ng setting | Default | Tuntunin |
|---|---|---|---|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, na may distansiya sa `ContentFilterBlockAvatarsAtDistanceDistance` | naka-off, `10` m | Itinatago sa labas ng takdang distansiya. Muling lumilitaw ang nakatagong avatar kapag nakapasok nang `0.5` m sa saklaw. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | naka-off | Itinatago habang wala sa view. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, na may bilang sa `ContentFilterBlockAvatarsMaximumLimit` | naka-off, `10` | Tanging pinakamalalapit na avatar hanggang sa takdang bilang ang ipinapakita. May `1.5` m na bentahe ang mga nakikita na upang hindi magpalit-palit ang pagpapakita sa hangganan. |

Hindi saklaw ng distance at rank culling ang mga kaibigan maliban kung naka-on ang `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Hindi kasama sa bilang ng rank ang mga kaibigang hindi saklaw nito.

Hiwalay ang culling ng nameplate. Nakikita ang nameplate habang nasa view at nasa loob ng `25` m ang manlalaro.

### Mga yugto ng culling ng avatar [#what-happens-when-an-avatar-is-culled]

1. Sa frame na magsisimula ang culling, itinatakda ng laro ang core parameter na `IsAnimatorEnabled` sa `false` at minsan pang nagsusuri ang Animator gamit ang value na iyon. Gamitin ito upang ilagay ang avatar sa state na maaaring manatiling nakapirmi (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters)).
2. Sa kasunod na frame, dini-deactivate ng laro ang root GameObject ng avatar. Pinananatili ng Animator ang state habang naka-disable.
3. Habang nakatago ang avatar, tumitigil ang client sa paglalapat ng mga core parameter mula sa movement packet at nag-a-unsubscribe sa stream ng [Advanced Avatar Settings](/avatars/aas-bookkeeping) ng manlalaro.
4. Kapag muling ipinakita ang avatar, ina-activate ulit ang root, bumabalik sa `true` ang `IsAnimatorEnabled`, inilalapat ang mga naka-buffer na value ng AAS, muling isinusulat ang buong set ng mga core value at sapilitang ino-on ang `CancelEmote` nang isang frame.

Dahil inactive ang root, humihinto ang Animator, Dynamic Bones at Magica Cloth (tingnan ang [Dynamics ng Avatar at Prop](/avatars/dynamics)), mga Unity constraint, particle, audio source, ilaw, Lua script, mga update ng Custom Render Texture at anumang tumatakbo lamang habang aktibo ang GameObject nito. Patuloy na gumagana ang nasa labas ng avatar, kabilang ang boses ng manlalaro, player capsule collider (na ina-adjust pa rin batay sa taas sa network), nameplate, posisyon ng root at network data na may mas mababang interest.

Kung nanatiling nakatago ang avatar dahil sa distansiya o rank nang mas matagal sa `ExperimentalDormantAvatarSeconds` (default na `60`), ganap itong ina-unload ng laro. Muli itong dina-download at binubuo kapag bumalik sa saklaw. Hindi nag-a-unload ang view culling.

Saklaw pa rin ng sariling culling ng Unity ang mga nakikitang remote na avatar. Itinatakda ng laro ang Animator sa Cull Update Transforms, kaya tumatakbo pa rin ang state machine habang wala sa screen at walang sinusulat na bone kapag walang nakikitang renderer ng avatar.

## Interest sa Network IK [#network-ik-interest]

Hiwalay sa pagtatago, ipinapaalam ng bawat client sa server ng laro kung gaano karaming data ang kailangan nito para sa bawat remote na manlalaro. Kinakalkula ang interest ayon sa distansiya mula sa pinakamalapit na kasaling camera, kung iginuguhit ang avatar at kung nasa view ito. Gumagamit ng hysteresis na `0.5` m upang hindi pabago-bago ang value sa hangganan. Ipinapadala ang mga nagbagong value nang hindi mas madalas sa bawat `0.15` s. Binabawasan ng server ang laki at dalas ng network IK packet ng manlalaro ayon dito, gaya ng flow control para sa boses.

Para lamang sa mga manlalarong nasa view hinihingi ang data ng face tracking, eye tracking at mga daliri. Habang bumababa ang interest, unang inaalis ang face at eye tracking, pagkatapos ang mga daliri. Sa pinakamababang level, halos root na lamang ang laman ng packet at nililimitahan ang dalas ng body muscle update. May sarili at mas mababang interest ang nakatagong avatar. Bahagi ng protocol ng server ang eksaktong mga hakbang sa distansiya at hindi makikita sa `Assembly-CSharp.dll`.

Kapag hindi na kasama ang data ng mukha sa interest para sa remote na avatar, dini-disable ng laro ang mga component nito para sa lip sync at galaw ng mata. Humihinto sa pag-update sa kopyang iyon ang mga viseme, pagkurap, galaw ng mata at mga value ng [face tracking gamit ang OSC](/avatars/osc-face-tracking) hanggang muling lumapit at mapunta sa view ang manlalaro. Sa mga effect na umaasa sa mga parameter ng face tracking, hindi makikita ang galaw mula sa malayo o kung nasa likod ng tumitinging manlalaro ang avatar.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Parameter ng Animator](/avatars/animator-parameters) ang `IsAnimatorEnabled` at iba pang core parameter. Saklaw ng [Face tracking gamit ang OSC](/avatars/osc-face-tracking) ang iba pang bahagi ng OSC. Sa [CVR Avatar](/cck/components/cvr-avatar) itinatakda ang View Position.
