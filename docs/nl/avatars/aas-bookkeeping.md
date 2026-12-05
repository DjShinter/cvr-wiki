---
title: "Synchronisatie en opslag met AAS"
description: "Welke Animator-parameters via Advanced Avatar Settings synchroniseren, hoe ze het budget van 3200 bits gebruiken, hoe de synchronisatie-indeling werkt, welke parameternamen het AAS-menu verwacht en wat er in profielen wordt opgeslagen."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Via Advanced Avatar Settings (AAS) krijgen andere spelers de waarden van je eigen Animator-parameters. Die parameters synchroniseren alleen als Advanced Avatar Settings aanstaat op je avatar. Samen hebben ze een budget van 3200 bits. Een gesynchroniseerde float of int kost 32 bits en elke groep van maximaal acht bools kost 8 bits. Alles wat buiten het budget valt, blijft lokaal. Menu-items voor kleuren en joysticks hebben achtervoegsels nodig in hun parameternamen (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Alleen parameters die bij een menu-item horen, worden in profielen opgeslagen.

## Welke parameters synchroniseren

Bij het laden van de avatar draait `AvatarAnimatorManager.CreateParameterDefinition` één keer per Animator-parameter. Een parameter komt alleen in de synchronisatie-indeling als Advanced Avatar Settings aanstaat op de `CVRAvatar` (`avatarUsesAdvancedSettings`), de naam geldig is en niet met `#` begint, het type geen `Trigger` is en de parameter binnen het budget past. Ook mag het geen [kernparameter](/avatars/animator-parameters/) zijn en mag er geen animatiecurve aan gekoppeld zijn.

Elke parameter op de controller die aan die voorwaarden voldoet, telt mee. Ook ongebruikte parameters nemen dus ruimte in, ongeacht wat er in het AAS-menu staat. Staat Advanced Avatar Settings uit op je avatar, dan blijven al je eigen parameters lokaal.

## Bitbudget

In `AvatarDefinitions` staan de limieten.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertype | Kosten |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits voor de eerste bool van elke groep van acht, `0` voor de volgende zeven |
| `Trigger` | 0 (altijd lokaal) |

Het spel controleert de parameters één voor één in de volgorde van de controller. Zou het totaal door een parameter boven de 3200 komen, dan slaat het spel die over en blijft hij lokaal. Een volgende parameter die minder bits kost, kan nog wel passen, bijvoorbeeld een bool waarvoor al ruimte is in een byte. Je krijgt geen waarschuwing als het spel een parameter overslaat, dus houd wat ruimte over.

## Synchronisatie-indeling

Na de initialisatie sorteert het spel de te synchroniseren parameters op type. Eerst komen de floats, dan de ints en dan de bools. Elke parameter krijgt een synchronisatie-index en de standaardwaarden gaan samen in een payload. Het spel berekent ook een hash van de indeling op basis van de namen en typen. Zo kunnen ontvangende clients controleren of ze voor dezelfde avatar dezelfde indeling hebben opgebouwd.

Telkens als de client van de speler die de avatar draagt een gesynchroniseerde parameter schrijft, werkt die client de payload bij en markeert hij de parameter als gewijzigd. De client stuurt ofwel de volledige payload met de hash van de indeling, ofwel een delta met alleen de gewijzigde waarden en hun indexen. De ontvangende client accepteert een volledige payload alleen als de hash en de grootte overeenkomen met die van zijn eigen payload. Delta's verwerkt hij per parameter. Kopieën op andere clients sturen nooit wijzigingen terug.

:::note[Coming in public-nightly]
Sinds build 27128313 (2026-12-03) houdt de ontvangende client een avatar van een andere speler inactief en stelt hij de initialisatie uit zolang hij wacht op de eerste pose en instellingen van die speler. Voorheen activeerde het spel de avatar en verborg hem daarna weer. Komt er intussen een volledige payload binnen, dan bewaart de client die en controleert hem bij de initialisatie, voordat het spel meldt dat de avatar geladen is. De client past de payload alleen toe als de hash van de indeling en de grootte overeenkomen. De avatar wordt vóór de initialisatie geactiveerd, dus `Awake` en `OnEnable` op de componenten en scripts draaien nog steeds voordat het spel die waarden toepast. Ook als het spel de payload afwijst, meldt het dat de avatar geladen is.
:::

## AAS-menu-items en parameternamen

Bij de initialisatie leest het spel elke `CVRAdvancedSettingsEntry`. Aan de hand van de `machineName` legt het vast welke Animator-parameters het menu-item aanstuurt.

| Type menu-item | Animator-parameters |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Alle overige typen (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Voor een kleurkiezer met de naam `HairColor` heb je op de controller dus de floatparameters `HairColor-r`, `HairColor-g` en `HairColor-b` nodig. Een losse parameter met de naam `HairColor` krijgt geen waarde van de kleurkiezer.

Komt een parameternaam bij een menu-item voor, dan markeert het spel de parameter als `IsAAS`. Daardoor komt hij in aanmerking voor opslag in een profiel.

## Profielen

`GetAdditionalSettingsCurrent()` verzamelt alle parameters waarvoor `CanSaveToProfile` waar is.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Het spel slaat alleen geldige parameters bij een AAS-menu-item op, zolang het geen kernparameters zijn en er geen animatiecurve aan gekoppeld is. Een parameter die je alleen via scripts, drivers of OSC aanstuurt, synchroniseert nog steeds als hij in het budget past. In een profiel wordt hij nooit opgeslagen.

Bij het laden van een profiel roept `ApplyAdvancedSettingsFileProfile(values)` voor elke opgeslagen waarde `SetParameter` aan en geeft de wijziging met `SendAdvancedAvatarUpdate(name, value, markChange: false)` door aan het menu. `ApplyDefaultAASProfile()` past de standaardwaarden van de avatar op dezelfde manier toe.

## Een avatar inspecteren

Als je een tool of mod schrijft, kun je op `AvatarAnimatorManager` twee alleen-lezen eigenschappen opvragen.

| Eigenschap | Betekenis |
| --- | --- |
| `SyncedParameterCount` | Aantal parameters in de synchronisatie-indeling. |
| `AasLayoutHash` | Hash van de synchronisatie-indeling. Twee clients met dezelfde avatar horen dezelfde waarde te geven. |

In oudere builds kon je per type een teller opvragen (`AASBitUsage`, `AASSyncedFloatCount` en vergelijkbare tellers) en was er één vlag die aangaf of er iets gewijzigd was. Die zijn inmiddels vervallen.
