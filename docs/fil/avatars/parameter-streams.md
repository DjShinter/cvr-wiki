---
title: "Mga Parameter Stream"
description: "Lahat ng type ng CVR Parameter Stream: naka-save na numero, binabasang value at range, mga mode ng paglalapat at pag-andar sa avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

Ipinapasa ng [CVR Parameter Stream](/cck/components/cvr-parameter-stream) sa mga parameter ng Animator ang mga kasalukuyang value mula sa laro, gaya ng oras, status ng mute ng lokal na manlalaro, ping o bilis ng rigidbody, kahit walang script. Nakalista sa pahinang ito ang bawat uri ng stream kasama ang numerong sine-save ng CCK, ang data na binabasa at ang range ng value, kasunod ang mga mode ng paglalapat ng value. Nasa pahina ng component ang mga field, mga kondisyon para sa pag-update at ang iba pang component na kailangan sa bawat kategorya.

## Mga stream sa avatar [#streams-on-an-avatar]

Sa sariling kopya lamang ng gumagamit ng avatar tumatakbo ang Parameter Stream. Tinatanggal ito ng laro sa mga kopya ng avatar ng ibang manlalaro kapag nilo-load ang mga ito. Dalawa ang pagpipiliang output sa Inspector para sa avatar.

| Output | Destinasyon ng value | Nakikita ng ibang manlalaro |
| --- | --- | --- |
| Avatar Animator | Isang parameter sa sariling `Animator` ng avatar, gamit ang paraan ng pagsulat na ginagamit din ng Advanced Settings menu | Oo, kapag may slot para sa pag-sync ang parameter |
| Sub Animator | Isang parameter sa ibang `Animator` sa loob ng avatar, na direktang itinatakda | Hindi |

Sinusunod ng Avatar Animator output ang [mga patakaran sa pagsulat ng parameter](/avatars/parameter-setters/). Hindi pinapansin ang mga core parameter, kino-convert ang value sa type ng parameter, at para lamang sa parameter na may slot para sa pag-sync nakakarating ang value sa ibang manlalaro ([Pagsubaybay sa mga parameter ng AAS](/avatars/aas-bookkeeping/)). Lagyan ng `#` sa simula ng pangalan ang parameter kapag kailangang manatili ang value sa screen ng gumagamit ng avatar, halimbawa, para sa icon ng mute na siya lamang ang kailangang makakita.

Dahil sa client lamang ng gumagamit ng avatar tumatakbo ang stream, ang gumagamit ng avatar mismo ang pinagmumulan ng data ng bawat uri ng stream na bumabasa sa "lokal na manlalaro". Sa prop o world, tumatakbo ang stream sa bawat client gamit ang sarili nitong mga value, maliban kung may kondisyon sa component na pumipigil sa pag-update. Kaya ipinapakita ng Local Ping sa prop ang sariling ping ng bawat manlalarong nakakakita sa prop.

Nag-a-update sa bawat frame ang karamihan sa mga uri ng stream. Sa slow tick lamang nag-a-update ang mga entry na nagsusulat sa CVR Variable Buffer, humigit-kumulang dalawang beses bawat segundo.

## Oras [#time]

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `0` | Time Seconds | Lokal na oras ng araw sa bilang ng segundo mula hatinggabi, kasama ang millisecond bilang decimal na bahagi. |
| `10` | Time Seconds Utc | Parehong bilang, pero sa UTC. |

## Headset, focus at zoom [#headset-focus-and-zoom]

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `20` | Device Mode | `1` sa VR, `0` sa desktop. |
| `30` | Headset On Head | `1` habang nade-detect ng proximity sensor ng headset na suot ito ng manlalaro. |
| `31` | Game Focused | `1` habang nasa window ng laro ang focus. |
| `40` | Zoom Factor | Kasalukuyang zoom sa desktop, `0` kapag walang zoom, na unti-unting umaabot sa `0.5` sa default na zoom. Sa pag-scroll habang naka-zoom, nagbabago ang value sa pagitan ng `0` at `0.9`. |
| `50` | Zoom Factor Curve | Parehong value ng Zoom Factor. |
| `130` | Time Since Headset Removed | Mga segundong lumipas mula nang alisin ang headset, `0` habang suot ito. |
| `131` | Time Since Game Unfocused | Mga segundong lumipas mula nang mawala ang focus sa laro, `0` habang nasa laro ang focus. |
| `132` | Time Since AFK | Mga segundong lumipas mula nang maging AFK ang manlalaro, `0` kapag hindi AFK. |

## Mga mata at lip sync [#eyes-and-lip-sync]

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Direksiyon ng tingin ng kaliwang mata ng avatar, paloob at palabas (X) at pababa at pataas (Y), mula `-1` hanggang `1` batay sa mga limitasyon ng anggulo ng mata. |
| `80`, `90` | Eye Movement Right X, Right Y | Parehong mga value para sa kanang mata. |
| `100`, `110` | Eye Blinking Left, Right | Antas ng pagkakapikit ng mata, mula `0` hanggang `1`. |
| `120` | Viseme Level | Lakas ng tunog para sa lip sync ng manlalaro, kapareho ng value ng core parameter na `VisemeLoudness`. |

## Avatar at lokal na manlalaro [#avatar-and-local-player]

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Mga segundong lumipas mula nang huling bigyan ng katawan ng laro ang lokal na manlalaro, kapag natapos ang pag-load ng avatar, pero kasama rin ang fallback na pigura na ibinibigay sa simula ng bawat pagpapalit ng avatar, at ang Lookalike kapag suot ito bilang preview. Sa sariling avatar, nagsisimula ang bilang kapag na-load ang avatar na iyon. Sa prop o world, nagsisimula ulit ito sa mismong pagsisimula ng pagpapalit, kaya hindi sapat ang maliit na value bilang patunay na handa na ang bagong avatar. |
| `150` | Local World Download Percentage | `0` hanggang `1` habang dina-download ang world na sasalihan, `0` sa ibang pagkakataon. |
| `160` | Local FPS | Frame rate ng lokal na manlalaro, batay sa tagal ng huling frame. |
| `170` | Local Ping | Kasalukuyang ping ng lokal na manlalaro sa game server ng instance, `0` kapag walang koneksiyon. |
| `180` | Local Player Count | Bilang ng mga manlalaro sa instance, kasama ang lokal na manlalaro. |
| `190` | Local Time Since First World Join | Mga segundong lumipas mula nang unang sumali ang lokal na manlalaro sa isang world sa kasalukuyang session. |
| `200` | Local Time Since World Join | Mga segundong lumipas mula nang sumali ang lokal na manlalaro sa kasalukuyang world. |
| `210` | Local Player Muted | `1` habang naka-mute ang mikropono ng lokal na manlalaro at habang inihahanda o pine-play ng text-to-speech ang mensahe nito. |
| `220` | Local Player Hud Enabled | `1` habang ipinapakita ang HUD. |
| `230` | Local Player Nameplates Enabled | `1` habang ipinapakita ang mga nameplate ng ibang manlalaro. |
| `240` | Local Player Height | Value ng setting na Player Height ng lokal na manlalaro sa metro, na hinati sa `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Numerong kumakatawan sa controller sa naturang kamay. Nakalista ang mga numero sa pahina ng component. |
| `260` | Local Player Full Body Enabled | `1` habang aktibo ang full body tracking. |
| `265` | Local Player Eye Tracking | `1` habang may data ang laro para sa eye tracking ng lokal na manlalaro. |
| `266` | Local Player Mouth Tracking | `1` habang may data ang laro para sa mouth tracking ng lokal na manlalaro. |
| `400` | Avatar Height | Taas ng viewpoint (mata) ng avatar sa metro, kasama ang epekto ng pag-scale. |
| `401` | Avatar Upright | Kasalukuyang taas ng view ng lokal na manlalaro na hinati sa taas nito kapag nakatayo, mula `0` hanggang `1`, kaya bumababa ang value kapag nakayukong nakabaluktot ang tuhod, nakadapa o nakahilig ang manlalaro. |

## Mga kamay at input [#hands-and-input]

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Antas ng pagpindot sa trigger, mula `0` hanggang `1`. Palaging `0` ang value para sa kaliwa sa desktop. |
| `290`, `300` | Grip Left Value, Grip Right Value | Antas ng pagpindot sa grip, mula `0` hanggang `1`. Palaging `0` ang value para sa kaliwa sa desktop. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` habang may hawak na object ang kamay na iyon. Sa desktop, sumusunod ang value para sa kanan sa iisang object na hawak ng manlalaro, habang nananatiling `0` ang sa kaliwa. |
| `1000` hanggang `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Mga input ng lokal na manlalaro para sa sasakyan. |
| `1100`, `1101` | Input Movement X, Y | Input ng lokal na manlalaro para sa paggalaw, patagilid (X) at pasulong (Y). |
| `1110`, `1111` | Input Look X, Y | Raw na input ng lokal na manlalaro para sa direksiyon ng pagtingin. |
| `1120` | Input Jump | `1` habang nakapindot ang kontrol para sa pagtalon. |
| `1150`, `1151` | Input Gesture Left, Right | Galaw ng naturang kamay, kapareho ng value ng `GestureLeft` at `GestureRight` (tingnan ang [Mga Galaw ng Kamay](/avatars/hand-gestures/)). |

## Transform [#transform]

Binabasa ng mga ito ang transform kung saan nakalagay ang Parameter Stream component.

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `500` hanggang `502` | Transform Global Position X, Y, Z | Posisyon sa world space. |
| `510` hanggang `512` | Transform Global Rotation X, Y, Z | Mga Euler angle sa world space, mula `0` hanggang `360`. |
| `513` hanggang `515` | Transform Global Scale X, Y, Z | Scale sa world space (lossy scale). |
| `520` hanggang `522` | Transform Local Position X, Y, Z | Posisyon sa local space. |
| `530` hanggang `532` | Transform Local Rotation X, Y, Z | Mga Euler angle sa local space, mula `0` hanggang `360`. |
| `533` hanggang `535` | Transform Local Scale X, Y, Z | Scale sa local space. |

## Mga fluid volume [#fluid-volumes]

Sa avatar, binabasa ng mga ito ang data ng gumagamit ng avatar. Sa prop, binabasa nila ang [Physics Influencer](/cck/components/physics-influencer) sa GameObject ng stream o sa isang parent nito.

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` habang nakalubog sa fluid hanggang balikat ang manlalaro (avatar), o habang nasa fluid ang prop. |
| `601` | Fluid Volume Depth | Lalim ng pagkakalubog ng manlalaro o prop sa fluid. |
| `602` | Fluid Volume Time Since Entered | Mga segundong lumipas mula nang pumasok sa fluid. |
| `603` | Fluid Volume Time Since Exit | Mga segundong lumipas mula nang lumabas sa fluid. |

## Instance at mga menu [#instance-and-menus]

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `1400` | Current Instance Type | Numerong kumakatawan sa uri ng privacy ng instance. Nakalista ang mga numero sa pahina ng component. |
| `1401` | Is Private Instance | `1` sa private na instance. |
| `1402` | Is Public Instance | `1` kapag hindi private ang instance. |
| `1403` | Is Group Instance | `1` sa instance ng isang group. |
| `3000` | Is Any Menu Open | `1` habang may anumang menu ng laro na nakabukas. |
| `3001` | Is Main Menu Open | `1` habang nakabukas ang Main Menu. |
| `3002` | Is Quick Menu Open | `1` habang nakabukas ang Quick Menu. |
| `10000` | ChatBox Is Typing | `1` habang ipinapakita ang indicator na nagta-type ang lokal na manlalaro. |

## Physics, mga sasakyan, combat at navigation [#physics-vehicles-combat-and-navigation]

Bawat isa sa mga ito ay bumabasa sa isang component sa GameObject ng stream o sa isang parent nito, at nananatiling `0` ang value kapag wala ang component.

| ID | Pangalan sa Inspector | Binabasa | Value |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Bilis sa metro bawat segundo. |
| `1601` hanggang `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Velocity sa world space. |
| `1604` hanggang `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Velocity sa local space ng rigidbody. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Laki ng pagbabago sa velocity bawat segundo. |
| `1611` hanggang `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Acceleration sa world space. |
| `1614` hanggang `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Acceleration sa local space. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Bilis ng pag-abante. |
| `1701` | WheelHubController/Speed Factor | Wheel hub controller | Speed factor. |
| `1710` | WheelHubController/Is Grounded | Wheel hub controller | `1` habang may kahit isang gulong na nakasayad sa lupa. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` habang nakasayad sa lupa ang gulong na ito. |
| `1721` | WheelController/RPM | Wheel controller | RPM ng gulong na ito. |
| `1800` hanggang `1802` | Current Health, Current Armor, Current Shield | [Combat System](/cck/components/combat-system) ng world para sa avatar, [Object Health](/cck/components/object-health) para sa prop | Kasalukuyang dami. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Bilis. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Natitirang distansiya sa ruta. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` habang may ruta ang agent. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` habang nasa off-mesh link. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Uri ng kasalukuyang link habang may aktibong link. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` habang nakasayad sa lupa ang naturang paa. |

## May-ari, mga seed at kulay ng manlalaro [#owner-seeds-and-player-colours]

Gumagana ang mga ito sa mga avatar at prop, at nananatiling `0` sa world. Ang may-ari ay ang gumagamit ng avatar o ang nag-spawn ng prop.

| ID | Pangalan sa Inspector | Value |
|----|----------------|-------|
| `90000` | Seed Owner | CRC32 ng user ID ng may-ari, na pareho ang numero sa bawat client. |
| `90001` | Seed Instance | CRC32 ng instance ID ng prop. Para lamang sa mga prop. |
| `90010` | Is Owner | `1` sa mga prop na ni-spawn ng lokal na manlalaro, `0` sa mga prop ng iba pang manlalaro. Sa avatar, palaging `1` ito dahil sa kopya lamang ng gumagamit ng avatar tumatakbo ang stream. |
| `90100` hanggang `90102` | Owner Primary Color R, G, B | Pangunahing kulay ng may-ari bilang manlalaro, mula `0` hanggang `1` bawat channel. |
| `90103` hanggang `90105` | Owner Secondary Color R, G, B | Pangalawang kulay ng may-ari. |
| `90106` hanggang `90108` | Owner Emission Color R, G, B | Kulay ng emission ng may-ari, ang pangunahing kulay nito kung iyon ang pinili para sa emission, at ang pangalawang kulay kung hindi. |

Ang CRC32 ay isang buong numero na maaaring umabot sa humigit-kumulang 4.3 bilyon. Eksaktong naitatago ng float ang mga buong numero hanggang humigit-kumulang 16.7 milyon, at kalahati ng lahat ng posibleng value ng CRC32 ay hindi kasya sa Int parameter. Kaya gamitin ang mga seed sa mode na `Mod` sa ibaba, na gumagamit ng buong numero sa pagkalkula. Sa Seed Owner na may `Mod` at Static Value na `4`, may nakapirming value mula `0` hanggang `3` ang bawat manlalaro. Para sa may-aring wala sa instance, ang mga default na kulay ng ChilloutVR ang binabasa.

## Mga mode ng paglalapat ng value [#application-modes]

Pinagsasama ng bawat entry ang value mula sa stream at ang isang constant (Static Value) o ang kasalukuyang value ng target bago isulat ang resulta.

| ID | Mode | Resulta |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` kapag ang `value` ay mas mababa, mas mababa o katumbas, katumbas, mas mataas o katumbas, o mas mataas sa `static`, ayon sa pagkakasunod ng mga mode. Kung hindi, `0`. |
| `141` | Mod | `value % static`, gamit ang absolute value ng `static` na itinuturing na may minimum na `0.0001`. Para sa Seed Owner at Seed Instance, modulo ng buong numero ang kinukuha gamit ang absolute value ng `static` na tinanggalan ng decimal na bahagi at itinuturing na may minimum na `1`. |
| `151` | Pow | `value` na ni-raise sa power na `static` |

Sa mga mode lamang na nagtatapos sa `1` ang ID ipinapakita ng CCK ang field na Static Value. Binabasa ng apat na mode na `Current` ang kasalukuyang value ng target sa bawat update: ang parameter ng avatar para sa Avatar Animator (bilang `1` o `0` kung bool), ang float value ng parameter na may tinukoy na pangalan para sa `Animator`, ang value ng buffer para sa Variable Buffer, at ang naka-sync na value para sa custom float. Bago ang build 27541677 (2026-12-20), ang binabasa roon para sa mga target na `Animator` ay palaging `0`, at `0` ang binabasa ng SubtractWithCurrent sa lahat ng target.
