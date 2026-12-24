---
title: "Synkronisering og profiler i AAS"
description: "Synkronisering av Animator-parametere med Advanced Avatar Settings, med vilkår, bitbudsjett på 3200 biter, synkroniseringsoppsett, parameternavn for menyvalg og lagring i profiler."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

Når Advanced Avatar Settings (AAS) er aktivert for en avatar, kan spillet synkronisere avatarens egendefinerte Animator-parametere med andre spillere. Parameterne deler et budsjett på 3200 biter, der hvert synkroniserte flyttall og heltall tar 32 biter og hver gruppe på opptil åtte boolske verdier tar 8 biter. Parametere som faller utenfor budsjettet, forblir lokale.

Menyvalg for farge og styrespak krever parameternavn med suffiks (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). I profiler lagrer spillet bare parametere som er knyttet til et menyvalg.

## Vilkår for synkronisering [#which-parameters-sync]

Ved innlasting av avataren kaller spillet `AvatarAnimatorManager.CreateParameterDefinition` én gang for hver Animator-parameter. Avataren må ha Advanced Avatar Settings aktivert i `CVRAvatar` (`avatarUsesAdvancedSettings`). For å bli med i synkroniseringsoppsettet må parameteren få plass i bitbudsjettet og ha et gyldig navn som ikke begynner med `#`. Spillet utelater parametere av typen `Trigger`, [kjerneparametere](/avatars/animator-parameters/) og parametere som styres av en animasjonskurve.

Spillet regner med alle parametere i Animator-kontrolleren som oppfyller vilkårene, uansett om de er knyttet til AAS-menyen. Dermed tar også ubrukte parametere plass i bitbudsjettet. Hvis Advanced Avatar Settings er deaktivert, synkroniserer spillet ingen egendefinerte parametere.

## Bitbudsjett [#bit-budget]

Grensene for bitbudsjettet er definert i `AvatarDefinitions`.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertype | Plass i budsjettet |
| --- | --- |
| `Float` | 32 biter |
| `Int` | 32 biter |
| `Bool` | 8 biter for den første verdien i hver gruppe på åtte, `0` for de neste sju |
| `Trigger` | 0 biter, siden parameteren alltid er lokal |

Spillet går gjennom parameterne i den rekkefølgen de står i kontrolleren, én om gangen. Hvis en parameter ville ha brakt summen over 3200 biter, forblir den lokal. En parameter lenger ned som krever færre biter, kan likevel få plass, for eksempel en boolsk verdi som kan dele en byte med verdier som allerede ligger der. La det være litt ledig plass i budsjettet, siden spillet ikke varsler når det hopper over en parameter.

## Synkroniseringsoppsett [#sync-layout]

Når oppsettet er ferdig, sorterer spillet de synkroniserte parameterne slik at flyttall kommer først, så heltall og til slutt boolske verdier. Spillet gir hver parameter en synkroniseringsindeks og pakker standardverdiene i en AAS-pakke. Det beregner også en hashverdi ut fra parameternavnene og typene, slik at mottakerne kan kontrollere at de har satt opp synkroniseringen på samme måte for den samme avataren.

Hver gang en verdi skrives til en synkronisert parameter på klienten til spilleren som bruker avataren, oppdaterer klienten AAS-pakken og merker oppføringen som endret. Den sender enten hele AAS-pakken med oppsettets hashverdi eller en pakke med bare de endrede oppføringene, angitt med indeks. Mottakerklienten godtar en full AAS-pakke bare hvis oppsettets hashverdi og pakkens størrelse stemmer med dens eget synkroniseringsoppsett. Når pakken bare inneholder endringer, oppdaterer mottakerklienten én oppføring om gangen. Avatarkopiene hos andre spillere sender aldri endringer tilbake.

Hvis mottakerklienten må vente på den første posituren og innstillingene for en annen spillers avatar, lar den avataren være inaktiv og utsetter oppsettet. Kommer det en full AAS-pakke i mellomtiden, holder klienten den tilbake og kontrollerer den under oppsettet, før spillet melder at avataren er lastet inn. Klienten bruker verdiene bare hvis oppsettets hashverdi og pakkens størrelse stemmer. Klienten aktiverer avataren før oppsettet, slik at `Awake` og `OnEnable` på komponentene og skriptene fortsatt kjører før verdiene tas i bruk. Spillet sender også meldingen om innlasting hvis klienten avviser pakken. Før 2026.4.0 aktiverte mottakerklienten avataren og skjulte den igjen mens den ventet.

## Parameternavn for menyvalg i AAS [#aas-menu-entries-and-parameter-names]

Når spillet setter opp avataren, leser det alle oppføringer av typen `CVRAdvancedSettingsEntry`. For hver oppføring bruker det `machineName` til å finne ut hvilke Animator-parametere menyvalget skal styre.

| Type menyvalg | Navn på Animator-parametere |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Øvrige typer (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Hvis du kaller en fargevelger `HairColor`, må Animator-kontrolleren derfor ha flyttallsparameterne `HairColor-r`, `HairColor-g` og `HairColor-b`. Fargevelgeren skriver ingen verdi til en parameter som bare heter `HairColor`.

Spillet merker parametere som menyvalg viser til, med `IsAAS`. Det er dette merket som gjør at de kan lagres i profiler.

## Profiler [#profiles]

`GetAdditionalSettingsCurrent()` henter alle parametere der `CanSaveToProfile` er sann.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Spillet lagrer bare gyldige parametere som er knyttet til et AAS-menyvalg. Kjerneparametere og parametere som styres av animasjonskurver, er unntatt. Parametere som bare styres av skript, Animator-drivere eller OSC, kan fremdeles synkroniseres hvis de får plass i bitbudsjettet, men spillet lagrer dem aldri i profiler.

Når spillet laster inn en profil, kaller `ApplyAdvancedSettingsFileProfile(values)` metoden `SetParameter` for hver lagrede verdi og gir menyen beskjed med `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` setter avatarens standardverdier på samme måte. Spillet kaller bare denne metoden når det setter opp din egen avatar.

## Oppslag i avatarens synkroniseringsoppsett [#inspecting-an-avatar]

Hvis du utvikler et verktøy eller en mod, kan du lese to skrivebeskyttede verdier fra `AvatarAnimatorManager`.

| Egenskap | Betydning |
| --- | --- |
| `SyncedParameterCount` | Hvor mange parametere som inngår i synkroniseringsoppsettet. |
| `AasLayoutHash` | Hashverdien for synkroniseringsoppsettet. To klienter med samme avatar skal rapportere samme verdi. |

Spillet har fjernet tellerne per parametertype (`AASBitUsage`, `AASSyncedFloatCount` og lignende) og det felles endringsflagget som fantes i tidligere spillbuilds.
