---
title: "Animator-parametre"
description: "Alle Animator-parametre, ChilloutVR læser eller skriver på avatarer: 25 kerneparametre, overførsel til andre spillere, lokalt #-præfiks og scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Spillet styrer 25 parametre på din avatars Animator. Deklarér en parameter med det tilsvarende navn på controlleren, så skriver spillet selv værdien. Scripts, OSC og menuen Advanced Settings kan ikke skrive til disse parametre. På andre spilleres klienter kommer værdierne enten fra dine bevægelsesdata eller beregnes lokalt af klienten. Alle øvrige parametre synkroniseres via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kerneparametre [#core-parameters]

Alle 25 kerneparametre er skrivebeskyttede over for samtlige andre metoder til at skrive parameterværdier (se [Ændring af avatarparametre](/avatars/parameter-setters/)). Kolonnen Type angiver den type værdi, spillet skriver. Du kan deklarere en kerneparameter med en anden type, så konverterer spillet værdien på samme måde som ved enhver anden skrivning. Int afrundes, Bool bliver `true` ved `0.5` eller mere, og Trigger aktiveres ved `0.5` eller mere og nulstilles ved lavere værdier. CCK's standardcontroller `AvatarAnimator` deklarerer `Emote` og `Toggle` som Float og `CancelEmote` som Trigger.

| Navn | Type | Overførsel til andre spillere | Bemærkninger |
| --- | --- | --- | --- |
| `MovementX` | `float` | bevægelsesdata | Input til sidebevægelse. For den lokale spiller ganges inputtet med sprintmultiplikatoren og divideres med verdens sprintmultiplikator, så værdien ved gang ligger under `1.0`, mens sprint når op på `1.0`. |
| `MovementY` | `float` | bevægelsesdata | Input til fremadgående bevægelse med samme skalering. |
| `Grounded` | `bool` | bevægelsesflag | Sand ved kontakt med underlaget, under svømning, når spilleren sidder, eller under pause. |
| `Crouching` | `bool` | bevægelsesflag | Angiver, om spilleren sidder på hug. |
| `Prone` | `bool` | bevægelsesflag | Angiver, om spilleren ligger ned. |
| `Flying` | `bool` | bevægelsesflag | Sand ved flyvning eller brug af styring i vægtløs tilstand. |
| `Sitting` | `bool` | bevægelsesflag | Sand, mens spilleren sidder på et sæde. |
| `Swimming` | `bool` | bevægelsesflag | Sand, mens controlleren bruger svømmeanimationen. |
| `GestureLeft` | `float` | bevægelsesdata | Venstre hånds gestus, se [Håndgestusser](/avatars/hand-gestures/). |
| `GestureRight` | `float` | bevægelsesdata | Højre hånds gestus. |
| `GestureLeftIdx` | `int` | beregnes lokalt | `GestureLeft` afrundet til nærmeste heltal. Skrives hver gang spillet skriver til `GestureLeft`. |
| `GestureRightIdx` | `int` | beregnes lokalt | Tilsvarende for højre hånd. |
| `Toggle` | `int` | bevægelsesdata (byte) | Den valgte skiftetilstand fra `0` til `7`. |
| `Emote` | `int` | bevægelsesdata (byte) | `0` betyder ingen emote, mens `1` til `8` afspiller `Emote1` til `Emote8`. For den lokale spiller vender værdien tilbage til `0` efter 0,1 s. |
| `CancelEmote` | `bool` | beregnes lokalt | Sættes, når en emote skal afbrydes. Kopier hos andre spillere beregner værdien pr. billede, se nedenfor. |
| `AFK` | `bool` | bevægelsesflag | Sand, når AFK-registrering i VR er slået til, og headsettet er taget af, eller når spilleren slår AFK til manuelt. |
| `IsLocal` | `bool` | beregnes lokalt | `true` på den lokale avatar og `false` på alle kopier hos andre spillere. |
| `IsFriend` | `bool` | beregnes lokalt | Angiver, om den spiller, der ser avataren, er ven med spilleren, der bruger den. Altid `false` på den lokale avatar. |
| `DistanceTo` | `float` | beregnes lokalt | Afstand i meter fra den lokale spiller til denne avatar. `0` på den lokale avatar. |
| `VisemeIdx` | `int` | beregnes lokalt | Det aktuelle visem fra `0` til `14`, beregnet af modtagerens egen læbesynkronisering. |
| `VisemeLoudness` | `float` | beregnes lokalt | Visemets lydstyrke. Ved læbesynkronisering med visemer er værdien `1 - peak`, når visemet er `0` (stilhed). Invertér den, hvis du vil have en kurve, der stiger ved tale. Ved brug af ét blendshape eller en kæbeknogle er værdien den uændrede vægt. |
| `VelocityX` | `float` | beregnes lokalt | Hastighed langs X-aksen i verdenskoordinater. På den lokale avatar bruges controllerens hastighed, på andres avatarer rodobjektets netværkssynkroniserede hastighed. |
| `VelocityY` | `float` | beregnes lokalt | Hastighed langs Y-aksen (lodret) i verdenskoordinater. |
| `VelocityZ` | `float` | beregnes lokalt | Hastighed langs Z-aksen i verdenskoordinater. |
| `IsAnimatorEnabled` | `bool` | beregnes lokalt | `true` fra opsætningen. På andre spilleres avatarer er værdien `false`, mens spillet frasorterer avataren på grund af synsfelt, afstand eller rang. |

Regn ikke med controllerens standardværdier for kerneparametrene. Spillet overskriver dem med egne værdier under opsætningen af avataren, efter udskiftning af en sidde- eller dødsanimation på en [plads til erstatningsklip](/avatars/override-slots-and-layers/), når en anden spillers indstilling Dehumanize Remote Avatars fjerner eller gendanner din avatars Humanoid-rig, og når en skjult avatar bliver synlig igen. Ved opsætningen er `IsAnimatorEnabled` sat til `true` på alle avatarer, også din egen, mens `DistanceTo` er `-1` indtil den første opdatering. I Lua leverer `Player.Core` også `GestureLeftIdx` og `GestureRightIdx`, selv hvis controlleren ikke deklarerer dem.

### Ændringer i kerneparametrene [#what-changed]

`Swimming`, `AFK` og `IsAnimatorEnabled` er nu kerneparametre. I tidligere klientbuilds var `Swimming` og `AFK` lokale parametre, som andre metoder kunne skrive til. Nu er de skrivebeskyttede og når frem til andre spillere via bevægelsesflag. `IsAnimatorEnabled` er ny.

I CCK 4.0.4 tæller `IsAnimatorEnabled` ikke med i synkroniseringsbudgettet for Advanced Avatar Settings.

## Overførsel af kerneværdier [#how-core-values-reach-other-players]

Dine bevægelsesdata indeholder `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som float-værdier, `Emote` og `Toggle` som bytes samt `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` og `AFK` som flagbit. Hver modtagende klient skriver værdierne til sin kopi af din avatar pr. billede. Modtagerne anvender ikke din egen værdi af `CancelEmote`, men beregner den selv, se nedenfor.

En undtagelse gælder under en dødsanimation i kamp. Her sætter andre spilleres klienter opdateringen af `Grounded` og `Emote` fra dine bevægelsesdata på pause, indtil animationen er færdig.

Hver modtager beregner de øvrige værdier ud fra sin egen tilstand: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

På din egen avatar er `CancelEmote` sat til `true`, mens en emote afspilles, og du giver bevægelsesinput. På andre spilleres avatarer sætter opdateringen pr. billede kun `CancelEmote` til `true`, mens en emote afspilles, spilleren giver bevægelsesinput, og der ikke afspilles en dødsanimation i kamp. Ellers sættes værdien til `false`. Spillet tvinger også værdien til `true`, når en skjult avatar bliver synlig igen, samt ved begyndelsen og slutningen af en dødsanimation, indtil næste almindelige opdatering. Før 2026.4.0 anvendte modtagerne værdien af `CancelEmote` fra afsenderens bevægelsesdata.

## Præfikset `#` for lokale parametre [#local-only--prefix]

En parameter, hvis navn begynder med `#`, er lokal. Lokale parametre og parametre af typen `Trigger` synkroniseres aldrig og optager ingen plads i AAS-budgettet. Giv parametre til menutilstand, til/fra-indstillinger til fejlfinding og andre værdier, som kun skal gælde på din klient, et navn med `#` som præfiks.

## AAS-synkronisering af øvrige parametre [#everything-else-aas-sync]

Parametre, der hverken er lokale, triggere, kerneparametre eller styret af en animationskurve, synkroniseres via Advanced Avatar Settings, hvis afkrydsningsfeltet Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) er markeret, og der er plads til dem inden for budgettet på 3200 bit. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/) for de nærmere regler.

## Adgang fra scripts [#scripting-view]

Lua-scripts kan læse en del af parametrene via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` og `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` og `VelocityX/Y/Z` findes ikke i `Player.Core`. Hvis avataren deklarerer dem, kan de læses fra avataren med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.

WASM-scripts i verdener og på props kan læse kerneparametrene på enhver spillers avatar via dens `Animator` på rodobjektet, men kan ikke ændre dem. Hent avataren med `GetWornAvatar()` på en `CVR.Player` og rodobjektet med `GetRootObject()`. Kald derefter `GetComponent<Animator>()` og `GetFloat`, `GetBool` eller `GetInteger`. Kontrollér hvert trin for `null`, da spillerens avatar måske endnu ikke er indlæst på klienten, er blokeret eller filtreret, er tvunget til at blive vist som sin Lookalike eller er fjernet fra hukommelsen efter at have været skjult et stykke tid. En spiller, der kun er skjult på grund af afstand eller indstillingen Max Shown Avatar Limit hos den spiller, der ser avataren, vises som en [Lookalike](/avatars/lookalikes), men `GetWornAvatar()` returnerer stadig avataren, indtil spillet fjerner den fra hukommelsen (Unload Hidden Avatars After, som standard 60 sekunder). Hvis spilleren er skjult af Cull Avatars by View, returneres avataren fortsat, fordi frasortering efter synsfelt aldrig fjerner den fra hukommelsen. I begge tilfælde er rodobjektet inaktivt, og kerneparametrene opdateres først igen, når avataren bliver synlig (se [Skalering og frasortering](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Slå Animator-komponenten op på ny ved hver brug, for den udskiftes, når spilleren skifter avatar, eller en skjult avatar indlæses igen. En parameter, controlleren ikke deklarerer, læses som `0`. Skrivemetoderne kaster en undtagelse, fordi avataren ikke er scriptets eget indhold (`... requires Self scope, the target object is ExternalContent.`). I et avatarscript kaster også `GetComponent` og læsemetoderne en undtagelse, ligesom alle kald med adgangskontrol (se [Ændring af avatarparametre](/avatars/parameter-setters/#wasm-scripts)).

Dette script til en verden eller prop skriver en linje i loggen pr. billede, mens den lokale spiller peger med venstre hånd, og `Grounded` er sand.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Brug en OSC-monitor på spillets afsendelsesport til at følge værdierne under test. Spillet sender alle deklarerede parametres værdier via OSC, når de ændres, også kerneparametrenes (se [OSC](/avatars/osc/)).
