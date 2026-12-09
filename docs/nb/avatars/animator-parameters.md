---
title: "Animator-parametere"
description: "Parameterne ChilloutVR leser eller skriver på avatarens Animator, med oversikt over de 25 kjerneparameterne, nettverkssynkronisering, prefikset # for lokale parametere og tilgang fra skript."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "033705b54b1a"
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
| `CancelEmote` | `bool` | Lokal beregning | Spillet setter flagget når en emote skal avbrytes. Mottakerklientene beregner verdien for hvert bilde, som beskrevet nedenfor. |
| `AFK` | `bool` | Bevegelsesflagg | Sann hvis spilleren har tatt av VR-hodesettet mens AFK-registrering er aktiv, eller har valgt AFK manuelt. |
| `IsLocal` | `bool` | Lokal beregning | `true` for den lokale avataren og `false` for alle avatarkopier hos andre spillere. |
| `IsFriend` | `bool` | Lokal beregning | Angir om den lokale spilleren er venn med spilleren som bruker avataren. For den lokale avataren er verdien alltid `false`. |
| `DistanceTo` | `float` | Lokal beregning | Avstanden i meter fra den lokale spilleren til avataren. For den lokale avataren er verdien `0`. |
| `VisemeIdx` | `int` | Lokal beregning | Gjeldende visem, fra `0` til `14`, slik mottakerklienten beregner det med sin egen leppesynkronisering. |
| `VisemeLoudness` | `float` | Lokal beregning | Visemets lydstyrke. Med visembasert leppesynkronisering er verdien `1 - peak` når visemet er `0` (stillhet), så snu verdien hvis du vil at kurven skal stige når spilleren snakker. I modusene med én blendshape eller med kjevebein bruker spillet vekten direkte. |
| `VelocityX` | `float` | Lokal beregning | Hastighet langs X-aksen i verdenskoordinater, hentet fra kontrolleren for den lokale avataren og fra rotobjektets hastighet over nettverket for avatarkopier. |
| `VelocityY` | `float` | Lokal beregning | Vertikal hastighet langs Y-aksen i verdenskoordinater. |
| `VelocityZ` | `float` | Lokal beregning | Hastighet i verdenskoordinater langs Z-aksen. |
| `IsAnimatorEnabled` | `bool` | Lokal beregning | Verdien er `true` fra oppsettet av. For andre spilleres avatarer er den `false` så lenge spillet skjuler avataren på grunn av synsfelt, avstand eller rangfiltrering. |

Spillet lagrer en egen kopi av alle kjerneverdiene og skriver hele kopien til Animator når det setter opp en avatar, etter at det har overstyrt et klipp (en sitte- eller dødsanimasjon), når det bytter ut Humanoid-avataren til en annen spiller, og når en annen spillers skjulte avatar blir synlig igjen. Ved hver slik skriving overskriver spillet kontrollerens standardverdier for kjerneparameterne. I kopien starter `IsAnimatorEnabled` på `true` og `DistanceTo` på `-1`, slik at spillet skriver `true` til `IsAnimatorEnabled` når det setter opp en avatar, også din egen. Spillet registrerer `GestureLeftIdx` og `GestureRightIdx` i kopien selv om kontrolleren ikke deklarerer dem, slik at Lua alltid kan lese dem via `Player.Core`.

### Endringer i kjerneparameterne [#what-changed]

`Swimming`, `AFK` og `IsAnimatorEnabled` hører nå til kjerneparameterne. I tidligere spillbuilds var `Swimming` og `AFK` lokale parametere som kunne endres. Nå er de skrivebeskyttet, og spillet sender verdiene til andre spillere som bevegelsesflagg. `IsAnimatorEnabled` er en ny parameter.

## Nettverkssynkronisering av kjerneparametere [#how-core-values-reach-other-players]

Bevegelsespakken fra spilleren som bruker avataren, inneholder `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som flyttall, `Emote` og `Toggle` som byte og `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` og `AFK` som flaggbiter. For hvert bilde skriver mottakerklientene verdiene til hver sin kopi av avataren. Pakken inneholder fortsatt en bit for `CancelEmote`, men mottakerklientene bruker den ikke.

Hvis avataren spiller av en dødsanimasjon fra kampsystemet, ser mottakerklientene bort fra `Grounded` og `Emote` i bevegelsespakken til animasjonen er ferdig.

Hver mottakerklient bruker sin egen tilstand til å beregne de øvrige verdiene, altså `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

For andre spilleres avatarer setter mottakerklienten `CancelEmote` til `true` i oppdateringen for hvert bilde bare hvis en emote spilles av, spilleren gir inndata for bevegelse og ingen dødsanimasjon fra kampsystemet pågår. Ellers setter den verdien til `false`. Når en skjult avatar vises igjen, og ved starten og slutten av en dødsanimasjon, setter spillet også verdien til `true` fram til neste vanlige oppdatering. Før 2026.4.0 brukte mottakerklientene flagget for `CancelEmote` fra bevegelsespakken til spilleren som bruker avataren.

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
