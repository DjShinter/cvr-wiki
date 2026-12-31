---
title: "OSC-ansiktssporing"
description: "OSC-ansiktssporing på avataren: flyttall via /avatar/parameters, navn for øyne og Unified Expressions, prefikset v2/, OSCQuery og ansiktsdatablokken."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Apper for ansiktssporing på PC-en kan styre ansiktet på avataren via OSC på to måter, med enkeltvise flyttall på `/avatar/parameters/<Name>` eller med én binær datablokk på 102 byte på `/tracking/face/v1`. Spillet leser begge formatene når OSC er valgt som modul for ansiktssporing, og avataren gjengir uttrykkene gjennom komponentene [CVR Face Tracking](/cck/components/cvr-face-tracking). Denne siden viser parameternavnene og rekkefølgen på bytene. Se [OSC](/avatars/osc/) for porter og øvrige OSC-adresser.

## Aktivering [#turning-it-on]

Velg OSC under Settings > Implementation > Face tracking > Eye Tracking Module og Mouth Tracking Module. De to modulene kan velges uavhengig av hverandre. OSC må også være på (se [OSC](/avatars/osc/)). En OSC-modul rapporterer bare data mens OSC-serveren kjører. Når det går 5 s etter siste gjenkjente verdi, slutter modulen å rapportere til den mottar nye data. Typene Local Player Eye Tracking og Local Player Mouth Tracking for [parameterstrømmer](/avatars/parameter-streams/) leser samme tilstand.

## Flyttall til Animator og ansiktssporing [#floats-feed-the-animator-and-face-tracking]

Hvert flyttall som sendes til `/avatar/parameters/<Name>`, har to funksjoner. Spillet skriver verdien til Animator-parameteren med nøyaktig dette navnet hvis avataren deklarerer den, på samme måte som ved andre parameterskrivinger via OSC. Spillet videresender også verdien til de aktive OSC-modulene for ansiktssporing, som bruker siste del av navnet etter siste `/` til å finne riktig uttrykk. Dermed styrer både `/avatar/parameters/EyeLidRight` og `/avatar/parameters/v2/EyeLidRight` verdien for `EyeLidRight` i ansiktssporingen, uavhengig av om Animator deklarerer noen av navnene.

For Animator gjelder hele navnet. `v2/EyeLidRight` skriver bare til en parameter med nøyaktig navnet `v2/EyeLidRight`. Navn med prefiks kommer derfor aldri i konflikt med egne parametere uten prefiks. Heltall, boolske verdier og meldinger uten argument skriver bare til Animator-parameteren. Ansiktssporing tar bare imot flyttall.

## Parametere for øyne og øyenbryn [#eye-and-brow-parameters]

OSC-modulen for øyesporing kjenner igjen følgende navn:

| Parameter | Virkning |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blikkretning for hvert øye, fra `-1` til `1`. Modulen kombinerer verdiene til ett blikkpunkt og fordeler dem etter fortegn på uttrykk for blikk mot venstre, høyre, opp og ned. |
| `EyeLidRight`, `EyeLidLeft` | `0` er lukket, `0.75` er åpent og avslappet, og `1` er vidåpent. Øyet lukkes fra `0.75` ned til `0` og åpnes mer fra `0.75` opp til `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Mysing. Modulen bruker verdien uendret. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillstørrelse for hvert øye. Modulen registrerer den laveste og høyeste verdien den har mottatt. Verdier over midtpunktet i intervallet utvider pupillen, mens verdier under midtpunktet trekker den sammen. |
| `BrowPinchRight`, `BrowPinchLeft` | Trekker øyenbrynet inn mot midten. |
| `BrowLowererRight`, `BrowLowererLeft` | Senker øyenbrynet. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Løfter øyenbrynet innerst. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Løfter øyenbrynet ytterst. |

`PupilDiameterRight` og `PupilDiameterLeft` erstatter den ene parameteren `PupilDilation` fra tidligere spillbuilds. Siden modulen finner verdiområdet mens den kjører, kan de første verdiene etter oppstart gi ujevne utslag.

## Munn, kjeve og tunge (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

OSC-modulen for munnsporing knytter hvert navn fra Unified Expressions v2 til ett munnuttrykk. Modulen kjenner igjen følgende navn:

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` og `NeckFlexLeft` er nye i gjeldende spillbuild.

### Munnparametere med fortegn [#signed-mouth-parameters]

Noen parametere består av ett flyttall med fortegn, som modulen fordeler på to uttrykk etter fortegnet:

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

Hvis avataren deklarerer en parameter med ett av disse navnene, får Animator-parameteren fortsatt det opprinnelige flyttallet med fortegn. Bare ansiktssporingen fordeler verdien mellom uttrykkene.

## OSCQuery [#oscquery]

OSCQuery viser alle parametere avataren deklarerer, under `/avatar/parameters/`. Mens OSC-modulen for øyesporing kjører, viser den også `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` og `v2/EyeLidLeft`. Hvis avataren har en CVR Face Tracking-komponent, legger OSCQuery til de øvrige øyeparameternavnene med `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` og så videre) mens OSC-modulen for øyesporing kjører, samt alle munnparameternavnene med `v2/` mens OSC-modulen for munnsporing kjører. OSCQuery utelater et navn hvis en av dine egne parametere allerede slutter på dette navnet. En app med støtte for OSCQuery finner dermed en kanal for hvert uttrykk, selv om du ikke har deklarert dem.

OSCQuery viser også `/avatar/avatarfullfacetracking`, en skrivebeskyttet boolsk verdi som er sann når avataren har en CVR Face Tracking-komponent, ingen synkronisert parameter har et navn som begynner med `v2/` eller inneholder `/v2/`, og en OSC-modul for øye- eller munnsporing kjører. En app som sender data, kan lese flagget (spillet sender det også etter hvert avatarbytte) for å velge mellom datablokken for ansiktssporing og kanalen `/avatar/parameters/`.

## Datablokk for ansiktssporing [#face-blob]

Spillet tar også imot ansiktssporing som én OSC-melding på `/tracking/face/v1` med en binær datablokk på nøyaktig 102 byte som eneste argument. Hver byte tilsvarer en form i Unified Expressions, og spillet omregner verdiene fra `0` til `255` til intervallet fra `0` til `1`. OSC-modulen for øyesporing leser de første 26 bytene, og modulen for munnsporing leser de resterende 76. Spillet ignorerer datablokker med annen lengde og meldinger med mer enn ett argument. Hvis flere datablokker kommer i løpet av ett bilde, bruker spillet bare den nyeste. Spillet beregner blikkretningen ut fra de fire blikkformene for hvert øye.

| Byte | Former i rekkefølge |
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

## Testing av ansiktssporing [#testing]

Slå på Settings > Implementation > OSC > Enable Verbose Logging og se etter `[Receiving] Found handler and Queued action for /tracking/face/v1` eller parameteradressene dine i spilloggen (se [OSC](/avatars/osc/#testing-your-setup)). Andre spillere ser bare at ansiktet ditt beveger seg når de er i nærheten og ser på deg. Se [Skalering og skjuling](/avatars/scaling-and-culling/#network-ik-interest).
