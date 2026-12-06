---
title: "Ansigtssporing via OSC"
description: "Fordeling af OSC-parametre til Animator og bufferen til ansigtssporing samt en komplet oversigt over de Unified Expressions-parametre for øjne, øjenbryn, mund, kæbe og tunge, som ChilloutVRs OSC-moduler genkender."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

For hver float-værdi, der kommer ind via OSC på `/avatar/parameters/<Name>`, lægger spillet værdien i både køen til avatarens Animator-parametre og køen til ansigtssporing. Når OSC-modulet til øjen- eller mundsporing er aktivt, styrer parametrene på denne side derfor ansigtssporingen, også hvis avatarens Animator ikke deklarerer dem. OSC-værdier af typen `int` og `bool` går kun til Animator, og modulerne til øjen- og mundsporing holder op med at levere data efter 5 s uden en genkendt parameter.

## Fordeling til de to parameterkøer [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` fordeler værdien ud fra beskedens adresse og argumentets type.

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

Til ansigtssporing beregner spillet nyttedataenes hashværdi ud fra det sidste led i stien, dvs. det, der står efter den sidste `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Til ansigtssporing giver `/avatar/parameters/EyeLidRight` og `/avatar/parameters/v2/EyeLidRight` derfor samme hashværdi. Til køen for avatarens Animator-parametre bruger spillet hele den del af stien, der følger efter adressens faste del, som parameternavn (`v2/EyeLidRight`). VRC-navne med præfiks bliver dermed ikke forvekslet med Animator-parametre uden præfiks. Et match kræver, at avataren deklarerer hele navnet ordret, f.eks. `v2/Foo`.

Spillet skriver altid værdien til Animator via `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. Se [Ændring af avatarparametre](/avatars/parameter-setters/).

## Parametre for øjne og øjenbryn [#eye-and-brow-parameters]

Følgende parametre genkendes af OSC-modulet til øjensporing (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`).

| Parameter | Virkning |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blikretning for hvert øje, angivet fra `-1` til `1`. Modulet kombinerer værdierne til et fælles blikpunkt og bruger fortegnet til at fordele dem på udtrykkene for blik mod venstre, mod højre, opad og nedad. |
| `EyeLidRight`, `EyeLidLeft` | Modulet beregner blink som `InverseLerp(0.75, 0, value)`, hvor øjet er helt lukket ved `0`, og øjets åbning som `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Modulet bruger værdien direkte til at angive, hvor meget øjet knibes sammen. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillens størrelse for hvert øje. Modulet registrerer den mindste og største modtagne værdi. Værdier over midten af intervallet udvider pupillen, mens værdier under midten trækker den sammen. |
| `BrowPinchRight`, `BrowPinchLeft` | Trækker øjenbrynet ind mod midten. |
| `BrowLowererRight`, `BrowLowererLeft` | Sænker øjenbrynet. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Løfter øjenbrynets inderste del. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Løfter øjenbrynets yderste del. |

`PupilDiameterRight` og `PupilDiameterLeft` erstatter den fælles parameter `PupilDilation` fra tidligere builds. Da OSC-modulet fastlægger intervallet ud fra de værdier, det modtager under kørsel, kan de første værdier efter opstart give ujævne ændringer i pupilstørrelsen.

## Mund, kæbe og tunge (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

OSC-modulet til mundsporing (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) genkender navnene nedenfor og knytter hvert navn fra Unified Expressions v2 til ét mundudtryk.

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

Det aktuelle klientbuild introducerer `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` og `NeckFlexLeft`.

### Mundparametre med fortegn [#bipolar-mouth-parameters]

Enkelte parametre har hver én float-værdi med fortegn, som modulet bruger til at styre det ene eller det andet af to udtryk i Unified Expressions.

| Parameter | Udtryk ved positiv værdi | Udtryk ved negativ værdi |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | puster højre kind op | suger højre kind ind |
| `CheekPuffSuckLeft` | puster venstre kind op | suger venstre kind ind |
| `JawX` | kæben mod højre | kæben mod venstre |
| `JawZ` | kæben frem | kæben tilbage |
| `MouthUpperX` | overlæben mod højre | overlæben mod venstre |
| `MouthLowerX` | underlæben mod højre | underlæben mod venstre |
| `TongueX` | tungen mod højre | tungen mod venstre |
| `TongueY` | tungen op | tungen ned |
| `TongueArchY` | tungen buer opad | tungen buer nedad |
| `TongueShape` | positiv variant af tungeformen | negativ variant af tungeformen |

Animator-parameteren modtager den oprindelige float-værdi med fortegn, mens ansigtssporingen fordeler værdien efter fortegnet.

## Tidsgrænse for sporingsdata [#timeout]

Begge moduler registrerer, hvornår de senest modtog en genkendt parameter. Efter 5 s uden en genkendt parameter returnerer `IsDataAvailable()` værdien `false`, indtil der igen kommer data. Metoden returnerer også `false`, når OSC-serveren ikke kører.

## Parametre i OSCQuery [#oscquery-surface]

Når OSC-serveren er bundet til en adresse, gør `OSCAvatarModule.SetupOSCQuery` alle avatarens parametre tilgængelige under `/avatar/parameters/...`. Når OSC-modulet til øjensporing er aktivt, tilføjer metoden også øjenparametre med præfikset `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` osv.). Tilsvarende tilføjer den mundparametrene, når OSC-modulet til mundsporing er aktivt. I begge tilfælde gælder det også for navne, som avatarens Animator ikke deklarerer, så en ekstern OSCQuery-klient kan sende sporingsdata via standardkanalen `/avatar/parameters/`, uden at du behøver at deklarere hvert enkelt udtryk på avataren.

:::note[Kommende ændring i public-nightly]
Fra build 27002562 (2026-11-29) kan spillet også modtage data til ansigtssporing som én OSC-besked på `/tracking/face/v1`. Beskedens eneste argument er en blob på præcis 102 bytes med én byte pr. udtryk i Unified Expressions. Spillet omsætter værdierne fra intervallet 0 til 255 til intervallet 0 til 1. OSC-modulet til øjensporing læser de første 26 bytes, og modulet til mundsporing læser de resterende 76. Spillet ignorerer en blob med enhver anden længde. OSCQuery viser desuden `/avatar/name`, den aktuelle avatars navn som en skrivebeskyttet streng, samt `/avatar/avatarfullfacetracking`, en skrivebeskyttet bool-værdi. Den er sand, når avataren har ansigtssporing og ingen synkroniserede parametre med navne, der begynder med `v2/`, og et OSC-modul til øjen- eller mundsporing kører. En afsenderapp kan læse flaget for at vælge mellem at sende en blob og at sende via `/avatar/parameters/`.
:::
