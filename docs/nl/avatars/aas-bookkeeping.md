---
title: "Synchronisatie en opslag met AAS"
description: "De synchronisatie van Animator-parameters via Advanced Avatar Settings, met het budget van 3200 bits, de synchronisatie-indeling, parameternamen voor het AAS-menu en opslag in profielen."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Via Advanced Avatar Settings (AAS) ontvangen andere spelers de waarden van zelf toegevoegde Animator-parameters, mits AAS op de avatar is ingeschakeld. Voor die parameters geldt een gezamenlijk synchronisatiebudget van 3200 bits. Een gesynchroniseerde float of int kost 32 bits, terwijl een groep van maximaal acht bools samen 8 bits kost. Parameters die buiten het budget vallen, blijven lokaal. Menu-items voor kleuren en joysticks verwachten parameternamen met een achtervoegsel (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Alleen parameters die bij een menu-item horen, worden in profielen opgeslagen.

## Voorwaarden voor synchronisatie [#which-parameters-sync]

Bij het laden van de avatar roept het spel `AvatarAnimatorManager.CreateParameterDefinition` eenmaal aan voor elke Animator-parameter. Een parameter komt alleen in de synchronisatie-indeling als Advanced Avatar Settings op de `CVRAvatar` zijn ingeschakeld (`avatarUsesAdvancedSettings`). De naam moet geldig zijn en mag niet met `#` beginnen. Verder moet de parameter binnen het budget passen. Parameters van het type `Trigger`, [kernparameters](/avatars/animator-parameters/) en parameters die door een animatiecurve worden aangestuurd, blijven buiten de indeling.

Het AAS-menu speelt bij deze selectie geen rol. Elke parameter in de controller die aan de voorwaarden voldoet, telt mee, ook als die inmiddels ongebruikt is. Zonder Advanced Avatar Settings blijven alle zelf toegevoegde parameters lokaal.

## Synchronisatiebudget [#bit-budget]

`AvatarDefinitions` legt het totale budget en het verbruik per type vast.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertype | Verbruik |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits voor de eerste bool van elke groep van maximaal acht, `0` voor de volgende zeven |
| `Trigger` | 0 bits, altijd lokaal |

Het spel doorloopt de parameters in de volgorde waarin ze in de controller staan. Zodra een parameter het totaal boven 3200 bits zou brengen, slaat het spel die over en blijft de parameter lokaal. Een latere parameter die minder bits kost, kan alsnog passen, bijvoorbeeld een bool die nog in een deels gevulde byte past. Houd wat ruimte over, want als het spel een parameter overslaat, verschijnt er geen waarschuwing.

## Synchronisatie-indeling [#sync-layout]

Na de initialisatie zet het spel de parameters die het gaat synchroniseren op volgorde van type, eerst de floats, dan de ints en ten slotte de bools. Het kent elke parameter een synchronisatie-index toe en bundelt de standaardwaarden in een payload. Het spel berekent ook een hash van de namen en typen, zodat ontvangende clients kunnen nagaan of ze voor dezelfde avatar dezelfde indeling hebben opgebouwd.

Telkens wanneer de client van de speler die de avatar draagt een gesynchroniseerde parameter instelt, werkt die client de payload bij en markeert de bijbehorende waarde als gewijzigd. De client verzendt de volledige payload met de hash van de indeling of een delta met alleen de gewijzigde waarden en hun indexen. De ontvangende client accepteert een volledige payload alleen als de hash van de indeling en de omvang overeenkomen met die van de eigen payload. Een delta verwerkt de client per parameter. Kopieën van de avatar op andere clients sturen nooit wijzigingen terug.

:::note[Vooruitblik op public-nightly]
Sinds build 27128313 (2026-12-03) blijft de avatar van een andere speler inactief zolang de ontvangende client op de eerste pose en instellingen van die speler wacht. In die periode stelt de client ook de initialisatie uit. Voorheen werd de avatar geactiveerd en daarna weer verborgen. Een volledige payload die in de tussentijd binnenkomt, bewaart de client tot de initialisatie. Tijdens de initialisatie controleert de client de hash van de indeling en de omvang, nog voordat het spel meldt dat de avatar is geladen. Alleen als beide overeenkomen, past de client de waarden toe. Omdat het spel de avatar vóór de initialisatie activeert, worden `Awake` en `OnEnable` op de componenten en scripts nog steeds aangeroepen voordat het spel de waarden toepast. De melding dat de avatar is geladen volgt ook als de client de payload afwijst.
:::

## Parameternamen voor het AAS-menu [#aas-menu-entries-and-parameter-names]

Tijdens de initialisatie leest het spel elke `CVRAdvancedSettingsEntry` uit en bepaalt het aan de hand van de `machineName` welke Animator-parameters het menu-item aanstuurt.

| Type menu-item | Bijbehorende Animator-parameters |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Overige typen (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Een kleurkiezer met de naam `HairColor` verwacht dus drie floatparameters in de controller, namelijk `HairColor-r`, `HairColor-g` en `HairColor-b`. Een parameter die alleen `HairColor` heet, ontvangt geen waarde van de kleurkiezer.

Als een menu-item naar een parameter verwijst, markeert het spel die parameter als `IsAAS`. Daarmee komt de parameter in aanmerking voor opslag in een profiel.

## Profielopslag [#profiles]

`GetAdditionalSettingsCurrent()` verzamelt de parameters waarvoor `CanSaveToProfile` waar is.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Het spel slaat alleen geldige parameters op die bij een AAS-menu-item horen, mits het geen kernparameters zijn en ze niet door een animatiecurve worden aangestuurd. Een parameter die uitsluitend via scripts, Animator-drivers of OSC wordt ingesteld, kan binnen het budget wel worden gesynchroniseerd, maar wordt nooit in een profiel opgeslagen.

Bij het laden van een profiel roept `ApplyAdvancedSettingsFileProfile(values)` voor elke opgeslagen waarde `SetParameter` aan en brengt het met `SendAdvancedAvatarUpdate(name, value, markChange: false)` ook het menu op de hoogte. `ApplyDefaultAASProfile()` gebruikt dezelfde route om de standaardwaarden van de avatar toe te passen.

## Inspectie van de synchronisatie-indeling [#inspecting-an-avatar]

Voor hulpmiddelen en mods biedt `AvatarAnimatorManager` twee alleen-lezen eigenschappen.

| Eigenschap | Betekenis |
| --- | --- |
| `SyncedParameterCount` | Het aantal parameters in de synchronisatie-indeling. |
| `AasLayoutHash` | De hash van de synchronisatie-indeling, die op twee clients voor dezelfde avatar gelijk hoort te zijn. |

Oudere builds van het spel boden tellers per type (`AASBitUsage`, `AASSyncedFloatCount` en vergelijkbare tellers) en één vlag voor wijzigingen. Die zijn inmiddels vervallen.
