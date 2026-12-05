---
title: "Synkronisering og profiler i AAS"
description: "Hvilke Animator-parametre på din avatar der synkroniseres via Advanced Avatar Settings, hvordan de bruger budgettet på 3200 bit, hvordan synkroniseringslayoutet fungerer, hvordan AAS-menuen danner parameternavne, og hvad profilerne gemmer."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Med Advanced Avatar Settings (AAS) kan du sende værdierne fra dine egne Animator-parametre til andre spillere. Du skal slå Advanced Avatar Settings til på avataren, før dine egne parametre kan synkroniseres. De deler et budget på 3200 bit, hvor hver synkroniseret float- eller int-parameter bruger 32 bit, og hver gruppe på op til otte bool-parametre bruger 8 bit. Parametre, der ikke er plads til, forbliver lokale. Farvevælgere og joysticks i menuen kræver suffikser på parameternavnene (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), og profiler gemmer kun parametre, der hører til et menupunkt.

## Hvilke parametre synkroniseres?

Når avataren indlæses, kører `AvatarAnimatorManager.CreateParameterDefinition` én gang pr. Animator-parameter. En parameter kommer kun med i synkroniseringslayoutet, hvis Advanced Avatar Settings er slået til på avatarens `CVRAvatar` (`avatarUsesAdvancedSettings`), navnet er gyldigt og ikke begynder med `#`, typen er en anden end `Trigger`, parameteren hverken er en [kerneparameter](/avatars/animator-parameters/) eller styres af en animationskurve, og der stadig er plads i budgettet.

AAS-menuen afgør ikke, om en parameter synkroniseres. Alle parametre på controlleren, der opfylder kravene, tæller med. Det gælder også parametre, du ikke længere bruger. Hvis du slår Advanced Avatar Settings fra på avataren, synkroniserer den ingen af dine egne parametre.

## Bitbudget

`AvatarDefinitions` angiver grænserne:

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertype | Forbrug |
| --- | --- |
| `Float` | 32 bit |
| `Int` | 32 bit |
| `Bool` | 8 bit for den første bool i hver gruppe på otte, `0` for de næste syv |
| `Trigger` | 0 (altid lokal) |

Spillet tjekker parametrene én ad gangen i den rækkefølge, de står i controlleren. Hvis en parameter ville bringe forbruget over 3200 bit, springer spillet den over, og den forbliver lokal. Parametre længere nede på listen kan stadig få plads, hvis de kræver færre bit. En bool kan for eksempel bruge en ledig bit i en byte, der allerede er taget i brug. Du får ingen advarsel, når en parameter springes over, så sørg for at have lidt plads til overs.

## Synkroniseringslayout

Når opsætningen er færdig, grupperer spillet de synkroniserede parametre efter type. Float-parametre kommer først, derefter int og til sidst bool. Spillet giver hver parameter et synkroniseringsindeks og pakker standardværdierne i en datapakke. Det beregner også en hashværdi ud fra navnene og typerne, så modtagerne kan tjekke, at de har dannet det samme layout ud fra avataren.

Hver gang spillet skriver til en synkroniseret parameter på avatarbrugerens klient, opdaterer spillet datapakken og markerer posten som ændret. Klienten sender enten hele datapakken med layoutets hashværdi eller en delopdatering med kun de ændrede poster, identificeret ved deres indeks. Modtageren accepterer kun en hel datapakke, hvis layoutets hashværdi og pakkens størrelse stemmer overens med modtagerens egne. Delopdateringer anvendes post for post. Kopier af avataren på andre klienter sender aldrig ændringer tilbage.

:::note[Coming in public-nightly]
Fra build 27128313 (2026-12-03) holder modtageren en anden spillers avatar inaktiv og venter med opsætningen, hvis spillerens første positur og indstillinger endnu ikke er kommet frem. Tidligere aktiverede spillet avataren og skjulte den igen. Hvis en hel datapakke ankommer undervejs, gemmer spillet den og tjekker den under opsætningen, før det melder avataren indlæst. Spillet bruger kun pakken, hvis layoutets hashværdi og pakkens størrelse stemmer overens. Spillet aktiverer avataren før opsætningen, så `Awake` og `OnEnable` på dens komponenter og scripts stadig kører, før værdierne anvendes. Spillet melder også avataren indlæst, hvis det afviste datapakken.
:::

## Menupunkter og parameternavne i AAS

Under opsætningen læser spillet hver `CVRAdvancedSettingsEntry` og bruger dens `machineName` til at registrere navnene på de Animator-parametre, menupunktet styrer.

| Menupunktets type | Animator-parametre |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Alle andre (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

En farvevælger, der hedder `HairColor`, kræver derfor float-parametrene `HairColor-r`, `HairColor-g` og `HairColor-b` på controlleren. Farvevælgeren skriver ingen værdier til en enkelt parameter med navnet `HairColor`.

Spillet markerer en parameter som `IsAAS`, når et menupunkt henviser til den. Den markering er et krav for at kunne gemme parameteren i en profil.

## Profiler

`GetAdditionalSettingsCurrent()` samler alle parametre, hvor `CanSaveToProfile` er sand:

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Profiler gemmer kun gyldige parametre, der hører til et menupunkt i AAS, hverken er kerneparametre eller styres af en animationskurve. En parameter, du kun styrer med scripts, drivere eller OSC, synkroniseres stadig, hvis den passer ind i budgettet. Den bliver aldrig gemt i en profil.

Når du indlæser en profil, kalder `ApplyAdvancedSettingsFileProfile(values)` metoden `SetParameter` for hver gemt værdi og giver menuen besked med `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` anvender avatarens standardværdier på samme måde.

## Undersøg en avatar

Hvis du skriver et værktøj eller et mod, kan du læse to skrivebeskyttede værdier fra `AvatarAnimatorManager`:

| Egenskab | Betydning |
| --- | --- |
| `SyncedParameterCount` | Antal parametre i synkroniseringslayoutet. |
| `AasLayoutHash` | Hashværdien for synkroniseringslayoutet. To klienter med samme avatar bør få samme værdi. |

I tidligere builds kunne du læse tællere for hver type (`AASBitUsage`, `AASSyncedFloatCount` og lignende) og ét fælles flag for ændringer. De er fjernet.
