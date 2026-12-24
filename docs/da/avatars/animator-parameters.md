---
title: "Animator-parametre"
description: "Animator-parametre, som ChilloutVR læser eller skriver på en avatar, med opslag i de 25 kerneparametre, deres overførsel til andre spillere, præfikset # for lokale parametre og adgangen fra scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "033705b54b1a"
---

ChilloutVR styrer de 25 kerneparametre fra `AvatarDefinitions.CoreParameter` på avatarens Animator. Deklarér en kerneparameter med det angivne navn og den angivne type, så skriver spillet værdien automatisk. Scripts, OSC og AAS-menuen kan ikke ændre den. På andre spilleres klienter kommer værdierne enten fra bevægelsespakken eller fra klientens egen beregning. Synkronisering af øvrige parametre foregår via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kerneparametre [#core-parameters]

Alle 25 kerneparametre er skrivebeskyttede over for de eksterne [metoder til ændring af parametre](/avatars/parameter-setters/), mens spillet selv skriver værdierne via egenskaber med en fast datatype i `AvatarAnimatorManager`.

| Navn | Type | Kilde hos andre spillere | Betydning |
| --- | --- | --- | --- |
| `MovementX` | `float` | bevægelsespakke | Input til sidebevægelse. For den lokale spiller ganger spillet inputtet med spillerens sprintfaktor og dividerer med verdenens sprintfaktor, så værdien ligger under `1.0` ved gang og når `1.0` ved sprint. |
| `MovementY` | `float` | bevægelsespakke | Input til bevægelse fremad, skaleret på samme måde som input til sidebevægelse. |
| `Grounded` | `bool` | bevægelsesflag | Sand, når spilleren har kontakt med underlaget, svømmer eller sidder, eller når spillet er sat på pause. |
| `Crouching` | `bool` | bevægelsesflag | Angiver, om spilleren sidder på hug. |
| `Prone` | `bool` | bevægelsesflag | Angiver, om spilleren ligger ned. |
| `Flying` | `bool` | bevægelsesflag | Sand, mens spilleren flyver eller bruger styringen til vægtløshed. |
| `Sitting` | `bool` | bevægelsesflag | Sand, når spilleren benytter en siddeplads. |
| `Swimming` | `bool` | bevægelsesflag | Sand, mens controlleren bruger svømmeanimationen. |
| `GestureLeft` | `float` | bevægelsespakke | Gestusværdi for venstre hånd. Se [Håndgestusser](/avatars/hand-gestures/). |
| `GestureRight` | `float` | bevægelsespakke | Gestusværdi for højre hånd. |
| `GestureLeftIdx` | `int` | beregnes lokalt | Spillet skriver resultatet af `Mathf.RoundToInt(GestureLeft)`, hver gang det skriver til `GestureLeft`. |
| `GestureRightIdx` | `int` | beregnes lokalt | Spillet laver samme beregning for højre hånd. |
| `Toggle` | `int` | bevægelsespakke (byte) | Den valgte skiftetilstand, angivet som et tal fra `0` til `7`. |
| `Emote` | `int` | bevægelsespakke (byte) | Ved `0` afspilles ingen emote, mens værdierne `1` til `8` afspiller henholdsvis `Emote1` til `Emote8`. På den lokale avatar går værdien tilbage til `0` efter 0,1 s. |
| `CancelEmote` | `bool` | beregnes lokalt | Spillet sætter værdien, når en emote skal afbrydes. Modtagerklienterne beregner den for hvert billede som beskrevet nedenfor. |
| `AFK` | `bool` | bevægelsesflag | Sand, hvis spilleren har taget headsettet af med automatisk AFK-registrering i VR slået til eller selv har slået AFK til. |
| `IsLocal` | `bool` | beregnes lokalt | `true` på den lokale avatar og `false` på alle andre klienters kopier af den. |
| `IsFriend` | `bool` | beregnes lokalt | Angiver, om den lokale spiller er ven med spilleren, der bruger avataren. Værdien er altid `false` på den lokale avatar. |
| `DistanceTo` | `float` | beregnes lokalt | Afstanden i meter fra den lokale spiller til avataren, med værdien `0` på den lokale avatar. |
| `VisemeIdx` | `int` | beregnes lokalt | Det aktuelle visem, fra `0` til `14`, som modtagerens egen læbesynkronisering beregner. |
| `VisemeLoudness` | `float` | beregnes lokalt | Lydstyrken for det aktuelle visem. Ved læbesynkronisering med visemer har parameteren værdien `1 - peak`, når visemet er `0` (stilhed), så invertér værdien, hvis du vil have en kurve, der stiger ved tale. Ved læbesynkronisering med ét blendshape eller en kæbeknogle bruger spillet den uændrede vægt. |
| `VelocityX` | `float` | beregnes lokalt | Hastigheden langs X-aksen i verdenskoordinater, beregnet ud fra controllerens hastighed på den lokale avatar og ud fra rodobjektets netværkssynkroniserede hastighed på andre spilleres avatarer. |
| `VelocityY` | `float` | beregnes lokalt | Den lodrette hastighed langs Y-aksen i verdenskoordinater. |
| `VelocityZ` | `float` | beregnes lokalt | Hastighedskomponenten langs verdens Z-akse. |
| `IsAnimatorEnabled` | `bool` | beregnes lokalt | Spillet sætter værdien til `true` ved opsætningen. På andre spilleres avatarer er værdien `false`, mens spillet frasorterer avataren på grund af synsfelt, afstand eller rang. |

Spillet gemmer sin egen kopi af alle kerneværdier og skriver hele kopien til Animator under opsætningen af en avatar, efter at det har erstattet et klip til en sidde- eller dødsanimation, når det udskifter den Avatar, som en anden spillers Humanoid-rig bruger, og når en skjult avatar bliver synlig igen. Spillet overskriver i alle tilfælde controllerens standardværdier for kerneparametrene. Kopien starter med `IsAnimatorEnabled` på `true` og `DistanceTo` på `-1`, så spillet skriver `true` til `IsAnimatorEnabled` ved opsætningen af alle avatarer, også din egen. Kopien holder styr på `GestureLeftIdx` og `GestureRightIdx`, selv hvis controlleren ikke deklarerer dem, så `Player.Core` i Lua altid leverer begge værdier.

### Ændringer i kerneparametrene [#what-changed]

`Swimming`, `AFK` og `IsAnimatorEnabled` hører nu til kerneparametrene. I tidligere builds var `Swimming` og `AFK` lokale, og eksterne metoder kunne skrive til dem. Nu er de skrivebeskyttede og når frem til andre spillere via bevægelsesflagene. `IsAnimatorEnabled` er en ny parameter.

## Overførsel af kerneværdier [#how-core-values-reach-other-players]

Bevægelsespakken sender `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som float-værdier, `Emote` og `Toggle` som bytes og `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` og `AFK` som flagbit. For hvert billede skriver den modtagende klient værdierne til sin kopi af afsenderens avatar. Pakken indeholder stadig et flagbit for `CancelEmote`, som modtagerne ser bort fra.

Ved en dødsanimation i kamp sætter de modtagende klienter opdateringen af `Grounded` og `Emote` fra bevægelsespakken på pause, indtil animationen er færdig.

Ud fra sin egen tilstand beregner hver modtager de øvrige værdier for `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

På andre spilleres avatarer sætter spillet ved opdateringen for hvert billede kun `CancelEmote` til `true`, hvis en emote afspilles, spilleren giver bevægelsesinput, og der ikke afspilles en dødsanimation i kamp. Ellers sætter opdateringen værdien til `false`. Når en skjult avatar bliver synlig igen, eller en dødsanimation begynder eller slutter, tvinger spillet værdien til `true` frem til næste almindelige opdatering. Før 2026.4.0 anvendte modtagerne afsenderens eget `CancelEmote`-flag fra pakken.

## Præfikset `#` for lokale parametre [#local-only--prefix]

Præfikset `#` i parameternavnet gør parameteren lokal.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale parametre og parametre af typen `Trigger` forbliver på klienten og bruger ingen af de bit, AAS har til rådighed. Sæt `#` foran navnet på parametre til menutilstand, til/fra-indstillinger til fejlfinding eller andet, der kun skal gælde på din klient.

## AAS-synkronisering af øvrige parametre [#everything-else-aas-sync]

Advanced Avatar Settings synkroniserer en parameter, hvis funktionen er slået til på `CVRAvatar` (`avatarUsesAdvancedSettings`), og hvis der er plads til parameteren inden for budgettet på 3200 bit. Det gælder kun parametre, der hverken er lokale, er triggere, er kerneparametre eller styres af en animationskurve. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/).

## Adgang fra scripts [#scripting-view]

Lua-scripts kan læse en del af kerneværdierne via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)). Det gælder `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` og `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` og `VelocityX/Y/Z` er ikke tilgængelige via `Player.Core`. Hvis avataren deklarerer dem, kan scriptet læse dem direkte fra avataren med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.
