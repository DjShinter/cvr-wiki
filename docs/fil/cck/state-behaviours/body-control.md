---
title: "BodyControl"
description: "State behaviour na nag-o-on o nag-o-off ng IK ng lokal na manlalaro para sa ulo, balakang, mga braso, mga binti at locomotion sa pagpasok o paglabas sa state ng animator."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

Sa BodyControl, maaaring kontrolin ng animation ng avatar ang isang bahagi ng katawan nang hindi ito sumusunod sa tracking. Sa pagpasok o paglabas sa state, itinatakda ng behaviour ang IK weight ng bahagi para sa lokal na manlalaro. Halimbawa, maaaring igalaw ng emote ang mga braso, panatilihin sa isang posisyon ang mga binti habang nakaupo, o pigilan ang awtomatikong paghakbang ng mga paa habang sumasayaw. Ibalik ang weight sa susunod na state o sa mga exit task upang muling sumunod sa tracking ang bahagi.

## Mga field [#fields]

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | walang laman | Mga task na tumatakbo sa pagpasok sa state. |
| `ExitTasks` | `List<BodyControlTask>` | walang laman | Mga task na tumatakbo sa paglabas sa state. |

Isang beses lamang maaaring isama ang bawat bahagi ng katawan sa bawat listahan. Mga bahaging wala pa sa listahan lamang ang iniaalok ng editor at inaalis nito ang mga duplicate.

## Mga field ng task [#task-fields]

May ganitong mga field ang bawat entry sa dalawang listahan.

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Bahagi ng katawan: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` o `Locomotion`. |
| `targetWeight` | `float` (0 hanggang 1) | `1` | IK weight na itatakda. Dropdown ito sa Inspector. `1` ang isinusulat ng Enabled at `0` ng Disabled. |
| `transitionDuration` | `float` | `0` | Hindi ginagamit sa kasalukuyang build ng laro. |
| `isBlend` | `bool` | `false` | Nakalaan para sa blend mode na nakatago sa editor. Walang epekto sa kasalukuyang build ng laro ang task na naka-on ang `isBlend`. |

## Kontrol sa bawat bahagi [#what-each-part-controls]

Iniimbak ang mga weight para sa lokal na manlalaro at binabasa ng IK system sa bawat frame. Sumusunod lamang sa tracker ang bahagi ng katawan kung aktibo ang tracking nito at higit sa zero ang weight. Kapag `0` ang weight, animation ang kumokontrol sa bahagi.

| Target | Epekto kapag `0` ang weight |
| --- | --- |
| `Head` | Hindi na sumusunod sa headset ang ulo sa pamamagitan ng IK. |
| `Pelvis` | Hindi na sumusunod ang balakang sa tracker nito. |
| `LeftArm`, `RightArm` | Hindi na umaabot ang braso sa controller nito. |
| `LeftLeg`, `RightLeg` | Hindi na sumusunod ang binti sa tracker ng paa. |
| `Locomotion` | Naka-off ang procedural stepping, kaya nananatili ang mga paa sa itinakdang posisyon ng animation. |

## Pagpasok at paglabas [#enter-and-exit]

Sa pagpasok o paglabas sa state, tumatakbo ang mga task ayon sa pagkakasunod sa listahan at agad na itinatakda ang weight. Walang awtomatikong pag-reset kapag natapos ang state, kaya mananatiling naka-disable ang bahagi hanggang i-enable ito ng ibang task o script. Nire-reset ng laro sa `1` ang bawat weight kapag inalis ang avatar ng lokal na manlalaro, halimbawa sa pagpapalit ng avatar, kaya hindi nadadala sa susunod na avatar ang naiwang weight.

Maaari ring baguhin ng mga Lua script ang parehong mga weight gamit ang mga method na `SetBodyControl...Weight` sa [Player API](/lua/api/player-api). Ang huling isinulat na value ang ginagamit.

## Mga tuntunin sa sync [#sync-rules]

May epekto lamang ang BodyControl kapag nasa ilalim ng lokal na manlalaro ang animator nito, kaya sa sariling avatar ng manlalaro lamang ito gumagana sa lokal na client. Sa ibang client, sinusuri ng behaviour ang kondisyong ito sa unang pagtakbo at wala na itong ginagawa pagkatapos. Nakikita pa rin ng ibang manlalaro ang resulta dahil binabago nito ang pose ng avatar sa client ng gumagamit, at iyon ang pose na natatanggap nila. Walang opsyong Local Only dahil palaging lokal ang behaviour.

## Mga avatar, prop at world [#avatars-props-and-worlds]

| Content | Paggana |
| --- | --- |
| Avatar | Oo, para sa gumagamit ng avatar, sa pangunahing animator o alinmang animator sa avatar. |
| Prop | Hindi. Wala sa ilalim ng lokal na manlalaro ang animator ng prop. |
| World | Hindi. Gamitin ang [Player API](/lua/api/player-api) ng Lua para baguhin ang mga weight mula sa world. |
