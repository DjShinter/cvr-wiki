---
title: "Pag-filter ng Content"
description: "Pag-load ng avatar, prop at world sa ChilloutVR: mga setting ng filter, limitasyon sa laki, pag-block, Lookalike, pagproseso sa server at shader filter."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Sinusuri ng content filter ng laro ang bawat avatar, prop at world bago ito maidagdag sa scene. Tinatanggal ng laro ang mga component na hindi pinapayagan at ang mga naka-off sa filter ng manlalarong makakakita sa content, pinapalitan ang mga shader kung kinakailangan, at kinokopya ang mga material para sa bawat naka-load na kopya. Kapag alam kung ano ang ginagawa ng filter, mas madaling matukoy kung bakit nawawala sa laro ang isang bagay na gumagana naman sa editor, at kung ano ang maaaring baguhin upang makita ng ibang manlalaro ang content ayon sa pagkakabuo nito.

## Proseso ng pag-load ng content [#what-happens-when-content-loads]

1. Kung pinoproseso pa ng mga server ng ChilloutVR ang upload, hihintayin muna ng laro na matapos ito (tingnan ang [Pagproseso sa server](#server-processing)).
2. Bago mag-download ng avatar, tinitingnan ng laro kung papayagan ba itong makita ng manlalaro batay sa self moderation, mga tag ng content, setting na Show Avatars for, at mga limitasyon sa laki ng download at laki pagkatapos ng decompression. Kung hindi ito ipapakita, hindi ida-download ang avatar at sa halip ay makikita ng manlalaro ang Lookalike ng gumagamit ng avatar o ang fallback na pigura, kasama ang dahilan bilang status sa nameplate ng gumagamit ng avatar (tingnan ang [Naka-block na content, mga Lookalike at status sa nameplate](#blocked-content-lookalikes-and-the-nameplate-status)). Palaging dina-download ang sariling avatar at hindi ito sinusuri ayon sa sariling mga limitasyon sa laki. Gayunman, sa pag-load nito, nalalapat pa rin ang sariling setting para sa mature content at ang mga filter ng tag habang naka-on ang Filter Own Avatar (tingnan ang [Mature content at mga tag ng content](#mature-content-and-content-tags)). Kapag hinarang ito ng mga setting, ang fallback na pigura na mukhang pulang hologram ang magiging sariling avatar.
3. Sa pag-load ng bundle, sinusuri ng laro kung minarkahang non-SPI ang upload. Wala nang epekto ang markang ito sa mga avatar at prop. Para sa world, dito na lamang ibinabatay kung gagamitin ang manual na multi-pass fallback sa VR (tingnan ang [Mga shader na walang suporta sa single pass instanced](#shaders-without-single-pass-instanced-support)). Hindi na inilalapat ng laro ang mga [pagwawasto para sa lumang content](#legacy-content-fixes) sa mga lumang bundle.
4. Isang beses bawat bundle, tinatanggal ng laro ang lahat ng type ng component na hindi pinapayagan sa uri ng content (tingnan ang mga listahan sa [Mga Pinapayagang Component](/cck/allowed-components)), ino-off ang mga hindi pinapayagang tawag ng Unity Event, nire-reset sa `Untagged` ang tag ng bawat GameObject at inaayos ang mga layer.
5. Inihahanda pagkatapos ang bawat kopyang ini-spawn para sa manlalarong makakakita rito. Inilalapat ang mga setting ng filter ng manlalaro, binibilang ang mga component ayon sa limitasyon ng bawat kopya, inililipat ang mga avatar sa mga layer ng manlalaro at kinokopya ang mga material kung kailangan. Kapag sabay-sabay na naglo-load ang maraming bagay, hinahati ng laro ang gawain sa ilang frame, kaya maaaring magtagal nang kaunti bago lumitaw ang content.
6. Kapag nabigo ang paghahanda ng isang kopya, inaalis ang avatar at ang fallback na pigura na mukhang pulang hologram ang makikita ng ibang manlalaro, na may status na Failed to load sa nameplate ng gumagamit ng avatar. Kung isang component lamang ang pumalya, inaalis ang component na iyon at nagpapatuloy ang pag-load ng iba.

Sabay na dumaraan ang mga world sa hakbang 4 at 5 sa pag-load ng scene, at muli sa bawat prefab na ginagawa nilang instance kalaunan. Hindi nalalapat sa world ang mga setting ng filter ng manlalaro, kaya walang inaalis sa world ang alinman sa mga setting sa ibaba.

## Mga setting ng filter [#filter-settings]

Itinatakda ng bawat manlalaro ang mga filter sa Settings, sa tab na Content Filters, kung saan may magkahiwalay na listahan para sa mga avatar at prop. Nasa tab na Interactions ang ilang setting ng collision para sa mga avatar. May tatlong pagpipilian sa bawat filter.

| Opsyon | Kahulugan |
|--------|---------|
| Hide (Disable sa mga setting ng collision) | Inaalis para sa lahat. |
| Friends | Inaalis maliban kung kaibigan ang gumagamit ng avatar o ang nag-spawn ng prop. Itinuturing din na sa kaibigan ang sariling avatar at prop. |
| Show (Everyone sa mga setting ng collision) | Hindi kailanman inaalis. |

Nakalista sa talahanayan ang inaalis ng bawat setting at ang default nito. Kapag walang default para sa prop, walang katumbas na setting para rito.

| Setting sa menu | Mga inaalis | Default sa avatar | Default sa prop |
|--------------|-----------|----------------|--------------|
| Loud Audio | Lahat ng `AudioSource`, lahat ng [CVR Particle Sound](/cck/components/cvr-particle-sound) at lahat ng audio filter, anuman ang lakas ng tunog | Show | Show |
| Audio Filters | Mga audio filter ng Unity (chorus, distortion, echo, high pass, low pass, reverb) at `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Wala. Sa halip, minamarkahang short range ang mga `AudioSource` at [CVR Particle Sound](/cck/components/cvr-particle-sound) ng avatar o prop (tingnan ang [Audio](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, ang renderer nito at mga force field | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`, at ino-off ang module na Lights ng mga particle system | Show | Show |
| Collider/Trigger (para sa mga prop, nasa Prop Animator Triggers Interaction) | Mga box, capsule, sphere at mesh collider (pati mga wheel collider sa avatar) | Show | Show |
| Enable Colliders (tab na Interactions para sa mga avatar, Prop Physics Intercollision para sa mga prop) | Sa avatar, lahat ng collider maliban sa mga trigger ng sariling avatar. Sa prop, mga solid collider. Nananatili ang mga trigger at wheel collider pero hindi na bumabangga sa lokal na manlalaro | Everyone | Everyone |
| Enable Selfcollision (tab na Interactions, isang switch) | Mga solid collider sa sariling avatar kapag naka-off | On | |
| Enable Particle Collision (tab na Interactions para sa mga avatar, Prop Physics Intercollision para sa mga prop) | Particle collision sa layer ng lokal na manlalaro | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone at mga bone cloth at bone spring ng Magica Cloth | Show | Show |
| Cloth Dynamics | Mga mesh cloth ng Magica Cloth | Show | Show |
| Dynamics Colliders | Mga collider ng Dynamic Bone at Magica Cloth | Show | Show |
| Enable Movement Parent (tab na Interactions, iisang setting para sa mga avatar at prop) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Mga wind zone ng Unity at Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Walang inaalis, pero pinapalitan ang mga shader (tingnan sa ibaba) | Show | Show |
| Scripts | Hindi nagsisimula ang mga Lua script. Sa scripting branch, inaalis din ang mga WASM script | Friends | Friends |

Hindi eksakto ang paglalarawan sa ilang tooltip sa menu. Inaalis ng Loud Audio ang lahat ng audio source, kahit mahina ang tunog. Pinaiikli naman ng Long Range Audio ang abot ng tunog sa halip na alisin ito.

Sa scripting branch (public-scripting), inaalis ng filter na Scripts ang mga WASM script mula sa mga avatar at prop, kaya walang anumang kopya ng script ang manlalarong nagtatago ng mga ito sa sariling setting. Sa default na setting, tumatakbo lamang ang mga script para sa gumagamit ng avatar o nag-spawn ng prop at sa kanilang mga kaibigan. Hindi kailanman fina-filter ang mga world, kaya tumatakbo ang mga world script para sa lahat.

Sa listahan ng mga manlalaro sa Quick Menu, may mga opsyon na Force Hide, Force Lookalike, Use Content Filter (ang default) at Force Show sa Avatar Visibility. Sa Prop Visibility naman, may Force Hide, Use Content Filter at Force Show. Kapag sapilitang ipinakita ng manlalaro ang avatar sa self moderation (Force Show, para sa gumagamit ng avatar o sa mismong avatar), nananatili ang mga camera, ilaw, dynamic bone, dynamic mesh, dynamics collider at script kahit aalisin sana ang mga ito ng filter. Nalalapat pa rin ang mga filter para sa audio, mga particle, mga collider at mga shader. Walang pinananatili sa mga ito ang Force Show para sa prop.

Inilalapat ng Filter Own Avatar (naka-on bilang default) ang mga filter na ito sa sariling avatar na parang avatar ito ng kaibigan. Kapag naka-off, itinuturing ang sariling avatar na parang pinili ang Force Show para rito. Mahalagang isaalang-alang ito sa pagsubok dahil nakadepende sa sariling mga setting na Friends ang hitsura ng sariling avatar.

Sa default na branch na `public`, wala sa allowlist ang mga Lua at WASM script, kaya inaalis ang mga ito sa bawat avatar, prop at world. Sa scripting branch (public-scripting) lamang tumatakbo ang mga ito.

Sa mga avatar, dinaragdagan ng kinematic na `Rigidbody` na walang gravity ang mga natitirang collider kung wala pa nito. Palaging tinatanggal ang mga solid collider sa ilalim ng hips bone ng sariling avatar upang hindi maitulak ng mga ito ang lokal na manlalaro. Hindi kailanman bumabangga sa layer 2 (`Ignore Raycast`) ang mga particle ng avatar at prop, at hanggang `1000000` lamang ang puwersa ng collider.

Walang inaalis ang Show Lookalikes for (Nobody, Friends o Everyone, default ang Everyone, naka-save bilang `ContentFilterLookalikes`). Dito nakabatay kung kaninong Lookalike ang makikita bilang kapalit ng avatar na hindi ipinapakita. Fallback na pigura ang makikita para sa mga manlalarong hindi saklaw ng setting (tingnan ang [Mga Lookalike](/avatars/lookalikes)).

### Mga limitasyon sa laki [#size-limits]

Nagtatakda rin ang bawat manlalaro ng dalawang limitasyon sa laki para sa mga avatar at dalawa para sa mga prop. Ang limitasyon sa laki ng download ay `200` MB bilang default (`ContentFilterMaxDownloadSize`, at `ContentFilterPropsMaxDownloadSize` para sa prop), at ang limitasyon sa laki pagkatapos ng decompression ay `500` MB bilang default (`ContentFilterMaxDecompressedSize` at `ContentFilterPropsMaxDecompressedSize`). Ang isang MB dito ay 1,048,576 byte. Laki ng file ang laki ng download. Ang laki pagkatapos ng decompression ay ang numerong iniuulat ng mga server ng ChilloutVR para sa upload, na tinutukoy sa mga release note ng 2026.6.0 bilang tinatayang paggamit ng memory. Inuuna ng laro ang pagsusuri sa laki ng download. Kapag `0` ang limitasyon, walang takdang maximum, at palaging pumapasa sa limitasyon pagkatapos ng decompression ang upload na walang naiulat na ganitong laki. Kung may piniling limitasyon ang manlalaro sa lumang setting na iisa lamang ang limitasyon sa laki, mananatili iyon bilang limitasyon sa laki ng download.

Hindi sinusuri ayon sa mga limitasyon sa laki ang sariling avatar, mga avatar na Build & Test, mga avatar o prop na sapilitang ipinakita ng manlalaro sa self moderation, at mga world. Nalalapat sa sariling mga prop ang sariling mga limitasyon hangga't fina-filter ang mga ito (`PlayerLocalPropFiltering`, naka-on bilang default). Hindi pinapayagang i-spawn ang prop na lampas sa limitasyon at lalabas ang Prop spawn refused, "Over your max download size" o "Over your max decompressed size". Kung may prop pa ring dumating na lampas sa limitasyon, inaalis ito at lalabas ang Your prop was removed.

## Mga limitasyong inilalapat habang fina-filter ang content [#limits-applied-while-filtering]

Binibilang ang ilang component sa bawat naka-load na kopya at tinatanggal ang anumang lampas sa takdang maximum. Hanggang 100 audio source at 100 audio filter sa bawat avatar at prop, at isang video player bawat prop. Nasa [Mga Limitasyon sa Content](/cck/content-limits) ang iba pang bilang at ang mga limitasyon ng eksperimental na Advanced Safety na maaaring i-on ng manlalaro.

## Audio [#audio]

Sa paghahanda ng bawat kopya, idinadaan ang bawat `AudioSource` sa mixer group para sa avatar, prop o world at binibigyan ito ng panimulang priority na 64 para sa mga world, 128 para sa mga avatar at 192 para sa mga prop. Isang beses lamang itinatakda ng laro ang priority sa pag-load at hindi na ito nire-reset kalaunan.

Palaging naka-spatialize ang mga audio source sa avatar at prop, anuman ang Spatial Blend ng mga ito, at dumaraan ang mga ito sa spatializer ng laro. Itinatakda ng laro ang limitasyon ng abot ng tunog sa spatializer sa 40 m para sa mga audio source ng avatar, 80 m para sa mga audio source ng prop at 15 m para sa mga short range na source. Nagiging short range ang source kapag itinatago ng setting na Long Range Audio ng manlalarong makakarinig dito ang long range audio para sa avatar o prop na iyon. Nananatili ang mismong source. Pinananatili ng mga audio source sa world ang spatialize setting na itinakda ng creator. Sumusunod ang mga tunog mula sa [CVR Particle Sound](/cck/components/cvr-particle-sound) sa parehong mga tuntunin para sa avatar, prop o world, depende sa uri ng content na kinabibilangan ng mga ito.

## Naka-block na content, mga Lookalike at status sa nameplate [#blocked-content-lookalikes-and-the-nameplate-status]

Kapag hindi maaaring i-load o hindi dapat ipakita ang isang avatar sa manlalaro, hindi na ito pinapalitan ng fallback avatar na may nakasulat na dahilan sa mismong modelo. Makikita ng manlalaro ang [Lookalike](/avatars/lookalikes) ng gumagamit ng avatar o ang fallback na pigura, isang modelong kasama sa laro na kinukulayan ayon sa mga kulay ng gumagamit ng avatar. Lumalabas ang dahilan bilang status sa nameplate ng gumagamit ng avatar. Kung generic ang avatar na ginagamit, pinapalitan ng generic na modelo ng laro ang humanoid na Lookalike o fallback na pigura.

Ginagamit lamang ang Lookalike kapag nabibilang sa mga sumusunod ang lahat ng dahilan ng pag-block o hindi pagpapakita ng avatar: hindi compatible na content, Build & Test na avatar o preview ng Lookalike, alinman sa dalawang limitasyon sa laki, setting na Show Avatars for, mga tag na Flashing Effects, Screen Effects o Jumpscare, pagproseso sa server, o Force Lookalike. Kung minarkahan ng creator na wala sa Lookalike ang alinman sa mga tag ng avatar, pinapayagan din itong ipakita para sa mature content at sa mga tag na Explicit, Suggestive, Violence, Gore at Horror. Maliban sa Force Lookalike, kailangang saklaw ng setting na Show Lookalikes for ng manlalarong makakakita rito ang gumagamit ng avatar. Palaging fallback na pigura ang makikita ng manlalarong sapilitang nagtago ng avatar. Ito rin ang makikita ng manlalarong hindi nakapag-load ng kopya, bilang pulang hologram.

Ito ang mga status sa nameplate na katumbas ng lumang teksto sa fallback avatar.

| Lumang teksto sa fallback avatar | Status sa nameplate |
|---------------------------------|------------------|
| Not Logged In | Not logged in, sa sariling nameplate sa login room |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, kasama rin dito ang nabigong pagproseso sa server at ang gumagamit ng avatar na hindi na-load ng sariling client ang avatar |
| Content Incompatible | Incompatible, kasama rin ang mga Build & Test na avatar at ngayon pati mga preview ng Lookalike |
| Blocked by Max Size | Download size o Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, ito rin ang lumalabas kapag sapilitang itinago ang avatar |
| Avatar Blocked by Visibility | Visibility, mula sa setting na Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | Pangalan ng tag, na sinusundan ng ` +` kapag may iba pang dahilan |

May mga bagong status para sa progreso ng pag-load at self moderation: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike at Shown. Nakalista sa [Mga Lookalike](/avatars/lookalikes#the-nameplate-status) ang bawat status at ang kahulugan nito.

Kapag hindi ma-load ang sariling avatar, fallback na pigura na mukhang pulang hologram ang gagamitin ng lokal na manlalaro. Walang pag-filter o paghahandang gaya ng sa mga avatar para sa Lookalike at fallback na pigura. Nire-render ang mga ito sa parehong mga layer ng manlalaro: `PlayerLocal` (8) para sa sarili at `PlayerNetwork` (10) para sa lahat ng iba pang manlalaro.

Walang fallback na modelo ang mga prop. Kapag naka-block ang prop, hindi ito ini-spawn. Kung sariling prop ito ng manlalaro, lalabas sa HUD ang Your prop was removed kasama ang dahilan ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size", mga pangalan ng tag). Hindi nalalapat ang visibility filter sa sariling mga prop, at hindi kailanman bina-block ang prop na ini-spawn ng system.

## Mature content at mga tag ng content [#mature-content-and-content-tags]

Mula sa metadata ng content ang mga tag na itinakda sa pag-upload: `Gore`, `Horror`, `Jumpscare`, `Explicit` (kahubaran), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` at `LongRangeAudio`. Ganito ang pagkakasunod-sunod ng pagsusuri ng laro.

1. Kung pinili ang Force Lookalike sa self moderation para sa gumagamit ng avatar o sa mismong avatar, ipapakita ang Lookalike nito (o ang fallback na pigura kung wala nito) bago pa ang anumang ibang pagsusuri, na may status na Lookalike. Kung may tag na `Explicit` o `Gore` ang avatar at hindi naka-enable ang mature content ng manlalarong makakakita rito, bina-block na lamang ito bilang mature content (status na Mature). Hindi kailanman sapilitang inilalapat ang Force Lookalike sa sariling avatar.
2. Bina-block ang avatar o prop na sapilitang itinago. Lalabas ang status na Self Moderation para sa avatar at ang Prop Blocked by Self Moderation para sa prop.
3. Itinuturing na mature content ang content na may tag na `Explicit` o `Gore`. Kung hindi naka-enable ang mature content ng manlalaro (kailangang may unlock ang account at naka-on ito), bina-block ang content na may status na Mature (Prop Blocked for Mature Content para sa prop). Hindi mapapawalang-bisa ang block kahit piliing ipakita ang content sa self moderation.
4. Mula sa puntong ito ay ipinapakita na ang content na sapilitang piniling ipakita.
5. Sa bawat isa sa `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` at `Jumpscare`, bina-block ang content kung itinatago ito ng katumbas na setting sa Avatar Tag Blocking o Prop Tag Blocking para sa gumagamit ng avatar o nag-spawn ng prop. Hide ang default para sa Explicit at sa Gore, Death, Cruelty. Show ang default para sa iba.
6. Inilalapat ang setting na Show Avatars for o Show Props for (status na Visibility). Nilalaktawan ito para sa sariling avatar at sariling mga prop.
7. Sinusuri ang mga pumasa na avatar at prop ayon sa limitasyon sa laki ng download at pagkatapos ay sa limitasyon sa laki pagkatapos ng decompression, maliban sa mga sapilitang ipinakita at sa sariling avatar.

Maaaring parehong malapat ang hakbang 5 at 6. Sa ganitong kaso, nauuna ang Visibility sa status at dinaragdagan ito ng ` +`. Para sa mga avatar, ipinapakita pa rin ang Lookalike ng gumagamit ng avatar sa mga sumusunod na kaso: Force Lookalike, Visibility, mga limitasyon sa laki, at mga tag na Flashing Effects, Screen Effects at Jumpscare. Maliban sa Force Lookalike, kailangan ding saklaw ng setting na Show Lookalikes for ng manlalarong makakakita rito ang gumagamit ng avatar. Para sa mature content at sa iba pang tag, ipinapakita lamang ang Lookalike kapag minarkahan ng creator na wala rito ang alinman sa mga tag ng avatar. Palaging fallback na pigura ang ipapakita para sa avatar na sapilitang itinago. Nasa [Mga Lookalike](/avatars/lookalikes#content-tags-and-filters) ang mga detalye.

Hindi kailanman bina-block ng mga tag na `LoudAudio` at `LongRangeAudio` ang buong avatar o prop. Sa mga component mismo nalalapat ang mga audio filter sa talahanayan sa itaas, anuman ang mga tag.

Sa mga avatar, maaaring maglagay ng tag sa bawat GameObject gamit ang [Advanced Tagging](/cck/components/cvr-avatar). May epekto lamang ang mga entry habang naka-on ang Enable Advanced Tagging (`enableAdvancedTagging`). Kapag naka-off ito, babalewalain ang laman ng listahan sa lahat ng sumusunod na pagsusuri. Sa paghahanda ng kopya, binubura ang bawat entry na may tag na bina-block ng filter ng manlalarong makakakita rito at ino-on ang `fallbackGameObject` nito. Inaalis din ang mga entry na may tag na `Explicit` o `Gore` kapag naka-disable ang mature content ng manlalaro. Kung hindi pa naka-unlock ang mature content sa account, inaalis na ang mga entry sa pag-load pa lamang ng bundle.

## Pagproseso sa server [#server-processing]

Pinoproseso ng mga server ng ChilloutVR ang mga na-upload na avatar, prop at world. Kung iniuulat ng API na pinoproseso pa ang isang upload, hihintayin ng laro na matapos ang job bago i-download ang file, nang walang limitasyon sa oras ng paghihintay. Ayon sa mga release note ng 2026.6.0, inaayos sa prosesong ito ang content para sa kasalukuyang bersiyon ng Unity at pina-patch ang mga non-SPI na shader upang mag-render sa VR. Mula sa lokal na disk nilo-load ang Build & Test na bundle at hindi ito kailanman pinoproseso sa server.

| Content | Habang pinoproseso | Nabigo ang pagproseso | Naka-pause ang pagproseso |
|---------|-----------------------|-------------------|-------------------|
| World | Server Processing World ang nakasulat sa loading indicator. | Lalabas sa HUD ang alert na World unavailable, "Processing it failed, job <id>". Processing Failed ang nakasulat sa indicator. | Lalabas sa HUD ang alert na World unavailable, "Processing is paused for maintenance". Processing Paused ang nakasulat sa indicator. |
| Sariling avatar | Fallback na pigura ang ginagamit na avatar at Processing ang status sa sariling nameplate. | Lalabas sa HUD ang Avatar unavailable, "Processing it failed, job <id>", at fallback na pigura na mukhang pulang hologram ang ginagamit na avatar. | Lalabas sa HUD ang Avatar unavailable, "Processing is paused for maintenance", at fallback na pigura na mukhang pulang hologram ang ginagamit na avatar. |
| Avatar ng ibang manlalaro | Processing ang status nila at ang Lookalike nila o ang fallback na pigura ang makikita. | Failed to load, fallback na pigura na mukhang pulang hologram | Processing paused, fallback na pigura |
| Prop sa instance | Nananatili sa loading state ang prop para sa lahat at maglo-load ito kapag tapos na ang pagproseso. | Makikita ng nag-spawn ang Your prop was removed, "Processing it failed, job <id>", at buburahin ang prop. | Hindi maglo-load ang prop. |
| Prop na ini-spawn offline | Lalabas sa HUD ang Prop is being processed, "It spawns once it's ready". Mag-i-spawn lamang ito kung nasa parehong world pa rin ang manlalaro. | Lalabas sa HUD ang Cannot spawn prop, "Processing it failed, job <id>". | Lalabas sa HUD ang Cannot spawn prop, "Processing is paused for maintenance". |

Kapag hindi pinayagang mag-spawn ng prop, maaari ring lumabas ang Prop spawn refused na may "Prop is being processed", "Processing it failed" o "Processing is paused for maintenance". Nakatala sa log ang `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>` kung nabigo ang pagproseso ng world, `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` kung naka-pause ito, at `Prop <prop id> (<instance id>) failed processing, job <id>` kung nabigo ang pagproseso ng prop. Isama ang job ID sa pag-uulat ng nabigong upload.

## Pag-filter ng custom shader [#custom-shader-filtering]

Kapag nakatakda ang Custom Shaders na itago ang mga shader ng avatar o prop, binibigyan ng sariling instance ang bawat material sa kopya at muling hinahanap ang shader ng instance ayon sa pangalan gamit ang `Shader.Find`. Kung may mahanap na shader na may kaparehong pangalan, iyon ang gagamitin ng material. Kung wala, gagamitin ang shader na `Standard` ng Unity bilang fallback. Kasama ang mga material na ginagamit lamang sa pagpapalit ng material sa animation, kaya hindi maibabalik ng pagpapalit na iyon ang orihinal na shader. Sa preview ng avatar sa mga menu, mga filter lamang para sa particle at custom shader ang inilalapat.

Dahil pinananatili ng `Standard` ang mga property na kapareho ng mga pangalan nito, mananatiling halos tama ang hitsura ng material na nasa `_MainTex` din ang pangunahing texture at nasa `_Color` ang kulay pagkatapos gamitin ang fallback.

## Mga shader na walang suporta sa single pass instanced [#shaders-without-single-pass-instanced-support]

Gumagamit ang ChilloutVR ng single pass instanced (SPI) stereo sa pag-render sa VR. Maaaring sa isang mata lamang lumitaw ang mga shader na ginawa para sa lumang double-wide stereo. Maaari pa ring markahan ng API ang upload bilang non-SPI, pero wala nang babala tungkol dito sa mga pahina ng detalye, at hindi na pinapalitan ng laro ang mga shader ng non-SPI na avatar at prop sa anumang world. Ayon sa mga release note ng 2026.6.0, pina-patch na ngayon ng mga server ng ChilloutVR ang non-SPI na content upang mag-render ito gamit ang SPI.

Ang world na itinuturing pa rin ng laro na non-SPI ay nagre-render gamit ang manual na multi-pass fallback sa VR. May sariling camera na nagre-render para sa bawat mata at naka-on ang global na shader keyword na `CVR_NON_SPI_HACK`. Nakasaad sa log ang `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Hindi na humihingi ng kumpirmasyon sa paglipat sa VR sa ganitong world. Walang epekto ito sa desktop mode, kaya subukan sa VR ang lumang content.

## Mga pagwawasto para sa lumang content [#legacy-content-fixes]

Hindi na inaayos ng kasalukuyang build ng laro ang mga lumang bundle habang nilo-load ang mga ito. Hindi na binabago ang `MeshCollider` na may mesh na hindi mabasa. Nananatili ang mga shader ng content na minarkahang non-SPI. Hindi na ibinabalik sa shader para sa gumagalaw na damo ng bundle ang damo sa terrain ng mga world na ginawa sa Unity 2019. Hindi na nilalagyan ng `keepGammaVertexColors` ang TextMeshPro na teksto sa content na binuo bago ang Unity 6. Ayon sa mga release note ng 2026.6.0, inaayos na ng mga server ng ChilloutVR ang mga upload para sa kasalukuyang bersiyon ng Unity (tingnan ang [Pagproseso sa server](#server-processing)). Para sa mga world na binuo bago ang Unity 6, muling hinahanap pa rin ang mga material ng TextMeshPro ayon sa pangalan ng shader.

Kailangang mabasa ng Unity ang mesh upang makabuo ng Mesh Collider mula rito kapag iba sa default ang Cooking Options ng collider o hindi pantay ang scale sa bawat axis. Kaya i-on ang Read/Write para sa mga mesh na iyon, dahil hindi na gumagawa ang laro ng nababasang kopya.

## Material instancing [#material-instancing]

Hindi laging may sariling kopya ng bawat material ang mga avatar at prop. Kapag naka-on ang Minimal Instancing (Settings, Experimental, Content Filter, naka-on bilang default), ang mga material lamang na may render texture ang binibigyan ng sariling instance para sa bawat naka-load na kopya. Kinokopya ang lahat ng material kapag may Lua o WASM script ang content, kapag pinapalitan ng custom shader filter ang mga shader nito, o kapag ino-off ng manlalaro ang setting. Ang iba pang material ay nananatiling shared na material mula sa bundle, na ginagamit ng bawat naka-load na kopya ng avatar o prop na iyon.

Binibigyan din ng sariling kopya ang mga render texture na ginagamit ng mga kinopyang material, mga target ng camera at mga output ng video player. Ang laro mismo, sa halip na Unity, ang nag-a-update sa mga realtime na custom render texture. Kapag may kinopyang material, kinokopya rin ang animator controller upang sa mga kopya nakaturo ang mga animation na nagpapalit ng material. Hindi kailanman binibigyan ang mga world ng mga material na hiwalay sa bawat kopya.

Sa aktuwal na paggamit, anumang nagsusulat sa shared na material ay nagbabago sa bawat kopya sa instance. Sa shared na material nagsusulat ang [CVR Material Driver](/cck/components/cvr-material-driver), kaya para sa hitsurang hiwalay sa bawat avatar, i-animate ang mga material property sa renderer upang ilapat ng Unity ang mga pagbabago sa bawat renderer at hindi sa asset.

## Iba pang laging ginagawa ng filter [#other-things-the-filter-always-does]

| Saklaw | Pagbabago |
|----|--------|
| Lahat ng content | Nagiging `Untagged` ang tag ng bawat GameObject. Ino-off ang mga UnityEvent call na walang target, mga tawag sa type o method na hindi pinapayagan para sa uri ng content, at mga tawag sa mga object sa labas ng content. |
| Mga avatar at prop | Itinatakda sa sorting layer na `0` at sorting order na hanggang `1` ang mga renderer. Inaalis ang `Camera` na walang target texture, at nililimitahan ang camera depth sa pagitan ng `1` at `99`. Itinatakdang mag-spatialize ang bawat audio source (tingnan ang [Audio](#audio)). |
| Mga world | Dini-disable ang `Camera` na walang target texture. Inililipat sa `Default` ang mga object na nasa nakalaang layer (tingnan ang [Mga Layer](/cck/layers)). |
| Mga prop | Inililipat sa `Default` ang mga object na nasa mga layer na hindi pinapayagang gamitin ng prop (tingnan ang [Mga Layer](/cck/layers)). |
| Mga avatar | Inililipat ang bawat object sa layer ng lokal o remote na manlalaro. |

## Paghahanda ng content para sa filter [#making-your-content-survive-the-filter]

| Ginagamit | Paghahanda |
|------------|---------|
| Audio | Gumamit ng mas kaunti sa 100 source at idisenyo ang tunog ayon sa mga limitasyon ng abot ng spatializer (tingnan ang [Audio](#audio)) sa halip na umasa sa Spatial Blend upang marinig ito saanman. Iwasang umasa sa mga audio filter dahil para lamang sa mga kaibigan pinapayagan ang mga ito ng karamihan sa mga manlalaro. |
| Mga camera at projector | Magtalaga ng target render texture sa bawat camera, at tiyaking maayos pa rin ang hitsura ng content kapag na-filter ang mga camera. |
| Mga custom shader | Lagyan ng value ang `_MainTex` at `_Color` upang maayos pa rin ang hitsura kapag ginamit ang fallback na `Standard`, at gumamit ng mga shader na sumusuporta sa SPI. |
| Mga lumang upload | I-upload muli gamit ang kasalukuyang CCK. Hindi na pina-patch ng laro mismo ang lumang content habang nilo-load ito. |
| Mga mesh collider | I-on ang Read/Write para sa mga mesh na ginagamit ng Mesh Collider na may Cooking Options na iba sa default o scale na hindi pantay sa bawat axis. |
| Mga bahaging may tag | Lagyan ng tamang mga tag ang avatar at magdagdag ng mga entry sa Advanced Tagging na may `fallbackGameObject`, upang may kapalit ang mga bahaging na-filter. |
| Mga collider, cloth at ilaw | Ituring na opsyonal ang mga ito. Maaaring i-off ng manlalarong makakakita sa content ang bawat isa. |
| Mga script | Tiyaking magagamit ang content kahit hindi tumatakbo ang mga script nito. Sa default na setting, para lamang sa gumagamit ng avatar o nag-spawn ng prop at sa kanilang mga kaibigan nagsisimula ang mga Lua script at umiiral ang mga WASM script sa scripting branch. Tuluyang inaalis ang mga Lua at WASM script sa public branch. |
| Laki ng file | Panatilihin ang mga avatar at prop sa mas mababa sa 200 MB na laki ng download at 500 MB na laki pagkatapos ng decompression, ang mga panimulang limitasyon ng bawat manlalaro. Paliitin pa ito para sa mga manlalarong nagbababa ng mga limitasyong iyon. |
| Hitsura kapag hindi ipinapakita ang avatar | Suriin ang [Lookalike](/avatars/lookalikes) ng avatar, na makikita ng ibang manlalaro kapag fina-filter o itinatago nila ang avatar o hindi pa nila ito nilo-load. |
| Mga tag ng GameObject | Iwasang umasa sa mga ito. Nire-reset lahat sa `Untagged`. |
| Mga UnityEvent | Tumawag lamang sa mga pinapayagang target sa loob ng sariling content. |
| Mga shared na material | Asahang makikita sa bawat kopya ang mga pagbabago sa material maliban kung may sariling instance ang material (tingnan sa itaas). |

## Mga camera na nagre-render sa texture [#cameras-that-render-to-a-texture]

Kapag nakapag-render na ang camera sa isang `targetTexture`, iniuugnay ito ng laro sa GameObject nito. Kapag na-deactivate ang GameObject na iyon, dini-disable ang camera kung naka-enable ito. Sa muling pag-activate ng GameObject, ine-enable ang camera kahit na-disable ito ng script o animation habang inactive ang GameObject. Kung i-off ang ganitong camera sa pamamagitan ng pag-disable ng component habang inactive ang GameObject nito, asahang mag-o-on muli ang camera kapag na-activate ang GameObject.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Pinapayagang Component](/cck/allowed-components) ang mga component na pinananatili sa bawat uri ng content at kung paano makikita kung alin ang inalis, sa [Mga Limitasyon sa Content](/cck/content-limits) ang mga takdang maximum para sa bawat uri ng content, sa [Mga Layer](/cck/layers) ang mga tuntunin sa layer, at sa [Mga Lookalike](/avatars/lookalikes) ang nakikita ng mga manlalaro bilang kapalit ng avatar na hindi nila ipinapakita. Nakasaad sa mga pahina ng [Reperensiya ng mga component](/cck/components/) ang kategorya ng filter na kinabibilangan ng bawat component.
