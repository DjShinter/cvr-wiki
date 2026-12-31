---
title: "Mga Limitasyon sa Content"
description: "Lahat ng takdang limitasyong ipinapatupad ng kasalukuyang build ng laro sa pag-load ng mga avatar, prop at world, kasama ang mga value at ang mangyayari sa content na lumampas sa mga ito."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Bago lumitaw ang avatar, prop o world, inaalis ng laro ang mga component na hindi pinapayagan at nagpapatupad ng ilang takdang limitasyon. Nakalista rito ang mga limitasyon para sa bawat uri ng content upang malaman ang mga dapat sundin bago bumuo ng setup na sa editor lang pala gagana.

Sinuri ang lahat ng impormasyon dito sa public build 27800784 (Disyembre 31, 2026). Mula naman sa scripting build (public-scripting, build 27800895) ang mga hanay tungkol sa pagsisimula ng script. Nasa [Mga Pinapayagang Component](/cck/allowed-components) ang hiwalay na listahan ng mga component na puwedeng gamitin.

## Pagpapatupad ng mga limitasyon [#how-limits-are-applied]

Sinusuri ng laro ang bawat component sa ilalim ng root ng content, kasama ang mga inactive na object, ayon sa pagkakasunod-sunod na ibinabalik ng `GetComponentsInChildren` ng Unity (depth first, ayon sa hierarchy). Inaalis ang component na hindi pumasa sa pagsusuri, pati ang lahat ng component sa parehong GameObject na nangangailangan dito sa pamamagitan ng `[RequireComponent]`. Kapag naabot ang limitasyon sa bilang, pinananatili ang mga naunang component sa pagkakasunod-sunod na iyon at inaalis ang mga kasunod, kaya ang source na nasa mas malalim o mas huling child ang nawawala.

Ipinapatupad ang mga limitasyon sa bilang sa bawat kopya ng avatar o prop sa pag-spawn nito, sa bawat client, kaya pare-pareho ang mga limitasyon sa lahat ng kopya. Walang ipinapakita sa manlalaro kapag may inalis. Para malaman ang mga inalis, i-on ang Enable Verbose Logging sa ilalim ng Content Filter sa mga setting ng Experimental at basahin ang log, gaya ng inilalarawan sa [Pagtukoy sa mga inalis na component](/cck/allowed-components#finding-out-what-was-removed).

## Mga avatar [#avatars]

| Limitasyon | Value | Nangyayari kapag lumampas |
|-------|-------|----------------------|
| Mga audio source | 100 bawat avatar | Inaalis ang ika-101 na `AudioSource` at lahat ng kasunod na source. |
| Mga audio filter | 100 bawat avatar | Binibilang ang anim na component ng audio filter ng Unity at ang `SteamAudioSource`. Inaalis ang mga sobra. |
| Mga active na pointer at trigger | 256 sa lokal na avatar, 64 sa mga avatar ng iba | Inaalis sa registry ang pinakamatagal nang nakarehistro sa avatar upang magkaroon ng puwang. Tingnan ang [Mga pointer at trigger](#pointers-and-triggers). |
| Mga camera | Kailangang may Target Texture | Inaalis ang camera kung wala nito. Nililimitahan ang depth sa 1 hanggang 99. |
| `RectTransform` | Hindi pinapayagan | Tinatanggal ang buong GameObject, pati ang mga child nito, dahil sinisira ng filter ang GameObject ng transform na hindi pinapayagan. |
| Mga layer | Itinatakda ng laro | Inililipat ang lahat ng object sa layer 8 (PlayerLocal) sa lokal na avatar at sa layer 10 (PlayerNetwork) sa mga avatar ng ibang manlalaro. |
| Mga tag | Nire-reset | Itinatakda sa `Untagged` ang bawat GameObject. |
| Sorting ng renderer | Default na sorting layer, order na hanggang 1 | Nire-reset ang `sortingLayerID` at nililimitahan sa 1 ang `sortingOrder`. |
| Mga collider na hindi trigger | Sa ilalim ng hip bone ng lokal na avatar | Inaalis. Nilalagyan ng kinematic na `Rigidbody` ang mga collider na nananatili kung wala pa ang mga ito. Hindi saklaw ng tuntuning ito ang mga trigger collider sa lokal na avatar. |
| Collision ng particle | Hindi kailanman tumatama sa layer 2 (Ignore Raycast) | Inaalis ang layer sa `collidesWith` at nililimitahan ang `colliderForce` sa 1,000,000. |
| Pagsisimula ng script | 30 segundo | Sa scripting build, kailangang matapos ang pag-set up ng mga Lua at WASM script sa avatar sa loob ng 30 segundo. Kung hindi, hindi maglo-load ang avatar sa client na iyon at lalabas sa log ang `Async tasks of ... did not finish in 30 seconds`. Makikita ng manlalaro ang fallback na pigura bilang pulang hologram at ang Failed to load sa nameplate ng avatar. Sa client mismo ng gumagamit ng avatar, ang pulang fallback na pigura ang suot. Hindi rin maglo-load ang avatar kung may Lua script na naglalabas ng exception sa pag-set up nito. Sa log lang makikita ang error sa pag-set up ng WASM, at maglo-load ang avatar nang nakahinto ang mga WASM script nito. |
| Mga naka-sync na parameter | 3200 bit | Lokal lang ang mga parameter na lampas sa budget, nang walang warning. Tingnan ang [Pagsubaybay sa mga parameter ng AAS](/avatars/aas-bookkeeping/). |

Ang mga component na pinapayagan lang sa lokal na avatar (halimbawa, [FPR Exclusion](/cck/components/fpr-exclusion) at [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) ay inaalis sa mga kopyang nakikita ng ibang manlalaro.

## Mga prop [#props]

| Limitasyon | Value | Nangyayari kapag lumampas |
|-------|-------|----------------------|
| Mga audio source | 100 bawat prop | Inaalis ang mga kasunod na component na `AudioSource`. |
| Mga audio filter | 100 bawat prop | Pareho ang pagbibilang sa avatar. |
| Mga video player | 1 bawat prop | Ang unang [CVR Video Player](/cck/components/cvr-video-player) lang ang pinananatili. |
| Mga active na pointer at trigger | 64 bawat prop | Inaalis sa registry ang pinakamatagal nang nakarehistro sa prop na iyon. |
| Mga canvas | World Space lamang | Tinatanggal ang `Canvas` na nasa mode na Screen Space Overlay o Screen Space Camera, kasama ang GameObject at mga child nito. |
| Mga camera | Kailangang may Target Texture | Inaalis ang camera kung wala nito. Nililimitahan ang depth sa 1 hanggang 99. |
| Mga layer | 0, 1, 2, 4, 5, 6, 7, 11 at 12 | Pinapalitan ng 0 (Default) ang anumang ibang layer. |
| Mga tag | Nire-reset | Itinatakda sa `Untagged` ang bawat GameObject. |
| Sorting ng renderer | Default na sorting layer, order na hanggang 1 | Gaya sa mga avatar. |
| Mga root ng content sa loob ng ibang content | Hindi pinapayagan | Ang root na [CVR Spawnable](/cck/components/cvr-spawnable) ang kumakatawan sa prop mismo. Inaalis ang pangalawang `CVRSpawnable` o ang `CVRAvatar` na nasa loob ng prop. |
| [CVR Interactable](/cck/components/cvr-interactable) | Mga trigger ng prop lamang | Inaalis ang mga trigger na wala sa listahan para sa prop, ginagawang Local Not Networked ang bawat action at inaalis ang mga operation na Spawn Object. |
| Mga Lua script na lokal lamang | Sa nag-spawn lamang | Inaalis ang [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) na naka-on ang Local Only sa lahat maliban sa manlalarong nag-spawn ng prop. |
| Collision ng particle | Gaya sa mga avatar | Inaalis ang layer 2 at nililimitahan sa 1,000,000 ang `colliderForce`. |
| Pagsisimula ng script | 30 segundo | Pareho ang tuntunin sa mga avatar, at sinusuri ito sa bawat client. Kapag nangyari ito sa client mismo ng nag-spawn, ipinapakita roon sa HUD ang Prop Failed to Load na may dahilang Async Error, at tinatanggal ang prop para sa lahat. Sa client ng ibang manlalaro, hindi lang lumilitaw ang prop at walang nakatatanggap ng mensahe. Makikita ang `Prop failed to load` sa listahan ng mga prop sa Quick Menu kapag itinakda itong ipakita ang lahat ng kilalang prop sa halip na ang mga na-spawn lamang. |
| Mga naka-sync na value at sub-sync | 160 byte, hanggang 160 entry sa bawat listahan | Unang binibilang ang mga sync value, saka ang mga sub-sync. Mula sa unang entry na hindi na kasya, wala nang iba pang magsi-sync, at lalabas sa log ang `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (o para sa mga sub-sync). Nilalaktawan ang buong listahan kung may higit sa 160 entry ito. Tingnan ang [CVR Spawnable](/cck/components/cvr-spawnable). |

Ang mga pinapayagang layer ay Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) at CameraOnly (12).

## Mga world [#worlds]

| Limitasyon | Value | Nangyayari kapag lumampas |
|-------|-------|----------------------|
| Mga audio source, filter at video player | Walang limitasyon | Walang takdang limitasyon sa bilang sa profile ng world. |
| Mga active na pointer at trigger | Anumang natitira sa 4096 | Walang sariling limitasyon ang world at pinaghahatian nito at ng lahat ng avatar at prop ang kabuuang bilang sa scene. |
| Mga nakalaang layer | 9, 13, 14 at 15 | Inililipat sa layer 0 ang mga object sa PlayerClone (9), dalawang nakalaang CVR layer (13, 14) o UIInternal (15). Ganito rin ang ginagawa sa mga prefab ng puno sa `Terrain`. |
| Mga tag | Nire-reset | Itinatakda sa `Untagged` ang bawat GameObject. |
| Mga camera | Depth na 1 hanggang 99 | Nililimitahan ang depth. Pinananatili ang camera na walang Target Texture pero dini-disable ito. |
| `CVRWorld` | Eksaktong isa ang kailangan | Kung walang [CVR World](/cck/components/cvr-world) sa scene, hindi maglo-load ang world at lalabas sa log ang `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 bawat world, 16 na team bawat controller | Inaalis ang controller na higit sa 16 ang team sa pag-load ng world. Kapag may limang nakarehistrong controller na, binabalewala ng laro ang natitira at isinusulat sa log ang `Ignoring game instance controller <id>, the world already has 5`. |
| LOD bias | 2 sa field of view na 60 digri | Itinatakda sa bawat pag-load ng world bilang `2 * tan(fov / 2) / tan(30)`, ayon sa field of view ng active na camera. |
| Laki ng download at laki pagkatapos ng decompression | Hindi ipinapatupad | Sa mga avatar at prop lang nalalapat ang mga limitasyon sa laki na itinakda ng mga manlalaro. |

## Mga one shot sound [#one-shot-sounds]

Pine-play ng [CVR Particle Sound](/cck/components/cvr-particle-sound) at [Gun Controller](/cck/components/gun-controller) ang mga clip nito bilang mga one shot sound. Nililimitahan ng laro ang bilang ng mga sabay-sabay na tunog nito mula sa lahat ng naka-load na content sa bawat kategorya.

| Kategorya | Sabay-sabay na tunog |
|----------|----------------|
| Mga avatar | 10 |
| Mga prop | 25 |
| Mga world | 50 |

Kapag puno na ang kategorya, naghahanap ang laro ng ibang avatar, prop o world sa kategoryang iyon na may mas maraming one shot sound kaysa sa magiging bilang ng sa humihiling kung maidagdag ang bagong tunog. Kung may makita, pinatitigil ang pinakamatagal nang tunog mula sa content na may pinakamaraming tunog at pine-play ang bago. Kung wala, hindi pine-play ang bagong tunog. Kasama na sa bilang ang tunog na naghihintay matapos ang delay batay sa bilis ng tunog. Bumababa ang bilang kapag huminto ang tunog o kapag lumipas na mula sa nakatakdang simula nito ang haba ng clip na hinati sa absolute value ng pitch (itinuturing na hindi bababa sa 0.1) at dinagdagan ng isang segundo, alinman ang mauna. Humihinto ang tunog kapag sinira ang particle sound o baril na nagpatugtog nito.

Sa aktuwal na paggamit, hindi mapagkakaitan ng isang avatar ang lahat ng iba pang avatar ng mga slot, pero hanggang 10 one shot sound ng avatar lang ang sabay-sabay na pine-play ng bawat client, na pinaghahatian ng lahat ng naka-load na avatar. Gumamit ng maiikling one shot clip at iwasang magpatugtog ng marami nang sabay-sabay upang hindi maputol o hindi marinig ang ilan.

## Mga pointer at trigger [#pointers-and-triggers]

Hindi na gumagamit ng mga collider ng Unity ang [CVR Pointer](/cck/components/cvr-pointer) at mga component ng trigger. Sinusubaybayan ng laro ang bawat naka-enable na pointer at trigger gamit ang sarili nitong sistema ng contact na may mga takdang limitasyon sa bilang.

| Limitasyon | Value | Nangyayari kapag lumampas |
|-------|-------|----------------------|
| Mga contact sa scene | 4096 | Kapag puno na ang scene, hindi nirerehistro ang anumang bagong na-enable na pointer at trigger. |
| Lokal na avatar | 256 | Kapag may isa pang na-enable, inaalis sa registry ang pinakamatagal nang nakarehistrong contact ng avatar na iyon. |
| Mga avatar ng ibang manlalaro | 64 bawat isa | Pareho ang paraan ng pag-alis sa registry. |
| Bawat prop | 64 | Pareho ang paraan ng pag-alis sa registry. |
| World | Walang sariling limitasyon | Saklaw lamang ng kabuuang limitasyon na 4096. |
| Mga pointer na idinaragdag ng laro sa mga manlalaro | Hindi kasama sa bilang ng bawat avatar | Pag-aari ng manlalaro ang mga awtomatikong pointer na Head, Hand, Finger, Foot, Torso at Mouth. Hindi sila kasama sa 256 o 64 na limitasyon ng avatar, pero kasama sila sa 4096. |
| Mga type bawat trigger | 16 | Ang unang 16 na entry lamang sa mga pinapayagang type ng trigger ang ginagamit. Kung may listahan ng mga pinapayagang pointer ang trigger, iyon ang ginagamit sa halip na mga type at nililimitahan din ito sa 16. |
| Mga particle pointer | 2 contact bawat isa | Nakikipag-contact ang pointer sa Particle System sa mga trigger gamit ang hanggang 2 particle nang sabay. Kumukuha ito ng hanggang 2 particle mula sa bawat Enter trigger event ng particle system, naglalagay ng sphere sa kinalalagyan ng bawat isa na ang laki ay laki ng particle na minultiply sa Radius Scale ng Trigger module, at pinananatiling active ang sphere na iyon sa loob ng 10 frame. |
| Mga overlap na sinusuri | 512 bawat frame | Hanggang 512 overlap ng pointer at trigger ang sinusuri ng laro bawat frame sa buong scene. Inuuna pa rin ang mga overlap na magkadikit na. Hindi natutukoy sa frame na iyon ang mga bagong overlap na lumampas sa limitasyon. |

Mga naka-enable na contact lamang ang binibilang. Hindi muling narerehistro ang pointer na inalis sa registry hanggang sa i-disable at i-enable ulit ang GameObject o component nito. Pinaghahambing ang mga tag bilang lowercase, kaya magkatugma ang `Hand` at `hand`.

## Rendering at mga texture [#rendering-and-textures]

| Setting | Value | Epekto |
|---------|-------|--------|
| Mga skin weight | 4 na bone bawat vertex | Apat na skin weight ang ginagamit ng parehong quality level na kasama sa laro (Low PC at High PC), kaya inaalis ang mga weight na lampas sa pang-apat. |
| Mipmap streaming | Naka-on bilang default | 80 porsiyento ng memory ng graphics card sa MB ang budget para sa texture. Kung mas mababa ito sa 2048 MB, ino-off ang streaming. Puwede itong i-off ng mga manlalaro sa mga eksperimental na setting. |
| Pagbaba ng mipmap level | Hanggang 2 | Hanggang dalawang mip level lang ang maaaring ibaba sa isang texture ng streamer ayon sa mga quality setting ng laro. |
| Render queue ng nameplate | 3010 | Sa queue 3010 nire-render ang text ng nameplate, mga indicator plate at chat bubble. Nahuhuling i-render ang material na mas mataas ang queue at maaaring matakpan nito ang mga iyon. |
| Depth ng camera | 1 hanggang 99 | Nalalapat sa mga camera sa bawat uri ng content. |

Sa mga texture lang na in-import nang naka-on ang Streaming Mipmaps nalalapat ang mipmap streaming. Mula sa mga quality setting ng laro itinatalaga ang limitasyon sa mga skin weight at sa pagbaba ng mipmap level, hindi mula sa script.

## Pag-scale ng manlalaro at hangganan ng world [#player-scaling-and-world-bounds]

| Limitasyon | Value | Nangyayari kapag lumampas |
|-------|-------|----------------------|
| Taas ng avatar na itinakda mismo ng gumagamit | 0.2 m hanggang 5 m | Sa range na ito nililimitahan ang pag-scale gamit ang mga galaw ng kamay at menu. |
| Taas ng avatar mula sa anumang ibang source | 0.01 m hanggang 10,000 m | Sa range na ito nililimitahan ang mga taas na itinakda gamit ang OSC at ng laro mismo. |
| Layo mula sa origin ng world | 50,000 m | Tinatanggihan ang teleport o paggalaw kung lalampas dito ang destinasyon, walang epekto ang pag-upo sa upuang lampas dito, at nire-respawn ang manlalarong napunta sa labas ng hangganan. |

Hiwalay na sinusuri ang respawn height, na inilalarawan sa [CVR World](/cck/components/cvr-world).

## Mga limitasyong itinatalaga ng manlalaro [#limits-viewers-set]

May mga pag-alis na nakadepende sa manlalarong nakakakita sa content, sa halip na sa content mismo. Sa mga setting ng content filter ng bawat manlalaro itinatakda, nang magkahiwalay para sa mga kaibigan at sa lahat ng iba pa, kung aalisin sa mga avatar at prop ang mga kategoryang gaya ng audio, audio filter, audio na may mahabang range, particle, camera, light, collider, dynamic bone, script o custom shader. Nakalista sa [Mga Pinapayagang Component](/cck/allowed-components) ang kategorya ng bawat component. Walang inaalis ang kategorya para sa audio na may mahabang range. Minamarkahan nito ang audio ng avatar at prop bilang may maikling range, gaya ng inilalarawan sa [Pag-filter ng Content](/cck/content-filtering#audio).

Mayroon ding dalawang limitasyon sa laki ang bawat manlalaro na hiwalay na itinatakda para sa mga avatar at para sa mga prop. Ang default na limitasyon sa laki ng download ay 200 MB at sa laki pagkatapos ng decompression ay 500 MB. Ang laki ng download ay ang laki ng file. Ang laki pagkatapos ng decompression ay ang value na iniuulat ng mga server ng ChilloutVR para sa upload, na inilalarawan sa mga release note ng 2026.6.0 bilang tinatayang paggamit ng memory. Unang sinusuri ng laro ang laki ng download. Laging pumapasa sa pangalawang pagsusuri ang upload na walang iniulat na laki pagkatapos ng decompression, at walang limitasyon kung 0 ang nakatakdang value. Kung nakapagtakda ang manlalaro ng limitasyon sa lumang iisang setting ng laki (Max Avatar Size o Max Prop Size), iyon ang pinananatiling limitasyon sa laki ng download. Nagsisimula sa 200 MB ang limitasyon sa laki ng download para sa iba pang manlalaro, at sa 500 MB naman ang limitasyon sa laki pagkatapos ng decompression para sa lahat.

May ilang content na hindi saklaw ng mga limitasyong ito. Hindi kailanman sinusuri ang sariling avatar ng manlalaro ayon sa sarili nitong mga limitasyon, kasama ang mga avatar na mula sa Build & Test. Hindi rin sinusuri ang avatar o prop na piniling sapilitang ipakita ng manlalaro sa self moderation. Walang anumang limitasyon sa laki ng world.

Kung lumampas ang avatar sa alinmang limitasyon ng isang manlalaro, hindi ito ida-download ng client ng manlalarong iyon. Makikita niya ang [Lookalike](/avatars/lookalikes) ng avatar kung mayroon ito at pinili niyang ipakita ang Lookalike para sa gumagamit ng avatar. Kung hindi, fallback na pigura ang makikita, at ang status sa nameplate ng gumagamit ng avatar ay Download size o Decompressed size. Para matukoy kung aling limitasyon ang pumigil sa avatar, hanapin sa log ng manlalarong iyon ang `Blocked download for <avatar id> - MaxDownloadSize` (o `MaxDecompressedSize`).

Hindi nagsi-spawn ang prop na lampas sa limitasyon sa client ng manlalarong iyon, at may markang `Prop was filtered: Blocked by Download Size` (o `Blocked by Decompressed Size`) ito sa listahan ng mga prop sa Quick Menu ng manlalaro kapag nakatakda ang listahan na ipakita ang lahat ng kilalang prop sa halip na ang mga na-spawn lang. Saklaw din ng sariling mga limitasyon ng lokal na manlalaro ang mga prop niya habang naka-on ang filter para sa sariling mga prop (`PlayerLocalPropFiltering`, naka-on bilang default). Kasama ang mga limitasyon sa prop sa kahilingan ng manlalaro na mag-spawn, kaya tinatanggihan ang prop na lumampas sa isa sa mga limitasyong iyon. Makikita sa HUD ang mensaheng Prop spawn refused at "Over your max download size" o "Over your max decompressed size". Kung may sariling prop na dumating pa rin kahit lampas sa limitasyon, inaalis ito at makikita sa HUD ang mensaheng Your prop was removed at Blocked by Download Size o Blocked by Decompressed Size. Kapag naka-off ang setting na iyon, hindi saklaw ng dalawang limitasyon ang mga sariling prop.

Nagdaragdag ang eksperimental na opsyong Advanced Safety ng sarili nitong mga limitasyon sa mga avatar at prop (naka-off bilang default, at nilalaktawan para sa mga kaibigan maliban kung tahasang i-on ito ng manlalaro para sa kanila). Ito ang mga default na value:

| Limitasyon ng Advanced Safety | Default |
|-----------------------|---------|
| Mga transform | 3000 |
| Lalim ng hierarchy | 50 |
| Mga audio source | 128 |
| Mga rigidbody | 32 |
| Mga constraint | 512 |
| Mga collider | 256 |
| Mga animator | 64 |
| Mga light (hindi kasama sa bilang ang mga light na Not Important) | 2 |
| Mga particle | 1,000,000 |
| Mga particle ribbon | 10,000 |
| Mga mesh | 100 |
| Mga polygon | 2,000,000 |
| Mga projector | 20 |

Kapag naka-on ang Advanced Safety, nililimitahan din ng laro ang mga particle burst sa 10,000, mga particle collision shape sa 256, mga polygon ng mesh particle sa 100,000, mga material sa 750 at mga value ng spring joint sa 512,000. Unang pinananatili ang mga component sa active na mga object na hindi gaanong malalim sa hierarchy at inaalis ang iba.

## Mga limitasyon mula sa mga naunang release note [#limits-from-older-release-notes]

May ilang limitasyong inanunsiyo noong mga naunang release na wala na sa kasalukuyang build. Hindi na nalalapat ang limitasyon na 1000 renderer bawat avatar at bawat prop (2025r181). Nililimitahan na lang sa kasalukuyang build ng laro ang mga renderer ayon sa mga opsyonal na limitasyon ng Advanced Safety sa itaas. Wala na rin ang dating tuntunin sa RectMask2D para sa mga prop (isang RectMask2D bawat prop na may hanggang 250 renderer sa ilalim nito, mula sa 2022r170). Pinapayagan na ang `RectMask2D` sa mga prop at world. Sa lokal na avatar lang nalalapat ang limitasyon na 256 pointer para sa mga avatar na inanunsiyo noong 2026r181. Hanggang 64 lang ang mga avatar ng ibang manlalaro.

## Mga kaugnay na pahina [#related]

Para sa mga component na pinapayagang manatili, tingnan ang [Mga Pinapayagang Component](/cck/allowed-components). Para sa mga setting ng filter ng manlalaro, tingnan ang [Pag-filter ng Content](/cck/content-filtering), at para sa mga budget ng script, tingnan ang [Mga limitasyon](/wasm/limits).
