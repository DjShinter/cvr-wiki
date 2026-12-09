---
title: "Gezichtstracking via OSC"
description: "De verwerking van OSC-parameters voor de Animator en de buffer voor gezichtstracking, met alle Unified Expressions-parameters voor ogen, wenkbrauwen, mond, kaak en tong die ChilloutVR herkent."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Een float die via OSC binnenkomt op `/avatar/parameters/<Name>` gaat naar twee wachtrijen, één voor de Animator-parameters van de avatar en één voor gezichtstracking. Als gezichtstracking de OSC-module voor oog- of mondtracking gebruikt, volstaan de parameternamen op deze pagina om de tracking aan te sturen. De Animator hoeft die parameters daarvoor niet te declareren. Bij OSC-waarden van het type `int` en `bool` verandert alleen de Animator-parameter. De OSC-modules voor oog- en mondtracking geven geen gegevens meer door zodra ze 5 s lang geen herkende parameter hebben ontvangen.

## Verwerking via twee wachtrijen [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` ontleedt het adres en bepaalt aan de hand van het waardetype welke wachtrij de gegevens krijgt.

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

Voor de hash in de payload voor gezichtstracking telt alleen het laatste segment van het pad, met `/` als scheidingsteken.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

`/avatar/parameters/EyeLidRight` en `/avatar/parameters/v2/EyeLidRight` leveren daardoor dezelfde hash op voor gezichtstracking. De wachtrij voor de Animator gebruikt het volledige deel na het adresvoorvoegsel (`v2/EyeLidRight`) als parameternaam. Een naam met een voorvoegsel in VRC-stijl komt dus alleen overeen met een Animator-parameter als de avatar die parameter met exact dezelfde naam declareert, bijvoorbeeld `v2/Foo`.

De Animator-parameter wordt altijd ingesteld via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. De pagina [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/) beschrijft die aanroep.

## Parameters voor ogen en wenkbrauwen [#eye-and-brow-parameters]

De OSC-module voor oogtracking (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) herkent de namen in de tabel.

| Parameter | Werking |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kijkrichting per oog, van `-1` tot en met `1`. De module combineert de waarden om te bepalen waarop de blik is gericht. Het teken van de waarden bepaalt bovendien welke afzonderlijke expressies voor links, rechts, omhoog en omlaag kijken de module aanstuurt. |
| `EyeLidRight`, `EyeLidLeft` | Voor knipperen gebruikt de module `InverseLerp(0.75, 0, value)`, waarbij het oog bij `0` volledig dicht is. Voor een wijd geopend oog gebruikt de module `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | De module neemt de waarde voor het samenknijpen van het oog ongewijzigd over. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupilgrootte per oog. De module houdt bij wat de laagste en hoogste ontvangen waarde is. Waarden boven het midden van dat bereik sturen pupilverwijding aan, waarden onder het midden pupilvernauwing. |
| `BrowPinchRight`, `BrowPinchLeft` | Naar binnen trekken van de wenkbrauw. |
| `BrowLowererRight`, `BrowLowererLeft` | Laten zakken van de wenkbrauw. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Optrekken van de binnenkant van de wenkbrauw. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Optrekken van de buitenkant van de wenkbrauw. |

`PupilDiameterRight` en `PupilDiameterLeft` vervangen `PupilDilation`, de enige parameter voor pupilgrootte in oudere builds. De module bepaalt het bereik aan de hand van de binnenkomende waarden. Daardoor kan de eerste reeks waarden na het starten nog ongelijkmatig worden omgerekend.

## Mond, kaak en tong (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

Voor elk van de onderstaande namen uit Unified Expressions v2 stuurt de OSC-module voor mondtracking (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) één mondexpressie aan.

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

In de huidige build zijn `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` en `NeckFlexLeft` toegevoegd.

### Mondparameters met positieve en negatieve waarden [#bipolar-mouth-parameters]

Voor sommige parameters verdeelt de module de waarden over twee expressies uit Unified Expressions. Elke ontvangen float gaat op basis van het teken naar één van die twee expressies.

| Parameter | Expressie bij een positieve waarde | Expressie bij een negatieve waarde |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | rechterwang opblazen | rechterwang intrekken |
| `CheekPuffSuckLeft` | linkerwang opblazen | linkerwang intrekken |
| `JawX` | kaak naar rechts bewegen | kaak naar links bewegen |
| `JawZ` | kaak naar voren bewegen | kaak naar achteren bewegen |
| `MouthUpperX` | bovenlip naar rechts bewegen | bovenlip naar links bewegen |
| `MouthLowerX` | onderlip naar rechts bewegen | onderlip naar links bewegen |
| `TongueX` | tong naar rechts bewegen | tong naar links bewegen |
| `TongueY` | tong omhoog bewegen | tong omlaag bewegen |
| `TongueArchY` | tong omhoog buigen | tong omlaag buigen |
| `TongueShape` | tongvorm voor positieve waarden | tongvorm voor negatieve waarden |

De splitsing geldt alleen voor de gezichtstracking. De Animator-parameter ontvangt de oorspronkelijke float, inclusief het teken.

## Time-out [#timeout]

Beide modules houden bij wanneer ze voor het laatst een herkende parameter hebben ontvangen. Verstrijkt er 5 s zonder zo'n parameter, dan geeft `IsDataAvailable()` de waarde `false` terug tot er nieuwe gegevens binnenkomen. Zolang de OSC-server niet draait, geeft de methode eveneens `false` terug.

## Beschikbare OSCQuery-adressen [#oscquery-surface]

Zodra de OSC-server aan een adres is gebonden, maakt `OSCAvatarModule.SetupOSCQuery` alle parameters van de avatar beschikbaar onder `/avatar/parameters/...`. Is de OSC-module voor oogtracking actief, dan voegt de methode de parameternamen voor ogen met het voorvoegsel `v2/` toe, zoals `v2/EyeLeftX`, `v2/EyeLidRight` en `v2/PupilDiameterRight`. Voor de OSC-module voor mondtracking geldt hetzelfde. De namen verschijnen ook als de Animator van de avatar die parameters niet declareert. Zo kan een OSCQuery-client op afstand via het standaardkanaal `/avatar/parameters/` gegevens voor gezichtstracking sturen zonder dat de maker elke expressie als parameter hoeft te declareren.

OSCQuery vermeldt daarnaast `/avatar/name`, een alleen-lezen tekenreeks met de naam van de huidige avatar, en `/avatar/avatarfullfacetracking`, een alleen-lezen bool. Die bool is waar als de avatar gezichtstracking heeft, geen gesynchroniseerde parameter heeft waarvan de naam met `v2/` begint of `/v2/` bevat, en er een OSC-module voor oog- of mondtracking draait. Aan de hand van deze vlag kan de verzendende app kiezen tussen de hieronder beschreven blob en het kanaal `/avatar/parameters/`.

## Blob voor gezichtstracking [#face-blob]

Het spel accepteert gezichtstracking ook als één OSC-bericht op `/tracking/face/v1`, met als enige argument een blob van exact 102 bytes. Elke expressie uit Unified Expressions krijgt één byte, waarbij waarden van 0 tot en met 255 worden omgerekend naar 0 tot en met 1. De OSC-module voor oogtracking leest de eerste 26 bytes en die voor mondtracking de overige 76. Het spel negeert een blob met een andere lengte en een bericht met meer dan één argument.
