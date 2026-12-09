---
title: "Mga Tool sa Pagsusuri at Performance"
description: "Mga tool sa laro para sa pagsusuri at pag-optimize ng content, kabilang ang Shader Performance Viewer, mga babala sa non-SPI, MockHMD, runtime gizmo, lokal na test content, offline na prop at mga opsyon sa paglunsad."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

May mga tool sa ChilloutVR upang masuri ang content sa mismong laro, bukod sa editor ng Unity. Inilalarawan dito kung nasaan ang mga tool, kung ano ang ipinapakita ng mga ito at kung ano ang nakikita ng ibang manlalaro habang isinasagawa ang pagsusuri.

Nasa kategoryang Developer Tools ng tab na Toolbox sa Quick Menu ang karamihan sa mga tool sa rendering, kabilang ang Toggle MockHMD, Force Multi-Pass at pahina ng Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Ipinapakita ng Shader Performance Viewer ang gastos sa pagproseso ng shader bilang heatmap sa mismong view, sa desktop at VR. Buksan ang Quick Menu, pumunta sa Toolbox at pagkatapos sa Developer Tools, at buksan ang pahina ng Shader Performance Viewer. Nasa itaas ang malaking switch para i-on o i-off ito.

Nire-reload ang kasalukuyang world sa pag-on o pag-off ng viewer, at nala-lock ang switch nang 5 segundo pagkatapos ng bawat pagpindot. Sa unang pag-on sa bawat session, nagwa-warm up muna ang laro ng bawat shader bago mag-load ang world. Dahil dito, maaaring mas matagal ang unang reload. Nasa linya ng log na nagsisimula sa `Shader warmup completed in` ang tagal nito.

May apat na view ang viewer. Isa lamang ang aktibo sa bawat pagkakataon, at naka-gray ang button nito. Instructions ang default.

| View | Ipinapakita ng bawat pixel | Default na range ng heatmap |
| --- | --- | --- |
| Instruction Visualizer | Kabuuang bilang ng mga shader instruction na isinagawa para sa pixel, mula sa lahat ng draw na tumama rito. | 8192 |
| Texture Fetch Visualizer | Bilang ng mga texture sample operation na ginawa ng mga shader para sa pixel. | 256 |
| Overdraw Visualizer | Dami ng beses na sinulatan ang pixel. | 128 |
| Surface Instruction Visualizer | Bilang ng instruction sa huling draw na sumulat sa pixel. Sinusukat nito ang shader ng nakikitang surface, bukod sa mga nasa likod nito. | 2048 |

Ang slider na Heatmap Range ang nagtatakda ng value sa itaas na dulo ng heatmap. Exponential ang slider, na may range na `2^(16 × slider)`, mula 16 sa pinakamababang setting hanggang 65536 sa pinakamataas. Ipinapakita sa itaas nito ang kasalukuyang numero. Cyan ang anumang lampas sa range. Sa pagpili ng view, bumabalik ang slider sa default ng view na nasa talahanayan.

Maaaring gamitin ang viewer sa ganitong pagkakasunod.

1. I-load ang avatar o world at pumuwesto sa karaniwang lugar kung saan ito tinitingnan.
2. I-on ang viewer at hintaying mag-reload ang world.
3. Magsimula sa Surface Instruction upang matukoy ang material na may pinakamataas na gastos sa pagproseso. Lumipat sa Instructions upang makita ang pinagsamang gastos ng magkakapatong na transparent na effect.
4. Suriin sa Overdraw ang mga particle, hair card, fur shell at magkakapatong na transparent plane, dahil karaniwang sanhi ang mga ito ng paulit-ulit na pagsulat sa parehong pixel.
5. I-off ang viewer pagkatapos ng pagsusuri. Muli nitong ire-reload ang world.

## Content na walang suporta sa single pass instanced [#content-without-single-pass-instanced-support]

Gumagamit ang laro ng single pass instanced (SPI) stereo sa pag-render ng VR. Maaaring mali ang render ng lumang content na binuo bago ang pagbabagong iyon, halimbawa kung lumalabas ito sa isang mata lamang. Nag-iimbak ang API ng compatibility version para sa bawat upload (`NotSpi`, `ShouldBeSpi` o `Unity2022`, sa `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Nagbababala ang laro at gumagamit ng alternatibong pag-render para sa content na `NotSpi`. Mula sa upload ang flag at walang hiwalay na pagsusuri sa bawat shader para sa babalang ito.

| Lugar o sitwasyon | Nangyayari |
| --- | --- |
| Mga pahina ng detalye ng avatar at prop | Tinatanggap ng pahina na `NotSpi` ang upload upang makapagbabala ang menu bago gamitin ang avatar o i-spawn ang prop. |
| Mga detalye ng world | Dala rin ng data ng world ang flag. |
| Paglipat sa VR sa world na `NotSpi` | Nagbababala ang dialog na “NonSpi World Detected” na gagamit ng mas mabagal na multi-pass rendering at hindi papalitan ang mga shader ng avatar at prop sa world na ito. |
| World na `NotSpi` sa VR | Gumagamit ang laro ng manual na multi-pass fallback. |
| Mga avatar at prop na `NotSpi` sa SPI world sa VR | Pinapalitan ng laro ang mga shader ng pinakamalapit na magagamit na kapalit. Itinatala ito bilang linya ng asset filter na `AF0010` sa log, gaya ng inilalarawan sa [Mga Log ng Laro](/logs/). |
| Desktop | Walang isinasagawang pag-aangkop. |

Dumaraan ang pagpapalit ng material sa animation sa parehong shader filter na ginagamit sa unang material ng object, kaya pinapalitan din ang material na inilalagay ng animation.

Pinapagana ng Force Multi-Pass sa Developer Tools ang manual na multi-pass fallback sa bawat world na parang `NotSpi` ito. May epekto lamang ito sa VR at dinodoble nito ang trabaho sa rendering. Humihingi ang laro ng kumpirmasyon sa unang pag-on. Gamitin ito upang ihambing ang hitsura ng content na may fallback at wala nito.

## MockHMD [#mockhmd]

Sini-simulate ng MockHMD ang stereo rendering ng VR sa desktop, na may kaliwa at kanang mata. Magagamit ito upang masuri kung gumagana ang mga shader sa stereo rendering kahit walang headset. Pindutin ang Toggle MockHMD sa Developer Tools. Hihingi ng kumpirmasyon ang laro at uulitin ang tanong kung nasa VR dahil lalabas sa VR kapag lumipat. Pindutin muli upang bumalik sa karaniwang desktop mode.

Habang aktibo ang MockHMD, itinuturing pa ring desktop player ang manlalaro, kaya para sa desktop pa rin ang mga control at menu. Hindi tumatakbo sa mode na ito ang mga hakbang para sa non-SPI mula sa naunang seksiyon, kaya makikita mismo ang stereo render ng mga shader ng content. Dahil dito, maaaring magmukhang sira ang mga lumang content ng ibang creator habang ginagamit ang tool.

Maaari ring simulan ang laro sa MockHMD gamit ang launch option na `--xrloader=mockhmd`. Matutukoy ng WASM script na ganito mag-render ang camera sa pamamagitan ng `CVRCameraRenderingMode.MockHMD`. Tingnan ang [CVR Camera](/wasm/api/cvr-camera).

## Mga runtime gizmo [#runtime-gizmos]

Ipinapakita ng mga runtime gizmo ang hugis at state ng iba't ibang component ng CCK habang tumatakbo ang laro, gaya ng trigger volume, hugis ng pointer, grab area ng pickup, range ng interactable, movement parent, physics influencer at damage ray. Naka-off ang mga ito bilang default. I-on ang mga ito sa Experimental settings, kung saan may sariling toggle ang bawat uri ng gizmo.

| Setting | Default | Gamit |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | naka-off | Pangunahing switch. Walang iginuguhit habang naka-off. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | naka-off | Iginuguhit ang mga gizmo sa ibabaw ng geometry upang hindi matakpan. |
| Show text (`ExperimentalGizmosShowText`) | naka-on | Iginuguhit ang mga text label na idinaragdag ng ilang gizmo. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | naka-on | Iginuguhit ang mga gizmo ng mga object sa lokal na avatar. I-off ito kung natatakpan ng mga trigger at pointer ng lokal na avatar ang sinusuri. |

Naka-on bilang default ang lahat ng toggle para sa bawat uri.

| Setting ng uri ng gizmo | Saklaw |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Mga pointer (bawat contact sender, tingnan ang [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Mga trigger na kabilang sa avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Mga trigger na kabilang sa prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), pati mga numero ng damage sa [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) at [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Mga Lua script na gumuguhit ng sarili nilang gizmo, tingnan ang [DebugAPI](/lua/api/debug-api) |

Mula sa contact system ang mga gizmo ng pointer at trigger. Ipinapakita lamang ang mga ito para sa mga contact na nasa loob ng 15 metro mula sa camera ng lokal na manlalaro. Ipinapakita ang mga trigger gizmo para sa mga trigger sa avatar at prop.

Nakabatay sa layer ang Show Own Gizmos. Kapag naka-off ito, nilalaktawan ang mga gizmo sa layer 8, ang layer ng lokal na manlalaro at ng lokal na avatar.

### Pagtatago ng gizmo ng isang object [#hiding-one-objects-gizmo]

Ilagay ang `[NoGizmo]` saanman sa pangalan ng GameObject upang hindi iguhit ng laro ang runtime gizmo para sa mga component nito. May pagkakaiba ang malaki at maliit na titik sa pagsusuri at minsan lamang ito ginagawa sa unang pag-enable ng component. Kaya walang epekto ang pagpapalit ng pangalan sa runtime. Nalalapat ito sa mga component na mismong nagrerehistro ng runtime gizmo, kabilang ang mga interactable, pickup, movement parent, physics influencer, force applicator, damage raycaster, binti, gulong at Lua behaviour. Contact system ang gumuguhit sa mga gizmo ng pointer at trigger, at hindi nito binabasa ang pangalan.

## Pagsusuri sa mga lokal na build [#testing-local-builds]

Binu-build ng button na Build & Test ng CCK ang content at ipinapasa ang bundle sa tumatakbong laro gamit ang link na `chilloutvr://test/...`, kaya masusubukan ito kahit walang upload. Gumagana ito para sa avatar, world at prop. Ipinapakita sa HUD ang “Loading local test avatar”, “Loading local test prop” o “Loading local test world”.

Sa pag-load ng lokal na test world, dinidiskonekta muna ang manlalaro sa kasalukuyang instance. Mapupunta ang manlalaro sa lokal na test instance nang mag-isa, at nakasaad lamang sa pahina ng instance na walang detalyeng available.

### Mga lokal na test avatar sa view ng ibang manlalaro [#local-test-avatars-and-other-players]

Kapag nag-load ng lokal na test avatar sa online na instance, ipinapaalam ng laro sa server na lokal na test ang pagpapalit at hindi ipinapadala ang bundle. Hindi dina-download ng ibang manlalaro ang test build. Sa halip, ipinapakita ng kanilang mga client ang placeholder ng laro para sa content na hindi ma-load, na may label na “Content Incompatible”.

Habang ginagamit ang lokal na test avatar, hindi ipinapadala ng laro ang Advanced Avatar Settings nito, kaya walang natatanggap na mga value ng parameter ang iba. Nililimitahan ang dalas ng pagpapalit ng avatar. Kapag napakabilis ng magkasunod na build at test, ipinapakita ng HUD ang “Switching avatar too fast” at “Others still see your previous avatar”.

Sa pag-reload ng avatar habang ginagamit ang lokal na test avatar, mula sa parehong file sa disk ito muling nilo-load. Hindi kinukuha ang huling na-upload na avatar. Kung wala na ang file, gaya ng kapag binura ng CCK ang lumang test bundle sa paggawa ng bago, walang nire-reload at nakatala ang dahilan sa log.

## Pag-spawn ng mga prop offline [#spawning-props-offline]

Posibleng i-spawn ang mga na-upload na prop ng manlalaro habang hindi nakakonekta sa isang instance, halimbawa sa lokal na test world. Kinukuha ng laro ang mga detalye ng prop mula sa API at lokal lamang itong sini-spawn. Walang sini-sync at kinikilalang spawner ang manlalaro, kaya tumatakbo para rito ang logic na para lamang sa may-ari.

Nalalapat pa rin ang mga karaniwang pagsusuri. Kailangang pinapayagan ng world ang mga prop, naka-enable ang mga prop sa content filter ng manlalaro at hindi itinatago ng world ang mga prop para sa manlalarong iyon. Binibilang din ang mga offline na prop sa limitasyon ng bawat manlalaro.

Hiwalay ang mga offline na prop at mga prop ng instance. Inaalis ang mga prop na na-spawn offline sa sandaling kumonekta sa instance, at inaalis ang mga prop na na-spawn sa instance kapag nadiskonekta rito.

## Mga opsyon sa paglunsad para sa pagsusuri [#launch-options-for-testing]

Inilalagay ang mga launch option sa Properties ng laro sa Steam. Nakalista sa [ChilloutVR sa Linux](/linux) ang mga opsyon para sa video at VR.

| Opsyon sa paglunsad | Gamit |
| --- | --- |
| `--xrloader=mockhmd` | Sinisimulan ang laro sa MockHMD mode. |
| `--safe-mode` | Nilo-load ang default na avatar at default na home world at ino-off ang setting ng OSC server. Gamitin kapag nagka-crash ang laro dahil sa avatar o home world ng manlalaro. Kung walang launch option, pindutin nang sabay ang Left Ctrl, Left Shift at S habang pumapasok ang laro sa world pagkatapos mag-log in upang i-load ang default na avatar at world. |
| `--profile=<name>` | Iniimbak ang login sa hiwalay na file para sa pangalan ng profile, kaya maaaring manatiling naka-sign in ang test account kasabay ng pangunahing account. Inaalis ang mga character na hindi pinapayagan sa pangalan ng file. |
| `--videoplayer-debug` | Ino-on ang verbose logging sa VLC video backend. Magagamit ito kapag may problema sa video player ng world. |
