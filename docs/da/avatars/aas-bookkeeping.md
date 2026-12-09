---
title: "Synkronisering og profiler i AAS"
description: "Synkronisering af avatarens Animator-parametre med Advanced Avatar Settings, herunder budgettet på 3200 bit, synkroniseringslayoutet, parameternavne i AAS-menuen og reglerne for lagring i profiler."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

Spillet sender værdierne for avatarens egne Animator-parametre til andre spillere via Advanced Avatar Settings (AAS), når indstillingen er slået til på avataren. Parametrene deler et budget på 3200 bit, hvor hver synkroniseret float- eller int-parameter optager 32 bit, og hver gruppe på op til otte bool-parametre optager 8 bit. Hvis en parameter ikke kan rummes inden for budgettet, forbliver den lokal. Farvevælgere og joysticks i AAS-menuen kræver bestemte endelser på parameternavnene (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), og en profil gemmer kun parametre, der er knyttet til et menupunkt.

## Krav til synkronisering [#which-parameters-sync]

Når spillet indlæser avataren, kalder det `AvatarAnimatorManager.CreateParameterDefinition` for hver Animator-parameter. For at en parameter kan indgå i synkroniseringslayoutet, skal Advanced Avatar Settings være slået til på avatarens `CVRAvatar` (`avatarUsesAdvancedSettings`), og parameteren skal have et gyldigt navn, der ikke begynder med `#`. Desuden skal der være plads i budgettet, og parameteren må hverken være af typen `Trigger`, være en [kerneparameter](/avatars/animator-parameters/) eller være styret af en animationskurve.

Alle parametre på controlleren, der opfylder kravene, tæller med i budgettet, også dem, der ikke står i AAS-menuen, eller som du ikke længere bruger. Hvis Advanced Avatar Settings er slået fra på avataren, synkroniserer spillet ingen af avatarens egne parametre.

## Bitbudget [#bit-budget]

Grænserne er fastlagt i `AvatarDefinitions`.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertype | Forbrug i bit |
| --- | --- |
| `Float` | 32 bit |
| `Int` | 32 bit |
| `Bool` | Den første bool-parameter i hver gruppe på otte optager 8 bit, og de næste syv optager `0` ekstra bit. |
| `Trigger` | 0 bit, da parameteren altid er lokal. |

Spillet gennemgår parametrene enkeltvis i controllerens rækkefølge. Hvis en parameter ville bringe forbruget over 3200 bit, lader spillet den forblive lokal, men en senere parameter kan stadig komme med, hvis den kræver færre bit. En bool-parameter kan f.eks. bruge en ledig bit i en byte, der allerede er i brug. Spillet giver ingen advarsel, når det springer en parameter over, så afsæt lidt plads i budgettet.

## Synkroniseringslayout [#sync-layout]

Efter opsætningen sorterer spillet de synkroniserede parametre, så float-parametrene ligger først, fulgt af int- og til sidst bool-parametrene. Hver parameter får et synkroniseringsindeks, og spillet pakker deres standardværdier som nyttedata til AAS-synkronisering. Ud fra navnene og typerne beregner spillet en hashværdi for layoutet, så modtagerne kan kontrollere, at de har oprettet det samme layout for den samme avatar.

Hver gang spillet skriver til en synkroniseret parameter på klienten hos den spiller, der bruger avataren, opdaterer det nyttedataene og markerer den pågældende post som ændret. Klienten sender enten de fulde nyttedata sammen med layoutets hashværdi eller en delopdatering, der kun indeholder de ændrede poster med deres indeks. Modtageren accepterer kun de fulde nyttedata, hvis layoutets hashværdi og nyttedataenes størrelse stemmer med modtagerens egne værdier. Delopdateringer anvender den post for post. Kopier af avataren på andre klienter sender aldrig ændringer tilbage.

Den modtagende klient lader avataren forblive inaktiv og udskyder opsætningen, mens den venter på den anden spillers første positur og indstillinger. Modtager klienten de fulde nyttedata i ventetiden, gemmer den dem og kontrollerer dem under opsætningen, før spillet melder avataren indlæst. Klienten anvender kun nyttedataene, hvis hashværdien for layoutet og nyttedataenes størrelse stemmer med klientens egne værdier. Da spillet aktiverer avataren før opsætningen, kører `Awake` og `OnEnable` på avatarens komponenter og scripts stadig, inden de modtagne værdier anvendes. Spillet melder også avataren indlæst, hvis klienten har afvist nyttedataene. Før 2026.4.0 aktiverede klienten avataren og skjulte den igen i ventetiden.

## Menupunkter og parameternavne i AAS [#aas-menu-entries-and-parameter-names]

Under opsætningen læser spillet hver `CVRAdvancedSettingsEntry` og registrerer ud fra dens `machineName`, hvilke Animator-parametre menupunktet styrer.

| Type af menupunkt | Navne på Animator-parametre |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Øvrige typer (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

En farvevælger med navnet `HairColor` skal derfor have float-parametrene `HairColor-r`, `HairColor-g` og `HairColor-b` på controlleren, fordi den skriver en værdi til hver farvekanal. En enkelt parameter med navnet `HairColor` modtager ingen værdi fra farvevælgeren.

Spillet markerer en parameter som `IsAAS`, hvis et menupunkt henviser til den, så parameteren kan komme i betragtning til lagring i en profil.

## Profiler [#profiles]

`GetAdditionalSettingsCurrent()` samler alle parametre, hvor `CanSaveToProfile` har værdien sand.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

En profil gemmer kun gyldige parametre, der er knyttet til et menupunkt i AAS, og som hverken er kerneparametre eller styres af en animationskurve. Hvis du kun styrer en parameter via scripts, Animator-drivere eller OSC, kan spillet stadig synkronisere den, hvis der er plads i budgettet, men den gemmes aldrig i en profil.

Når en profil indlæses, bruger `ApplyAdvancedSettingsFileProfile(values)` metoden `SetParameter` til at indstille hver af de gemte værdier og opdaterer menuen med `SendAdvancedAvatarUpdate(name, value, markChange: false)`. Metoden `ApplyDefaultAASProfile()` gør det samme med avatarens standardværdier, og spillet kalder kun metoden under opsætningen af din egen avatar.

## Opslag i avatarens synkroniseringslayout [#inspecting-an-avatar]

Til brug i værktøjer og mods stiller `AvatarAnimatorManager` to skrivebeskyttede værdier til rådighed.

| Egenskab | Betydning |
| --- | --- |
| `SyncedParameterCount` | Det samlede antal parametre i synkroniseringslayoutet. |
| `AasLayoutHash` | Synkroniseringslayoutets hashværdi, som bør være ens på to klienter med samme avatar. |

Tidligere builds havde tællere pr. type (`AASBitUsage`, `AASSyncedFloatCount` og lignende) og et fælles ændringsflag, som nu er fjernet.
