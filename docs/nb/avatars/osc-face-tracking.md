---
title: "OSC-ansiktssporing"
description: "Fordeling av OSC-parametere til Animator og bufferen for ansiktssporing, med alle Unified Expressions-parametere OSC-modulene kjenner igjen for øyne, øyenbryn, munn, kjeve og tunge."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Spillet legger hvert OSC-flyttall som sendes til `/avatar/parameters/<Name>`, i to køer, én for avatarens Animator-parametere og én for ansiktssporing. Når OSC-modulen for øye- eller munnsporing står for ansiktssporingen, styrer parameterne på denne siden ansiktsuttrykkene uavhengig av om avataren har Animator-parametere med de samme navnene. OSC-verdier av typen `int` og `bool` oppdaterer bare Animator-parameteren, og sporingsmodulene slutter å rapportere data hvis det går 5 sekunder uten at de mottar en parameter de kjenner igjen.

## Køer for Animator og ansiktssporing [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` tolker OSC-adressen og ser hvilken type verdi meldingen inneholder.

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

Spillet beregner hashverdien for ansiktssporingen ut fra det siste leddet i stien, etter siste `/` hvis stien har flere ledd.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

For ansiktssporingen får `/avatar/parameters/EyeLidRight` og `/avatar/parameters/v2/EyeLidRight` dermed samme hashverdi, mens køen for Animator bruker hele delen etter adresseprefikset (`v2/EyeLidRight`) som parameternavn. Et navn med prefiks i VRC-stil treffer derfor bare en Animator-parameter hvis avataren har en parameter med nøyaktig samme navn, for eksempel `v2/Foo`.

Spillet bruker alltid `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)` når det skriver en verdi til Animator. Se [Parametersettere](/avatars/parameter-setters/).

## Parametere for øyne og øyenbryn [#eye-and-brow-parameters]

Tabellen viser navnene OSC-modulen for øyesporing (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) kjenner igjen.

| Parameter | Virkning |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blikkretning for hvert øye, fra `-1` til `1`. Modulen kombinerer verdiene til ett blikkpunkt og bruker fortegnet til å velge uttrykk for blikk til venstre eller høyre og opp eller ned. |
| `EyeLidRight`, `EyeLidLeft` | Modulen beregner blunk med `InverseLerp(0.75, 0, value)` (øyet er helt lukket ved `0`) og graden av vidåpent øye med `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Graden av mysing. Modulen bruker verdien som den er. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillstørrelse for hvert øye. Modulen registrerer den laveste og høyeste verdien den har mottatt. Verdier over midtpunktet i intervallet utvider pupillen, mens verdier under midtpunktet trekker den sammen. |
| `BrowPinchRight`, `BrowPinchLeft` | Trekker øyenbrynet inn mot midten. |
| `BrowLowererRight`, `BrowLowererLeft` | Senker øyenbrynet. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Løfter øyenbrynet innerst. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Løfter øyenbrynet ytterst. |

`PupilDiameterRight` og `PupilDiameterLeft` erstatter `PupilDilation`, som tidligere spillbuilds brukte for begge pupillene. Siden modulen finner verdiområdet etter hvert som den mottar data, kan de første verdiene etter oppstart gi ujevne utslag.

## Parametere for munn, kjeve og tunge i Unified Expressions [#mouth-jaw-tongue-unified-expressions]

OSC-modulen for munnsporing (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) kjenner igjen navnene nedenfor og knytter hvert navn fra Unified Expressions v2 til ett munnuttrykk.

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

Navnene `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` og `NeckFlexLeft` kom til i gjeldende spillbuild.

### Munnparametere med to retninger [#bipolar-mouth-parameters]

For noen parametere mottar modulen ett flyttall med fortegn og bruker fortegnet til å velge hvilket av to uttrykk i Unified Expressions som får verdien.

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

Animator-parameteren får flyttallet med fortegnet i behold, siden det bare er ansiktssporingen som fordeler verdien mellom uttrykkene.

## Tidsavbrudd [#timeout]

Begge modulene registrerer når de sist mottok en parameter de kjente igjen. Hvis det går 5 sekunder uten en slik parameter, returnerer `IsDataAvailable()` `false` til modulen mottar nye data. Metoden returnerer også `false` når OSC-serveren ikke kjører.

## Parametere i OSCQuery [#oscquery-surface]

Når OSC-serveren er bundet til en adresse, gjør `OSCAvatarModule.SetupOSCQuery` alle avatarparameterne tilgjengelige under `/avatar/parameters/...`. Hvis OSC-modulen står for øyesporingen, legger metoden også til navnene på øyeparameterne med prefikset `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` og så videre). Tilsvarende gjelder for munnsporing, og i begge tilfeller blir navnene tilgjengelige selv om de mangler i avatarens Animator. En ekstern OSCQuery-klient kan dermed sende ansiktssporingsdata gjennom standardkanalen `/avatar/parameters/` uten at du må opprette en parameter for hvert uttrykk på avataren.

OSCQuery viser også `/avatar/name`, navnet på gjeldende avatar som en skrivebeskyttet streng, og `/avatar/avatarfullfacetracking`, en skrivebeskyttet boolsk verdi. Verdien er sann når avataren har ansiktssporing, ingen av de synkroniserte parameterne har navn som begynner med `v2/` eller inneholder `/v2/`, og en OSC-modul for øyne eller munn kjører. En app som sender sporingsdata, kan lese flagget for å velge mellom blob-formatet nedenfor og kanalen `/avatar/parameters/`.

## Ansiktssporingsdata i blob-format [#face-blob]

Spillet kan også motta ansiktssporing som én OSC-melding på `/tracking/face/v1`. Det eneste argumentet er en blob på nøyaktig 102 byte, med én byte per form i Unified Expressions. Spillet mapper byteverdiene fra 0 til 255 til intervallet fra 0 til 1. OSC-modulen for øyne leser de første 26 bytene, og OSC-modulen for munn leser de resterende 76. Spillet ignorerer blobber med annen lengde og meldinger med mer enn ett argument.
