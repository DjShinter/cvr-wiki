---
title: "Face tracking gamit ang OSC"
description: "Pagpasa ng face tracking sa avatar gamit ang OSC, kabilang ang mga float sa /avatar/parameters para sa Animator at face tracking, mga pangalan para sa mata at Unified Expressions na kinikilala ng mga OSC module, prefix na v2/, timeout, OSCQuery at pagkakasunod-sunod ng mga byte sa face blob."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "035d3e909d4f"
---

May dalawang paraan upang kontrolin ng mga face tracking app sa PC ang mukha ng avatar gamit ang OSC. Maaaring magpadala ng magkakahiwalay na float sa `/avatar/parameters/<Name>` o ng isang blob na may 102 byte sa `/tracking/face/v1`. Binabasa ng laro ang alinman sa dalawa kapag OSC ang napiling module para sa face tracking, at ipinapakita ang galaw ng mukha ng avatar gamit ang mga component na [CVR Face Tracking](/cck/components/cvr-face-tracking). Nakatala rito ang mga pangalan at pagkakasunod-sunod ng mga byte. Nasa [OSC](/avatars/osc/) ang mga port at ang iba pang gamit ng OSC.

## Pag-enable [#turning-it-on]

Piliin ang OSC sa Settings > Implementation > Face tracking > Eye Tracking Module at Mouth Tracking Module. Puwedeng piliin nang magkahiwalay ang dalawang module. Kailangang naka-on din ang OSC (tingnan ang [OSC](/avatars/osc/)). Nag-uulat lamang ng data ang OSC module habang tumatakbo ang OSC server. Humihinto ito 5 segundo matapos matanggap ang huling value na kinikilala nito, hanggang sa may bagong data. Binabasa rin ang parehong state ng mga uri ng [parameter stream](/avatars/parameter-streams/) na Local Player Eye Tracking at Local Player Mouth Tracking.

## Pagpasa ng mga float sa Animator at face tracking [#floats-feed-the-animator-and-face-tracking]

Dalawa ang ginagawa ng bawat float na ipinapadala sa `/avatar/parameters/<Name>`. Isinusulat ito sa parameter ng Animator na may eksaktong pangalang iyon kung naka-declare ito sa avatar, gaya ng karaniwang pagsulat mula sa OSC. Ipinapasa rin ito sa mga aktibong OSC module para sa face tracking, na tumutukoy sa parameter ayon sa bahagi ng pangalan pagkatapos ng huling `/`. Kaya parehong nakokontrol ng `/avatar/parameters/EyeLidRight` at `/avatar/parameters/v2/EyeLidRight` ang value ng face tracking para sa `EyeLidRight`, naka-declare man o hindi sa Animator ang alinman sa mga pangalan.

Sa Animator, ang buong pangalan ang ginagamit. Sa parameter lamang na eksaktong `v2/EyeLidRight` ang pangalan isinusulat ang value ng `v2/EyeLidRight`. Kaya hindi sumasalungat ang mga pangalang may prefix sa mga parameter na walang prefix. Sa parameter lamang ng Animator isinusulat ang mga int at bool na value at mga mensaheng walang argument. Float lamang ang tinatanggap ng face tracking.

## Mga parameter ng mata at kilay [#eye-and-brow-parameters]

Kinikilala ng OSC module para sa mata ang mga sumusunod na pangalan.

| Parameter | Epekto |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direksiyon ng tingin ng bawat mata, mula `-1` hanggang `1`. Pinagsasama ang mga value upang matukoy ang puntong tinitingnan. Hinahati rin ang mga value ayon sa sign para sa mga expression ng pagtingin pakaliwa, pakanan, pataas at pababa. |
| `EyeLidRight`, `EyeLidLeft` | Ganap na nakapikit sa `0`, nakadilat nang normal sa `0.75` at malaki ang pagkakadilat sa `1`. Para sa pagpikit, bumababa ang value mula `0.75` hanggang `0`, at para sa paglaki ng pagkakadilat, tumataas ito mula `0.75` hanggang `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Bahagyang pagpikit. Isinusulat ang value nang walang pagbabago. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Laki ng pupil ng bawat mata. Sinusubaybayan ng module ang pinakamababa at pinakamataas na value na natanggap nito. Ang mga value na mas mataas sa gitna ng range ay nagpapalaki ng pupil, at ang mga mas mababa rito ay nagpapaliit nito. |
| `BrowPinchRight`, `BrowPinchLeft` | Paglapit ng mga kilay sa isa't isa. |
| `BrowLowererRight`, `BrowLowererLeft` | Pagbaba ng kilay. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Pagtaas ng dulo ng kilay sa panig ng ilong. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Pagtaas ng dulo ng kilay sa panig ng sentido. |

Pumalit ang `PupilDiameterRight` at `PupilDiameterLeft` sa iisang parameter na `PupilDilation` ng mga naunang build ng laro. Habang tumatakbo ang module nabubuo ang range, kaya maaaring hindi pantay ang pagtutugma ng mga unang value pagkasimula nito.

## Bibig, panga at dila (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

Sa OSC module para sa bibig, tumutugma sa isang expression ng bibig ang bawat pangalan ng Unified Expressions v2. Kinikilala nito ang mga sumusunod na pangalan.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

Bago sa kasalukuyang build ng laro ang `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` at `NeckFlexLeft`.

### Mga parameter ng bibig na may sign [#signed-mouth-parameters]

May ilang parameter na binubuo ng iisang float na may sign. Hinahati ito ng module sa dalawang expression depende sa sign ng value.

| Parameter | Isinusulat kapag positibo ang value | Isinusulat kapag negatibo ang value |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | paglobo ng kanang pisngi | pagpasok ng kanang pisngi |
| `CheekPuffSuckLeft` | paglobo ng kaliwang pisngi | pagpasok ng kaliwang pisngi |
| `JawX` | panga pakanan | panga pakaliwa |
| `JawZ` | panga pasulong | panga paatras |
| `MouthUpperX` | itaas na bahagi pakanan | itaas na bahagi pakaliwa |
| `MouthLowerX` | ibabang bahagi pakanan | ibabang bahagi pakaliwa |
| `TongueX` | dila pakanan | dila pakaliwa |
| `TongueY` | dila pataas | dila pababa |
| `TongueArchY` | pagkakurba pataas | pagkakurba pababa |
| `TongueShape` | positibong shape | negatibong shape |

Kung naka-declare sa avatar ang isa sa mga pangalang ito, natatanggap pa rin ng parameter ng Animator ang orihinal na float kasama ang sign nito. Sa face tracking lamang nagaganap ang paghahati.

## OSCQuery

Inililista ng OSCQuery sa ilalim ng `/avatar/parameters/` ang bawat parameter na naka-declare sa avatar. Habang tumatakbo ang OSC module para sa mata, kasama rin sa listahan ang `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` at `v2/EyeLidLeft`. Kung may component na CVR Face Tracking ang avatar, idinaragdag ang iba pang pangalang `v2/` para sa mata (`v2/EyeSquintRight`, `v2/PupilDiameterRight` at iba pa) habang tumatakbo ang OSC module para sa mata, at lahat ng pangalang `v2/` para sa bibig habang tumatakbo ang OSC module para sa bibig. Hindi isinasama ang isang pangalan kung mayroon nang parameter ng avatar na nagtatapos sa pangalang iyon. Kaya nakakahanap ang app na sumusuporta sa OSCQuery ng channel para sa bawat shape kahit hindi naka-declare ang mga ito sa avatar.

Nakalista rin sa OSCQuery ang `/avatar/avatarfullfacetracking`, isang read-only na bool na true kapag may component na CVR Face Tracking ang avatar, wala itong naka-sync na parameter na nagsisimula sa `v2/` o naglalaman ng `/v2/`, at tumatakbo ang OSC module para sa mata o bibig. Mababasa ng nagpapadalang app ang flag na ito (ipinapadala rin ito ng laro pagkatapos ng bawat pagpapalit ng avatar) upang pumili sa face blob at sa channel na `/avatar/parameters/`.

## Face blob [#face-blob]

Tumatanggap din ang laro ng face tracking bilang iisang mensahe sa OSC sa `/tracking/face/v1` na may iisang argument na blob na eksaktong 102 byte ang haba. May tig-iisang byte bawat shape ng Unified Expressions, kung saan tumutugma ang `0` hanggang `255` sa `0` hanggang `1`. Binabasa ng OSC module para sa mata ang unang 26 byte at ng OSC module para sa bibig ang natitirang 76. Nilalaktawan ang blob na may ibang haba o mensaheng may higit sa isang argument. Kapag maraming blob ang dumating sa loob ng isang frame, ang pinakabago lamang ang ginagamit. Kinukuwenta ang direksiyon ng tingin mula sa apat na shape ng pagtingin ng bawat mata.

| Mga byte | Mga shape ayon sa pagkakasunod-sunod |
|-------|------------------|
| `0` hanggang `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` hanggang `9` | EyeClosedRight, EyeClosedLeft |
| `10` hanggang `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` hanggang `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` hanggang `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` hanggang `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` hanggang `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` hanggang `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` hanggang `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` hanggang `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` hanggang `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Pagsubok [#testing]

I-on ang Settings > Implementation > OSC > Enable Verbose Logging at hanapin sa log ng laro ang `[Receiving] Found handler and Queued action for /tracking/face/v1` o ang mga address ng mga parameter na ginagamit (tingnan ang [OSC](/avatars/osc/#testing-your-setup)). Nakikita lamang ng ibang manlalaro ang paggalaw ng mukha ng avatar kapag malapit sila at nakatingin sa gumagamit nito, gaya ng ipinaliwanag sa [Pag-scale at Culling](/avatars/scaling-and-culling/#network-ik-interest).
