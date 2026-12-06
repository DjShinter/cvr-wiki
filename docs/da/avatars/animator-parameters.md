---
title: "Animator-parametre"
description: "Animator-parametre, som ChilloutVR læser eller skriver på en avatar, med opslag i de 25 kerneparametre, deres overførsel til andre spillere, præfikset # for lokale parametre og adgangen fra scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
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
| `CancelEmote` | `bool` | bevægelsesflag | Spillet sætter flaget, når en emote skal afbrydes. På en anden spillers avatar sker det også, hver gang spilleren bevæger sig. |
| `AFK` | `bool` | bevægelsesflag | Sand, hvis spilleren har taget headsettet af med automatisk AFK-registrering i VR slået til eller selv har slået AFK til. |
| `IsLocal` | `bool` | beregnes lokalt | `true` på den lokale avatar og `false` på alle andre klienters kopier af den. |
| `IsFriend` | `bool` | beregnes lokalt | Angiver, om den lokale spiller er ven med spilleren, der bruger avataren. Værdien er altid `false` på den lokale avatar. |
| `DistanceTo` | `float` | beregnes lokalt | Afstanden i meter fra den lokale spiller til avataren, med værdien `0` på den lokale avatar. |
| `VisemeIdx` | `int` | beregnes lokalt | Det aktuelle visem, fra `0` til `14`, som modtagerens egen læbesynkronisering beregner. |
| `VisemeLoudness` | `float` | beregnes lokalt | Lydstyrken for det aktuelle visem. Ved læbesynkronisering med visemer har parameteren værdien `1 - peak`, når visemet er `0` (stilhed), så invertér værdien, hvis du vil have en kurve, der stiger ved tale. Ved læbesynkronisering med ét blendshape eller en kæbeknogle bruger spillet den uændrede vægt. |
| `VelocityX` | `float` | beregnes lokalt | Hastigheden langs X-aksen i verdenskoordinater, beregnet ud fra controllerens hastighed på den lokale avatar og ud fra rodobjektets netværkssynkroniserede hastighed på andre spilleres avatarer. |
| `VelocityY` | `float` | beregnes lokalt | Den lodrette hastighed langs Y-aksen i verdenskoordinater. |
| `VelocityZ` | `float` | beregnes lokalt | Hastighedskomponenten langs verdens Z-akse. |
| `IsAnimatorEnabled` | `bool` | beregnes lokalt | Spillet sætter værdien til `true`, når en anden spillers avatar indlæses, og til `false`, mens avataren er frasorteret på grund af synsfelt, afstand eller rangfilter. Sæt standardværdien til `true`, da spillet aldrig skriver til parameteren på den lokale avatar. |

:::note[Kommende ændring i public-nightly]
Fra build 27075534 (2026-12-02) gemmer spillet en kopi af alle kerneværdier og skriver dem til Animator ved opsætning af avataren eller efter udskiftning af et klip til en sidde- eller dødsanimation. På andre spilleres avatarer gør spillet også dette, når den Avatar, der bruges til Humanoid-rigget, udskiftes, eller når en skjult avatar igen bliver synlig. I alle tilfælde overskriver spillet controllerens standardværdier for kerneparametrene. Spillets kopi starter med `IsAnimatorEnabled` på `true` og `DistanceTo` på `-1`, så spillet sætter nu `IsAnimatorEnabled` til `true` på den lokale avatar under opsætningen, uanset controllerens standardværdi.
:::

:::note[Kommende ændring i public-nightly]
Fra build 27075534 (2026-12-02) registrerer spillet `GestureLeftIdx` og `GestureRightIdx`, selv hvis controlleren ikke deklarerer dem, så `Player.Core` i Lua altid leverer begge værdier. For andre spilleres avatarer beregner spillet nu `CancelEmote` ved den normale opdatering pr. billede ud fra spillerens bevægelsesinput frem for at anvende spillerens flag. Det sætter værdien til `true`, hvis en emote afspilles, og spilleren giver bevægelsesinput, så længe der ikke afspilles en dødsanimation i kamp. I andre tilfælde sætter den normale opdatering værdien til `false`. Når en skjult avatar bliver synlig igen, eller en dødsanimation begynder eller slutter, tvinger spillet stadig værdien til `true` frem til næste normale opdatering.
:::

### Ændringer i kerneparametrene [#what-changed]

`Swimming`, `AFK` og `IsAnimatorEnabled` hører nu til kerneparametrene. I tidligere builds var `Swimming` og `AFK` lokale, og eksterne metoder kunne skrive til dem. Nu er de skrivebeskyttede og når frem til andre spillere via bevægelsesflagene. `IsAnimatorEnabled` er en ny parameter.

## Overførsel af kerneværdier [#how-core-values-reach-other-players]

Bevægelsespakken sender `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som float-værdier, `Emote` og `Toggle` som bytes og `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` og `AFK` som flagbit. For hvert billede skriver den modtagende klient værdierne til sin kopi af afsenderens avatar.

Ud fra sin egen tilstand beregner hver modtager de øvrige værdier for `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

Ved en dødsanimation i kamp sætter de modtagende klienter opdateringen af `Grounded` og `Emote` fra bevægelsespakken på pause, indtil animationen er færdig.

:::note[Kommende ændring i public-nightly]
Fra build 27075534 (2026-12-02) indeholder afsenderens bevægelsespakke stadig flagbittet for `CancelEmote`, men modtagerne ser bort fra det. De beregner selv `CancelEmote` ud fra, om afsenderen afspiller en emote og bevæger sig. Værdien hører derfor nu til de værdier, modtageren beregner lokalt.
:::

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
