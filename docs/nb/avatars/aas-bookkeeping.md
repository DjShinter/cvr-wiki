---
title: "Synkronisering og profiler i AAS"
description: "Hvilke Animator-parametere som synkroniseres med Advanced Avatar Settings, hvordan de bruker bitbudsjettet på 3200 biter, hvordan synkroniseringsoppsettet fungerer, hvilke navn AAS-menyen bruker, og hva som lagres i profiler."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings (AAS) synkroniserer egendefinerte Animator-parametere med andre spillere når funksjonen er slått på for avataren. Parameterne deler et budsjett på 3200 biter. Hvert flyttall og hvert heltall koster 32 biter, og hver gruppe på inntil åtte boolske verdier koster 8 biter. Parametere som ikke får plass, forblir lokale. Menyvalg for farge og styrespak trenger parameternavn med suffiks (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), og bare parametere som tilhører et menyvalg, lagres i profiler.

## Hvilke parametere synkroniseres?

Når avataren lastes inn, kjøres `AvatarAnimatorManager.CreateParameterDefinition` én gang per Animator-parameter. En parameter blir med i synkroniseringsoppsettet bare hvis Advanced Avatar Settings er slått på i avatarens `CVRAvatar` (`avatarUsesAdvancedSettings`), navnet er gyldig og ikke begynner med `#`, og parameteren får plass i bitbudsjettet. `Trigger`, [kjerneparametere](/avatars/animator-parameters/) og parametere som styres av en animasjonskurve, holdes utenfor.

Alle parametere på kontrolleren som oppfyller kravene, teller med, uavhengig av AAS-menyen. Ubrukte parametere kan derfor fortsatt ta opp plass i bitbudsjettet. Når Advanced Avatar Settings er slått av for avataren, synkroniseres ingen egendefinerte parametere.

## Bitbudsjett

`AvatarDefinitions` angir grensene.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertype | Kostnad |
| --- | --- |
| `Float` | 32 biter |
| `Int` | 32 biter |
| `Bool` | 8 biter for den første boolske verdien i hver gruppe på åtte, `0` for de neste sju |
| `Trigger` | 0 (alltid lokal) |

Spillet sjekker parameterne én for én i den rekkefølgen de står i kontrolleren. Hvis en parameter ville fått summen til å gå over 3200 biter, hopper spillet over den og lar den forbli lokal. En billigere parameter lenger ned kan fremdeles få plass, for eksempel en boolsk verdi som kan bruke en byte som allerede er tatt i bruk. Du får ikke noe varsel når spillet hopper over en parameter, så la det være litt plass igjen.

## Synkroniseringsoppsett

Når oppsettet er ferdig, sorterer spillet de synkroniserte parameterne med flyttall først, deretter heltall og til slutt boolske verdier. Hver parameter får en synkroniseringsindeks, og spillet legger standardverdiene i en AAS-pakke. Det beregner også en hash av oppsettet (navn og typer) slik at mottakerne kan sjekke at de har bygd samme oppsett fra samme avatar.

Hver gang en synkronisert parameter endres på klienten til spilleren som bruker avataren, oppdateres AAS-pakken og oppføringen merkes som endret. Klienten sender enten hele AAS-pakken med oppsettets hash eller en pakke med bare de endrede oppføringene, angitt med indeks. Mottakeren godtar bare hele AAS-pakken hvis oppsettets hash og pakkestørrelsen stemmer med mottakerens eget oppsett. Endringer i en endringspakke brukes én oppføring om gangen. Kopier hos andre spillere sender aldri endringer tilbake.

:::note[Coming in public-nightly]
Fra og med bygg 27128313 (2026-12-03) lar mottakerklienten avataren være inaktiv og venter med oppsettet hvis den først må motta de første dataene om positur og innstillinger fra spilleren som bruker avataren. Tidligere ble avataren aktivert og deretter skjult igjen. Kommer en full AAS-pakke i mellomtiden, holder klienten den tilbake og sjekker den under oppsettet, før spillet melder at avataren er lastet inn. Verdiene brukes bare hvis oppsettets hash og størrelsen stemmer. Avataren aktiveres før oppsettet, så `Awake` og `OnEnable` på komponentene og skriptene kjører fortsatt før disse verdiene brukes. Meldingen om at avataren er lastet inn, sendes også hvis AAS-pakken blir avvist.
:::

## Menyvalg i AAS og parameternavn

Under oppsettet leser spillet hver `CVRAdvancedSettingsEntry` og bruker `machineName` til å finne navnene på Animator-parameterne oppføringen styrer.

| Type menyvalg | Animator-parametere |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Alle andre (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

En fargevelger som heter `HairColor`, trenger derfor flyttallsparameterne `HairColor-r`, `HairColor-g` og `HairColor-b` på kontrolleren. En parameter som bare heter `HairColor`, får ingen verdi fra fargevelgeren.

Når et menyvalg bruker en parameter, merkes parameteren med `IsAAS` slik at den kan lagres i profiler.

## Profiler

`GetAdditionalSettingsCurrent()` samler alle parametere der `CanSaveToProfile` er sann.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Bare gyldige parametere som hører til et AAS-menyvalg, lagres. Kjerneparametere og parametere som styres av animasjonskurver, er unntatt. En parameter du bare styrer med skript, drivere eller OSC, synkroniseres hvis den får plass i bitbudsjettet, men den lagres aldri i profilen.

For å laste inn en profil kaller `ApplyAdvancedSettingsFileProfile(values)` `SetParameter` for hver lagrede verdi og oppdaterer menyen med `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` bruker avatarens standardverdier på samme måte.

## Undersøk en avatar

Hvis du skriver et verktøy eller en mod, har `AvatarAnimatorManager` to skrivebeskyttede verdier.

| Egenskap | Betydning |
| --- | --- |
| `SyncedParameterCount` | Antall parametere i synkroniseringsoppsettet. |
| `AasLayoutHash` | Hash for synkroniseringsoppsettet. To klienter med samme avatar skal rapportere samme verdi. |

Tidligere spillbygg hadde tellere for hver type (`AASBitUsage`, `AASSyncedFloatCount` og lignende) og ett felles endringsflagg. Disse er fjernet.
