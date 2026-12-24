---
title: "Synkronisering och profiler i AAS"
description: "Synkronisering av avatarens Animator-parametrar via Advanced Avatar Settings, med bitbudgeten på 3200 bitar, synklayouten, AAS-menyns regler för parameternamn och vilka värden som sparas i profiler."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

Advanced Avatar Settings (AAS) synkroniserar egna Animator-parametrar med andra spelare när funktionen är aktiverad på avataren. Parametrarna delar på en budget på 3200 bitar. Varje flyttal eller heltal tar 32 bitar och varje grupp om högst åtta booleska värden tar 8 bitar. Parametrar som hamnar utanför budgeten förblir lokala. Menyposter för färg och styrspak kräver suffix i parameternamnen (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), och profiler sparar bara parametrar som hör till en menypost.

## Villkor för synkronisering [#which-parameters-sync]

När avataren läses in körs `AvatarAnimatorManager.CreateParameterDefinition` en gång för varje Animator-parameter. För att en parameter ska ingå i synklayouten måste Advanced Avatar Settings vara aktiverat i avatarens `CVRAvatar` (`avatarUsesAdvancedSettings`), och parametern måste ha ett giltigt namn som inte börjar med `#`. En `Trigger`, en [kärnparameter](/avatars/animator-parameters/) eller en parameter som styrs av en animationskurva ingår aldrig. Dessutom måste parametern rymmas inom budgeten.

AAS-menyn påverkar inte vilka parametrar som synkroniseras. Alla parametrar i kontrollern som uppfyller villkoren tar plats i budgeten, även de som ligger kvar oanvända. När Advanced Avatar Settings är avstängt på avataren förblir alla egna parametrar lokala.

## Bitbudget [#bit-budget]

`AvatarDefinitions` anger den totala bitbudgeten och hur många bitar varje parametertyp tar.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertyp | Bitåtgång |
| --- | --- |
| `Float` | 32 bitar |
| `Int` | 32 bitar |
| `Bool` | 8 bitar för det första booleska värdet i varje grupp om åtta, `0` för vart och ett av de övriga sju |
| `Trigger` | 0 bitar (alltid lokal) |

Spelet prövar en parameter i taget i kontrollerns ordning. En parameter som skulle få summan att överstiga 3200 bitar förblir lokal, medan en senare parameter som tar färre bitar fortfarande kan få plats, till exempel ett booleskt värde i en byte som redan används. Lämna marginal i budgeten, eftersom spelet inte varnar när det hoppar över en parameter.

## Synklayout [#sync-layout]

När avataren har konfigurerats ordnar spelet de synkroniserade parametrarna efter typ, med flyttal först, därefter heltal och sist booleska värden. Spelet tilldelar varje parameter ett synkindex och packar standardvärdena i ett datablock för synkronisering. Det beräknar också ett hashvärde utifrån parameternamnen och typerna, så att mottagarna kan kontrollera att de har byggt samma synklayout för samma avatar.

Varje skrivning till en synkroniserad parameter på bärarens klient uppdaterar datablocket och markerar parameterns post som ändrad. Klienten skickar antingen hela datablocket med synklayoutens hashvärde eller en deltauppdatering som bara innehåller de ändrade posterna och deras index. Mottagaren godtar ett helt datablock bara om synklayoutens hashvärde och datablockets storlek stämmer med mottagarens egna värden, och tillämpar deltauppdateringar post för post. Andra spelares kopior av avataren skickar aldrig tillbaka ändringar.

Mottagaren låter en annan spelares avatar förbli inaktiv och väntar med att konfigurera den om bärarens första pose och inställningar ännu inte har kommit fram. Ett helt datablock som kommer fram under tiden hålls kvar och kontrolleras när avataren konfigureras, innan spelet meddelar att den är inläst. Värdena tillämpas bara om synklayoutens hashvärde och datablockets storlek stämmer. Eftersom avataren aktiveras före konfigurationen körs `Awake` och `OnEnable` fortfarande på dess komponenter och skript innan värdena tillämpas. Spelet meddelar att avataren är inläst även om datablocket avvisas. Före 2026.4.0 aktiverade mottagaren avataren och dolde den sedan igen under väntan.

## AAS-menyposter och parameternamn [#aas-menu-entries-and-parameter-names]

När avataren konfigureras läser spelet varje `CVRAdvancedSettingsEntry` och registrerar, utifrån postens `machineName`, namnen på de Animator-parametrar som menyposten styr.

| Typ av menypost | Animator-parametrar |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Övriga typer (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

För en färgväljare med namnet `HairColor` behövs därför flyttalsparametrarna `HairColor-r`, `HairColor-g` och `HairColor-b` i kontrollern. En ensam parameter med namnet `HairColor` får inget värde från färgväljaren.

En parameter som en menypost pekar ut markeras som `IsAAS`, en förutsättning för att värdet ska kunna sparas i en profil.

## Profiler [#profiles]

`GetAdditionalSettingsCurrent()` hämtar alla parametrar för vilka `CanSaveToProfile` är sant.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Bara giltiga parametrar som hör till en post i AAS-menyn kan sparas, och endast om de varken är kärnparametrar eller styrs av en animationskurva. En parameter som bara styrs via skript, Animator-drivare eller OSC synkroniseras om den ryms inom budgeten, men sparas aldrig i en profil.

När spelet läser in en profil anropar `ApplyAdvancedSettingsFileProfile(values)` metoden `SetParameter` för varje sparat värde och uppdaterar menyn via `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` tillämpar avatarens standardvärden på samma sätt och anropas bara när spelet konfigurerar den lokala spelarens egen avatar.

## Avläsning av synklayouten [#inspecting-an-avatar]

Verktyg och moddar kan läsa två skrivskyddade värden från `AvatarAnimatorManager`.

| Egenskap | Betydelse |
| --- | --- |
| `SyncedParameterCount` | Antal parametrar i synklayouten. |
| `AasLayoutHash` | Synklayoutens hashvärde, som ska vara detsamma på två klienter med samma avatar. |

I tidigare spelbuilds gick det att läsa separata räknare per typ (`AASBitUsage`, `AASSyncedFloatCount` och liknande) och en gemensam ändringsflagga. De värdena finns inte längre.
