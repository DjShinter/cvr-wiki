---
title: "Pagsubaybay sa mga parameter ng AAS"
description: "Mga parameter ng Animator ng avatar na sini-sync ng Advanced Avatar Settings, ang paggamit ng budget na 3200 bits, dalas ng pagpapadala ng mga value, mga pangalan ng parameter sa menu, mga value na sine-save sa profile at mga log na nagpapakita ng problema sa pag-sync."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Sa Advanced Avatar Settings (AAS) naipapasa sa ibang manlalaro ang mga custom na parameter ng Animator. Nagsi-sync lamang ang mga custom na parameter kung may check ang checkbox na Advanced Settings sa [CVR Avatar](/cck/components/cvr-avatar) (ang checkbox sa header ng foldout na Advanced Settings). Pinaghahatian ng mga parameter ang budget na 3200 bits. Kumokonsumo ng 32 bits ang bawat sini-sync na float o int at 8 bits ang bawat pangkat ng hanggang walong bool. Mananatiling lokal ang anumang hindi kasya. Kailangan ng mga entry sa menu para sa kulay at joystick ng mga pangalan ng parameter na may suffix (`-r`, `-g`, `-b` at `-x`, `-y`, `-z`), at mga parameter lamang na ginagamit ng isang entry sa menu ang sine-save sa mga profile.

## Mga kundisyon sa pag-sync ng parameter [#which-parameters-sync]

Kapag nag-load ang avatar, isang beses na sinusuri ng laro ang mga parameter ng `Animator` ng avatar ayon sa pagkakasunod-sunod sa controller. Maisasama lamang ang isang parameter sa set ng mga sini-sync kung natutugunan ang lahat ng kundisyon: may check ang checkbox na Advanced Settings sa CVR Avatar, hindi nagsisimula sa `#` ang pangalan ng parameter, hindi ito Trigger o [core parameter](/avatars/animator-parameters/), walang animation curve na kumokontrol dito at kasya pa ito sa budget.

Walang epekto ang menu ng Advanced Settings sa kung magsi-sync ang parameter. Kasama sa bilang ang bawat parameter sa controller na pasok sa mga kundisyon, kaya kumokonsumo pa rin ng budget ang mga naiwan na hindi na ginagamit. Kung walang check ang checkbox na Advanced Settings ng avatar, walang magsi-sync na custom na parameter.

## Budget sa bits [#bit-budget]

| Uri ng parameter | Konsumo |
| --- | --- |
| Float | 32 bits |
| Int | 32 bits (nagsi-sync ang buong range ng integer) |
| Bool | 8 bits para sa unang bool ng bawat pangkat ng walo, `0` para sa pitong kasunod |
| Trigger | 0 (laging lokal) |

Isa-isang sinusuri ang mga parameter ayon sa pagkakasunod-sunod sa controller. Kapag lalampas sa 3200 ang kabuuan dahil sa isang parameter, lalaktawan ito at mananatiling lokal. Maaari pa ring magkasya ang mga kasunod na mas maliit ang konsumo (halimbawa, isang bool na kasali sa pangkat na nasimulan na). Walang babala sa laro kapag may nilaktawang parameter, kaya maglaan ng kaunting reserba sa budget.

Ipinapakita ng CCK ang bilang sa foldout na Advanced Settings ng CVR Avatar bilang `(current, generated) of 3200 Synced Bits used`. Ang unang bilang ay para sa kasalukuyang controller sa Animation Overrides, at ang ikalawa ay ang magagamit ng controller na bubuuin ng CCK mula sa mga entry sa menu. Isinasama sa bilang ng CCK ang mga parameter na kontrolado ng animation curve, na nilalaktawan ng laro, kaya maaaring bahagyang mas mataas ang bilang ng CCK kaysa sa aktuwal na gamit ng laro.

## Pagpasa ng mga value sa ibang manlalaro [#how-values-reach-other-players]

Inilalapat lamang ng ibang manlalaro ang mga value mula sa gumagamit ng avatar kung pareho ang mga sini-sync na parameter sa kanilang kopya at sa lokal na kopya ng avatar. Kailangang magkatugma ang pangalan, type at pagkakasunod-sunod ng mga parameter. Ganito ang kalagayan kapag iisang upload ang na-load ng lahat. Kung magkaiba ang kopya, karaniwan dahil mas lumang bersiyon pa ang nasa isang client, binabalewala ng client ang mga value, pinananatili ang mga default at isinusulat ang ikalawang linya sa [Mga problema sa pag-sync](#when-sync-fails).

Ipinapadala ng client ng gumagamit ng avatar ang mga nabagong sini-sync na value nang humigit-kumulang kada apat na server tick (sampung beses kada segundo sa default na tick rate na 40, na maaaring baguhin ng server). Kaya maaaring hindi makarating sa iba ang value na nagbago at bumalik agad sa dating value sa pagitan ng dalawang pagpapadala. Ang client na kasisimula pa lang tumanggap mula sa gumagamit ng avatar, o may napalampas na update, ay tumatanggap muna ng kumpletong set ng mga value at binabalewala ang mga pagbabago hanggang sa matanggap iyon.

Kung maunang matapos ang pag-load ng avatar sa client ng ibang manlalaro kaysa sa client ng gumagamit ng avatar, mananatiling nakatago ang remote na kopya hanggang sa ma-load ito ng client ng gumagamit o dumating ang unang pose at mga value. Tumatakbo pa rin ang `Awake` at `OnEnable` ng mga component at script sa avatar bago mailapat ang mga value ng gumagamit, kaya ang mga default na value ng controller ang nakikita ng mga ito. Bago ang 2026.4.0, ina-activate muna ng tumatanggap na client ang avatar at muli itong itinatago habang naghihintay.

Samantala, ang [Lookalike](/avatars/lookalikes) ng avatar o ang fallback na pigura ang nakikita ng ibang manlalaro, kasama ang Waiting for wearer sa ilalim ng nameplate ng gumagamit ng avatar. Hindi na rin naaantala ang pag-load ng ibang avatar sa tumatanggap na client dahil sa kopyang naghihintay. Kung iulat ng client ng gumagamit na nabigong mag-load ang avatar (halimbawa, dahil hindi natapos ang setup ng isang script o bina-block ito ng sariling mga filter ng gumagamit), ititigil ng ibang manlalaro ang pag-load ng kani-kanilang kopya at ipapakitang nabigo ang pag-load ng avatar. Makikita ang fallback na pigura bilang pulang hologram, na may Failed to load sa ilalim ng nameplate. Kapag iniulat kalaunan ng client ng gumagamit na na-load na ang avatar, ilo-load ulit ito ng ibang manlalaro. Habang dina-download ang avatar, iniuulat ng client ng gumagamit ang progreso nito nang hindi bababa sa isang beses kada 20 segundo hangga't patuloy itong tumataas, kaya hindi na magmumukhang nabigo ang mabagal na download sa ibang manlalaro.

## Mga entry sa Advanced Settings at pangalan ng mga parameter [#advanced-settings-entries-and-parameter-names]

Binabasa ng laro ang bawat entry sa Advanced Settings at itinatala kung aling mga pangalan ng parameter ng Animator ang kinokontrol nito batay sa pangalan ng parameter ng entry:

| Uri ng entry | Mga parameter ng Animator |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Iba pa (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Kaya kung `HairColor` ang pangalan ng color picker, kailangan sa controller ang mga float na parameter na `HairColor-r`, `HairColor-g` at `HairColor-b`. Walang matatanggap na value mula sa color picker ang nag-iisang parameter na pinangalanang `HairColor`. Maaari lamang maisama sa mga profile ang parameter kung tinutukoy ang pangalan nito ng isang entry sa menu.

## Mga profile [#profiles]

Sine-save ng profile ang bawat parameter na ginagamit ng isang entry sa menu, maliban sa mga core parameter at mga parameter na kontrolado ng animation curve, kasama ang value nito sa sandaling mag-save ang manlalaro. Nagsi-sync pa rin ang parameter na kontrolado lamang ng mga trigger, driver, stream o OSC kung kasya ito sa budget, pero hindi ito kailanman sine-save.

Kapag nag-load ang sariling avatar ng manlalaro, inilalapat muna ng laro ang mga default na value ng mga entry sa menu. Pagkatapos ay nilo-load ang huling profile na pinili ng manlalaro para sa avatar, kung mayroon. Sa pag-load ng profile mula sa menu o sa OSC na `/avatar/profile/change`, isinusulat ang bawat naka-save na value gamit ang parehong paraan ng pagsulat na ginagamit ng menu, kaya nagsi-sync ito gaya ng pagbabago mula sa menu. Sa sariling avatar lamang ng manlalaro ganito inilalapat ang mga default at profile. Sa pag-sync natatanggap ng mga kopya ng ibang manlalaro ang mga value.

Nasa iisang file ang mga profile ng bawat avatar, ang `<avatar id>.advavtr`, sa folder na `AvatarsAdvancedSettingsProfiles` sa loob ng folder ng data ng laro (ang folder na kinalalagyan ng `Player.log`, tingnan ang [Mga log ng laro](/logs/)). I-delete ang file upang maibalik ang avatar sa mga default nito nang walang naka-save na profile. Pangalan lamang ng mga parameter ang natatandaan ng naka-save na profile, kaya kapag pinalitan ang pangalan ng isang parameter, hindi na ito maitatakda ng mga lumang profile.

## Mga problema sa pag-sync [#when-sync-fails]

Makikita sa mga sumusunod na linya sa log ng laro kung may problema:

| Linya ng log | Kahulugan |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Hindi nabuo ng client ng gumagamit ng avatar ang sync layout. Walang custom na parameter ng avatar na ito ang magsi-sync. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Magkaiba ang set ng mga sini-sync na parameter sa kopya ng tumatanggap na client at sa kopya ng gumagamit, karaniwan dahil magkaibang bersiyon ng avatar ang na-load ng dalawang client. Pananatilihin ng kopyang iyon ang mga default na value nito. |

Upang subukan ang pag-sync, baguhin ang isang entry sa menu sa isang client at obserbahan ang avatar mula sa ikalawang client sa parehong instance. Lokal ang mga parameter na nagbabago sa screen ng gumagamit ng avatar pero hindi sa ibang client. Suriin ang prefix na `#`, ang type, ang budget at ang checkbox na Advanced Settings sa CVR Avatar. Gawin ang pagsubok gamit ang na-upload na avatar. Habang suot ang avatar mula sa Build & Test, lalabas ang gumagamit bilang Incompatible sa ibang manlalaro (fallback na pigura ang makikita nila) at walang ipapadalang value ng parameter ang laro (tingnan ang [Pagsubok sa mga lokal na build](/cck/testing-and-performance#testing-local-builds)).
