---
title: "Ansigtssporing via OSC"
description: "OSC-ansigtssporing på avatarer: float-værdier på /avatar/parameters, navne for øjne og Unified Expressions, præfikset v2/, OSCQuery og ansigtsblobben."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Apps til ansigtssporing på din computer kan styre avatarens ansigt via OSC på to måder, enten med enkelte float-værdier på `/avatar/parameters/<Name>` eller med en samlet blob på 102 bytes på `/tracking/face/v1`. Spillet læser begge formater, når OSC er valgt som modul til ansigtssporing, og avataren viser udtrykkene via sine [CVR Face Tracking](/cck/components/cvr-face-tracking)-komponenter. Her finder du navnene og rækkefølgen af bytes. Porte og de øvrige OSC-funktioner er beskrevet på siden [OSC](/avatars/osc/).

## Aktivering [#turning-it-on]

Vælg OSC under Settings > Implementation > Face tracking > Eye Tracking Module og Mouth Tracking Module. De to moduler kan vælges uafhængigt af hinanden. Selve OSC skal være slået til (se [OSC](/avatars/osc/)). Et OSC-modul leverer kun data, mens OSC-serveren kører. 5 s efter den seneste genkendte værdi holder modulet op med at levere data, indtil der kommer nye. Typerne Local Player Eye Tracking og Local Player Mouth Tracking i [parameterstrømme](/avatars/parameter-streams/) læser samme tilstand.

## Float-værdier til Animator og ansigtssporing [#floats-feed-the-animator-and-face-tracking]

Hver float-værdi, der sendes til `/avatar/parameters/<Name>`, bruges to steder. Spillet skriver værdien til Animator-parameteren med præcis det navn, hvis avataren deklarerer den, ligesom ved andre parameterændringer via OSC. Spillet sender også værdien videre til de aktive OSC-moduler til ansigtssporing, som genkender den ud fra den sidste del af navnet efter den sidste `/`. Både `/avatar/parameters/EyeLidRight` og `/avatar/parameters/v2/EyeLidRight` styrer derfor værdien for `EyeLidRight` i ansigtssporingen, uanset om din Animator deklarerer et af de to navne.

For Animator gælder hele navnet. `v2/EyeLidRight` skriver kun til en parameter, der hedder nøjagtigt `v2/EyeLidRight`. Navne med præfiks kommer derfor aldrig i konflikt med dine egne parametre uden præfiks. Int- og bool-værdier samt beskeder uden argument skrives kun til Animator-parameteren. Ansigtssporing modtager kun float-værdier.

## Parametre for øjne og øjenbryn [#eye-and-brow-parameters]

OSC-modulet til øjensporing genkender følgende navne.

| Parameter | Virkning |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blikretning for hvert øje fra `-1` til `1`. Modulet kombinerer værdierne til blikpunktet og fordeler dem desuden efter fortegn på udtrykkene for blik mod venstre, mod højre, opad og nedad. |
| `EyeLidRight`, `EyeLidLeft` | Ved `0` er øjet lukket, ved `0.75` er det åbent og afslappet, og ved `1` er det vidt åbent. Øjet lukkes fra `0.75` ned til `0` og åbnes yderligere fra `0.75` op til `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Angiver direkte, hvor meget øjet knibes sammen. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillens størrelse for hvert øje. Modulet registrerer den mindste og største værdi, det har modtaget. Værdier over intervallets midtpunkt udvider pupillen, mens værdier under midtpunktet trækker den sammen. |
| `BrowPinchRight`, `BrowPinchLeft` | Trækker øjenbrynet ind mod midten. |
| `BrowLowererRight`, `BrowLowererLeft` | Sænker øjenbrynet. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Løfter den inderste del af øjenbrynet. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Løfter den yderste del af øjenbrynet. |

`PupilDiameterRight` og `PupilDiameterLeft` erstatter den fælles parameter `PupilDilation` fra tidligere klientbuilds. Da modulet fastlægger intervallet under kørsel, kan de første værdier efter opstart give ujævne ændringer i pupilstørrelsen.

## Mund, kæbe og tunge (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

OSC-modulet til mundsporing knytter hvert navn fra Unified Expressions v2 til ét mundudtryk. Modulet genkender følgende navne.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` og `NeckFlexLeft` er nye i det aktuelle klientbuild.

### Mundparametre med fortegn [#signed-mouth-parameters]

Enkelte parametre består af én float-værdi med fortegn, som modulet fordeler på to udtryk afhængigt af fortegnet.

| Parameter | Udtryk ved positiv værdi | Udtryk ved negativ værdi |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | Puster højre kind ud | Suger højre kind ind |
| `CheekPuffSuckLeft` | Puster venstre kind ud | Suger venstre kind ind |
| `JawX` | Kæbe mod højre | Kæbe mod venstre |
| `JawZ` | Kæbe fremad | Kæbe bagud |
| `MouthUpperX` | Øverste del af munden mod højre | Øverste del af munden mod venstre |
| `MouthLowerX` | Nederste del af munden mod højre | Nederste del af munden mod venstre |
| `TongueX` | Tunge mod højre | Tunge mod venstre |
| `TongueY` | Tunge opad | Tunge nedad |
| `TongueArchY` | Tunge buet opad | Tunge buet nedad |
| `TongueShape` | Positiv tungeform | Negativ tungeform |

Hvis avataren deklarerer et af disse navne, modtager dens Animator-parameter stadig den oprindelige float-værdi med fortegn. Opdelingen i to udtryk sker kun i ansigtssporingen.

## OSCQuery [#oscquery]

OSCQuery viser alle de parametre, avataren deklarerer, under `/avatar/parameters/`. Mens OSC-modulet til øjensporing kører, viser OSCQuery også `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` og `v2/EyeLidLeft`. Hvis avataren har en CVR Face Tracking-komponent, tilføjer OSCQuery de øvrige øjenparametre med præfikset `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` osv.), mens OSC-modulet til øjensporing kører, og alle mundparametre med præfikset `v2/`, mens OSC-modulet til mundsporing kører. OSCQuery udelader et navn, hvis en af dine egne parametre allerede ender på det. Dermed finder en app med understøttelse af OSCQuery en kanal til hvert udtryk, selvom du ikke har deklareret dem.

OSCQuery viser også `/avatar/avatarfullfacetracking`, en skrivebeskyttet bool-værdi, der er sand, når avataren har en CVR Face Tracking-komponent, ingen af dens synkroniserede parametre har et navn, der begynder med `v2/` eller indeholder `/v2/`, og et OSC-modul til øjen- eller mundsporing kører. En afsenderapp kan læse flaget (spillet sender det også efter hvert avatarskift) for at vælge mellem blobben til ansigtssporing og kanalen `/avatar/parameters/`.

## Blob til ansigtssporing [#face-blob]

Spillet kan også modtage ansigtssporing som én OSC-besked på `/tracking/face/v1`, hvis eneste argument er en blob på præcis 102 bytes, én byte pr. udtryk i Unified Expressions. Intervallet fra `0` til `255` omsættes til intervallet fra `0` til `1`. OSC-modulet til øjensporing læser de første 26 bytes, mens OSC-modulet til mundsporing læser de resterende 76. Spillet ignorerer en blob med en anden længde og beskeder med mere end ét argument. Hvis der kommer flere blobs inden for samme billede, bruges kun den nyeste. Spillet beregner blikretningen ud fra de fire blikudtryk for hvert øje.

| Bytes | Udtryk i rækkefølge |
|-------|------------------|
| `0` til `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` til `9` | EyeClosedRight, EyeClosedLeft |
| `10` til `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` til `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` til `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` til `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` til `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` til `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` til `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` til `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` til `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Afprøvning [#testing]

Slå Settings > Implementation > OSC > Enable Verbose Logging til, og søg i spillets log efter `[Receiving] Found handler and Queued action for /tracking/face/v1` eller dine parameteradresser (se [OSC](/avatars/osc/#testing-your-setup)). Andre spillere ser kun dit ansigt bevæge sig, når de befinder sig tæt på dig og kigger på dig. Se [Skalering og frasortering](/avatars/scaling-and-culling/#network-ik-interest).
