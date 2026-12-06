---
title: "Animator-parametere"
description: "Parameterne ChilloutVR leser eller skriver på avatarens Animator, med oversikt over de 25 kjerneparameterne, nettverkssynkronisering, prefikset # for lokale parametere og tilgang fra skript."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Spillet styrer de 25 parameterne som er oppført i `AvatarDefinitions.CoreParameter`, og skriver verdiene til avatarens Animator når du deklarerer parameterne med riktig navn og type. Kjerneparameterne kan ikke endres fra skript, OSC eller AAS-menyen. Andre spilleres klienter henter kjerneverdiene fra bevegelsespakken eller beregner dem selv, mens øvrige parametere synkroniseres via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kjerneparametere [#core-parameters]

Alle de 25 kjerneparameterne er skrivebeskyttet for eksterne [parametersettere](/avatars/parameter-setters/). Spillet setter selv verdiene via egenskaper med angitt datatype i `AvatarAnimatorManager`.

| Navn | Type | Kilde på mottakerklienten | Merknader |
| --- | --- | --- | --- |
| `MovementX` | `float` | Bevegelsespakke | Inndata for sideveis bevegelse. For den lokale spilleren ganger spillet inndataene med spillerens sprintfaktor og deler på verdenens sprintfaktor, slik at verdien holder seg under `1.0` ved gange og når `1.0` ved sprint. |
| `MovementY` | `float` | Bevegelsespakke | Inndata for bevegelse framover, med samme skalering som for sideveis bevegelse. |
| `Grounded` | `bool` | Bevegelsesflagg | Sann så lenge spilleren har bakkekontakt, svømmer eller sitter, eller spillet står på pause. |
| `Crouching` | `bool` | Bevegelsesflagg | Angir om spilleren sitter på huk. |
| `Prone` | `bool` | Bevegelsesflagg | Angir om spilleren ligger på magen. |
| `Flying` | `bool` | Bevegelsesflagg | Sann under flyging eller ved bruk av styring i vektløshet. |
| `Sitting` | `bool` | Bevegelsesflagg | Sann så lenge spilleren sitter i et sete. |
| `Swimming` | `bool` | Bevegelsesflagg | Sann mens kontrolleren bruker svømmeanimasjonen. |
| `GestureLeft` | `float` | Bevegelsespakke | [Håndbevegelse](/avatars/hand-gestures/) med venstre hånd. |
| `GestureRight` | `float` | Bevegelsespakke | Håndbevegelse med høyre hånd. |
| `GestureLeftIdx` | `int` | Lokal beregning | Spillet skriver resultatet av `Mathf.RoundToInt(GestureLeft)` hver gang det skriver til `GestureLeft`. |
| `GestureRightIdx` | `int` | Lokal beregning | Tilsvarende avrunding for høyre hånd. |
| `Toggle` | `int` | Bevegelsespakke (byte) | Valgt tilstand i vekslevalget, fra `0` til `7`. |
| `Emote` | `int` | Bevegelsespakke (byte) | Ved `0` spilles ingen emote av, mens verdiene fra `1` til `8` spiller av henholdsvis `Emote1` til `Emote8`. For den lokale spilleren går verdien tilbake til `0` etter 0,1 s. |
| `CancelEmote` | `bool` | Bevegelsesflagg | Spillet setter flagget når en emote skal avbrytes. Mottakerklientene setter det også hver gang spilleren som bruker avataren, beveger seg. |
| `AFK` | `bool` | Bevegelsesflagg | Sann hvis spilleren har tatt av VR-hodesettet mens AFK-registrering er aktiv, eller har valgt AFK manuelt. |
| `IsLocal` | `bool` | Lokal beregning | `true` for den lokale avataren og `false` for alle avatarkopier hos andre spillere. |
| `IsFriend` | `bool` | Lokal beregning | Angir om den lokale spilleren er venn med spilleren som bruker avataren. For den lokale avataren er verdien alltid `false`. |
| `DistanceTo` | `float` | Lokal beregning | Avstanden i meter fra den lokale spilleren til avataren. For den lokale avataren er verdien `0`. |
| `VisemeIdx` | `int` | Lokal beregning | Gjeldende visem, fra `0` til `14`, slik mottakerklienten beregner det med sin egen leppesynkronisering. |
| `VisemeLoudness` | `float` | Lokal beregning | Visemets lydstyrke. Med visembasert leppesynkronisering er verdien `1 - peak` når visemet er `0` (stillhet), så snu verdien hvis du vil at kurven skal stige når spilleren snakker. I modusene med én blendshape eller med kjevebein bruker spillet vekten direkte. |
| `VelocityX` | `float` | Lokal beregning | Hastighet langs X-aksen i verdenskoordinater, hentet fra kontrolleren for den lokale avataren og fra rotobjektets hastighet over nettverket for avatarkopier. |
| `VelocityY` | `float` | Lokal beregning | Vertikal hastighet langs Y-aksen i verdenskoordinater. |
| `VelocityZ` | `float` | Lokal beregning | Hastighet i verdenskoordinater langs Z-aksen. |
| `IsAnimatorEnabled` | `bool` | Lokal beregning | Spillet setter verdien til `true` når det laster inn en annen spillers avatar, og til `false` så lenge det skjuler avataren på grunn av synsfelt, avstand eller rangfiltrering. Bruk `true` som standardverdi, siden spillet aldri skriver denne verdien på den lokale avataren. |

:::note[Kommer i public-nightly]
Fra og med spillbuild 27075534 (2026-12-02) lagrer spillet en egen kopi av alle kjerneverdiene. Når det setter opp en avatar eller har overstyrt et klipp (en sitte- eller dødsanimasjon), skriver spillet verdiene fra kopien til Animator og overskriver kontrollerens standardverdier. Det samme skjer når spillet bytter ut Humanoid-avataren til en annen spiller, eller når en annen spillers skjulte avatar blir synlig igjen. I spillets kopi starter `IsAnimatorEnabled` på `true` og `DistanceTo` på `-1`. Ved oppsett av den lokale avataren skriver spillet dermed `true` til `IsAnimatorEnabled` uavhengig av standardverdien som anbefales i tabellen.
:::

:::note[Kommer i public-nightly]
Fra og med spillbuild 27075534 (2026-12-02) registrerer spillet `GestureLeftIdx` og `GestureRightIdx` selv om kontrolleren ikke deklarerer dem, slik at Lua alltid kan lese dem via `Player.Core`. Ved den vanlige oppdateringen for hvert bilde beregner mottakerklienten `CancelEmote` selv og ser bort fra flagget som spilleren sender. Klienten setter verdien til `true` bare hvis en emote spilles av, spilleren gir inndata for bevegelse og ingen dødsanimasjon fra kampsystemet pågår. Ellers setter den verdien til `false`. Når en annen spillers skjulte avatar vises igjen, og ved starten og slutten av en dødsanimasjon, setter spillet fortsatt verdien til `true` fram til neste vanlige oppdatering.
:::

### Endringer i kjerneparameterne [#what-changed]

`Swimming`, `AFK` og `IsAnimatorEnabled` hører nå til kjerneparameterne. I tidligere spillbuilds var `Swimming` og `AFK` lokale parametere som kunne endres. Nå er de skrivebeskyttet, og spillet sender verdiene til andre spillere som bevegelsesflagg. `IsAnimatorEnabled` er en ny parameter.

## Nettverkssynkronisering av kjerneparametere [#how-core-values-reach-other-players]

Bevegelsespakken fra spilleren som bruker avataren, inneholder `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som flyttall, `Emote` og `Toggle` som byte og `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` og `AFK` som flaggbiter. For hvert bilde skriver mottakerklientene verdiene til hver sin kopi av avataren.

Hver mottakerklient bruker sin egen tilstand til å beregne de øvrige verdiene, altså `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

Hvis avataren spiller av en dødsanimasjon fra kampsystemet, ser mottakerklientene bort fra `Grounded` og `Emote` i bevegelsespakken til animasjonen er ferdig.

:::note[Kommer i public-nightly]
Fra og med spillbuild 27075534 (2026-12-02) ser mottakerklientene bort fra biten for `CancelEmote`, som fortsatt følger med bevegelsespakken fra spilleren som bruker avataren. Mottakerklientene beregner i stedet `CancelEmote` ut fra om spilleren beveger seg og om avataren spiller av en emote. Dermed hører parameteren til blant verdiene som beregnes lokalt.
:::

## Prefikset `#` for lokale parametere [#local-only--prefix]

Parametere er lokale når navnet begynner med `#`.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Spillet synkroniserer aldri lokale parametere eller parametere av typen `Trigger`, så ingen av dem tar plass i bitbudsjettet for AAS. Gi parametere for menytilstander, vekslevalg for feilsøking og annet som skal forbli lokalt på klienten, et navn som begynner med `#`.

## AAS-synkronisering av øvrige parametere [#everything-else-aas-sync]

Når Advanced Avatar Settings er aktivert i `CVRAvatar` (`avatarUsesAdvancedSettings`), synkroniserer spillet øvrige parametere som får plass i bitbudsjettet på 3200 biter. Spillet utelater lokale parametere, parametere av typen Trigger, kjerneparametere og parametere som styres av en animasjonskurve. Vilkårene er nærmere beskrevet under [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/).

## Tilgang fra skript [#scripting-view]

Fra Lua kan du lese følgende kjerneparametere via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` og `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` og `VelocityX/Y/Z` er ikke tilgjengelige via `Player.Core`. Hvis avataren deklarerer dem, kan du hente verdiene direkte fra avataren med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.
