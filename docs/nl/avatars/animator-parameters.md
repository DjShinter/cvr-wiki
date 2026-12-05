---
title: "Animator-parameters"
description: "Alle Animator-parameters die ChilloutVR op een avatar leest of schrijft, met de 25 kernparameters, hoe ze andere spelers bereiken, het voorvoegsel # voor lokale parameters en wat scripts kunnen lezen."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Het spel stuurt 25 parameters aan op de Animator van je avatar. Je vindt ze in `AvatarDefinitions.CoreParameter`. Voeg je een parameter met de juiste naam en het juiste type toe, dan schrijft het spel de waarde voor je. Scripts, OSC en het AAS-menu kunnen die waarden niet schrijven. Op de clients van andere spelers komen ze uit je bewegingspakket of worden ze lokaal berekend. Overige parameters synchroniseren via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kernparameters

Voor alle externe mechanismen die parameters schrijven, zijn de 25 kernparameters alleen-lezen (zie [Parameters schrijven](/avatars/parameter-setters/)). Het spel zelf schrijft ze via getypeerde eigenschappen op `AvatarAnimatorManager`.

| Naam | Type | Bereikt andere spelers via | Opmerkingen |
| --- | --- | --- | --- |
| `MovementX` | `float` | bewegingspakket | Invoer voor zijwaartse beweging. Bij de lokale speler vermenigvuldigt het spel de invoer met de sprintfactor en deelt het resultaat door de sprintfactor van de wereld. Zo blijft lopen onder `1.0` en bereikt sprinten `1.0`. |
| `MovementY` | `float` | bewegingspakket | Invoer voor voorwaartse beweging, op dezelfde manier geschaald. |
| `Grounded` | `bool` | bewegingsvlag | Waar zolang je op de grond staat, zwemt of zit, of het spel gepauzeerd is. |
| `Crouching` | `bool` | bewegingsvlag | Geeft aan of je gehurkt bent. |
| `Prone` | `bool` | bewegingsvlag | Geeft aan of je platligt. |
| `Flying` | `bool` | bewegingsvlag | Waar zolang je vliegt of de besturing voor gewichtloosheid gebruikt. |
| `Sitting` | `bool` | bewegingsvlag | Waar zolang je op een zitplaats zit. |
| `Swimming` | `bool` | bewegingsvlag | Waar zolang de controller de zwemanimatie gebruikt. |
| `GestureLeft` | `float` | bewegingspakket | Handgebaar van de linkerhand, zie [Handgebaren](/avatars/hand-gestures/). |
| `GestureRight` | `float` | bewegingspakket | Handgebaar van de rechterhand. |
| `GestureLeftIdx` | `int` | lokale berekening | `Mathf.RoundToInt(GestureLeft)`. Wordt telkens geschreven als het spel `GestureLeft` schrijft. |
| `GestureRightIdx` | `int` | lokale berekening | Hetzelfde voor de rechterhand. |
| `Toggle` | `int` | bewegingspakket (byte) | Geselecteerde schakelstand, van `0` tot en met `7`. |
| `Emote` | `int` | bewegingspakket (byte) | Bij `0` speelt er niets. `1` tot en met `8` spelen `Emote1` tot en met `Emote8` af. Bij de lokale speler springt de waarde na 0,1 s terug naar `0`. |
| `CancelEmote` | `bool` | bewegingsvlag | Wordt gezet als een emote moet stoppen. Bij avatars van andere spelers zet het spel de vlag ook telkens als de speler beweegt. |
| `AFK` | `bool` | bewegingsvlag | Waar als VR-AFK-detectie aanstaat en je je headset hebt afgezet, of als je de AFK-schakelaar gebruikt. |
| `IsLocal` | `bool` | lokale berekening | `true` op de lokale avatar, `false` op elke kopie op een andere client. |
| `IsFriend` | `bool` | lokale berekening | Geeft aan of de speler die de avatar ziet bevriend is met de speler die hem draagt. Op de lokale avatar altijd `false`. |
| `DistanceTo` | `float` | lokale berekening | Afstand van de lokale speler tot deze avatar in meters. Op de lokale avatar is dit `0`. |
| `VisemeIdx` | `int` | lokale berekening | Huidig viseem, van `0` tot en met `14`, uit de lipsynchronisatie van de ontvangende client. |
| `VisemeLoudness` | `float` | lokale berekening | Volume van het viseem. Bij lipsynchronisatie met visemen is dit `1 - peak` zolang het viseem `0` is (stilte). Keer de waarde dus om als je een curve wilt die tijdens het praten oploopt. Bij lipsynchronisatie met één blendshape of een kaakbot krijg je het onbewerkte gewicht. |
| `VelocityX` | `float` | lokale berekening | Snelheid langs de X-as in wereldcoördinaten. Voor de lokale avatar is dit de snelheid van de controller. Voor avatars van andere spelers is dit de snelheid van het hoofdobject van de avatar zoals die via het netwerk binnenkomt. |
| `VelocityY` | `float` | lokale berekening | Snelheid langs de verticale Y-as in wereldcoördinaten. |
| `VelocityZ` | `float` | lokale berekening | Snelheid langs de Z-as in wereldcoördinaten. |
| `IsAnimatorEnabled` | `bool` | lokale berekening | Wordt `true` als de avatar van een andere speler laadt en `false` zolang het spel die avatar buiten beeld, op afstand of op basis van rang wegfiltert. Het spel schrijft dit nooit op de lokale avatar, dus stel `true` in als standaardwaarde. |

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) bewaart het spel een eigen kopie van elke kernwaarde. Het schrijft die waarden naar de Animator bij de initialisatie van een avatar, na toepassing van een clipoverride (zit- of sterfanimatie), bij vervanging van de humanoïde avatar van een andere speler en zodra een verborgen avatar van een andere speler weer zichtbaar wordt. Op die momenten overschrijft het spel de standaardwaarden van de kernparameters op de controller. In de kopie begint `IsAnimatorEnabled` op `true` en `DistanceTo` op `-1`. Bij de initialisatie van de lokale avatar schrijft het spel daardoor nu `IsAnimatorEnabled` als `true`, ongeacht de standaardwaarde die de tabel hierboven aanraadt.
:::

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) houdt het spel `GestureLeftIdx` en `GestureRightIdx` ook bij als ze niet op de controller staan. Daardoor geeft `Player.Core` in Lua ze altijd door. Bij avatars van andere spelers kijkt de gewone update per frame nu naar de invoer van die speler in plaats van naar de meegestuurde vlag. Als er een emote speelt en de speler bewegingsinvoer geeft, zet die update `CancelEmote` op `true`, behalve tijdens een sterfanimatie in een gevecht. In alle andere gevallen zet de update de parameter op `false`. Het spel zet de waarde zelf nog steeds op `true` als het een verborgen avatar van een andere speler weer toont en aan het begin en eind van een sterfanimatie, totdat de gewone update weer draait.
:::

### Wat er is veranderd

`Swimming`, `AFK` en `IsAnimatorEnabled` zijn nu kernparameters. In oudere builds waren `Swimming` en `AFK` lokaal en kon je ze schrijven. Nu zijn ze alleen-lezen en bereiken ze andere spelers via de bewegingsvlaggen. `IsAnimatorEnabled` is nieuw.

## Hoe kernwaarden andere spelers bereiken

Je bewegingspakket bevat `MovementX`, `MovementY`, `GestureLeft` en `GestureRight` als floats, `Emote` en `Toggle` als bytes, en `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` en `AFK` als vlagbits. Elke ontvangende client schrijft die waarden elk frame naar zijn kopie van je avatar.

Elke ontvangende client berekent de rest aan de hand van zijn eigen toestand. Dat zijn `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` en `IsAnimatorEnabled`.

Tijdens een sterfanimatie in een gevecht gebruiken ontvangende clients de pakketwaarden voor `Grounded` en `Emote` pas weer als de animatie is afgelopen.

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) negeren ontvangende clients het bit voor `CancelEmote` dat nog steeds in je bewegingspakket zit. Elke ontvangende client berekent `CancelEmote` zelf door te kijken of je emote afspeelt en of je beweegt. De parameter hoort dus bij de lokaal berekende waarden hierboven.
:::

## Voorvoegsel `#` voor lokale parameters

Een parameter met een naam die begint met `#` is lokaal.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale parameters en `Trigger`-parameters synchroniseren nooit en kosten niets van het AAS-budget. Gebruik een naam die met `#` begint voor de status van een menu, schakelaars voor foutopsporing en alles wat verder op je eigen client moet blijven.

## Synchronisatie van overige parameters via AAS

Een parameter synchroniseert via Advanced Avatar Settings als die op de `CVRAvatar` aanstaat (`avatarUsesAdvancedSettings`) en de parameter binnen het budget van 3200 bits past. Lokale parameters, triggers, kernparameters en parameters die door een animatiecurve worden aangestuurd, vallen hierbuiten. Zie [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/) voor meer details.

## Kernparameters in scripts

Lua-scripts kunnen een deel hiervan lezen via `Player.Core` (zie [PlayerAPI](/lua/api/player-api#core-parameters)). Het gaat om `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` en `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` en `VelocityX/Y/Z` ontbreken in `Player.Core`. Als ze op de avatar zijn gedeclareerd, lees je ze daar uit met `Avatar.GetParameterAsBool` of `GetParameterAsFloat`.
