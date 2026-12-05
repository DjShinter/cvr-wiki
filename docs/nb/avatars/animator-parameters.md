---
title: "Animator-parametere"
description: "Parameterne ChilloutVR leser eller skriver på avatarens Animator, med de 25 kjerneparameterne, hvordan de når andre spillere, prefikset # for lokale parametere og tilgang fra skript."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Spillet styrer 25 parametere på avatarens Animator. Du finner dem i `AvatarDefinitions.CoreParameter`. Deklarer en parameter med riktig navn og type, så skriver spillet verdien for deg. Skript, OSC og AAS-menyen kan ikke skrive til disse parameterne. Andre spilleres klienter får verdiene fra bevegelsespakken din eller beregner dem selv. Øvrige parametere synkroniseres via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kjerneparametere

Alle de 25 kjerneparameterne er skrivebeskyttet for eksterne settere (se [Parametersettere](/avatars/parameter-setters/)). Spillet skriver selv til dem via egenskaper med fast type på `AvatarAnimatorManager`.

| Navn | Type | Slik får andre spillere verdien | Merknader |
| --- | --- | --- | --- |
| `MovementX` | `float` | Bevegelsespakke | Inndata for sideveis bevegelse. For den lokale spilleren ganges inndata med sprintfaktoren og deles på verdens sprintfaktor. Da holder verdien seg under `1.0` når du går, og når `1.0` når du sprinter. |
| `MovementY` | `float` | Bevegelsespakke | Inndata for bevegelse fremover, skalert på samme måte. |
| `Grounded` | `bool` | Bevegelsesflagg | Sann når spilleren er på bakken, svømmer, sitter eller har satt spillet på pause. |
| `Crouching` | `bool` | Bevegelsesflagg | Om spilleren sitter på huk. |
| `Prone` | `bool` | Bevegelsesflagg | Om spilleren ligger på magen. |
| `Flying` | `bool` | Bevegelsesflagg | Sann når spilleren flyr eller bruker styring for vektløshet. |
| `Sitting` | `bool` | Bevegelsesflagg | Sann når spilleren sitter i et sete. |
| `Swimming` | `bool` | Bevegelsesflagg | Sann når kontrolleren bruker svømmeanimasjonen. |
| `GestureLeft` | `float` | Bevegelsespakke | Håndbevegelse for venstre hånd, se [Håndbevegelser](/avatars/hand-gestures/). |
| `GestureRight` | `float` | Bevegelsespakke | Håndbevegelse for høyre hånd. |
| `GestureLeftIdx` | `int` | Beregnes | `Mathf.RoundToInt(GestureLeft)`, skrives hver gang `GestureLeft` skrives. |
| `GestureRightIdx` | `int` | Beregnes | Samme beregning for høyre hånd. |
| `Toggle` | `int` | Bevegelsespakke (byte) | Valgt tilstand for vekslevalget, `0` til `7`. |
| `Emote` | `int` | Bevegelsespakke (byte) | `0` betyr ingen emote. `1` til `8` spiller av `Emote1` til `Emote8`. Hos den lokale spilleren går verdien tilbake til `0` etter 0,1 s. |
| `CancelEmote` | `bool` | Bevegelsesflagg | Settes når en emote skal stoppe. Andre spilleres klienter setter den også når spilleren som bruker avataren, beveger seg. |
| `AFK` | `bool` | Bevegelsesflagg | Sann når AFK-registrering i VR er på og spilleren har tatt av hodesettet, eller når spilleren slår på AFK manuelt. |
| `IsLocal` | `bool` | Beregnes | `true` på den lokale avataren, `false` på alle kopier hos andre spillere. |
| `IsFriend` | `bool` | Beregnes | Om den lokale spilleren er venn med spilleren som bruker avataren. Alltid `false` på den lokale avataren. |
| `DistanceTo` | `float` | Beregnes | Avstanden fra den lokale spilleren til avataren i meter. `0` på den lokale avataren. |
| `VisemeIdx` | `int` | Beregnes | Gjeldende visem fra `0` til `14`, fra mottakerens egen leppesynkronisering. |
| `VisemeLoudness` | `float` | Beregnes | Visemets lydstyrke. Med visembasert leppesynkronisering er verdien `1 - peak` når visemet er `0` (stillhet). Snu derfor verdien hvis du vil ha en kurve som stiger når spilleren snakker. Med én blendshape eller kjevebein brukes vekten direkte. |
| `VelocityX` | `float` | Beregnes | Hastighet langs X-aksen i verdenskoordinater. På den lokale avataren kommer den fra kontrolleren. På andre spilleres avatarer kommer den fra rotobjektets hastighet slik den mottas over nettverket. |
| `VelocityY` | `float` | Beregnes | Hastighet langs Y-aksen (vertikalt) i verdenskoordinater. |
| `VelocityZ` | `float` | Beregnes | Hastighet langs Z-aksen i verdenskoordinater. |
| `IsAnimatorEnabled` | `bool` | Beregnes | Settes til `true` når en annen spillers avatar lastes inn, og til `false` mens spillet skjuler avataren fordi den er utenfor synsfeltet, for langt unna eller filtrert etter rang. Spillet skriver aldri verdien på den lokale avataren, så bruk `true` som standardverdi. |

:::note[Coming in public-nightly]
Fra og med bygg 27075534 (2026-12-02) beholder spillet sin egen kopi av alle kjerneverdier. Det skriver disse til Animator når avataren settes opp, etter at et klipp overstyres (sitte- eller dødsanimasjoner), når humanoid-avataren til en annen spiller byttes ut, og når en skjult avatar blir synlig igjen. Da overskrives standardverdiene for kjerneparameterne i kontrolleren. Spillets kopi starter med `IsAnimatorEnabled` satt til `true` og `DistanceTo` satt til `-1`. Spillet skriver dermed `true` til `IsAnimatorEnabled` når den lokale avataren settes opp, uavhengig av standardverdien som tabellen over anbefaler.
:::

:::note[Coming in public-nightly]
Fra og med bygg 27075534 (2026-12-02) holder spillet styr på `GestureLeftIdx` og `GestureRightIdx` også når kontrolleren ikke deklarerer dem. Derfor rapporterer `Player.Core` i Lua dem alltid. Ved den vanlige oppdateringen for hvert bilde beregner mottakerklienten `CancelEmote` selv. Den setter verdien til `true` bare når en emote spilles av og spilleren gir inndata for å bevege seg, med unntak av mens en dødsanimasjon fra kampsystemet spilles av. Ellers settes den til `false`. Spillet tvinger fortsatt verdien til `true` når en skjult avatar vises igjen og ved starten og slutten av en dødsanimasjon, frem til neste vanlige oppdatering.
:::

### Hva er endret?

`Swimming`, `AFK` og `IsAnimatorEnabled` er nå kjerneparametere. I tidligere spillbygg var `Swimming` og `AFK` lokale parametere som du kunne skrive til. Nå er de skrivebeskyttet og når andre spillere via bevegelsesflaggene. `IsAnimatorEnabled` er ny.

## Slik når kjerneverdiene andre spillere

Bevegelsespakken din inneholder `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som flyttall, `Emote` og `Toggle` som byte, og `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` og `AFK` som flaggbiter. Klienten til hver av de andre spillerne skriver verdiene til sin kopi av avataren din for hvert bilde.

Hver mottaker beregner resten ut fra sin egen tilstand. Det gjelder `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

Mens en dødsanimasjon fra kampsystemet spilles av, venter de andre klientene med å bruke `Grounded` og `Emote` fra pakken til animasjonen er ferdig.

:::note[Coming in public-nightly]
Fra og med bygg 27075534 (2026-12-02) sendes biten for `CancelEmote` fortsatt i bevegelsespakken din. Mottakerne beregner nå `CancelEmote` selv ut fra om en emote spilles av og om du beveger deg. Parameteren hører derfor til blant de beregnede verdiene over.
:::

## Prefikset `#` for lokale parametere

En parameter med et navn som begynner med `#`, er lokal.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale parametere og `Trigger`-parametere synkroniseres aldri og tar ingen plass i AAS-budsjettet. Start navnet med `#` for menytilstander, valg for feilsøking og annet som skal bli på klienten din.

## Synkronisering av øvrige parametere med AAS

Advanced Avatar Settings synkroniserer de øvrige parameterne hvis funksjonen er slått på i `CVRAvatar` (`avatarUsesAdvancedSettings`) og parameterne får plass i budsjettet på 3200 biter. Lokale parametere, triggere, kjerneparametere og parametere som styres av en animasjonskurve, er unntatt. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/).

## Tilgang fra skript

Lua-skript kan lese noen av parameterne via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)). Disse er `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` og `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` og `VelocityX/Y/Z` finnes ikke i `Player.Core`. Hvis avataren deklarerer dem, kan du lese dem fra avataren med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.
