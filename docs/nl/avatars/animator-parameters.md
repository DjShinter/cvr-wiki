---
title: "Animator-parameters"
description: "De Animator-parameters die ChilloutVR op avatars leest of instelt, met de 25 kernparameters, de overdracht naar andere spelers, het lokale voorvoegsel # en toegang vanuit scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

ChilloutVR kan op de Animator van een avatar de 25 parameters uit `AvatarDefinitions.CoreParameter` instellen. Als de naam en het type van een parameter overeenkomen met de definitie, stelt het spel de waarde in. Scripts, OSC en het AAS-menu kunnen die waarden niet wijzigen. De clients van andere spelers halen de waarden uit het bewegingspakket of berekenen ze zelf. De overige parameters worden gesynchroniseerd via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kernparameters [#core-parameters]

Voor externe mechanismen zijn de 25 kernparameters alleen-lezen (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/)). Het spel stelt ze zelf in via getypeerde eigenschappen op `AvatarAnimatorManager`.

| Naam | Type | Bron op andere clients | Betekenis |
| --- | --- | --- | --- |
| `MovementX` | `float` | bewegingspakket | Invoer voor zijwaartse beweging. Voor de lokale speler vermenigvuldigt het spel de invoer met de sprintfactor en deelt het resultaat door de sprintfactor van de wereld, zodat de waarde bij lopen onder `1.0` blijft en bij sprinten `1.0` bereikt. |
| `MovementY` | `float` | bewegingspakket | Invoer voor voorwaartse beweging, met dezelfde schaalberekening als voor zijwaartse beweging. |
| `Grounded` | `bool` | bewegingsvlag | Waar zolang de speler op de grond staat, zwemt of zit, of zolang het spel gepauzeerd is. |
| `Crouching` | `bool` | bewegingsvlag | Geeft aan of de speler hurkt. |
| `Prone` | `bool` | bewegingsvlag | Geeft aan of de speler platligt. |
| `Flying` | `bool` | bewegingsvlag | Waar als de speler vliegt of de besturing voor gewichtloosheid gebruikt. |
| `Sitting` | `bool` | bewegingsvlag | Waar zolang de speler een zitplaats gebruikt. |
| `Swimming` | `bool` | bewegingsvlag | Waar zolang in de controller de zwemanimatie actief is. |
| `GestureLeft` | `float` | bewegingspakket | Gebaar van de linkerhand. De waarden staan bij [Handgebaren](/avatars/hand-gestures/). |
| `GestureRight` | `float` | bewegingspakket | Gebaar van de rechterhand. |
| `GestureLeftIdx` | `int` | lokale berekening | Het spel schrijft `Mathf.RoundToInt(GestureLeft)` telkens als het `GestureLeft` instelt. |
| `GestureRightIdx` | `int` | lokale berekening | Dezelfde afronding voor het gebaar van de rechterhand. |
| `Toggle` | `int` | bewegingspakket (byte) | Index van de geselecteerde schakelstand, van `0` tot en met `7`. |
| `Emote` | `int` | bewegingspakket (byte) | Bij `0` speelt er geen emote. De waarden `1` tot en met `8` starten respectievelijk `Emote1` tot en met `Emote8`. Voor de lokale speler keert de waarde na 0,1 s terug naar `0`. |
| `CancelEmote` | `bool` | bewegingsvlag | Het spel zet de vlag als een emote moet stoppen. Bij avatars van andere spelers gebeurt dat ook telkens wanneer de betreffende speler beweegt. |
| `AFK` | `bool` | bewegingsvlag | Waar als VR-AFK-detectie aanstaat en de speler de headset niet draagt, of als de speler de AFK-schakelaar gebruikt. |
| `IsLocal` | `bool` | lokale berekening | Op de lokale avatar `true`, op alle kopieën op andere clients `false`. |
| `IsFriend` | `bool` | lokale berekening | Geeft aan of de lokale speler bevriend is met de speler die de avatar draagt. Voor de eigen avatar is de waarde altijd `false`. |
| `DistanceTo` | `float` | lokale berekening | De afstand in meters van de lokale speler tot deze avatar. Voor de lokale avatar is de afstand `0`. |
| `VisemeIdx` | `int` | lokale berekening | Het huidige viseem, van `0` tot en met `14`, op basis van de lipsynchronisatie op de ontvangende client. |
| `VisemeLoudness` | `float` | lokale berekening | Het volume van het viseem. Bij lipsynchronisatie met visemen is de waarde `1 - peak` zolang viseem `0` (stilte) actief is. Keer de waarde om voor een curve die bij spraak oploopt. Bij lipsynchronisatie met één blendshape of met de bone van de kaak geeft de parameter het onbewerkte gewicht. |
| `VelocityX` | `float` | lokale berekening | Snelheid langs de X-as in het wereldcoördinatenstelsel. Voor de lokale avatar telt de snelheid van de controller, voor avatars van andere spelers de snelheid van het hoofdobject zoals die via het netwerk binnenkomt. |
| `VelocityY` | `float` | lokale berekening | Snelheid langs de verticale Y-as in het wereldcoördinatenstelsel. |
| `VelocityZ` | `float` | lokale berekening | Snelheid langs de Z-as in het wereldcoördinatenstelsel. |
| `IsAnimatorEnabled` | `bool` | lokale berekening | Het spel schrijft `true` zodra de avatar van een andere speler is geladen en `false` zolang die avatar buiten beeld, op afstand of op basis van rang wordt uitgefilterd. Stel voor de lokale avatar `true` in als standaardwaarde, omdat het spel deze parameter daar nooit instelt. |

:::note[Vooruitblik op public-nightly]
Sinds build 27075534 (2026-12-02) houdt het spel zelf de waarde van elke kernparameter bij. Het spel schrijft die waarden naar de Animator bij de initialisatie van een avatar, na een clipoverride voor een zit- of sterfanimatie, bij vervanging van de Humanoid-avatar van een andere speler en zodra een verborgen avatar van een andere speler weer zichtbaar wordt. Op die momenten overschrijft het de standaardwaarden in de controller. In de kopie die het spel bijhoudt, begint `IsAnimatorEnabled` op `true` en `DistanceTo` op `-1`. Het spel stelt daarom bij de initialisatie van de lokale avatar `IsAnimatorEnabled` in op `true` en is niet langer afhankelijk van de standaardwaarde die de tabel aanbeveelt.
:::

:::note[Vooruitblik op public-nightly]
Sinds build 27075534 (2026-12-02) houdt het spel `GestureLeftIdx` en `GestureRightIdx` ook bij wanneer de controller die parameters niet declareert, zodat `Player.Core` in Lua beide altijd teruggeeft. Voor avatars van andere spelers gebruikt de reguliere update per frame de meegestuurde vlag niet meer. De update zet `CancelEmote` alleen op `true` als er een emote speelt en de speler bewegingsinvoer geeft, behalve tijdens een sterfanimatie in een gevecht. In alle overige gevallen zet de update de waarde op `false`. Het spel zet de waarde nog steeds zelf op `true` als een verborgen avatar van een andere speler weer zichtbaar wordt en bij het begin en einde van een sterfanimatie. Die waarde geldt tot de volgende reguliere update.
:::

### Wijzigingen aan de kernparameters [#what-changed]

`Swimming`, `AFK` en `IsAnimatorEnabled` maken nu deel uit van de kernparameters. Waar `Swimming` en `AFK` in oudere builds nog lokaal en schrijfbaar waren, zijn beide nu alleen-lezen en krijgen andere spelers hun waarden via de bewegingsvlaggen. `IsAnimatorEnabled` is een nieuwe parameter.

## Overdracht van kernwaarden naar andere spelers [#how-core-values-reach-other-players]

Het bewegingspakket van een speler bevat `MovementX`, `MovementY`, `GestureLeft` en `GestureRight` als floats, `Emote` en `Toggle` als bytes en `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` en `AFK` als vlagbits. De ontvangende clients schrijven de waarden elk frame naar hun kopie van de avatar.

Voor de overige waarden gaat elke ontvangende client uit van zijn eigen toestand. Dat geldt voor `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` en `IsAnimatorEnabled`.

Een sterfanimatie in een gevecht vormt een uitzondering. De ontvangende clients nemen `Grounded` en `Emote` pas weer uit het bewegingspakket over wanneer de animatie is afgelopen.

:::note[Vooruitblik op public-nightly]
Sinds build 27075534 (2026-12-02) sturen clients het bit voor `CancelEmote` nog mee in het bewegingspakket, maar passen ontvangers het niet meer toe. Elke ontvanger kijkt zelf of bij de betreffende speler een emote speelt en of die speler beweegt. `CancelEmote` hoort daarmee bij de lokaal berekende waarden hierboven.
:::

## Voorvoegsel `#` voor lokale parameters [#local-only--prefix]

Een parameter blijft lokaal zodra de naam met `#` begint.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale parameters en `Trigger`-parameters worden nooit gesynchroniseerd en verbruiken geen AAS-budget. Laat de naam met `#` beginnen voor parameters die een menutoestand of een schakelstand voor foutopsporing vastleggen, of om een andere reden op dezelfde client moeten blijven.

## Synchronisatie van overige parameters via AAS [#everything-else-aas-sync]

Via Advanced Avatar Settings worden parameters gesynchroniseerd die niet lokaal zijn, geen trigger of kernparameter zijn en niet door een animatiecurve worden aangestuurd. Daarvoor moeten Advanced Avatar Settings op de `CVRAvatar` zijn ingeschakeld (`avatarUsesAdvancedSettings`) en moet de parameter binnen het gezamenlijke budget van 3200 bits passen. De pagina [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/) beschrijft hoe het spel dat budget verdeelt.

## Kernparameters in scripts [#scripting-view]

Voor Lua-scripts geeft `Player.Core` een deel van de kernparameters terug (zie [PlayerAPI](/lua/api/player-api#core-parameters)). Beschikbaar zijn `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` en `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` en `VelocityX/Y/Z` zijn niet beschikbaar via `Player.Core`. Lees ze uit op de avatar met `Avatar.GetParameterAsBool` of `GetParameterAsFloat`, mits de avatar ze declareert.
