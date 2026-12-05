---
title: "Ansigtssporing via OSC"
description: "Sådan skriver OSC-parametre både til Animator og bufferen til ansigtssporing. Her finder du også alle de Unified Expressions-parametre for øjne, øjenbryn, mund, kæbe og tunge, som OSC-modulerne i ChilloutVR genkender."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Hver float-værdi, du sender via OSC til `/avatar/parameters/<Name>`, lander i to køer. Den ene er til avatarens Animator-parametre, den anden til parametrene for ansigtssporing. Når OSC-modulet til øjen- eller mundsporing er aktivt, styrer navnene på denne side derfor ansigtssporingen, uanset om din Animator deklarerer dem. OSC-værdier af typen `int` og `bool` opdaterer kun Animator-parameteren. OSC-modulerne til øjen- og mundsporing holder op med at levere data, når der er gået 5 s uden en genkendt parameter.

## Sådan fordeles værdien til de to køer

`OSCAvatarModule.HandleIncoming` aflæser adressen og værditypen:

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

Hashværdien for datapakken til ansigtssporing beregnes ud fra den del af stien, der står efter den sidste `/`:

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Derfor får `/avatar/parameters/EyeLidRight` og `/avatar/parameters/v2/EyeLidRight` samme hashværdi til ansigtssporing. Køen til avatarens Animator bruger hele navnet efter adressens faste del (`v2/EyeLidRight`) som parameternavn. Et navn med præfiks i VRC-stil kan derfor kun ramme en Animator-parameter, hvis du deklarerer den med hele navnet, f.eks. `v2/Foo`.

Skrivning til Animator går altid via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, som beskrevet under [Sådan sættes parametre](/avatars/parameter-setters/).

## Parametre for øjne og øjenbryn

OSC-modulet til øjensporing (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) genkender følgende navne:

| Parameter | Virkning |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blikretning for hvert øje, fra `-1` til `1`. Værdierne kombineres til det punkt, du kigger på. Fortegnet fordeler også værdierne på udtrykkene for blik mod venstre, højre, op og ned. |
| `EyeLidRight`, `EyeLidLeft` | Blink beregnes som `InverseLerp(0.75, 0, value)` (helt lukket ved `0`). Hvor vidt øjet er åbent, beregnes som `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Hvor meget øjnene knibes sammen. Værdien bruges direkte. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupilstørrelse for hvert øje. Modulet husker den mindste og største værdi, det har modtaget. Værdier over midtpunktet udvider pupillen, og værdier under midtpunktet trækker den sammen. |
| `BrowPinchRight`, `BrowPinchLeft` | Trækker øjenbrynene sammen. |
| `BrowLowererRight`, `BrowLowererLeft` | Sænker øjenbrynene. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Hæver den inderste del af øjenbrynene. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Hæver den yderste del af øjenbrynene. |

`PupilDiameterRight` og `PupilDiameterLeft` erstatter den fælles parameter `PupilDilation` fra tidligere builds. Modulet finder intervallet under kørsel, så de første værdier efter opstart kan give ujævne udsving.

## Mund, kæbe og tunge (Unified Expressions)

OSC-modulet til mundsporing (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) knytter hvert navn i Unified Expressions v2 til ét mundudtryk. Modulet genkender følgende navne:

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` og `NeckFlexLeft` er nye i det aktuelle build.

### Mundparametre med to retninger

Nogle parametre består hver af én float-værdi med fortegn. Modulet bruger fortegnet til at vælge mellem to udtryk i Unified Expressions.

| Parameter | Udtryk ved positiv værdi | Udtryk ved negativ værdi |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | højre kind pustes op | højre kind suges ind |
| `CheekPuffSuckLeft` | venstre kind pustes op | venstre kind suges ind |
| `JawX` | kæben mod højre | kæben mod venstre |
| `JawZ` | kæben frem | kæben tilbage |
| `MouthUpperX` | overlæben mod højre | overlæben mod venstre |
| `MouthLowerX` | underlæben mod højre | underlæben mod venstre |
| `TongueX` | tungen mod højre | tungen mod venstre |
| `TongueY` | tungen op | tungen ned |
| `TongueArchY` | tungen buer opad | tungen buer nedad |
| `TongueShape` | positiv tungeform | negativ tungeform |

Kun ansigtssporingen fordeler værdien på to udtryk. Animator-parameteren får stadig den rå float-værdi med fortegn.

## Tidsgrænse

Begge moduler husker, hvornår de sidst modtog en genkendt parameter. Efter 5 s uden en sådan parameter returnerer `IsDataAvailable()` værdien `false`, indtil der kommer nye data. Metoden returnerer også `false`, mens OSC-serveren er stoppet.

## Tilgængelige parametre i OSCQuery

Når en OSC-server er bundet til en adresse, gør `OSCAvatarModule.SetupOSCQuery` alle avatarens parametre tilgængelige under `/avatar/parameters/...`. Hvis OSC-modulet er det aktive øjenmodul, tilføjer det også øjennavnene med `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` osv.). Det samme gælder, når OSC-modulet til mundsporing er aktivt, også selv om avatarens Animator ikke deklarerer navnene. En OSCQuery-klient på en anden enhed kan så sende data til ansigtssporing via standardkanalen `/avatar/parameters/`, uden at du behøver at deklarere hvert enkelt udtryk på avataren.

:::note[Kommer i public-nightly]
Fra og med build 27002562 (2026-11-29) kan spillet også modtage data til ansigtssporing i én OSC-besked på `/tracking/face/v1`. Beskedens eneste argument er en blob på præcis 102 byte, én byte pr. udtryk i Unified Expressions. Værdier fra 0 til 255 omregnes til værdier fra 0 til 1. OSC-modulet til øjensporing læser de første 26 byte, og OSC-modulet til mundsporing læser de resterende 76. Spillet ignorerer en blob med en anden længde. OSCQuery viser også `/avatar/name`, en skrivebeskyttet streng med den aktuelle avatars navn, og `/avatar/avatarfullfacetracking`, en skrivebeskyttet bool-værdi. Værdien er sand, når avataren har ansigtssporing uden nogen synkroniseret parameter med et `v2/`-navn, og et OSC-modul til øjen- eller mundsporing kører. En app, der sender data, kan læse værdien og bruge den til at vælge mellem blobben og kanalen `/avatar/parameters/`.
:::
