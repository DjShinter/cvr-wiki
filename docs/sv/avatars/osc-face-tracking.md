---
title: "Ansiktsspårning via OSC"
description: "OSC-parametrar i Animator och ansiktsspårningens buffert, med samtliga namn för ögon, ögonbryn, mun, käke och tunga som ChilloutVR:s OSC-moduler känner igen från Unified Expressions."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

När ett flyttal skickas via OSC till `/avatar/parameters/<Name>` köas det både för avatarens Animator och för ansiktsspårningen. När ansiktsspårningen använder OSC-modulen för ögon eller mun styr motsvarande parametrar på den här sidan spårningen även om de saknas i Animator. OSC-värden av typen `int` och `bool` uppdaterar bara Animator-parametern. Om det går 5 sekunder utan att en modul får en parameter som den känner igen slutar modulen rapportera data.

## Köer för Animator och ansiktsspårning [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` tolkar adressen och väljer kö utifrån värdets typ. Flyttal läggs även i kön för ansiktsspårning.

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

För ansiktsspårningen beräknas hashvärdet för meddelandedata från sökvägens sista del, avgränsad med `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

`/avatar/parameters/EyeLidRight` och `/avatar/parameters/v2/EyeLidRight` ger därför samma hashvärde för ansiktsspårningen. Animator-kön använder däremot hela den del av adressen som anger parameternamnet (`v2/EyeLidRight`). Animator-parametrar utan prefix berörs därför inte av namn med prefix enligt VRC:s konvention. Ett sådant namn träffar bara en Animator-parameter om avataren deklarerar exakt samma namn, till exempel `v2/Foo`.

På Animator-sidan går varje skrivning via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, enligt [Skrivning till parametrar](/avatars/parameter-setters/).

## Parametrar för ögon och ögonbryn [#eye-and-brow-parameters]

Tabellen visar vilka parameternamn OSC-modulen för ögonspårning (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) känner igen.

| Parameter | Effekt |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blickriktning för respektive öga, från `-1` till `1`. Modulen räknar fram en gemensam blickpunkt och använder dessutom värdenas tecken för att fördela dem mellan uttrycken för blick åt vänster, åt höger, uppåt och nedåt. |
| `EyeLidRight`, `EyeLidLeft` | Modulen beräknar blinkning med `InverseLerp(0.75, 0, value)` (ögat är helt stängt vid `0`) och uttrycket för vidöppet öga med `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Anger hur mycket ögat kisar. Modulen skriver värdet oförändrat. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillstorlek för respektive öga. Modulen håller reda på det minsta och största mottagna värdet. Över intervallets mittpunkt styr värdet hur mycket pupillen vidgas, och under den styr det hur mycket pupillen dras ihop. |
| `BrowPinchRight`, `BrowPinchLeft` | Ögonbrynet dras inåt. |
| `BrowLowererRight`, `BrowLowererLeft` | Ögonbrynet sänks. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Ögonbrynet höjs i innerkant. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Ögonbrynet höjs i ytterkant. |

`PupilDiameterRight` och `PupilDiameterLeft` har ersatt den gemensamma parametern `PupilDilation` från tidigare spelbuilds. Eftersom modulen bestämmer intervallet utifrån de värden den får vid körning kan de första värdena efter start ge ojämna utslag.

## Mun, käke och tunga (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

För vart och ett av följande namn i Unified Expressions v2 finns ett motsvarande uttryck i OSC-modulen för munspårning (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`).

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` och `NeckFlexLeft` har tillkommit i den aktuella spelbuilden.

### Munparametrar med positiva och negativa värden [#bipolar-mouth-parameters]

Vissa parametrar tar ett enda flyttal med tecken. Tecknet avgör vilket av två uttryck i Unified Expressions som modulen skriver till.

| Parameter | Uttryck vid positivt värde | Uttryck vid negativt värde |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | höger kind blåses upp | höger kind sugs in |
| `CheekPuffSuckLeft` | vänster kind blåses upp | vänster kind sugs in |
| `JawX` | käken åt höger | käken åt vänster |
| `JawZ` | käken framåt | käken bakåt |
| `MouthUpperX` | munnens överdel åt höger | munnens överdel åt vänster |
| `MouthLowerX` | munnens underdel åt höger | munnens underdel åt vänster |
| `TongueX` | tungan åt höger | tungan åt vänster |
| `TongueY` | tungan uppåt | tungan nedåt |
| `TongueArchY` | tungan välvs uppåt | tungan välvs nedåt |
| `TongueShape` | tungform för positivt värde | tungform för negativt värde |

Uppdelningen gäller enbart ansiktsspårningen, medan Animator-parametern fortfarande får det ursprungliga flyttalet med tecken.

## Tidsgräns för spårningsdata [#timeout]

Båda modulerna håller reda på när de senast tog emot en parameter som de känner igen. Om det går 5 sekunder utan en sådan parameter returnerar `IsDataAvailable()` värdet `false` tills nya data kommer in. Metoden returnerar också `false` när OSC-servern inte körs.

## Tillgängliga parametrar via OSCQuery [#oscquery-surface]

När OSC-servern har bundits till en adress gör `OSCAvatarModule.SetupOSCQuery` alla avatarens parametrar tillgängliga under `/avatar/parameters/...`. När OSC-modulen för ögonspårning är aktiv lägger metoden även till ögonparametrarnas namn med prefixet `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` och så vidare). Samma regel gäller OSC-modulen för munspårning, och namnen läggs till även om de saknas i avatarens Animator. En fjärransluten OSCQuery-klient kan därmed skicka ansiktsspårningsdata via standardkanalen `/avatar/parameters/` även när avataren saknar deklarationer för enskilda uttryck.

OSCQuery listar också `/avatar/name`, en skrivskyddad sträng med den aktuella avatarens namn, och `/avatar/avatarfullfacetracking`, ett skrivskyddat booleskt värde. Värdet är sant när avataren har ansiktsspårning och saknar synkroniserade parametrar vars namn börjar med `v2/` eller innehåller `/v2/`, samtidigt som en OSC-modul för ögon- eller munspårning körs. Appen som skickar data kan läsa flaggan för att välja mellan ansiktsblobben nedan och kanalen `/avatar/parameters/`.

## Binärdata för ansiktsspårning [#face-blob]

Spelet kan också ta emot ansiktsspårningsdata i ett enda OSC-meddelande till `/tracking/face/v1`. Meddelandets enda argument är en blob på exakt 102 byte, med en byte per uttryck i Unified Expressions. Bytevärdena 0 till 255 räknas om till intervallet 0 till 1. OSC-modulen för ögonspårning läser de första 26 byten och OSC-modulen för munspårning de återstående 76. Spelet ignorerar en blob med annan längd eller ett meddelande med fler än ett argument.
