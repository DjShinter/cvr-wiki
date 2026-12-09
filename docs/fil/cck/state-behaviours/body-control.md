---
title: "BodyControl"
description: "State behaviour na nag-o-on o nag-o-off ng IK ng lokal na manlalaro para sa ulo, balakang, mga braso, mga binti at locomotion sa pagpasok o paglabas sa state ng Animator."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

Sa BodyControl, maaaring kontrolin ng animation ng avatar ang isang bahagi ng katawan kahit may tracking. Itinatakda nito ang IK weight ng bahagi para sa lokal na manlalaro sa pagpasok o paglabas sa state. Halimbawa, maaaring igalaw ng emote ang mga braso, panatilihin ng pose sa pag-upo ang mga binti, o pigilan ng sayaw ang awtomatikong paghakbang. Ibalik ang weight sa kasunod na state o sa mga exit task upang muling sundan ng bahagi ang tracking.

## Mga field [#fields]

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | walang laman | Mga task na tumatakbo sa `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | walang laman | Mga task na tumatakbo sa `OnStateExit`. |

Maaaring lumitaw nang isang beses lamang ang bawat bahagi ng katawan sa isang listahan. Mga bahaging wala pa sa listahan lamang ang iniaalok ng editor, at inaalis ng `OnValidate` ang mga duplicate.

## Mga field ng task [#task-fields]

Ang bawat entry ay `ABI.CCK.Components.BodyControlTask`.

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Bahagi ng katawan, na maaaring `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` o `Locomotion`. |
| `targetWeight` | `float` (0 hanggang 1) | `1` | IK weight na itatakda. Sa dropdown ng inspector, `1` ang isinusulat ng Enabled at `0` ng Disabled. |
| `transitionDuration` | `float` | `0` | Hindi ginagamit sa kasalukuyang build ng laro. |
| `isBlend` | `bool` | `false` | Nakalaan para sa blend mode na nakatago sa editor. Walang epekto ang task na naka-on ang `isBlend` sa kasalukuyang build ng laro. |

## Kontrol sa bawat bahagi [#what-each-part-controls]

Iniimbak ang mga weight para sa lokal na manlalaro at binabasa ng IK system sa bawat frame. Sumusunod lamang sa tracker ang bahagi kung aktibo ang tracking nito at higit sa zero ang weight. Sa `0`, animation ang kumokontrol sa bahagi.

| Target | Epekto kapag `0` ang weight |
| --- | --- |
| `Head` | Hindi na sumusunod ang ulo sa headset sa pamamagitan ng IK. |
| `Pelvis` | Hindi na sumusunod ang balakang sa tracker nito. |
| `LeftArm`, `RightArm` | Hindi na inaabot ng braso ang controller nito. |
| `LeftLeg`, `RightLeg` | Hindi na sumusunod ang binti sa tracker ng paa nito. |
| `Locomotion` | Naka-off ang procedural stepping, kaya nananatili ang mga paa sa posisyong itinakda ng animation. |

## Pagpasok at paglabas [#enter-and-exit]

Tumatakbo ang mga task ayon sa ayos ng listahan sa pagpasok o paglabas sa state at agad na itinatakda ang weight. Hindi awtomatikong nire-reset ang weight sa pagtatapos ng state. Mananatiling naka-disable ang bahagi hanggang i-enable ito ng ibang task o script. Nire-reset ng laro sa `1` ang lahat ng weight kapag inalis ang avatar ng lokal na manlalaro, gaya ng sa pagpapalit ng avatar, kaya walang naiiwang weight sa susunod na avatar.

Maaari ring isulat ng mga Lua script ang parehong mga weight gamit ang mga method na `SetBodyControl...Weight` sa [Player API](/lua/api/player-api). Ang huling isinulat na value ang ginagamit.

## Mga tuntunin sa sync [#sync-rules]

Kumikilos lamang ang BodyControl kapag nasa ilalim ng lokal na manlalaro ang Animator nito, kaya sa lokal na client ng gumagamit lamang ito tumatakbo. Sa ibang client, sinusuri ito ng behaviour sa unang pagtakbo at wala itong epekto pagkatapos. Nakikita pa rin ng ibang manlalaro ang resulta dahil ang binagong pose sa client ng gumagamit ang natatanggap nila. Palaging lokal ang behaviour, kaya wala itong opsyong Local Only.

## Mga avatar, prop at world [#avatars-props-and-worlds]

| Content | Paggana |
| --- | --- |
| Avatar | Oo, para sa gumagamit, sa pangunahing Animator o sa alinmang Animator ng avatar. |
| Prop | Hindi. Wala sa ilalim ng lokal na manlalaro ang Animator ng prop. |
| World | Hindi. Gamitin ang [Player API](/lua/api/player-api) ng Lua upang baguhin ang mga weight mula sa world. |
