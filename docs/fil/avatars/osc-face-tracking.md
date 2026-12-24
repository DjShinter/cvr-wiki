---
title: "Face tracking gamit ang OSC"
description: "Pagsulat ng mga value mula sa OSC sa Animator at sa buffer ng face tracking, kasama ang kumpletong listahan ng mga parameter ng Unified Expressions para sa mata, kilay, bibig, panga at dila na kinikilala ng mga OSC module ng CVR."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Kapag may ipinadalang float mula sa OSC sa `/avatar/parameters/<Name>`, pumapasok ang value sa queue ng mga parameter ng Animator ng avatar at sa queue ng mga parameter ng face tracking. Kung ang OSC module para sa mata o bibig ang aktibong module ng face tracking, nakokontrol ng mga parameter na nakalista rito ang face tracking kahit hindi naka-declare ang mga pangalan ng parameter sa Animator ng avatar. Ang mga `int` at `bool` mula sa OSC ay nagbabago lamang sa parameter ng Animator. Tumitigil sa pag-uulat ng data ang mga OSC module para sa mata at bibig kapag lumipas ang 5 segundo nang walang natatanggap na parameter na kinikilala ng mga ito.

## Pagsulat sa dalawang queue [#how-the-dual-write-works]

Tinutukoy ng `OSCAvatarModule.HandleIncoming` ang address at type ng natanggap na value.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Para kunin ang hash ng payload ng face tracking, ginagamit ang pinakahuling bahagi ng path matapos itong hatiin sa bawat `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Dahil dito, iisa ang hash para sa face tracking ng `/avatar/parameters/EyeLidRight` at `/avatar/parameters/v2/EyeLidRight`. Sa queue para sa Animator ng avatar, ginagamit na pangalan ng parameter ang buong bahaging kasunod ng address prefix (`v2/EyeLidRight`), kaya walang salungatan sa pagitan ng mga pangalang may prefix na gaya sa VRC at ng mga parameter ng Animator na walang prefix. Magkakaroon lamang ng salungatan kung may naka-declare na parameter sa avatar na `v2/Foo` mismo ang pangalan.

Laging dumadaan sa `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)` ang pagsulat ng value sa Animator. Inilalarawan ang prosesong ito sa [Mga Setter ng Parameter](/avatars/parameter-setters/).

## Mga parameter ng mata at kilay [#eye-and-brow-parameters]

Ang mga sumusunod na pangalan ang kinikilala ng OSC module para sa mata (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`).

| Parameter | Epekto |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direksiyon ng tingin ng bawat mata, mula `-1` hanggang `1`. Pinagsasama ang mga value upang matukoy ang puntong tinitingnan. Pinaghihiwalay din ang mga positibo at negatibong value upang makuha ang mga expression ng pagtingin pakaliwa, pakanan, pataas at pababa. |
| `EyeLidRight`, `EyeLidLeft` | `InverseLerp(0.75, 0, value)` para sa pagkurap (ganap na nakapikit sa `0`) at `InverseLerp(0.75, 1, value)` para sa lawak ng pagdilat. |
| `EyeSquintRight`, `EyeSquintLeft` | Bahagyang pagpikit. Isinusulat ang natanggap na value nang walang pagbabago. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Laki ng pupil sa bawat mata. Sinusubaybayan ng module ang pinakamababa at pinakamataas na value na natanggap nito. Kapag lampas sa gitna ng range ang value, lumalaki ang pupil, at kapag mas mababa rito, lumiliit ito. |
| `BrowPinchRight`, `BrowPinchLeft` | Paglapit ng mga kilay sa isa’t isa. |
| `BrowLowererRight`, `BrowLowererLeft` | Pagbaba ng bawat kilay. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Pagtaas ng dulo ng kilay sa panig ng ilong. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Pagtaas ng dulo ng kilay sa panig ng sentido. |

Pumalit ang `PupilDiameterRight` at `PupilDiameterLeft` sa iisang parameter na `PupilDilation` na ginamit sa mga naunang build ng laro. Habang tumatakbo ang module nabubuo ang range batay sa mga natatanggap na value, kaya maaaring hindi pantay ang pagtutugma ng mga unang value pagkasimula ng module.

## Bibig, panga at dila (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

Sa OSC module para sa bibig (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`), tumutugma sa isang expression ng bibig ang bawat pangalan ng Unified Expressions v2 na nakatala rito.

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

Idinagdag sa kasalukuyang build ng laro ang `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` at `NeckFlexLeft`.

### Mga parameter ng bibig na may positibo o negatibong value [#bipolar-mouth-parameters]

Iisang signed float ang value ng bawat parameter na ito. Depende sa kung positibo o negatibo ang value, pumipili ang module ng isa sa dalawang slot ng Unified Expressions na susulatan.

| Parameter | Isinusulat kapag positibo ang value | Isinusulat kapag negatibo ang value |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | paglobo ng kanang pisngi | paghigop paloob ng kanang pisngi |
| `CheekPuffSuckLeft` | paglobo ng kaliwang pisngi | paghigop paloob ng kaliwang pisngi |
| `JawX` | paggalaw ng panga pakanan | paggalaw ng panga pakaliwa |
| `JawZ` | pag-usli ng panga | pag-urong ng panga |
| `MouthUpperX` | paggalaw pakanan ng itaas na bahagi ng bibig | paggalaw pakaliwa ng itaas na bahagi ng bibig |
| `MouthLowerX` | paggalaw pakanan ng ibabang bahagi ng bibig | paggalaw pakaliwa ng ibabang bahagi ng bibig |
| `TongueX` | paggalaw ng dila pakanan | paggalaw ng dila pakaliwa |
| `TongueY` | paggalaw ng dila pataas | paggalaw ng dila pababa |
| `TongueArchY` | pagkurba ng dila pataas | pagkurba ng dila pababa |
| `TongueShape` | hugis ng dila para sa positibong value | hugis ng dila para sa negatibong value |

Natatanggap ng parameter ng Animator ang signed float nang walang pagbabago, dahil sa face tracking lamang nakabatay sa sign ng value ang pagpili ng slot.

## Limitasyon sa paghihintay ng data [#timeout]

Itinatala ng bawat module kung kailan ito huling nakatanggap ng parameter na kinikilala nito. Kapag lumipas ang 5 segundo nang walang ganoong parameter, `false` ang ibinabalik ng `IsDataAvailable()` hanggang may dumating na bagong data. `false` din ang resulta habang hindi tumatakbo ang OSC server.

## Mga parameter na available sa OSCQuery [#oscquery-surface]

Kapag naka-bind ang OSC server, ginagawang available ng `OSCAvatarModule.SetupOSCQuery` ang lahat ng parameter ng avatar sa ilalim ng `/avatar/parameters/...`. Kung ang OSC module para sa mata ang aktibo, idinaragdag din ang mga pangalan ng parameter para sa mata na may prefix na `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` at iba pa). Ganito rin kapag aktibo ang OSC module para sa bibig, kahit hindi naka-declare sa Animator ng avatar ang mga pangalang iyon. Dahil dito, maaaring magpadala ng data ng face tracking ang remote na OSCQuery client sa karaniwang channel na `/avatar/parameters/` kahit hindi isa-isang ideklara ng creator ng avatar ang lahat ng shape.

Inililista rin ng OSCQuery ang `/avatar/name`, ang pangalan ng kasalukuyang avatar bilang read-only na string, at ang `/avatar/avatarfullfacetracking`, isang read-only na bool. May value na true ang bool kapag may face tracking ang avatar, wala itong naka-sync na parameter na nagsisimula sa `v2/` o naglalaman ng `/v2/` ang pangalan, at tumatakbo ang OSC module para sa mata o bibig. Maaaring basahin ng nagpapadalang app ang flag upang piliin kung gagamitin ang blob na inilalarawan sa ibaba o ang channel na `/avatar/parameters/`.

## Blob ng face tracking [#face-blob]

Tumatanggap din ang laro ng face tracking bilang iisang OSC message sa `/tracking/face/v1`. Ang tanging argument nito ay blob na eksaktong 102 byte, tig-iisang byte sa bawat shape ng Unified Expressions, kung saan itinutumbas ang 0 hanggang 255 sa 0 hanggang 1. Binabasa ng OSC eye module ang unang 26 na byte at ng OSC mouth module ang natitirang 76. Hindi pinapansin ang blob na iba ang haba o ang message na may higit sa isang argument.
