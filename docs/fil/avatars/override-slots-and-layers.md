---
title: "Mga Override Slot at Layer"
description: "Mga pangalan ng clip na pinapalitan ng laro para sa mga emote, toggle, animation ng pag-upo at pagkamatay sa combat (Emote1 hanggang Emote8, ToggleDefault hanggang ToggleState7, LocSitting), ang mga pangalan sa Quick Menu at ang apat na layer ng Animator na ginagamit ng laro."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "b9ef3ab8401c"
---

Gumagana ang mga emote, walong toggle state, mga animation ng pag-upo at animation ng pagkamatay sa combat sa pamamagitan ng pagpapalit ng mga clip sa controller na nasa Animation Overrides ng [CVR Avatar](/cck/components/cvr-avatar). Hinahanap ng laro ang bawat slot batay sa pangalan ng clip sa base controller ng override controller. Kaya gumagana lamang ang slot kung may clip na eksaktong ganoon ang pangalan sa base controller. Nasa default na controller na `AvatarAnimator` ng CCK ang lahat ng slot.

## Pag-set up ng controller sa laro [#how-the-game-sets-up-your-controller]

Kapag nag-load ang avatar, inilalagay ng laro ang controller na nasa Animation Overrides ng CVR Avatar sa `Animator` sa root ng avatar. Kung may sariling clip ang laro na kapangalan ng slot na iniwang walang laman, iyon ang inilalagay sa slot. Kung walang override controller ang avatar at karaniwang Animator Controller ang nasa `Animator` nito, pinapalitan iyon ng laro ng default na controller para sa mga avatar at nawawala ang mga custom na layer.

Itinatakda rin ng laro ang ilang opsyon ng `Animator` sa root anuman ang dating naka-save na value.

| Opsyon | Value |
|--------|-------|
| Apply Root Motion | Off, kaya hindi kailanman gagalaw ang manlalaro dahil sa root motion ng mga clip |
| Update Mode | Normal (tinatanggihan ng CCK ang pag-build gamit ang anumang ibang mode) |
| Keep Animator State On Disable | On, kaya nananatili ang mga state at parameter kahit itago ang avatar |
| Culling Mode | Always Animate, sa lokal na avatar at sa mga kopya nito sa ibang client |

Hindi kayang ilipat o iikot ng mga animation ang mismong root object (ang GameObject na may CVR Avatar at `Animator`). Sa client ng gumagamit ng avatar, itinatabi ng laro ang lokal na posisyon at rotation ng root bago tumakbo ang `Animator` at ibinabalik agad ang mga ito pagkatapos. Ginagawa rin ito kapag sapilitang nag-a-update ang laro ng `Animator`. Sa mga client ng ibang manlalaro, nire-reset sa posisyon at rotation ng gumagamit ng avatar ang root nito sa bawat frame. Kaya walang nakikitang epekto ang clip na nag-a-animate ng posisyon o rotation ng root. I-animate ang isang child gaya ng armature. Hindi nire-reset ang scale ng root, kaya natutukoy pa rin ang mga lumang animation para sa pag-scale (tingnan ang [Pag-scale at Culling](/avatars/scaling-and-culling#legacy-scaling-animations)). Bago ang 2026.6.0, hindi ibinabalik ng laro ang root sa dating posisyon at rotation.

## Mga slot ng emote [#emote-slots]

| Slot | Default na clip |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, ginagamit din pansamantala para sa animation ng pagkamatay sa combat (tingnan sa ibaba) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

May kategoryang Emotes na may walong button sa pahina ng mga aksiyon ng avatar sa Quick Menu. Makikita sa bawat button ang pangalan ng clip na inilagay sa slot o ang default na pangalan sa itaas kung walang laman ang slot. Kaya mismong pangalan ng clip ang nababasa ng mga manlalaro. Kung kapangalan ng isa sa mga default ang button, ginagamit pa rin nito ang icon ng emote na iyon. Para sa anumang ibang pangalan, ginagamit ang icon ng custom na emote. Kapag pinindot ang button, itinatakda sa numero ng slot ang core parameter na `Emote` sa loob ng 0.1 segundo. Kailangang may transition ang controller batay sa value na iyon (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/)). Kapag gumalaw ang manlalaro habang tumatakbo ang emote, itinatakda ang `CancelEmote`, na ginagamit ng default na controller upang lumabas sa emote. Sa desktop, pine-play ng mga number key na 1 hanggang 8 ang parehong walong emote.

## Mga slot ng toggle [#toggle-slots]

| Slot | Default na pangalan ng button | Value ng `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

Sa parehong pahina ng Quick Menu, may kategoryang Toggles na may walong button. Ang mga label nito ay mula sa pangalan ng clip na ipinalit sa bawat slot ng toggle o sa default na pangalan para sa mga natitirang slot. Itinatakda ng button ang core parameter na `Toggle` sa katumbas nitong value. Naipapasa ang value na iyon sa ibang manlalaro sa data ng paggalaw. Hiwalay ang mga toggle state sa Advanced Avatar Settings at hindi gumagamit ng budget nito sa pag-sync. Sa desktop, pindutin ang Ctrl kasabay ng isang number key mula 1 hanggang 8 upang piliin ang mga toggle state na `0` hanggang `7`.

## Mga animation ng pag-upo: `LocSitting` [#seat-animations-locsitting]

Kapag may Overwrite Sit Animation ang aksiyong Sit At Position ng [CVR Interactable](/cck/components/cvr-interactable) sa world o prop, inilalagay ng laro ang clip na iyon sa slot na `LocSitting` ng avatar habang nakaupo ang manlalaro. Ibinabalik ang sariling clip ng avatar sa `LocSitting` kapag tumayo ang manlalaro. Ginagawa ito sa lahat ng kopya ng avatar pati sa lokal na kopya. Tinutukoy ng ibang client ang upuan ayon sa state ng pag-upo at sa upuang kinabitan ng manlalaro. Muling inilalagay ang clip kung mag-load o mapalitan ang avatar habang nakaupo pa rin ang manlalaro. Bago ang 2026.4.0, sa lokal na kopya lamang inilalagay ang animation ng upuan.

## Animation ng pagkamatay sa combat: `Emote3` [#combat-death-animation-emote3]

Sa world na may [Combat System](/cck/components/combat-system), nakikita ng ibang manlalaro ang animation ng pagkamatay sa avatar kapag nabuwal ang gumagamit nito. Pinapalitan ng kanilang client ang clip sa slot na `Emote3` ng sariling clip ng laro para sa pagkamatay, pine-play ang slot 3, at ibinabalik ang sariling clip ng avatar sa `Emote3` matapos lumipas ang Respawn Time ng Combat System. Walang kontrol ang world o avatar sa pagpili ng clip na iyon, at hindi ito pine-play sa lokal na kopya ng avatar. Habang tumatakbo ito, binabalewala ng mga kopya sa ibang client ang mga value ng `Grounded` at `Emote` sa data ng paggalaw.

## Mga layer na ginagamit ng laro [#layers-the-game-uses]

| Pangalan ng layer | Gamit sa laro |
|------------|----------------------------|
| `Locomotion/Emotes` | Binabasa ang clip na tumatakbo rito upang matukoy kung may tumatakbong emote |
| `LeftHand` | Itinatakda ang weight sa `0` habang tumatakbo ang emote at sa `1` kapag natapos ito |
| `RightHand` | Katulad ng `LeftHand` |
| `Toggles` | Walang ginagawa ang laro sa layer na ito. Bahagi lamang ng default na controller ang pangalan. |

Itinuturing na emote ang clip sa `Locomotion/Emotes` kung naglalaman ng `Emote` ang pangalan nito o katumbas ng isa sa walong pangalan ng emote. Kabilang dito ang mga pangalan ng ipinalit na clip at ang mga default na pangalan (`Wave`, `Bow` at iba pa) para sa mga slot na iniwang walang laman. Ino-off ng alinmang clip na pasok sa kondisyong ito, pati ng custom na clip, ang dalawang layer ng kamay habang tumatakbo ito upang hindi sumalungat sa emote ang mga galaw ng kamay. Pagkatapos ng unang emote, iniiwan ng laro sa weight na `1` ang parehong layer ng kamay kahit ibang weight ang itinakda sa mga ito sa pagsisimula ng controller.

Hindi sinusuri ng mga kopya sa ibang client ang clip. Ipinapaalam ng client ng gumagamit ng avatar sa data ng paggalaw na may tumatakbong emote. Binabago rin ng mga kopya ang mga layer ng kamay sa parehong paraan, tumitigil sa pagsunod sa pose mula sa tracking ng gumagamit ng avatar, at pine-play ang emote gamit ang sarili nilang `Animator` hanggang sa matapos ito.

Para maglagay ng clip sa `Locomotion/Emotes` nang hindi ino-off ang mga layer ng kamay, gumamit ng pangalang walang `Emote` at hindi kapareho ng pangalan ng alinmang emote. Madaling masira ang ganitong setup kapag pinalitan ang pangalan ng clip, kaya mas maaasahang ilagay ang clip sa hiwalay na layer.
