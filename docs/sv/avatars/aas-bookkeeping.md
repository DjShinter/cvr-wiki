---
title: "Synkronisering och profiler i AAS"
description: "Vilka av avatarens Animator-parametrar som synkroniseras via Advanced Avatar Settings, hur de ryms i budgeten på 3200 bitar, hur synklayouten fungerar, hur AAS-menyn formar parameternamnen och vad som sparas i profiler."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Med Advanced Avatar Settings (AAS) kan du synkronisera dina egna Animator-parametrar med andra spelare. Synkroniseringen kräver att Advanced Avatar Settings är aktiverat på avataren och har en gemensam budget på 3200 bitar. Varje synkroniserat flyttal eller heltal tar 32 bitar och varje grupp med upp till åtta booleska värden tar 8 bitar. Parametrar som inte ryms förblir lokala. Menyposter för färg och styrspak kräver parameternamn med suffix (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Bara parametrar som hör till en menypost sparas i profiler.

## Vilka parametrar synkroniseras?

När avataren laddas körs `AvatarAnimatorManager.CreateParameterDefinition` en gång per Animator-parameter. För att en parameter ska ingå i synklayouten måste avatarens `CVRAvatar` ha Advanced Avatar Settings aktiverat (`avatarUsesAdvancedSettings`). Namnet måste vara giltigt och får inte börja med `#`. Parametern får varken vara en `Trigger` eller en [kärnparameter](/avatars/animator-parameters/), och den får inte styras av en animationskurva. Den måste också rymmas inom budgeten.

Alla parametrar på kontrollern som uppfyller villkoren räknas, även sådana som saknar en post i AAS-menyn eller som du har slutat använda. När Advanced Avatar Settings är avstängt för avataren förblir samtliga egna parametrar lokala.

## Bitbudget

I `AvatarDefinitions` finns gränserna för bitbudgeten.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertyp | Kostnad |
| --- | --- |
| `Float` | 32 bitar |
| `Int` | 32 bitar |
| `Bool` | 8 bitar för den första parametern i varje grupp om åtta, `0` för de följande sju |
| `Trigger` | 0 (alltid lokal) |

Spelet går igenom parametrarna en i taget i den ordning de ligger i kontrollern. En parameter som skulle få summan att överstiga 3200 bitar hoppas över och förblir lokal. Parametrar längre ned kan fortfarande rymmas om de kostar mindre, till exempel om ett booleskt värde får plats i en redan påbörjad byte. Spelet varnar inte när en parameter hoppas över, så lämna lite marginal.

## Synklayout

När avataren har ställts in sorterar spelet de synkroniserade parametrarna med flyttal först, sedan heltal och sist booleska värden. Varje parameter får ett synkindex och standardvärdena packas i ett datablock. Spelet beräknar också ett hashvärde av layouten (parameternamn och typer), så att mottagarna kan kontrollera att de fått fram samma layout från samma avatar.

Varje gång bärarens klient skriver till en synkroniserad parameter uppdaterar den datablocket och markerar posten som ändrad. Klienten skickar antingen hela datablocket med layoutens hashvärde eller en deltauppdatering med bara de ändrade posterna, angivna med index. Mottagaren godtar hela datablocket endast om layoutens hashvärde och storlek stämmer överens med de egna. Deltauppdateringar tillämpas post för post. Kopior hos andra spelare skickar aldrig tillbaka ändringar.

:::note[Coming in public-nightly]
Sedan bygge 27128313 (2026-12-03) håller mottagaren en annan spelares avatar inaktiv och väntar med att ställa in den tills bärarens första pose och inställningar har kommit fram. Tidigare aktiverades avataren och doldes sedan igen under väntan. Om ett helt datablock kommer fram under tiden sparas det och kontrolleras när avataren ställs in, innan spelet meddelar att den har laddats. Datablocket tillämpas bara om layoutens hashvärde och storlek stämmer. Avataren aktiveras innan den ställs in, så `Awake` och `OnEnable` på dess komponenter och skript körs fortfarande innan värdena tillämpas. Meddelandet om att avataren har laddats skickas även om datablocket avvisas.
:::

## Menyposter i AAS och parameternamn

När avataren ställs in läser spelet varje `CVRAdvancedSettingsEntry` och använder postens `machineName` för att avgöra vilka Animator-parametrar den styr.

| Typ av menypost | Animator-parametrar |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Alla andra (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

En färgväljare som heter `HairColor` behöver alltså flyttalsparametrarna `HairColor-r`, `HairColor-g` och `HairColor-b` i kontrollern. Färgväljaren skriver inget till en enskild parameter som heter `HairColor`.

När en menypost anger parameterns namn markeras parametern som `IsAAS`. Den kan då sparas i en profil.

## Profiler

`GetAdditionalSettingsCurrent()` samlar in alla parametrar där `CanSaveToProfile` är sant.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

En parameter sparas bara om den är giltig, hör till en post i AAS-menyn, ligger utanför kärnparametrarna och inte styrs av en animationskurva. En parameter som du bara styr via skript, drivare eller OSC synkroniseras om den ryms inom budgeten, men sparas aldrig i en profil.

När en profil laddas anropar `ApplyAdvancedSettingsFileProfile(values)` metoden `SetParameter` för varje sparat värde och meddelar menyn med `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` tillämpar avatarens standardvärden på samma sätt.

## Inspektera en avatar

Om du skriver ett verktyg eller en mod kan du läsa två skrivskyddade värden från `AvatarAnimatorManager`.

| Egenskap | Betydelse |
| --- | --- |
| `SyncedParameterCount` | Antalet parametrar i synklayouten. |
| `AasLayoutHash` | Synklayoutens hashvärde. Två klienter med samma avatar ska rapportera samma värde. |

Tidigare spelbyggen hade separata räknare per typ (`AASBitUsage`, `AASSyncedFloatCount` och liknande) och en gemensam flagga för ändringar. De har tagits bort.
