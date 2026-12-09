---
title: "Mga Limitasyon sa Content"
description: "Mga limitasyong ipinapatupad ng kasalukuyang build sa pag-load ng avatar, prop at world, kasama ang mga value at ang nangyayari kapag lumampas ang content."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Bago lumitaw ang avatar, prop o world, pinadaraan ito ng laro sa content filter na nag-aalis ng mga component na hindi pinapayagan at nagpapatupad ng mga takdang limitasyon. Nakalista ang mga limitasyon sa bawat uri ng content upang matukoy kung gagana rin sa laro ang setup na gumagana sa editor.

Sinuri ang lahat ng narito sa stable build na 2026.4.0 (public, build 27217636) at sa katumbas na scripting build (public-scripting, build 27217775). Nasa [Mga Pinapayagang Component](/cck/allowed-components) ang hiwalay na listahan ng mga component na maaaring gamitin.

## Pagpapatupad ng mga limitasyon [#how-the-filter-applies-limits]

Sinusuri ng filter (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) ang bawat component sa ilalim ng root ng content, kabilang ang mga inactive na object, ayon sa pagkakasunod ng `GetComponentsInChildren` ng Unity. Tinatanggal ang component na hindi pumasa sa pagsusuri, kasama ang bawat component sa parehong GameObject na may `[RequireComponent]` para rito. Kapag naabot ang limitasyon sa bilang, pinananatili ang mga nauna sa pagkakasunod at inaalis ang mga kasunod. Kaya maaaring mawala ang source na nasa mas malalim o mas huling child.

Dalawang beses na fina-filter ang avatar at prop, sa paghahanda ng prefab mula sa bundle at sa pag-spawn ng bawat kopya. Sa world, sabay na isinasagawa ang dalawang pagsusuri sa pag-load ng scene. Hinahati sa ilang frame ang pagproseso sa bawat kopya, kabilang ang material instancing at mga limitasyon sa bilang. May pinagsasaluhang budget na 3 ms kada frame ang magkakasabay na pag-load. Kapag naka-on ang eksperimental na verbose logging ng content filter, inilalagay sa log ang bawat inalis na component at ang dahilan. Ito ang pinakamabilis na paraan upang matukoy kung bakit may nawawala sa laro.

## Mga avatar [#avatars]

| Limitasyon | Value | Nangyayari kapag lumampas |
|---|---|---|
| Mga audio source | 100 bawat avatar | Inaalis ang ika-101 na `AudioSource` at ang mga kasunod. |
| Mga audio filter | 100 bawat avatar | Binibilang ang anim na audio filter component ng Unity at ang `SteamAudioSource`. Inaalis ang mga sobra. |
| Mga aktibong pointer at trigger | 256 sa lokal na avatar, 64 sa bawat remote na avatar | Inaalis ang pinakamatagal nang nakarehistro sa avatar upang magkaroon ng puwang. Tingnan ang [Mga pointer at trigger](#pointers-and-triggers). |
| Mga camera | Kailangang may Target Texture | Inaalis ang camera na walang Target Texture. Nililimitahan sa 1 hanggang 99 ang Depth. |
| `RectTransform` | Hindi pinapayagan | Binubura ang buong GameObject pati ang mga child, dahil ang GameObject ang tinatanggal ng filter para sa transform na hindi pinapayagan. |
| Mga layer | Itinatakda ng laro | Inililipat ang bawat object sa layer 8 (PlayerLocal) sa lokal na avatar at sa layer 10 (PlayerNetwork) sa avatar ng ibang manlalaro. |
| Mga tag | Nire-reset | Itinatakda sa `Untagged` ang bawat GameObject. |
| Renderer sorting | Default sorting layer, hanggang 1 ang order | Nire-reset ang `sortingLayerID` at nililimitahan sa 1 ang `sortingOrder`. |
| Mga collider na hindi trigger | Sa ilalim ng hip bone sa lokal na avatar | Inaalis ang mga collider sa ilalim ng hip bone. Nilalagyan ng kinematic na `Rigidbody` ang mga natitirang collider kung wala pa nito. Hindi saklaw ng tuntuning ito ang trigger collider sa lokal na avatar. |
| Particle collision | Hindi tumatama sa layer 2 (Ignore Raycast) | Inaalis ang layer mula sa `collidesWith` at nililimitahan sa 1,000,000 ang `colliderForce`. |
| Pagsisimula ng script | 30 segundo | Sa scripting build, kailangang matapos ang pagsisimula ng mga Lua script sa avatar sa loob ng `ContentLoadMeta.TaskTimeoutSeconds`. Kung hindi, mabibigo ang pag-load ng avatar na may “Async Error”. |

Inaalis sa mga kopyang nakikita ng ibang manlalaro ang mga component na pinapayagan lamang sa lokal na avatar, gaya ng [FPR Exclusion](/cck/components/fpr-exclusion) at [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger).

## Mga prop [#props]

| Limitasyon | Value | Nangyayari kapag lumampas |
|---|---|---|
| Mga audio source | 100 bawat prop | Inaalis ang mga kasunod na `AudioSource`. |
| Mga audio filter | 100 bawat prop | Kapareho ng pagbilang sa avatar. |
| Mga video player | 1 bawat prop | Unang [CVR Video Player](/cck/components/cvr-video-player) lamang ang pinananatili. |
| Mga aktibong pointer at trigger | 64 bawat prop | Inaalis ang pinakamatagal nang nakarehistro sa prop. |
| Mga canvas | World Space lamang | Binubura ang `Canvas` sa mode na Screen Space Overlay o Screen Space Camera, kasama ang GameObject at mga child nito. |
| Mga camera | Kailangang may Target Texture | Inaalis ang camera na walang Target Texture. Nililimitahan sa 1 hanggang 99 ang Depth. |
| Mga layer | 0, 1, 2, 4, 5, 6, 7, 11 at 12 | Ginagawang 0 (Default) ang anumang ibang layer. |
| Mga tag | Nire-reset | Itinatakda sa `Untagged` ang bawat GameObject. |
| Renderer sorting | Default sorting layer, hanggang 1 ang order | Kapareho ng sa avatar. |
| Mga nested na root ng content | Hindi pinapayagan | Ang root na [CVR Spawnable](/cck/components/cvr-spawnable) ang mismong prop. Inaalis ang ikalawang `CVRSpawnable` o ang `CVRAvatar` sa loob ng prop. |
| [CVR Interactable](/cck/components/cvr-interactable) | Mga trigger ng prop lamang | Inaalis ang mga trigger na wala sa listahan para sa prop at ang mga operasyong Spawn Object. Ginagawang Local Not Networked ang lahat ng action. |
| Mga Local Only na Lua script | Sa nag-spawn lamang | Inaalis ang `CVRLuaClientBehaviour` na naka-set sa Local Only para sa lahat maliban sa manlalarong nag-spawn ng prop. |
| Particle collision | Kapareho ng sa avatar | Inaalis ang layer 2 at nililimitahan sa 1,000,000 ang `colliderForce`. |
| Pagsisimula ng script | 30 segundo | Kapareho ng sa avatar. Mabibigo ang pag-load ng prop na may “Async Error”. |

Ang mga pinapayagang layer ay Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) at CameraOnly (12).

## Mga world [#worlds]

| Limitasyon | Value | Nangyayari kapag lumampas |
|---|---|---|
| Mga audio source, filter at video player | Walang limitasyon | Walang limitasyon sa bilang sa profile ng world. |
| Mga aktibong pointer at trigger | Natitirang puwang sa 4096 | Walang sariling limitasyon ang world at kasama ito sa kabuuang bilang sa scene, kasama ang bawat avatar at prop. |
| Mga nakalaang layer | 9, 13, 14 at 15 | Inililipat sa layer 0 ang mga object sa PlayerClone (9), dalawang nakalaang layer ng CVR (13, 14) at UIInternal (15). Ganito rin ang ginagawa sa mga tree prefab sa `Terrain`. |
| Mga tag | Nire-reset | Itinatakda sa `Untagged` ang bawat GameObject. |
| Mga camera | Depth na 1 hanggang 99 | Nililimitahan ang Depth. Pinananatili ang camera na walang Target Texture pero dini-disable ito. |
| `CVRWorld` | Eksaktong isa at kailangang naroon | Mabibigo ang pag-load kung walang [CVR World](/cck/components/cvr-world) sa scene. |
| LOD bias | 2 sa field of view na 60 degree | Itinatakda sa bawat pag-load ng world bilang `2 * tan(fov / 2) / tan(30)`, ayon sa field of view ng aktibong camera. |

## Mga pointer at trigger [#pointers-and-triggers]

Hindi na gumagamit ng Unity collider ang [CVR Pointer](/cck/components/cvr-pointer) at mga trigger component. Bawat isa ay nagiging contact sender o receiver sa `NAK.Contacts.ContactManager`, na may takdang kapasidad mula sa `NAK.Contacts.ContactLimits`.

| Limitasyon | Value | Nangyayari kapag lumampas |
|---|---|---|
| Mga contact sa scene | 4096 | Kapag puno na ang scene, hindi na nirerehistro ang mga bagong na-enable na pointer at trigger. |
| Lokal na avatar | 256 | Kapag may na-enable na isa pa, inaalis sa rehistro ang pinakamatagal nang nakarehistrong contact ng avatar. |
| Mga avatar ng ibang manlalaro | 64 bawat isa | Pareho ang paraan ng pag-aalis sa rehistro. |
| Bawat prop | 64 | Pareho ang paraan ng pag-aalis sa rehistro. |
| World | Walang sariling limitasyon | Saklaw lamang ng kabuuang 4096. |
| Mga pointer na idinaragdag ng laro sa manlalaro | Hindi kasama sa bilang bawat avatar | Ang mga awtomatikong pointer na Head, Hand, Finger, Foot, Torso at Mouth ay pag-aari ng manlalaro. Kasama ang mga ito sa kabuuang 4096, pero hindi sa limitasyong 256 o 64 ng avatar. |
| Mga type bawat trigger | 16 | Unang 16 na entry lamang sa mga pinapayagang type ang ginagamit. Kung may listahan ng mga pinapayagang pointer, iyon ang pumapalit sa mga type at nililimitahan din sa 16. |
| Mga particle pointer | 2 contact bawat isa | Gumagamit ng pool na may dalawang sphere sender ang pointer sa Particle System. Hanggang 2 pumapasok na particle bawat trigger event ang kinukuha at nananatiling aktibo nang 10 frame ang bawat sender. |
| Mga bagong collision pair | 512 bawat frame | Hindi kinokolekta sa frame na iyon ang mga pares na lampas sa 512. |

Mga naka-enable na contact lamang ang binibilang. Nananatiling wala sa rehistro ang inalis na pointer hanggang i-disable at muling i-enable ang GameObject o component nito. Inihahambing sa lowercase ang mga tag, kaya magkatugma ang `Hand` at `hand`.

## Rendering at mga texture [#rendering-and-textures]

| Setting | Value | Epekto |
|---|---|---|
| Mga skin weight | 4 na bone bawat vertex | Gamit ng parehong quality level ng laro (Low PC at High PC) ang apat na skin weight. Inaalis ang lampas sa ikaapat. |
| Mipmap streaming | Naka-on bilang default | Katumbas ng 80 porsiyento ng memory ng graphics card sa MB ang texture budget. Kung mas mababa ito sa 2048 MB, ino-off ang streaming. Maaari rin itong i-off sa mga eksperimental na setting. |
| Pagbaba ng mipmap level | Hanggang 2 | Hanggang dalawang mip level lamang ang maaaring ibaba ng streamer sa texture ayon sa quality setting ng laro. |
| Render queue ng nameplate | 3010 | Sa queue 3010 iginuguhit ang text ng nameplate, mga indicator plate at chat bubble. Pagkatapos pa ng mga ito iginuguhit ang material na mas mataas ang queue, kaya maaari silang matakpan. |
| Depth ng camera | 1 hanggang 99 | Nalalapat sa mga camera sa lahat ng uri ng content. |

Sa mga texture lamang na in-import nang naka-on ang Streaming Mipmaps nalalapat ang mipmap streaming. Sa quality setting ng laro nakatakda ang mga skin weight at ang pagbaba ng mipmap level.

## Pag-scale ng manlalaro at hangganan ng world [#player-scaling-and-world-bounds]

| Limitasyon | Value | Nangyayari kapag lumampas |
|---|---|---|
| Taas ng avatar na pinipili ng manlalaro | 0.2 m hanggang 5 m | Nililimitahan ang pag-scale sa gesture at menu sa `UniversalScaling.UserMinHeight` at `UserMaxHeight`. |
| Taas ng avatar mula sa ibang source | 0.01 m hanggang 10,000 m | `AbsoluteMinHeight` at `AbsoluteMaxHeight`, na ginagamit sa taas na itinakda sa OSC o ng laro mismo. |
| Distansiya mula sa origin ng world | 50,000 m | `CVRTools.MaxWorldBounds`. Tinatanggihan ang teleport o paggalaw na magtatapos sa labas nito. Nire-respawn ang manlalaro kapag umupo sa seat sa labas nito o napunta roon sa ibang paraan. |

Hiwalay na pagsusuri ang respawn height, na inilalarawan sa [CVR World](/cck/components/cvr-world).

## Mga limitasyong itinatakda ng tumitinging manlalaro [#limits-viewers-set]

Ang ilang pag-aalis ay nakabatay sa setting ng manlalarong tumitingin sa content. Magkahiwalay na itinatakda ng content filter kung aalisin sa avatar at prop ng kaibigan o ng ibang tao ang audio, audio filter, long-range audio, particle, camera, ilaw, collider, Dynamic Bones, script, custom shader at iba pang kategorya. Nakalista sa [Mga Pinapayagang Component](/cck/allowed-components) ang kategorya ng bawat component. Audio source na may Spatial Blend na mas mababa sa 1 ang long-range audio.

Maaari ring magtakda ang manlalaro ng maximum na laki ng download. Para lamang ito sa avatar, naka-off bilang default (0) at hindi nalalapat sa lokal na avatar. “Blocked by Max Size” ang ipinapakita para sa avatar na lumampas dito.

May sarili pang mga limitasyon sa avatar at prop ang eksperimental na Advanced Safety. Naka-off ito bilang default at nilalaktawan para sa mga kaibigan maliban kung pinagana rin para sa kanila. Ito ang mga default.

| Limitasyon ng Advanced Safety | Default |
|---|---|
| Mga transform | 3000 |
| Lalim ng hierarchy | 50 |
| Mga audio source | 128 |
| Mga Rigidbody | 32 |
| Mga constraint | 512 |
| Mga collider | 256 |
| Mga Animator | 64 |
| Mga ilaw (hindi kasama ang Not Important) | 2 |
| Mga particle | 1,000,000 |
| Mga particle ribbon | 10,000 |
| Mga mesh | 100 |
| Mga polygon | 2,000,000 |
| Mga projector | 20 |

Kapag naka-on ang Advanced Safety, nililimitahan din ng laro ang particle burst sa 10,000, ang particle collision shape sa 256, ang mesh particle polygon sa 100,000, ang material sa 750 at ang mga value ng spring joint sa 512,000. Inuuna nitong panatilihin ang mga component sa aktibong object na mas malapit sa root at inaalis ang natitira.

## Mga limitasyon mula sa mga lumang release note [#limits-from-older-release-notes]

Wala sa kasalukuyang build ang ilang limitasyong inanunsiyo sa naunang release. Wala na ang limitasyong 1000 renderer bawat avatar at prop (2025r181), at wala nang pagbilang ng renderer sa pag-load o pag-filter. Wala na rin ang tuntunin para sa RectMask2D sa prop (isa bawat prop na may hanggang 250 renderer sa ilalim nito, mula 2022r170). Pinapayagan ang `RectMask2D` sa prop at world. Ang limitasyong 256 pointer na inanunsiyo para sa avatar sa 2026r181 ay para lamang sa lokal na avatar. 64 ang limitasyon sa avatar ng ibang manlalaro.

## Mga kaugnay na pahina [#related]

Saklaw ng pahinang ito ang `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` at `ABI_RC.Core.CVRTools` sa `Assembly-CSharp.dll`. Nasa [Mga Pinapayagang Component](/cck/allowed-components) ang mga component na pinananatili ng filter at nasa [Mga Limitasyon ng WASM](/wasm/limits) ang mga budget ng script.
