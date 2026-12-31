---
title: "Gezichtstracking via OSC"
description: "OSC-gezichtstracking op avatars: floats op /avatar/parameters, oog- en Unified Expressions-namen, prefix v2/, OSCQuery en blob voor gezichtstracking."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Apps voor gezichtstracking op dezelfde computer kunnen de gezichtsuitdrukking van de avatar op twee manieren via OSC aansturen: met afzonderlijke floats op `/avatar/parameters/<Name>` of met één blob van 102 bytes op `/tracking/face/v1`. Wanneer OSC als module voor gezichtstracking is geselecteerd, verwerkt het spel beide vormen van invoer. De avatar geeft de expressies weer via de componenten [CVR Face Tracking](/cck/components/cvr-face-tracking). Deze pagina bevat de parameternamen en de bytevolgorde. Zie [OSC](/avatars/osc/) voor de poorten en de overige OSC-mogelijkheden.

## Activering [#turning-it-on]

Selecteer OSC onder Settings > Implementation > Face tracking > Eye Tracking Module en Mouth Tracking Module. Beide modules zijn afzonderlijk instelbaar. OSC zelf moet ook aanstaan (zie [OSC](/avatars/osc/)). Een OSC-module geeft alleen gegevens door zolang de OSC-server draait. Vijf seconden na de laatst herkende waarde stopt de doorgifte totdat er nieuwe gegevens binnenkomen. De [parameterstreamtypes](/avatars/parameter-streams/) Local Player Eye Tracking en Local Player Mouth Tracking lezen dezelfde toestand uit.

## Floats voor de Animator en gezichtstracking [#floats-feed-the-animator-and-face-tracking]

Elke float die op `/avatar/parameters/<Name>` binnenkomt, heeft twee functies. Net als bij andere OSC-schrijfacties stelt de waarde de Animator-parameter met exact die naam in, als de avatar zo'n parameter declareert. Daarnaast krijgen de actieve OSC-modules voor gezichtstracking de waarde. Zij zoeken de parameter op aan de hand van het naamgedeelte na de laatste `/`. Zowel `/avatar/parameters/EyeLidRight` als `/avatar/parameters/v2/EyeLidRight` stuurt daardoor de waarde voor gezichtstracking `EyeLidRight` aan, ongeacht of de Animator een van beide namen declareert.

Voor de Animator telt de volledige naam. `v2/EyeLidRight` stelt alleen een parameter in die letterlijk `v2/EyeLidRight` heet. Namen met een voorvoegsel botsen dus nooit met eigen parameternamen zonder voorvoegsel. Int- en boolwaarden en berichten zonder argument stellen alleen de Animator-parameter in. Gezichtstracking accepteert uitsluitend floats.

## Parameters voor ogen en wenkbrauwen [#eye-and-brow-parameters]

De OSC-module voor oogtracking herkent de volgende namen.

| Parameter | Werking |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kijkrichting per oog, van `-1` tot `1`. De module combineert de waarden tot het blikpunt en verdeelt ze op basis van het teken over de expressies voor links, rechts, omhoog en omlaag kijken. |
| `EyeLidRight`, `EyeLidLeft` | Bij `0` is het oog dicht, bij `0.75` ontspannen open en bij `1` wijd open. Het sluiten loopt van `0.75` naar `0` en het wijder openen van `0.75` naar `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Samenknijpen van het oog. De module neemt de waarde ongewijzigd over. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupilgrootte per oog. De module houdt de kleinste en grootste ontvangen waarde bij. Waarden boven het midden van dat bereik sturen pupilverwijding aan, waarden eronder pupilvernauwing. |
| `BrowPinchRight`, `BrowPinchLeft` | Naar binnen trekken van de wenkbrauw. |
| `BrowLowererRight`, `BrowLowererLeft` | Laten zakken van de wenkbrauw. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Optrekken van de binnenkant van de wenkbrauw. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Optrekken van de buitenkant van de wenkbrauw. |

`PupilDiameterRight` en `PupilDiameterLeft` vervangen de enkele parameter `PupilDilation` uit eerdere builds van het spel. Omdat de module het bereik tijdens het gebruik bepaalt, kan de omzetting van de eerste waarden na het starten nog ongelijkmatig verlopen.

## Mond, kaak en tong (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

De OSC-module voor mondtracking koppelt elke naam uit Unified Expressions v2 aan één mondexpressie. De module herkent de volgende namen.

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

In de huidige build van het spel zijn `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` en `NeckFlexLeft` nieuw.

### Mondparameters met positieve en negatieve waarden [#signed-mouth-parameters]

Enkele parameters bestaan uit één float met teken, die de module op basis van het teken over twee expressies verdeelt.

| Parameter | Expressie bij een positieve waarde | Expressie bij een negatieve waarde |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | rechterwang opblazen | rechterwang intrekken |
| `CheekPuffSuckLeft` | linkerwang opblazen | linkerwang intrekken |
| `JawX` | kaak naar rechts | kaak naar links |
| `JawZ` | kaak naar voren | kaak naar achteren |
| `MouthUpperX` | bovenlip naar rechts | bovenlip naar links |
| `MouthLowerX` | onderlip naar rechts | onderlip naar links |
| `TongueX` | tong naar rechts | tong naar links |
| `TongueY` | tong omhoog | tong omlaag |
| `TongueArchY` | tong omhoog buigen | tong omlaag buigen |
| `TongueShape` | tongvorm bij positieve waarden | tongvorm bij negatieve waarden |

Als de avatar een van deze namen declareert, ontvangt de Animator-parameter nog steeds de oorspronkelijke float met teken. De splitsing vindt alleen bij de gezichtstracking plaats.

## OSCQuery [#oscquery]

OSCQuery vermeldt alle door de avatar gedeclareerde parameters onder `/avatar/parameters/`. Zolang de OSC-module voor oogtracking draait, vermeldt OSCQuery ook `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` en `v2/EyeLidLeft`. Heeft de avatar een component CVR Face Tracking, dan verschijnen ook de overige oognamen met `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` enzovoort) zolang de OSC-module voor oogtracking draait, en alle mondnamen met `v2/` zolang de OSC-module voor mondtracking draait. OSCQuery laat een naam weg als een van de eigen parameters van de avatar al op die naam eindigt. Zo vindt een app die OSCQuery ondersteunt voor elke expressie een kanaal, ook wanneer de maker die parameters niet heeft gedeclareerd.

OSCQuery vermeldt ook `/avatar/avatarfullfacetracking`, een alleen-lezen bool die waar is als de avatar een component CVR Face Tracking heeft, geen gesynchroniseerde parameter heeft waarvan de naam met `v2/` begint of `/v2/` bevat en er een OSC-module voor oog- of mondtracking draait. Een verzendende app kan die vlag uitlezen om te kiezen tussen de blob voor gezichtstracking en het kanaal `/avatar/parameters/`. Het spel verzendt de vlag ook na elke avatarwisseling.

## Blob voor gezichtstracking [#face-blob]

Het spel accepteert gezichtstracking ook als één OSC-bericht op `/tracking/face/v1`, met als enige argument een blob van exact 102 bytes. Elke expressie uit Unified Expressions krijgt één byte, waarbij het bereik van `0` tot `255` wordt omgerekend naar `0` tot `1`. De OSC-module voor oogtracking leest de eerste 26 bytes en die voor mondtracking de overige 76. Het spel negeert een blob met een andere lengte of een bericht met meer dan één argument. Als binnen één frame meerdere blobs binnenkomen, gebruikt het spel alleen de nieuwste. De kijkrichting wordt afgeleid uit de vier blikexpressies van elk oog.

| Bytes | Expressies, op volgorde |
|-------|------------------|
| `0` to `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` to `9` | EyeClosedRight, EyeClosedLeft |
| `10` to `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` to `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` to `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` to `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` to `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` to `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` to `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` to `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` to `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Testen [#testing]

Zet Settings > Implementation > OSC > Enable Verbose Logging aan en controleer het logbestand van het spel op `[Receiving] Found handler and Queued action for /tracking/face/v1` of op de betreffende parameteradressen (zie [OSC](/avatars/osc/#testing-your-setup)). Andere spelers zien het gezicht van de avatar alleen bewegen als ze dichtbij zijn en ernaar kijken. Zie [Schaling en culling](/avatars/scaling-and-culling/#network-ik-interest).
