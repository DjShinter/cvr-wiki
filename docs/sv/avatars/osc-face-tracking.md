---
title: "Ansiktsspårning via OSC"
description: "OSC-ansiktsspårning på avataren: flyttal via /avatar/parameters, namn för ögon och Unified Expressions, prefixet v2/, OSCQuery och ansiktsblobben."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Program för ansiktsspårning på datorn kan styra avatarens ansikte via OSC på två sätt: med enskilda flyttal på `/avatar/parameters/<Name>` eller med en enda blob på 102 byte på `/tracking/face/v1`. När OSC är valt som modul för ansiktsspårning läser spelet båda formaten, och avataren återger uttrycken med sina [CVR Face Tracking](/cck/components/cvr-face-tracking)-komponenter. Här beskrivs namnen och byteordningen. Portar och övriga delar av OSC-gränssnittet beskrivs under [OSC](/avatars/osc/).

## Aktivering [#turning-it-on]

Välj OSC under Settings > Implementation > Face tracking > Eye Tracking Module respektive Mouth Tracking Module. Modulerna kan väljas oberoende av varandra. OSC måste också vara aktiverat (se [OSC](/avatars/osc/)). En OSC-modul rapporterar data så länge OSC-servern körs, men upphör att rapportera 5 sekunder efter det senaste värde som modulen känner igen, tills nya data kommer in. Typerna Local Player Eye Tracking och Local Player Mouth Tracking för [parameterströmmar](/avatars/parameter-streams/) läser samma tillstånd.

## Flyttal till Animator och ansiktsspårningen [#floats-feed-the-animator-and-face-tracking]

Varje flyttal som skickas till `/avatar/parameters/<Name>` får två effekter. Värdet skrivs till Animator-parametern med exakt det namnet om den finns deklarerad på avataren, precis som vid annan skrivning via OSC. Värdet skickas även till de aktiva OSC-modulerna för ansiktsspårning, som matchar den sista delen av namnet efter det sista `/`. Både `/avatar/parameters/EyeLidRight` och `/avatar/parameters/v2/EyeLidRight` styr därför ansiktsspårningens värde för `EyeLidRight`, oavsett om något av namnen finns deklarerat i Animator.

För Animator gäller hela namnet: `v2/EyeLidRight` skriver endast till en parameter med det exakta namnet `v2/EyeLidRight`. Namn med prefix krockar därför aldrig med avatarens egna parametrar utan prefix. Heltal, booleska värden och meddelanden utan argument skriver bara till Animator-parametern. Ansiktsspårningen tar endast emot flyttal.

## Parametrar för ögon och ögonbryn [#eye-and-brow-parameters]

OSC-modulen för ögonspårning känner igen följande namn.

| Parameter | Effekt |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blickriktning för respektive öga, från `-1` till `1`. Värdena kombineras till en blickpunkt och fördelas även efter tecken mellan uttrycken för blick åt vänster, åt höger, uppåt och nedåt. |
| `EyeLidRight`, `EyeLidLeft` | Vid `0` är ögat stängt, vid `0.75` är det öppet och avslappnat, och vid `1` är det vidöppet. Ögat sluts från `0.75` ned till `0` och öppnas mer från `0.75` upp till `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Kisning. Värdet skrivs oförändrat. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillstorlek för respektive öga. Modulen håller reda på det minsta och största värde den har tagit emot. Värden över intervallets mittpunkt styr pupillens vidgning och värden under mittpunkten styr sammandragningen. |
| `BrowPinchRight`, `BrowPinchLeft` | Ögonbrynet dras inåt. |
| `BrowLowererRight`, `BrowLowererLeft` | Ögonbrynet sänks. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Ögonbrynet höjs i innerkant. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Ögonbrynet höjs i ytterkant. |

`PupilDiameterRight` och `PupilDiameterLeft` ersätter den gemensamma parametern `PupilDilation` från tidigare spelbuilds. Modulen bestämmer intervallet under körning, så de första värdena efter start kan ge ojämna utslag.

## Mun, käke och tunga (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

OSC-modulen för munspårning kopplar varje namn i Unified Expressions v2 till ett munuttryck. Följande namn känns igen.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` och `NeckFlexLeft` är nya i den aktuella spelbuilden.

### Munparametrar med positiva och negativa värden [#signed-mouth-parameters]

Vissa parametrar består av ett enda flyttal med tecken. Modulen delar upp värdet mellan två uttryck beroende på tecknet.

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

Om avataren har en parameter deklarerad med något av dessa namn får dess Animator-parameter fortfarande det ursprungliga flyttalet med tecken. Uppdelningen gäller endast ansiktsspårningen.

## OSCQuery [#oscquery]

OSCQuery listar alla parametrar som avataren deklarerar under `/avatar/parameters/`. Medan OSC-modulen för ögonspårning körs listas även `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` och `v2/EyeLidLeft`. Om avataren har en CVR Face Tracking-komponent tillkommer övriga ögonparametrar med prefixet `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` och så vidare) medan OSC-modulen för ögonspårning körs, samt alla munparametrar med prefixet `v2/` medan OSC-modulen för munspårning körs. Ett namn utelämnas om någon av avatarens egna parametrar redan slutar med det. På så sätt hittar program med stöd för OSCQuery en kanal för varje uttryck även om uttrycken saknas bland avatarens deklarerade parametrar.

OSCQuery listar också `/avatar/avatarfullfacetracking`, ett skrivskyddat booleskt värde som är sant när avataren har en CVR Face Tracking-komponent, saknar synkroniserade parametrar vars namn börjar med `v2/` eller innehåller `/v2/` och en OSC-modul för ögon- eller munspårning körs. Programmet som skickar data kan läsa flaggan (spelet skickar den också efter varje avatarbyte) för att välja mellan ansiktsblobben och kanalen `/avatar/parameters/`.

## Binärdata för ansiktsspårning [#face-blob]

Spelet tar också emot ansiktsspårning i ett enda OSC-meddelande på `/tracking/face/v1` med en blob på exakt 102 byte som enda argument. Varje uttryck i Unified Expressions motsvarar en byte, där värden från `0` till `255` räknas om till intervallet `0` till `1`. OSC-modulen för ögonspårning läser de första 26 byten och OSC-modulen för munspårning läser de återstående 76. En blob med annan längd eller ett meddelande med fler än ett argument ignoreras. Om flera blobbar kommer in under samma bildruta används bara den senaste. Blickriktningen beräknas utifrån de fyra blickuttrycken för varje öga.

| Byte | Uttryck i ordningsföljd |
|-------|------------------|
| `0` till `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` till `9` | EyeClosedRight, EyeClosedLeft |
| `10` till `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` till `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` till `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` till `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` till `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` till `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` till `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` till `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` till `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Testning [#testing]

Aktivera Settings > Implementation > OSC > Enable Verbose Logging och leta i spelloggen efter `[Receiving] Found handler and Queued action for /tracking/face/v1` eller efter adresserna till avatarens parametrar (se [OSC](/avatars/osc/#testing-your-setup)). Andra spelare ser endast avatarens ansiktsrörelser när de är nära och tittar på den, se [Skalning och synlighetsgallring](/avatars/scaling-and-culling/#network-ik-interest).
