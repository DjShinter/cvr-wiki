---
title: "Animator-parametre"
description: "De Animator-parametre, ChilloutVR læser eller skriver på en avatar. Se de 25 kerneparametre, hvordan de når frem til andre spillere, hvad præfikset # gør, og hvilke værdier scripts kan læse."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Spillet styrer 25 parametre på din avatars Animator. Du finder dem i `AvatarDefinitions.CoreParameter`. Deklarér en parameter med det angivne navn og den angivne type, så skriver spillet værdien for dig. Scripts, OSC og AAS-menuen kan ikke skrive til dem. På andre spilleres klienter kommer værdierne enten fra din bevægelsespakke eller beregnes lokalt. Alle andre parametre synkroniseres via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kerneparametre

Alle 25 kerneparametre er skrivebeskyttede for eksterne metoder (se [Sådan sættes parametre](/avatars/parameter-setters/)). Spillet skriver selv til dem via egenskaber med en fast type på `AvatarAnimatorManager`.

| Navn | Type | Når frem til andre spillere via | Bemærkninger |
| --- | --- | --- | --- |
| `MovementX` | `float` | bevægelsespakke | Input for sidelæns bevægelse. For den lokale spiller ganges inputtet med sprintfaktoren og divideres med verdens sprintfaktor. Derfor ligger gang under `1.0`, mens sprint når `1.0`. |
| `MovementY` | `float` | bevægelsespakke | Input for bevægelse fremad. Skaleres på samme måde. |
| `Grounded` | `bool` | bevægelsesflag | Sand, når du er på jorden, svømmer, sidder ned eller har sat spillet på pause. |
| `Crouching` | `bool` | bevægelsesflag | Angiver, om du sidder på hug. |
| `Prone` | `bool` | bevægelsesflag | Angiver, om du ligger ned. |
| `Flying` | `bool` | bevægelsesflag | Sand, når du flyver eller bruger styringen til vægtløshed. |
| `Sitting` | `bool` | bevægelsesflag | Sand, når du bruger en siddeplads. |
| `Swimming` | `bool` | bevægelsesflag | Sand, når controlleren bruger svømmeanimationen. |
| `GestureLeft` | `float` | bevægelsespakke | Venstre hånds gestus. Se [Håndgestusser](/avatars/hand-gestures/). |
| `GestureRight` | `float` | bevægelsespakke | Højre hånds gestus. |
| `GestureLeftIdx` | `int` | beregnes lokalt | `Mathf.RoundToInt(GestureLeft)`. Skrives, hver gang spillet skriver til `GestureLeft`. |
| `GestureRightIdx` | `int` | beregnes lokalt | Samme beregning for højre hånd. |
| `Toggle` | `int` | bevægelsespakke (byte) | Valgt skiftetilstand, fra `0` til `7`. |
| `Emote` | `int` | bevægelsespakke (byte) | `0` betyder ingen emote. Værdierne `1` til `8` afspiller `Emote1` til `Emote8`. Hos den lokale spiller vender værdien tilbage til `0` efter 0,1 s. |
| `CancelEmote` | `bool` | bevægelsesflag | Sættes, når en emote skal stoppe. Hos andre spilleres avatarer sættes flaget også, så snart spilleren bevæger sig. |
| `AFK` | `bool` | bevægelsesflag | Sand, når VR-detektion af AFK er slået til, og headsettet er taget af, eller når du slår AFK til manuelt. |
| `IsLocal` | `bool` | beregnes lokalt | `true` på den lokale avatar, `false` på alle kopier hos andre spillere. |
| `IsFriend` | `bool` | beregnes lokalt | Angiver, om den, der ser avataren, er ven med den spiller, der bruger den. Altid `false` på den lokale avatar. |
| `DistanceTo` | `float` | beregnes lokalt | Afstanden fra den lokale spiller til avataren i meter. `0` på den lokale avatar. |
| `VisemeIdx` | `int` | beregnes lokalt | Det aktuelle visem fra `0` til `14`, beregnet af modtagerens egen læbesynkronisering. |
| `VisemeLoudness` | `float` | beregnes lokalt | Visemets lydstyrke. Ved læbesynkronisering med visemer er værdien `1 - peak`, når visemet er `0` (stilhed). Invertér værdien, hvis du vil have en kurve, der stiger ved tale. Bruger du læbesynkronisering med ét blendshape eller en kæbeknogle, får du den rå vægt. |
| `VelocityX` | `float` | beregnes lokalt | Hastighed langs X-aksen i verdenskoordinater. Spillet bruger controllerens hastighed på den lokale avatar og hastigheden for det rodobjekt, der synkroniseres over netværket, på andre spilleres avatarer. |
| `VelocityY` | `float` | beregnes lokalt | Hastighed langs Y-aksen (lodret) i verdenskoordinater. |
| `VelocityZ` | `float` | beregnes lokalt | Hastighed langs Z-aksen i verdenskoordinater. |
| `IsAnimatorEnabled` | `bool` | beregnes lokalt | Sættes til `true`, når en anden spillers avatar indlæses, og til `false`, mens spillet frasorterer den, fordi den er uden for synsfeltet, for langt væk eller omfattet af rangfilteret. Spillet skriver aldrig værdien på den lokale avatar, så sæt standardværdien til `true`. |

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) gemmer spillet sin egen kopi af hver kerneværdi og skriver den til Animator under opsætning, efter et klip er blevet erstattet (sidde- eller dødsanimationer), når den humanoide avatar på en anden spillers avatar udskiftes, og når en skjult avatar bliver synlig igen. Ved de lejligheder overskriver spillet controllerens standardværdier for kerneparametrene. I spillets kopi starter `IsAnimatorEnabled` på `true` og `DistanceTo` på `-1`. Derfor sætter spillet nu `IsAnimatorEnabled` til `true` på den lokale avatar under opsætningen, uanset hvilken standardværdi du har valgt i controlleren.
:::

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) holder spillet styr på `GestureLeftIdx` og `GestureRightIdx`, selv når controlleren ikke deklarerer dem. Du kan derfor altid læse dem fra `Player.Core` i Lua. Ved den normale opdatering for hvert billede bruger spillet nu andre spilleres bevægelsesinput frem for deres flag. Det sætter kun `CancelEmote` til `true`, når en emote afspilles, og spilleren giver bevægelsesinput uden for en dødsanimation i kamp. Ellers sætter det værdien til `false`. Spillet sætter stadig selv værdien til `true`, når en skjult avatar bliver synlig igen, og når en dødsanimation starter eller slutter. Værdien gælder frem til næste normale opdatering.
:::

### Hvad har ændret sig?

`Swimming`, `AFK` og `IsAnimatorEnabled` er nu kerneparametre. I tidligere builds kunne du skrive til `Swimming` og `AFK`, og de var kun lokale. Nu er de skrivebeskyttede og når frem til andre spillere via bevægelsesflagene. `IsAnimatorEnabled` er ny.

## Sådan når kerneværdierne frem til andre spillere

Din bevægelsespakke indeholder `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som float-værdier, `Emote` og `Toggle` som bytes samt `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` og `AFK` som flagbit. Hver modtagende klient skriver værdierne til sin kopi af din avatar for hvert billede.

Hver modtager beregner de øvrige værdier ud fra sin egen tilstand. Det gælder `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

Mens en dødsanimation i kamp afspilles, venter de modtagende klienter med at anvende pakkens `Grounded` og `Emote`, til animationen er færdig.

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) sender spillet stadig flagbittet for `CancelEmote` i din bevægelsespakke, men modtagerne bruger det ikke længere. Hver modtager beregner selv `CancelEmote` ud fra, om din emote afspilles, og om du bevæger dig. Den hører derfor til blandt de værdier ovenfor, der beregnes lokalt.
:::

## Præfikset `#` for lokale parametre

En parameter er lokal, når dens navn begynder med `#`:

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale parametre og parametre af typen `Trigger` synkroniseres aldrig og bruger ingen af de bit, AAS har til rådighed. Giv menutilstand, knapper til fejlfinding og andet, der skal forblive på din klient, et navn med `#`.

## AAS-synkronisering af øvrige parametre

En parameter synkroniseres via Advanced Avatar Settings, hvis den hverken er lokal, en trigger, en kerneparameter eller styret af en animationskurve. Det kræver også, at Advanced Avatar Settings er slået til på `CVRAvatar` (`avatarUsesAdvancedSettings`), og at parameteren passer ind i budgettet på 3200 bit. Læs mere under [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/).

## Adgang fra scripts

Lua-scripts kan læse nogle af værdierne via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)). Det gælder `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` og `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` og `VelocityX/Y/Z` findes ikke på `Player.Core`. Hvis avataren deklarerer dem, kan du læse dem direkte fra den med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.
