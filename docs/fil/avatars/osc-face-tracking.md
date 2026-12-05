---
title: "OSC Face Tracking"
description: "Paano nagsusulat ang mga OSC parameter sa Animator at sa face tracking buffer, kasama ang buong listahan ng mga Unified Expressions parameter para sa mata, kilay, bibig, panga at dila na kinikilala ng mga OSC module ng CVR."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Bawat OSC float na ipinapadala sa `/avatar/parameters/<Name>` ay pumapasok sa dalawang queue, isa para sa mga parameter ng Animator ng avatar at isa para sa mga parameter ng face tracking. Kapag OSC eye o mouth tracking module ang aktibong face tracking module, kinokontrol ng mga pangalang nasa page na ito ang face tracking kahit hindi naka-declare ang mga ito sa Animator mo. Sa mga OSC value na `int` at `bool`, ang parameter lang ng Animator ang ina-update. Humihinto sa pag-report ng data ang mga OSC eye at mouth module kapag 5 segundo nang walang natatanggap na parameter na kinikilala nila.

## Paano nagsusulat sa dalawang queue

Binabasa ng `OSCAvatarModule.HandleIncoming` ang address at ang uri ng value.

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

Kinukuha ang hash ng face tracking payload mula sa huling bahagi ng path na pinaghihiwalay ng `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Kaya iisa ang face tracking hash ng `/avatar/parameters/EyeLidRight` at `/avatar/parameters/v2/EyeLidRight`. Sa queue ng Animator ng avatar, buong bahagi (`v2/EyeLidRight`) ang ginagamit na pangalan ng parameter. Kaya hindi magbabanggaan ang mga pangalang VRC-style na may prefix at ang mga parameter ng Animator na walang prefix, maliban kung may parameter ang avatar mo na literal na `v2/Foo` ang pangalan.

Sa Animator, laging dumadaan ang pagsulat sa `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, gaya ng nakasaad sa [Mga Setter ng Parameter](/avatars/parameter-setters/).

## Mga parameter ng mata at kilay

Kinikilala ng OSC eye module (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) ang mga pangalang ito.

| Parameter | Epekto |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direksiyon ng tingin ng bawat mata, mula `-1` hanggang `1`. Pinagsasama ang mga value para makuha ang puntong tinitingnan at hinahati rin ayon sa sign para sa mga expression ng pagtingin sa kaliwa, kanan, itaas at ibaba. |
| `EyeLidRight`, `EyeLidLeft` | Para sa pagkurap, `InverseLerp(0.75, 0, value)` (ganap na nakapikit sa `0`). Para sa pagdilat, `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Pagpikit nang bahagya. Isinusulat ang value nang walang pagbabago. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Laki ng pupil ng bawat mata. Sinusubaybayan ng module ang pinakamababa at pinakamataas na value na natanggap nito. Lumalaki ang pupil sa mga value na lampas sa gitna ng range at lumiliit sa mga value na mas mababa rito. |
| `BrowPinchRight`, `BrowPinchLeft` | Paglapit ng mga kilay sa isa't isa. |
| `BrowLowererRight`, `BrowLowererLeft` | Pagbaba ng kilay. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Pag-angat ng dulo ng kilay na malapit sa ilong. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Pag-angat ng dulo ng kilay na malapit sa sentido. |

Pinalitan ng `PupilDiameterRight` at `PupilDiameterLeft` ang iisang parameter na `PupilDilation` mula sa mga naunang build ng laro. Dahil tinutukoy ang range habang tumatakbo ang module, puwedeng hindi pantay ang pagtutugma ng mga unang value pagkapagsimula nito.

## Bibig, panga at dila (Unified Expressions)

Itinutugma ng OSC mouth module (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) ang bawat pangalan sa Unified Expressions v2 sa isang expression ng bibig. Kinikilala nito ang mga sumusunod na pangalan.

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

### Mga parameter ng bibig na may dalawang direksiyon

Iisang signed float ang value ng ilang parameter. Depende sa sign nito kung alin sa dalawang slot ng Unified Expressions ang susulatan ng module.

| Parameter | Isinusulat kapag positibo ang value | Isinusulat kapag negatibo ang value |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | palobong kanang pisngi | pasok na kanang pisngi |
| `CheekPuffSuckLeft` | palobong kaliwang pisngi | pasok na kaliwang pisngi |
| `JawX` | panga pakanan | panga pakaliwa |
| `JawZ` | panga pasulong | panga paatras |
| `MouthUpperX` | itaas na bahagi ng bibig pakanan | itaas na bahagi ng bibig pakaliwa |
| `MouthLowerX` | ibabang bahagi ng bibig pakanan | ibabang bahagi ng bibig pakaliwa |
| `TongueX` | dila pakanan | dila pakaliwa |
| `TongueY` | dila pataas | dila pababa |
| `TongueArchY` | kurba ng dila pataas | kurba ng dila pababa |
| `TongueShape` | positibong hugis | negatibong hugis |

Direktang natatanggap ng parameter ng Animator ang signed float. Sa face tracking lang ito hinahati ayon sa sign.

## Timeout

Tinatandaan ng dalawang module kung kailan sila huling nakatanggap ng parameter na kinikilala nila. Kapag 5 segundo nang walang natatanggap na ganoong parameter, `false` ang ibinabalik ng `IsDataAvailable()` hanggang may dumating na bagong data. `false` din ang ibinabalik nito habang hindi tumatakbo ang OSC server.

## Mga parameter na inilalabas sa OSCQuery

Kapag naka-bind ang OSC server, inilalabas ng `OSCAvatarModule.SetupOSCQuery` ang bawat parameter ng avatar sa ilalim ng `/avatar/parameters/...`. Kung OSC eye module ang aktibong module para sa mata, idinadagdag din nito ang mga pangalan para sa mata na may `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` at iba pa). Ganoon din sa mouth module, kahit hindi naka-declare ang mga pangalang iyon sa Animator ng avatar. Kaya puwedeng magpadala ang remote na OSCQuery client ng face tracking data sa karaniwang channel na `/avatar/parameters/` kahit hindi i-declare ng gumawa ng avatar ang bawat shape.

:::note[Paparating sa public-nightly]
Mula sa build 27002562 (2026-11-29), tumatanggap din ang laro ng face tracking data sa iisang OSC message sa `/tracking/face/v1`. Ang tanging argument nito ay blob na eksaktong 102 byte, tig-isang byte para sa bawat shape ng Unified Expressions. Kino-convert ang mga value mula sa range na 0 hanggang 255 papunta sa 0 hanggang 1. Binabasa ng OSC eye module ang unang 26 byte at ng OSC mouth module ang natitirang 76. Binabalewala ng laro ang blob na iba ang haba. Nakalista rin sa OSCQuery ang `/avatar/name`, isang read-only na string na naglalaman ng pangalan ng kasalukuyang avatar, at `/avatar/avatarfullfacetracking`, isang read-only na bool. Ang bool ay true kapag may face tracking ang avatar, wala itong naka-sync na parameter na may pangalang nagsisimula sa `v2/`, at tumatakbo ang OSC eye o mouth module. Puwedeng basahin ng app na nagpapadala ng data ang flag na ito para pumili kung gagamitin nito ang blob o ang channel na `/avatar/parameters/`.
:::
