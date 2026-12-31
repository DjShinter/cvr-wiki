---
title: "Mga Tool sa Pagsusuri at Performance"
description: "Mga tool sa laro para sa pagsusuri at pag-optimize ng content, kabilang ang Shader Performance Viewer, fallback para sa non-SPI, MockHMD, mga runtime gizmo, log, lokal na test content, preview ng Lookalike, offline na prop at mga kapaki-pakinabang na launch option."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

May ilang tool sa ChilloutVR para masuri ang content sa mismong laro bukod sa Unity Editor. Saklaw ng pahinang ito ang lokasyon ng mga tool, ang ipinapakita ng mga ito, ang mga log na nagpapaliwanag kung ano ang nangyari sa content, at ang nakikita ng ibang manlalaro habang isinasagawa ang pagsusuri.

Nasa kategoryang Developer Tools ng tab na Toolbox sa Quick Menu ang karamihan sa mga tool sa rendering, kabilang ang Toggle MockHMD, Force Multi-Pass at pahina ng Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Direktang ipinapatong ng Shader Performance Viewer ang gastos sa pagproseso ng mga shader bilang heatmap sa view ng manlalaro, sa desktop at VR. Buksan ang Quick Menu, pumunta sa Toolbox, pagkatapos ay sa Developer Tools, at buksan ang pahina ng Shader Performance Viewer. I-on o i-off ito gamit ang malaking switch sa itaas.

Nire-reload ang kasalukuyang world tuwing ino-on o ino-off ang viewer, at nala-lock ang switch sa loob ng 5 segundo pagkaraang pindutin ito. Sa unang pag-on sa isang session, nagwa-warm up muna ang laro ng bawat shader bago mag-load ang world, kaya maaaring kapansin-pansing mas matagal ang unang reload. Nakasaad ang tagal nito sa linya ng log na nagsisimula sa `Shader warmup completed in`.

Apat ang view ng viewer. Isa lamang ang aktibo sa bawat pagkakataon, at naka-gray ang button ng aktibong view. Instructions ang default.

| View | Ipinapakita ng bawat pixel | Default na range ng heatmap |
| --- | --- | --- |
| Instruction Visualizer | Kabuuang bilang ng mga shader instruction na isinagawa para sa pixel sa lahat ng draw na sumulat dito. | 8192 |
| Texture Fetch Visualizer | Bilang ng mga texture sample operation na isinagawa ng mga shader para sa pixel. | 256 |
| Overdraw Visualizer | Bilang ng beses na sinulatan ang pixel. | 128 |
| Surface Instruction Visualizer | Bilang ng instruction sa huling draw na sumulat sa pixel. Gastos sa pagproseso ng shader sa nakikitang surface lamang ang makikita, hindi ang kabuuang gastos kasama ang nasa likod nito. | 2048 |

Itinatakda ng slider na Heatmap Range ang value na katumbas ng pinakamataas na dulo ng heatmap. Exponential ang slider, kaya ang range na `2^(16 × slider)` ay mula 16 sa pinakamababang setting hanggang 65536 sa pinakamataas. Makikita ang kasalukuyang numero sa text sa itaas ng slider. Kulay cyan ang anumang lumampas sa range. Sa pagpili ng view, bumabalik ang slider sa default na value ng view na nasa talahanayan.

Isang praktikal na paraan ng paggamit nito:

1. I-load ang avatar o world at pumuwesto kung saan ito karaniwang tinitingnan.
2. I-on ang viewer at hintaying mag-reload ang world.
3. Magsimula sa view na Surface Instruction upang matukoy ang material na may pinakamataas na gastos sa pagproseso, pagkatapos ay lumipat sa Instructions upang makita ang pinagsamang gastos ng magkakapatong na transparent na effect.
4. Suriin sa Overdraw ang mga particle, hair card, fur shell at magkakapatong na transparent plane, dahil karaniwang sanhi ang mga ito ng paulit-ulit na pagsulat sa iisang pixel.
5. I-off ang viewer kapag tapos na ang pagsusuri. Magre-reload muli ang world.

## Content na walang suporta sa single pass instanced [#content-without-single-pass-instanced-support]

Gumagamit ang laro ng single pass instanced (SPI) stereo sa pag-render ng VR. Maaaring mag-render nang mali sa VR ang lumang content na na-build bago ang pagbabagong iyon, halimbawa kung sa isang mata lamang ito lumalabas. Maaari pa ring markahan ng API bilang non-SPI ang isang upload, pero hindi na nagbababala ang laro tungkol sa mga ganitong upload o nagpapalit ng mga shader ng mga ito. Ayon sa release notes ng 2026.6.0, pina-patch na ng mga server ng ChilloutVR ang mga ito para mag-render sa SPI (tingnan ang [Pag-filter ng Content](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Mula sa upload ang flag. Hindi sinusuri ng laro ang mga shader ng content.

| Lugar o sitwasyon | Nangyayari |
| --- | --- |
| Non-SPI na world sa VR | Gumagamit ang laro ng manual na multi-pass fallback sa pag-render. Hindi na humihingi ng kumpirmasyon kapag lumilipat sa VR sa world na iyon. |
| Desktop | Walang isinasagawang pag-aangkop. |

Sa pag-on ng Force Multi-Pass sa Developer Tools, gumagamit ang laro ng manual na multi-pass fallback para mag-render ng bawat world na parang non-SPI ito. Sa VR lamang ito may epekto, dinodoble nito ang trabaho sa rendering, at humihingi ang laro ng kumpirmasyon sa unang pag-on. Gamitin ito upang ihambing ang hitsura ng content kapag may fallback at kapag wala.

## MockHMD [#mockhmd]

Sini-simulate ng MockHMD ang stereo rendering ng VR sa desktop, para sa kaliwa at kanang mata, upang masuri kung maayos na gumagana ang mga shader sa stereo rendering kahit walang headset. Pindutin ang Toggle MockHMD sa kategoryang Developer Tools. Humihingi ang laro ng kumpirmasyon at uulitin ang tanong kung nasa VR sa sandaling iyon dahil lalabas sa VR kapag lumipat. Pindutin muli upang bumalik sa karaniwang desktop mode.

Habang aktibo ang MockHMD, itinuturing pa rin ng laro na desktop player ang manlalaro, kaya gaya ng sa desktop ang mga kontrol at menu. Hindi gumagana sa mode na ito ang mga hakbang sa pag-aangkop sa non-SPI mula sa naunang seksiyon, kaya makikita ang aktuwal na stereo render ng sariling mga shader ng content. Iyon ang layunin ng tool, pero dahil dito, maaaring magmukhang sira ang lumang content ng ibang creator habang ginagamit ito.

Maaari ring direktang simulan ang laro sa MockHMD gamit ang launch option na `--xrloader=mockhmd`. Wala sa API na ginagamit sa pag-build ng mga WASM script ang type na `CVRCameraRenderingMode` na ipinapakita ng CCK sa Unity, kasama ang value nitong `MockHMD`, kaya mabibigo ang pag-build ng script na gumagamit nito (tingnan ang [CVR Camera](/wasm/api/cvr-camera)).

## Mga runtime gizmo [#runtime-gizmos]

Iginuguhit ng mga runtime gizmo ang hugis at state ng ilang component ng CCK sa tumatakbong laro, gaya ng mga trigger volume, hugis ng pointer, grab area ng pickup, range ng interactable, movement parent, physics influencer, damage ray at iba pa. Naka-off ang mga ito bilang default. I-on ang mga ito sa Settings, sa tab na Experimental, sa ilalim ng Runtime Gizmos, kung saan may sarili ring toggle ang bawat uri ng gizmo.

| Setting | Default | Gamit |
| --- | --- | --- |
| Enable Gizmos | naka-off | Pangunahing switch. Walang iginuguhit habang naka-off ito. |
| Render on Top | naka-off | Iginuguhit ang mga gizmo sa ibabaw ng geometry upang hindi matakpan. |
| Show Text | naka-on | Iginuguhit ang mga text label na idinaragdag ng ilang gizmo, gaya ng mga tag ng pointer at trigger. |
| Show Own Gizmos | naka-on | Iginuguhit ang mga gizmo para sa mga object sa lokal na avatar. I-off ito kapag nakahahadlang sa view ng sinusuring object ang mga trigger at pointer ng lokal na avatar. |

Naka-on bilang default ang lahat ng toggle para sa bawat uri.

| Setting ng uri ng gizmo | Saklaw |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Bawat pointer, kabilang ang mga idinaragdag ng laro sa mga manlalaro (tingnan ang [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Mga trigger na kabilang sa avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Mga trigger na kabilang sa prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), pati mga numero ng damage sa [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) at [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Mga Lua script na gumuguhit ng sarili nilang gizmo, tingnan ang [DebugAPI](/lua/api/debug-api) |

Iginuguhit lamang ang mga gizmo ng pointer at trigger sa loob ng 15 metro mula sa camera ng lokal na manlalaro. Iginuguhit ang mga trigger gizmo para sa mga trigger sa avatar at prop, pero hindi para sa mga trigger na bahagi ng world.

Nakabatay sa layer ang "Show Own Gizmos". Kapag naka-off ito, nilalaktawan ang mga gizmo na iginuguhit sa layer ng lokal na manlalaro (layer 8, kung saan naroon ang lokal na avatar).

### Pagtatago ng gizmo ng isang object [#hiding-one-objects-gizmo]

Ilagay ang `[NoGizmo]` saanman sa pangalan ng GameObject upang pigilang gumuhit ang laro ng mga runtime gizmo para sa mga component ng object na iyon. Mahalaga ang eksaktong laki o liit ng bawat titik at minsan lamang sinusuri ang pangalan, sa unang pag-enable ng component, kaya walang epekto ang pagpapalit ng pangalan ng object sa runtime. Nalalapat ito sa mga interactable, pickup, movement parent, physics influencer, force applicator, damage raycaster, binti, gulong at Lua behaviour. Hindi binabasa ng mga gizmo ng pointer at trigger ang pangalan, kaya hindi naitatago ng `[NoGizmo]` ang mga ito.

## Mga log para sa nawawalang content [#logs-that-explain-missing-content]

May dalawa pang switch sa tab na Experimental na nagdaragdag ng mga linya sa `Player.log` (tingnan ang [Mga log ng laro](/logs/) para sa lokasyon nito). Parehong maraming isinusulat sa log sa isang abalang instance, kaya i-off muli ang mga ito pagkatapos gamitin.

| Setting | Itinatala sa log |
| --- | --- |
| Content Filter, Enable Verbose Logging | Bawat component na inaalis ng laro sa avatar, prop o world at bawat tawag sa Unity Event na dini-disable nito, kasama ang dahilan at ang tagal ng pagsusuri sa bawat pag-load. Nakalista ang mga linya sa [Pagtukoy sa mga inalis na component](/cck/allowed-components#finding-out-what-was-removed). |
| Synced Objects, Enable Verbose Logging | Mga linyang nagsisimula sa `[sync]` tungkol sa mga naka-sync na prop at object sa world: kung sino ang may-ari at kumukuha ng ownership, mga hindi natanggap na update (`missed 1 relay(s), asking for a resync`), at naka-sync na value na hindi tugma sa parameter ng animator nito, na nagtatapos sa "so something is writing the parameter without going through the spawnable". |

Palaging isinusulat ang iba pang linya. Hanapin ang mga ito kapag hindi lumalabas ang avatar o Lookalike nito:

| Linya ng log | Kahulugan |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Pinigilan ng mga filter ng lokal na manlalaro ang pag-download ng avatar. Mga pangalan gaya ng `Visibility`, `Explicit`, `MaxDownloadSize` o `MaxDecompressedSize` ang mga dahilan. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Inanunsiyo ng server ang avatar ng isang manlalaro. Nagtatapos ang linya sa `, failed job <id>` kapag nabigo ang pagproseso sa server. |
| `Lookalike for avatar <id> could not be read: <reason>` | Hindi mabasa ang na-download na Lookalike file (kapag nabigo ang download, `Unable to finish download job for lookalike/<id>` ang nasa log). Kung nangyari ito sa unang pag-load ng Lookalike, ipinapakita ng lokal na client ang fallback na pigura para sa manlalarong iyon. |
| `Lookalike for avatar <id> could not be created: <reason>` | Nabasa ang Lookalike file, pero hindi na-set up ang isang level ng detalye. Nalalapat din ang parehong tuntunin. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (o `its rig could not be built`) | Nabigo ang Wear Lookalike. |

Nakalista sa [Mga Lookalike](/avatars/lookalikes#log-lines) ang mga dahilan, at nasa [Pagproseso sa server](/cck/content-filtering#server-processing) ang mga linya ng log para sa mga upload na nabigo ang pagproseso.

## Pagsusuri sa mga lokal na build [#testing-local-builds]

Binu-build ng button na Build & Test ng CCK ang content at ibinibigay ang bundle sa tumatakbong laro gamit ang link na `chilloutvr://test/...`, kaya masusubukan ang content nang hindi ito ina-upload. Gumagana ito sa mga avatar at world, at ipinapakita ng HUD ang "Loading local test avatar" o "Loading local test world". Hindi ito gumagana para sa prop sa kasalukuyang build ng laro. Ipinapakita ng HUD ang "Loading local test prop", pero hindi talaga nag-i-spawn ang prop at walang natatanggap ang ibang manlalaro. I-upload ang prop at saka ito i-spawn (gumagana rin iyon offline, tingnan ang [Pag-spawn ng mga prop offline](#spawning-props-offline)).

Kapag nag-load ng lokal na test world, dinidiskonekta muna ang manlalaro sa kasalukuyang instance. Mapupunta ang manlalaro nang mag-isa sa lokal na test instance, at sinasabi lamang sa pahina ng mga detalye ng instance na walang detalyeng available.

### Mga lokal na test avatar sa view ng ibang manlalaro [#local-test-avatars-and-other-players]

Kapag nag-load ng lokal na test avatar habang nasa online na instance, ipinapaalam ng laro sa server na lokal na test ang pagpapalit ng avatar sa halip na ipadala ang bundle. Hindi kailanman dina-download ng ibang manlalaro ang test build. Ipinapakita ng kanilang mga client ang fallback na pigura na may mga kulay ng manlalarong gumagamit ng test avatar (ang Lookalike nito kung may ipinadala ang server), na may status na Incompatible sa ilalim ng nameplate.

Habang ginagamit ang lokal na test avatar, hindi ipinapadala ng laro ang Advanced Avatar Settings ng gumagamit, kaya walang natatanggap na mga value ng parameter ang iba. May limitasyon sa dalas ng pagpapalit ng avatar. Kung masyadong mabilis ang magkasunod na build at test, ipinapakita ng HUD ang "Switching avatar too fast" kasama ang "Others still see your previous avatar".

Sa pag-reload ng avatar habang ginagamit ang lokal na test avatar, muli itong nilo-load mula sa parehong file sa disk sa halip na kunin ang huling na-upload na avatar. Kung wala na ang file (binubura ng CCK ang naunang test bundle kapag gumagawa ng bago), walang nire-reload at nakasaad ito sa log. Nakikilala ng laro ang magkakaibang lokal na test bundle batay sa pangalan ng file, laki at oras ng huling pagsulat sa file, kaya nilo-load pa rin bilang bagong bundle ang bagong build kahit pareho ang laki nito sa nauna.

### Preview ng Lookalike [#previewing-your-lookalike]

Sa pagpili ng Wear Lookalike sa panel na Lookalike ng pahina ng mga detalye ng na-upload na avatar ng lokal na manlalaro, ginagamit ng manlalaro ang Lookalike ng avatar na iyon sa sariling client (tingnan ang [Mga Lookalike](/avatars/lookalikes#wearing-your-lookalike)). Para sa ibang manlalaro, lokal na test ito. Nakikita nila ang fallback na pigura na may status na Incompatible, at walang ipinapadalang setting ng avatar ang laro. Tinatapos ng Reload Avatar ang preview sa pamamagitan ng pag-load sa avatar na ginamit bago nito. Natatapos din ang preview kapag nagpalit ng avatar.

## Pag-spawn ng mga prop offline [#spawning-props-offline]

Maaaring i-spawn ng manlalaro ang sariling mga na-upload na prop habang hindi nakakonekta sa instance, halimbawa sa lokal na test world. Kapag nag-spawn ng prop nang walang koneksiyon sa instance, kinukuha ng laro ang mga detalye ng prop mula sa API at lokal lamang itong sini-spawn. Walang sini-sync at kinikilalang nag-spawn ang lokal na manlalaro, kaya tumatakbo para rito ang logic na para lamang sa may-ari.

Kung pinoproseso pa ng mga server ng ChilloutVR ang prop, ipinapakita ng HUD ang Prop is being processed at mag-i-spawn ang prop kapag tapos na ang pagproseso, basta nasa parehong world pa rin ang manlalaro. Kung nabigo o pansamantalang nahinto ang pagproseso, ipinapakita ng HUD ang Cannot spawn prop kasama ang dahilan (tingnan ang [Pagproseso sa server](/cck/content-filtering#server-processing)).

Nalalapat pa rin ang mga karaniwang pagsusuri. Kailangang pinapayagan ng world ang mga prop, naka-enable ang mga prop sa content filter ng manlalaro, at hindi itinatago ng world ang mga prop para sa manlalarong iyon. Kabilang din ang mga offline na prop sa limitasyon sa dami ng prop ng bawat manlalaro.

Hindi kailanman nagsasama ang mga offline na prop at mga prop ng instance. Sinisira ang mga prop na na-spawn offline sa sandaling kumonekta ang manlalaro sa isang instance, at sinisira ang mga prop na na-spawn sa instance kapag nadiskonekta rito.

## Mga launch option para sa pagsusuri [#launch-options-for-testing]

Inilalagay ang mga launch option sa Properties ng laro sa Steam. Nakalista sa [ChilloutVR sa Linux](/linux) ang mga opsyon para sa video at VR.

| Launch option | Gamit |
| --- | --- |
| `--xrloader=mockhmd` | Sinisimulan ang laro sa MockHMD mode. |
| `--safe-mode` | Nilo-load ang default na avatar at default na home world sa halip na ang sariling avatar at home world ng manlalaro, at ino-off ang setting ng OSC server. Gamitin ito kapag nagka-crash ang laro dahil sa avatar o home world ng manlalaro. Para i-load ang default na avatar at world nang walang launch option, pindutin nang matagal at sabay ang Left Ctrl, Left Shift at S habang pumapasok ang laro sa world pagkatapos mag-log in. |
| `--profile=<name>` | Iniimbak ang naka-save na login sa hiwalay na file para sa pangalan ng profile, kaya maaaring manatiling naka-sign in ang test account kasabay ng pangunahing account. Inaalis ang mga character na hindi pinapayagan sa mga pangalan ng file. |
| `--videoplayer-debug` | Ino-on ang verbose logging sa VLC video backend, na kapaki-pakinabang kapag may problema sa video player ng world. |
