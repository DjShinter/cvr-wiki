---
title: "Mga Galaw ng Kamay"
description: "Mga value ng GestureLeft at GestureRight sa ChilloutVR, input sa bawat VR controller, desktop at gamepad, at pagpapakita ng mga kamay sa Lookalike."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Isinusulat ng laro ang galaw ng bawat kamay sa `GestureLeft` at `GestureRight` bilang float mula `-1` hanggang `6`. Bukas ang kamay sa `-1`, neutral sa `0`, at mula `0` hanggang `1` ang analog na kamao. Katumbas naman ng `2` hanggang `6` ang thumbs up, baril gamit ang mga daliri, pagturo, peace sign at rock and roll. Nakadepende sa uri ng controller ang mga button o pagbaluktot ng daliri na nagbibigay ng bawat value.

## Mga value ng galaw [#gesture-values]

Ito ang mga value at katumbas na pangalan na ginagamit ng CCK:

| Value | Galaw |
| --- | --- |
| `-1` | Bukas na kamay |
| `0` | Neutral |
| `0` hanggang `1` | Analog na kamao (ganap na nakatikom sa `1`) |
| `2` | Thumbs up |
| `3` | Baril gamit ang mga daliri |
| `4` | Pagturo |
| `5` | Victory (peace sign) |
| `6` | Rock and roll |

Nasa `GestureLeftIdx` at `GestureRightIdx` ang parehong value na ni-round sa pinakamalapit na buong numero (tingnan ang [Mga Parameter ng Animator](/avatars/animator-parameters/)). Mababasa ang mga ito sa Lua gamit ang `Player.Core` (tingnan ang [PlayerAPI](/lua/api/player-api#gesture-values)).

## Pagtukoy ng galaw ayon sa device [#per-device-behaviour]

Sa VR, pumipili ang laro ng isa sa tatlong paraan ayon sa uri ng controller sa bawat kamay. Nakabatay sa pagbaluktot ng daliri ang Valve Index controller at XR hand tracking, sa trackpad naman ang Vive wand at Windows Mixed Reality controller, at sa default na paraan ang lahat ng iba pang controller (gaya ng mga controller na katulad ng Touch).

### Default na paraan (mga controller na gaya ng Touch) [#default-touch-style-controllers]

Default na paraan ang ginagamit para sa mga controller na hindi kabilang sa Index, hand tracking, Vive o Mixed Reality. Sinusuri kung nakadikit ang hinlalaki sa thumbstick o sa alinman sa dalawang face button, kung nahahawakan o napipisil ang trigger, at kung nahahawakan o napipisil ang grip, kahit bahagya lamang.

| Pagdikit ng hinlalaki | Trigger | Grip | Galaw |
| --- | --- | --- | --- |
| hindi | hindi | hindi | `-1` bukas na kamay |
| oo | oo | oo | analog na kamao ayon sa value ng grip |
| hindi | oo | `> 0.5` | `2` thumbs up |
| hindi | hindi | `> 0.5` | `3` baril gamit ang mga daliri |
| oo | hindi | `> 0.5` | `4` pagturo |
| oo | hindi | hindi | `5` peace sign |
| oo | `> 0.5` | hindi | `6` rock and roll |

Sa anumang ibang kombinasyon, `0` ang resulta. Kailangang aktibo ang tatlong input para sa analog na kamao, at sumusunod ito sa grip axis sa halip na sa trigger.

### Vive at Windows Mixed Reality [#vive-and-windows-mixed-reality]

Binabasa bilang anggulo ang input sa trackpad (`Primary2DAxis`), kaya nakabatay ang galaw sa bahagi ng trackpad na kinaroroonan ng hinlalaki. Sa dead zone sa gitna ng trackpad (30% ng radius nito), sumusunod sa trigger ang analog na kamao. Kapag lumampas sa `0.5` ang value ng grip nang walang click sa trackpad, `-1` ang resulta.

| Bahagi ng trackpad | Kaliwang kamay | Kanang kamay |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` at `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| sa loob ng dead zone at walang click | value ng trigger | value ng trigger |
| grip `> 0.5` at walang click | `-1` | `-1` |

### Index at XR hand tracking [#index-and-xr-hand-tracking]

Inihahambing ng laro ang antas ng pagbaluktot ng limang daliri (`0` kapag tuwid hanggang `1` kapag ganap na nakabaluktot) sa `0.5` at `0.75`:

| Pagbaluktot ng mga daliri | Galaw |
| --- | --- |
| Lahat ng lima ay mas mababa sa `0.5` | `-1` bukas na kamay |
| Hinlalaki na mas mababa sa `0.5`, apat na iba pa na `0.75` o higit pa | `2` thumbs up |
| Hinlalaki at hintuturo na mas mababa sa `0.5`, tatlong iba pa na `0.75` o higit pa | `3` baril gamit ang mga daliri |
| Hintuturo na mas mababa sa `0.5`, apat na iba pa na `0.75` o higit pa | `4` pagturo |
| Hintuturo at gitnang daliri na mas mababa sa `0.5`, hinlalaki, palasingsingan at kalingkingan na `0.75` o higit pa | `5` peace sign |
| Gitnang daliri na mas mababa sa `0.5`, apat na iba pa na `0.75` o higit pa | `6` |
| Hintuturo at kalingkingan na mas mababa sa `0.75`, gitnang daliri na `0.5` o higit pa, hinlalaki at palasingsingan na `0.75` o higit pa | `6` rock and roll |
| Anumang ibang posisyon na may kahit isang daliring nasa `0.75` o higit pa | value ng trigger (analog na kamao) |
| Anumang iba pa | mananatili ang dating value |

Sa mga Index controller, sumusunod sa talahanayan ang galaw habang naka-on ang Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, naka-on bilang default) o ang skeletal gesture input. Toggle ang skeletal gesture input na naka-off sa simula para sa mga Index controller. Pindutin ang primary button ng kaliwang controller (kapag naka-off ang one handed mode) o ang binding na `ControllerToggleGestures` sa SteamVR upang ilipat ang setting. Kapag ini-on ito, nao-off din ang tracking ng bawat daliri, at nagpapakita ng abiso ang HUD sa bawat pagbabago maliban kung naka-off ang Skeletal Input Change sa Settings > User Interface > HUD Notifications. Kapag parehong naka-off, mananatili ang huling value ng galaw.

Sa XR hand tracking, sumusunod sa talahanayan ang galaw habang parehong naka-on ang skeletal gesture input at Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, naka-on bilang default). Naka-on sa simula ang skeletal gesture input at naililipat ang setting sa pamamagitan ng pinch gamit ang kalingkingan habang nakaharap sa headset ang kanang palad. Mananatili rin ang huling value ng galaw habang nakaharap sa headset ang palad ng naturang kamay, o habang hindi pa binibitawan ang pinch na sinimulan sa posisyong iyon, dahil binabasa ng laro ang mga pinch na iyon bilang pagpindot sa button.

Puwede ring i-bind ang `ControllerLockGestures` sa SteamVR upang mapanatiling nakapirmi ang galaw ng dalawang kamay hanggang sa muling pagpindot.

### Desktop at gamepad [#desktop-and-gamepad]

Sa mga default na key binding, pindutin nang matagal ang Left Shift para sa kaliwang kamay o Right Shift para sa kanan at pindutin ang number key mula 1 hanggang 8. Ang value ng galaw ay ang numero na binawasan ng dalawa. Ang 1 ay bukas na kamay (`-1`), 2 ay neutral (`0`), 3 ay ganap na nakatikom na kamao (`1`), 4 ay thumbs up, 5 ay baril gamit ang mga daliri, 6 ay pagturo, 7 ay peace sign at 8 ay rock and roll. Mananatili ito hanggang sa magtakda ng ibang galaw, kaya ibinabalik ng Shift at 2 sa neutral ang kamay. Sa gamepad, pindutin nang matagal ang kaliwa o kanang shoulder button at pindutin ang isang direksiyon sa D-pad. Katumbas ng 1 hanggang 8 ang walong direksiyon, paikot pakanan mula sa itaas. Ito ang pinakamabilis na paraan upang subukan ang mga animation ng galaw ng kamay nang walang headset.

## Galaw ng kamay kapag hindi ipinapakita ang avatar [#when-a-viewer-doesnt-see-your-avatar]

Kapag hindi nakikita ng ibang manlalaro ang avatar (naka-block, sinala ng filter, naglo-load pa o nakatago dahil sa distansiya), ang [Lookalike](/avatars/lookalikes) o ang fallback na pigura ang ipinapakita bilang kapalit. Walang nagbabasa ng `GestureLeft` o `GestureRight` sa dalawa. Parehong kinokopya ng mga ito ang pose ng mga daliri ng avatar mula sa network IK. Kaya nakikita sa mga ito ang anumang epekto ng mga animation ng galaw o finger tracking sa mga daliri ng avatar, ngunit habang natatanggap lamang ng client ng tumitinging manlalaro ang data ng mga daliri. Kailangang nasa view at sapat na malapit ang gumagamit ng avatar. Kapag Lookalike ang ipinapakita para sa isang manlalarong nakatago dahil sa distansiya o rank, data ng katawan lamang ang hinihingi ng client ng tumitinging manlalaro, kaya hindi na sumusunod ang mga daliri.
