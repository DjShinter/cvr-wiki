---
title: "OSC-ansiktssporing"
description: "Hvordan OSC-parametere går til både Animator og bufferen for ansiktssporing, og hvilke Unified Expressions-parametere OSC-modulene i ChilloutVR kjenner igjen for øyne, bryn, munn, kjeve og tunge."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Hvert OSC-flyttall du sender til `/avatar/parameters/<Name>`, havner i to køer, én for avatarens Animator-parametere og én for ansiktssporing. Når OSC-modulen for øye- eller munnsporing er aktiv, styrer navnene på denne siden ansiktssporingen uavhengig av om Animator deklarerer dem. OSC-verdier av typen `int` og `bool` oppdaterer bare Animator-parameteren. OSC-modulene for øyne og munn slutter å rapportere data etter 5 s uten en parameter de kjenner igjen.

## Slik går verdien til begge køene

`OSCAvatarModule.HandleIncoming` leser adressen og verditypen.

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

Hashen for ansiktssporing beregnes fra den siste delen av stien etter `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Dermed får `/avatar/parameters/EyeLidRight` og `/avatar/parameters/v2/EyeLidRight` samme hash for ansiktssporing. Køen for avatarens Animator bruker hele delen etter adressens prefiks (`v2/EyeLidRight`) som parameternavn. Navn med VRC-prefiks kolliderer derfor bare med Animator-parametere hvis avataren deklarerer nøyaktig samme navn, for eksempel `v2/Foo`.

Skriving til Animator går alltid via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, som beskrevet i [Parametersettere](/avatars/parameter-setters/).

## Parametere for øyne og øyenbryn

OSC-modulen for øyesporing (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) kjenner igjen disse navnene.

| Parameter | Virkning |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blikkretning per øye, fra `-1` til `1`. Verdiene kombineres til blikkpunktet. Fortegnet avgjør også hvilket uttrykk som brukes for blikk mot venstre, høyre, opp eller ned. |
| `EyeLidRight`, `EyeLidLeft` | Blunk beregnes som `InverseLerp(0.75, 0, value)` (helt lukket ved `0`). Vidåpent øye beregnes som `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Myser med øyet. Verdien skrives direkte. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillstørrelse per øye. Modulen holder styr på den minste og største verdien den har sett. Verdier over midtpunktet utvider pupillen, og verdier under midtpunktet trekker den sammen. |
| `BrowPinchRight`, `BrowPinchLeft` | Trekker øyenbrynet inn mot midten. |
| `BrowLowererRight`, `BrowLowererLeft` | Senker øyenbrynet. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Hever den indre delen av øyenbrynet. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Hever den ytre delen av øyenbrynet. |

`PupilDiameterRight` og `PupilDiameterLeft` erstatter den felles parameteren `PupilDilation` fra tidligere spillbygg. Modulen finner verdiområdet mens den kjører, så de første verdiene etter oppstart kan gi ujevne utslag.

## Munn, kjeve og tunge (Unified Expressions)

OSC-modulen for munnsporing (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) kobler hvert navn fra Unified Expressions v2 til ett uttrykk for munnen. Modulen kjenner igjen disse navnene.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` og `NeckFlexLeft` er nye i gjeldende spillbygg.

### Munnparametere med to retninger

Noen parametere er ett flyttall med fortegn. Modulen bruker fortegnet til å velge hvilket av to uttrykk den skriver til i Unified Expressions.

| Parameter | Positiv verdi styrer | Negativ verdi styrer |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | blåser opp høyre kinn | suger inn høyre kinn |
| `CheekPuffSuckLeft` | blåser opp venstre kinn | suger inn venstre kinn |
| `JawX` | kjeven mot høyre | kjeven mot venstre |
| `JawZ` | kjeven frem | kjeven tilbake |
| `MouthUpperX` | øvre del av munnen mot høyre | øvre del av munnen mot venstre |
| `MouthLowerX` | nedre del av munnen mot høyre | nedre del av munnen mot venstre |
| `TongueX` | tungen mot høyre | tungen mot venstre |
| `TongueY` | tungen opp | tungen ned |
| `TongueArchY` | tungen bues opp | tungen bues ned |
| `TongueShape` | positiv tungeform | negativ tungeform |

Animator-parameteren får flyttallet direkte, med fortegnet i behold. Bare ansiktssporingen fordeler verdien mellom uttrykkene.

## Tidsavbrudd

Begge modulene husker når de sist mottok en parameter de kjente igjen. Etter 5 s uten en slik parameter returnerer `IsDataAvailable()` `false` til nye data kommer inn. Den returnerer også `false` når OSC-serveren ikke kjører.

## Parametere i OSCQuery

Når en OSC-server er bundet til en adresse, gjør `OSCAvatarModule.SetupOSCQuery` alle avatarens parametere tilgjengelige under `/avatar/parameters/...`. Hvis OSC-modulen for øyesporing er aktiv, legger den også til øyenavnene med `v2/`-prefiks (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` og så videre). Det samme gjelder munnmodulen, også når avatarens Animator ikke deklarerer navnene. En ekstern OSCQuery-klient kan da sende data for ansiktssporing gjennom standardkanalen `/avatar/parameters/` uten at du må deklarere hvert enkelt uttrykk på avataren.

:::note[Kommer i public-nightly]
Fra og med bygg 27002562 (2026-11-29) tar spillet også imot ansiktssporing som én OSC-melding på `/tracking/face/v1`. Det eneste argumentet er en blob på nøyaktig 102 byte, med én byte per uttrykk i Unified Expressions. Verdier fra 0 til 255 skaleres til området fra 0 til 1. OSC-modulen for øyesporing leser de første 26 bytene, og OSC-modulen for munnsporing leser de resterende 76. Spillet ignorerer en blob med en annen lengde. OSCQuery viser også `/avatar/name`, navnet på den aktive avataren som en skrivebeskyttet streng, og `/avatar/avatarfullfacetracking`, en skrivebeskyttet boolsk verdi. Den boolske verdien er sann når avataren har ansiktssporing, ingen synkroniserte parametere med `v2/`-prefiks og en aktiv OSC-modul for øye- eller munnsporing. Appen som sender data, kan lese flagget for å velge mellom bloben og kanalen `/avatar/parameters/`.
:::
