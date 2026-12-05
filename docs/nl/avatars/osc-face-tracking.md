---
title: "Gezichtstracking via OSC"
description: "Hoe OSC-parameters zowel naar de Animator als naar de buffer voor gezichtstracking gaan, met alle Unified Expressions-parameters voor ogen, wenkbrauwen, mond, kaak en tong die de OSC-modules van ChilloutVR herkennen."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Elke OSC-float die je naar `/avatar/parameters/<Name>` stuurt, komt in twee wachtrijen terecht. De ene is voor Animator-parameters van de avatar, de andere voor parameters voor gezichtstracking. Als de OSC-module voor oog- of mondtracking actief is, sturen de namen op deze pagina dus de gezichtstracking aan, ook als ze niet op je Animator staan. OSC-waarden van het type `int` en `bool` werken alleen de Animator-parameter bij. De OSC-modules voor oog- en mondtracking geven geen gegevens meer door als ze 5 s lang geen herkende parameter hebben ontvangen.

## Hoe beide wachtrijen worden gevuld

`OSCAvatarModule.HandleIncoming` leest het adres en bepaalt het type van de waarde.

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

De hash voor gezichtstracking wordt berekend uit het laatste deel van het pad na een `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Daardoor leveren `/avatar/parameters/EyeLidRight` en `/avatar/parameters/v2/EyeLidRight` dezelfde hash op voor gezichtstracking. De wachtrij voor de Animator gebruikt het hele deel na het adresvoorvoegsel (`v2/EyeLidRight`) als parameternaam. Namen in VRC-stijl met zo'n voorvoegsel botsen dus alleen met Animator-parameters als je avatar een parameter heeft die letterlijk zo heet, bijvoorbeeld `v2/Foo`.

Het schrijven naar de Animator loopt altijd via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, zoals beschreven bij [Parameters schrijven](/avatars/parameter-setters/).

## Parameters voor ogen en wenkbrauwen

De OSC-module voor oogtracking (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) herkent de volgende namen.

| Parameter | Effect |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kijkrichting per oog, van `-1` tot en met `1`. De module combineert de waarden tot het kijkpunt en verdeelt ze op basis van hun teken over expressies voor links, rechts, boven en beneden kijken. |
| `EyeLidRight`, `EyeLidLeft` | De waarde voor knipperen is `InverseLerp(0.75, 0, value)` (oog volledig dicht bij `0`). Voor wijd opengesperde ogen gebruikt de module `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Oog samenknijpen. De module neemt de waarde rechtstreeks over. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupilgrootte per oog. De module onthoudt de kleinste en grootste waarde die is binnengekomen. Waarden boven het midden van dat bereik sturen de pupilverwijding aan, waarden eronder de pupilvernauwing. |
| `BrowPinchRight`, `BrowPinchLeft` | Wenkbrauw naar binnen trekken. |
| `BrowLowererRight`, `BrowLowererLeft` | Wenkbrauw laten zakken. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Binnenkant van de wenkbrauw optrekken. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Buitenkant van de wenkbrauw optrekken. |

`PupilDiameterRight` en `PupilDiameterLeft` vervangen de ene parameter `PupilDilation` uit oudere builds. De module bepaalt het bereik tijdens het uitvoeren, dus vlak na het starten kunnen de eerste waarden nog onregelmatig uitpakken.

## Mond, kaak en tong (Unified Expressions)

De OSC-module voor mondtracking (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) koppelt elke naam uit Unified Expressions v2 aan één mondexpressie. De module herkent deze namen.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` en `NeckFlexLeft` zijn nieuw in de huidige build.

### Bipolaire mondparameters

Sommige parameters bestaan uit één float met teken. Aan de hand van dat teken kiest de module een van twee expressies uit Unified Expressions.

| Parameter | Positieve waarde stuurt aan | Negatieve waarde stuurt aan |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | rechterwang opblazen | rechterwang intrekken |
| `CheekPuffSuckLeft` | linkerwang opblazen | linkerwang intrekken |
| `JawX` | kaak naar rechts | kaak naar links |
| `JawZ` | kaak naar voren | kaak naar achteren |
| `MouthUpperX` | bovenlip naar rechts | bovenlip naar links |
| `MouthLowerX` | onderlip naar rechts | onderlip naar links |
| `TongueX` | tong naar rechts | tong naar links |
| `TongueY` | tong omhoog | tong omlaag |
| `TongueArchY` | tong naar boven buigen | tong naar beneden buigen |
| `TongueShape` | positieve tongvorm | negatieve tongvorm |

De Animator-parameter krijgt de oorspronkelijke float met teken. Alleen voor gezichtstracking bepaalt het teken welke expressie wordt aangestuurd.

## Time-out

Beide modules onthouden wanneer ze voor het laatst een herkende parameter hebben ontvangen. Na 5 s zonder zo'n parameter geeft `IsDataAvailable()` de waarde `false` terug tot er nieuwe gegevens binnenkomen. De methode geeft ook `false` als de OSC-server niet draait.

## Beschikbare OSCQuery-adressen

Zodra een OSC-server aan een adres is gebonden, stelt `OSCAvatarModule.SetupOSCQuery` alle parameters op de avatar beschikbaar onder `/avatar/parameters/...`. Als de OSC-module voor oogtracking actief is, voegt de methode ook de oognamen met `v2/` toe (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` enzovoort). Hetzelfde geldt voor de module voor mondtracking, ook als die namen niet op de Animator van de avatar staan. Een OSCQuery-client kan dan op afstand via het standaardkanaal `/avatar/parameters/` gegevens voor gezichtstracking sturen zonder dat je als maker elke gezichtsvorm hoeft te declareren.

:::note[Binnenkort in public-nightly]
Sinds build 27002562 (2026-11-29) ontvangt het spel ook gezichtstracking via één OSC-bericht op `/tracking/face/v1`. Het enige argument is een blob van precies 102 bytes, met één byte per gezichtsvorm van Unified Expressions. Het spel zet waarden van 0 tot en met 255 om naar waarden van 0 tot en met 1. De OSC-module voor oogtracking leest de eerste 26 bytes en de OSC-module voor mondtracking de overige 76. Het spel negeert blobs met een andere lengte. OSCQuery toont ook `/avatar/name`, de naam van de huidige avatar als alleen-lezen string, en `/avatar/avatarfullfacetracking`, een alleen-lezen bool. Die waarde is waar als de avatar gezichtstracking heeft, geen gesynchroniseerde parameter met een `v2/`-naam heeft en er een OSC-module voor oog- of mondtracking draait. Een app die de gegevens verstuurt, kan aan die waarde zien of ze de blob of het kanaal `/avatar/parameters/` moet gebruiken.
:::
