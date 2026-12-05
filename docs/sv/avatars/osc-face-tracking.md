---
title: "Ansiktsspårning via OSC"
description: "Så skriver OSC-parametrar till både Animator och ansiktsspårningens buffert, med alla parameternamn från Unified Expressions för ögon, ögonbryn, mun, käke och tunga som spelets OSC-moduler känner igen."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Varje flyttal som skickas via OSC till `/avatar/parameters/<Name>` hamnar i två köer, en för avatarens Animator-parametrar och en för ansiktsspårningens parametrar. När OSC-modulen för ögon- eller munspårning är aktiv styr namnen på den här sidan ansiktsspårningen oavsett om du har deklarerat dem i Animator. OSC-värden av typen `int` och `bool` uppdaterar bara Animator-parametern. OSC-modulerna för ögon och mun slutar rapportera data efter 5 s utan en parameter som de känner igen.

## Så skrivs värdet till båda köerna

`OSCAvatarModule.HandleIncoming` tolkar adressen och värdets typ.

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

Hashvärdet i ansiktsspårningens datablock beräknas från den sista delen av sökvägen, efter det sista `/`-tecknet.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Det betyder att `/avatar/parameters/EyeLidRight` och `/avatar/parameters/v2/EyeLidRight` får samma hashvärde för ansiktsspårning. Kön för avatarens Animator använder hela delen (`v2/EyeLidRight`) som parameternamn. Namn med prefix enligt VRC:s konvention krockar därför bara med Animator-parametrar om din avatar deklarerar precis det namnet, till exempel `v2/Foo`.

Skrivningen till Animator går alltid via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, som beskrivs i [Skrivning till parametrar](/avatars/parameter-setters/).

## Parametrar för ögon och ögonbryn

OSC-modulen för ögonspårning (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) känner igen följande namn.

| Parameter | Effekt |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blickriktning per öga, `-1` till `1`. Värdena kombineras till en blickpunkt och delas även upp efter tecken i uttrycken för blick åt vänster, åt höger, uppåt och nedåt. |
| `EyeLidRight`, `EyeLidLeft` | Blinkning beräknas med `InverseLerp(0.75, 0, value)` (helt stängt vid `0`) och vidöppet öga med `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Hur mycket ögat kisar. Värdet skrivs direkt. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillstorlek per öga. Modulen håller reda på det minsta och största värde den har sett. Värden över mittpunkten vidgar pupillen och värden under den drar ihop pupillen. |
| `BrowPinchRight`, `BrowPinchLeft` | Drar ögonbrynet inåt. |
| `BrowLowererRight`, `BrowLowererLeft` | Sänker ögonbrynet. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Höjer den inre delen av ögonbrynet. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Höjer den yttre delen av ögonbrynet. |

`PupilDiameterRight` och `PupilDiameterLeft` ersätter den gemensamma parametern `PupilDilation` från tidigare spelbyggen. Modulen lär sig intervallet under körtid, så de första värdena efter start kan ge ojämna utslag.

## Mun, käke och tunga (Unified Expressions)

OSC-modulen för munspårning (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) kopplar varje namn i Unified Expressions v2 till ett uttryck för munnen. Modulen känner igen följande namn.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` och `NeckFlexLeft` är nya i det aktuella spelbygget.

### Munparametrar med positiva och negativa värden

Vissa parametrar tar ett flyttal med tecken. Modulen använder tecknet för att avgöra vilket av de två uttrycken i Unified Expressions som ska få värdet.

| Parameter | Effekt vid positivt värde | Effekt vid negativt värde |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | blåser upp höger kind | suger in höger kind |
| `CheekPuffSuckLeft` | blåser upp vänster kind | suger in vänster kind |
| `JawX` | käken åt höger | käken åt vänster |
| `JawZ` | käken framåt | käken bakåt |
| `MouthUpperX` | övre delen av munnen åt höger | övre delen av munnen åt vänster |
| `MouthLowerX` | nedre delen av munnen åt höger | nedre delen av munnen åt vänster |
| `TongueX` | tungan åt höger | tungan åt vänster |
| `TongueY` | tungan uppåt | tungan nedåt |
| `TongueArchY` | tungan välvs uppåt | tungan välvs nedåt |
| `TongueShape` | tungans positiva form | tungans negativa form |

Animator-parametern får det ursprungliga flyttalet med tecken. Uppdelningen gäller bara ansiktsspårningen.

## Tidsgräns

Båda modulerna sparar tidpunkten då de senast fick en parameter som de kände igen. Efter 5 s utan en sådan parameter returnerar `IsDataAvailable()` värdet `false` tills nya data kommer in. Metoden returnerar även `false` när OSC-servern inte körs.

## Parametrar som visas via OSCQuery

När en OSC-server är bunden gör `OSCAvatarModule.SetupOSCQuery` alla avatarens parametrar tillgängliga under `/avatar/parameters/...`. Om den aktiva ögonmodulen är OSC-modulen lägger den också till ögonens `v2/`-namn (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` och så vidare). Detsamma gäller munmodulen. Namnen läggs till även om avatarens Animator inte deklarerar dem. En extern OSCQuery-klient kan sedan skicka ansiktsspårningsdata via standardkanalen `/avatar/parameters/` utan att du behöver deklarera varje uttryck på avataren.

:::note[Kommer i public-nightly]
Sedan bygge 27002562 (2026-11-29) tar spelet också emot ansiktsspårning som ett enda OSC-meddelande på `/tracking/face/v1`. Meddelandets enda argument är en blob på exakt 102 byte, en byte per uttryck i Unified Expressions. Värdena 0 till 255 motsvarar 0 till 1. OSC-ögonmodulen läser de första 26 byten och OSC-munmodulen läser de återstående 76. Spelet ignorerar en blob med annan längd. OSCQuery listar också `/avatar/name`, en skrivskyddad sträng med den aktuella avatarens namn, och `/avatar/avatarfullfacetracking`, ett skrivskyddat booleskt värde. Det är sant när avataren har ansiktsspårning, saknar synkroniserade parametrar med `v2/`-namn och en OSC-modul för ögon eller mun körs. Appen som skickar data kan läsa flaggan för att välja mellan bloben och kanalen `/avatar/parameters/`.
:::
