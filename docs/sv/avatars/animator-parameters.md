---
title: "Animator-parametrar"
description: "Animator-parametrar som ChilloutVR läser eller skriver på avatarer, med de 25 kärnparametrarna, överföringen mellan spelare, prefixet # för lokala parametrar och åtkomst från skript."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Spelet styr de 25 kärnparametrar som listas i `AvatarDefinitions.CoreParameter` och skriver värdet till avatarens Animator när parametern är deklarerad med rätt namn och typ. Skript, OSC och AAS-menyn kan inte skriva till kärnparametrarna. Andra spelares klienter hämtar värdena ur bärarens rörelsepaket eller beräknar dem lokalt. Övriga parametrar synkroniseras via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kärnparametrar [#core-parameters]

De 25 kärnparametrarna är skrivskyddade för alla externa anrop (se [Skrivning till parametrar](/avatars/parameter-setters/)). Spelet uppdaterar dem självt via typade egenskaper i `AvatarAnimatorManager`.

| Namn | Typ | Värdets källa hos andra spelare | Betydelse |
| --- | --- | --- | --- |
| `MovementX` | `float` | rörelsepaket | Insignal för rörelse i sidled. För den lokala spelaren multiplicerar spelet insignalen med sprintmultiplikatorn och delar resultatet med världens sprintmultiplikator, så att värdet vid gång ligger under `1.0` och vid sprint når `1.0`. |
| `MovementY` | `float` | rörelsepaket | Insignal för rörelse framåt, skalad på samma sätt som rörelse i sidled. |
| `Grounded` | `bool` | rörelseflagga | Sant när spelaren har markkontakt, simmar, sitter eller har pausat. |
| `Crouching` | `bool` | rörelseflagga | Anger om spelaren är i hukläge. |
| `Prone` | `bool` | rörelseflagga | Anger om spelaren ligger ner. |
| `Flying` | `bool` | rörelseflagga | Sant vid flygning eller när spelaren använder styrningen för tyngdlöshet. |
| `Sitting` | `bool` | rörelseflagga | Sant så länge spelaren sitter på en sittplats. |
| `Swimming` | `bool` | rörelseflagga | Sant så länge kontrollern använder simanimationen. |
| `GestureLeft` | `float` | rörelsepaket | Gestvärde för vänster hand enligt [Handgester](/avatars/hand-gestures/). |
| `GestureRight` | `float` | rörelsepaket | Gestvärde för höger hand. |
| `GestureLeftIdx` | `int` | beräknas lokalt | Resultatet av `Mathf.RoundToInt(GestureLeft)` skrivs varje gång `GestureLeft` uppdateras. |
| `GestureRightIdx` | `int` | beräknas lokalt | Beräknas på motsvarande sätt för höger hand. |
| `Toggle` | `int` | rörelsepaket (byte) | Index för det valda växlingsläget, från `0` till `7`. |
| `Emote` | `int` | rörelsepaket (byte) | Vid `0` spelas ingen emote upp, medan `1` till `8` spelar upp motsvarande klipp på platserna `Emote1` till `Emote8`. På den lokala avataren återgår värdet till `0` efter 0,1 s. |
| `CancelEmote` | `bool` | rörelseflagga | Markeras när en emote ska avbrytas. För andra spelares avatarer sätts flaggan även när spelaren rör sig. |
| `AFK` | `bool` | rörelseflagga | Sant när AFK-detektering i VR är aktiverad och spelaren inte har headsetet på sig, eller när spelaren växlar till AFK-läget manuellt. |
| `IsLocal` | `bool` | beräknas lokalt | Har värdet `true` på den lokala avataren och `false` på varje kopia hos andra spelare. |
| `IsFriend` | `bool` | beräknas lokalt | Anger om den som ser avataren är vän med spelaren som bär den. Värdet är alltid `false` på den lokala avataren. |
| `DistanceTo` | `float` | beräknas lokalt | Avstånd i meter från den lokala spelaren till avataren, med värdet `0` på den lokala avataren. |
| `VisemeIdx` | `int` | beräknas lokalt | Index för det aktuella visemet, från `0` till `14`, enligt mottagarens egen läppsynk. |
| `VisemeLoudness` | `float` | beräknas lokalt | Visemets ljudstyrka. Vid läppsynk med visem används `1 - peak` när visemet är `0` (tystnad), så värdet behöver inverteras för en kurva som stiger när spelaren talar. I lägena för en enda blendshape respektive käkben används vikten direkt. |
| `VelocityX` | `float` | beräknas lokalt | Hastighet längs X-axeln i världskoordinater. För den lokala avataren används kontrollerns hastighet. För andra spelares avatarer används rotobjektets hastighet från nätverket. |
| `VelocityY` | `float` | beräknas lokalt | Hastighet längs den lodräta Y-axeln i världskoordinater. |
| `VelocityZ` | `float` | beräknas lokalt | Hastighet längs Z-axeln i världskoordinater. |
| `IsAnimatorEnabled` | `bool` | beräknas lokalt | Spelet sätter värdet till `true` när en annan spelares avatar läses in och till `false` så länge avataren döljs på grund av synfält, avstånd eller rang. Använd `true` som standardvärde eftersom spelet aldrig skriver till parametern på den lokala avataren. |

:::note[Kommer i public-nightly]
Sedan build 27075534 (2026-12-02) håller spelet en egen kopia av varje kärnvärde. Spelet skriver kopian till Animator när avataren konfigureras eller när ett ersättningsklipp för en sitt- eller dödsanimation har lagts in. För andra spelares avatarer sker det också när humanoidriggens avatarresurs byts ut eller när en dold avatar visas igen. Vid de tillfällena skriver spelet över kontrollerns standardvärden för kärnparametrarna. I spelets kopia är startvärdet för `IsAnimatorEnabled` satt till `true` och för `DistanceTo` till `-1`. Spelet sätter därför `IsAnimatorEnabled` till `true` när den lokala avataren konfigureras, så det rekommenderade standardvärdet i tabellen behövs inte längre.
:::

:::note[Kommer i public-nightly]
Sedan build 27075534 (2026-12-02) håller spelet reda på `GestureLeftIdx` och `GestureRightIdx` även när parametrarna saknas i kontrollern, så `Player.Core` rapporterar alltid båda värdena till Lua. För andra spelares avatarer beräknar mottagaren nu `CancelEmote` vid den ordinarie uppdateringen varje bildruta och använder därför inte längre bärarens flagga. Värdet blir `true` bara om en emote spelas upp, spelaren ger en insignal för rörelse och ingen dödsanimation från stridssystemet pågår. I övriga fall blir det `false`. Spelet sätter fortfarande värdet till `true` när en dold avatar från en annan spelare visas igen och när en dödsanimation börjar eller slutar. Värdet ligger då kvar tills den ordinarie uppdateringen körs igen.
:::

### Ändringar av kärnparametrarna [#what-changed]

`Swimming`, `AFK` och `IsAnimatorEnabled` ingår numera bland kärnparametrarna. I tidigare spelbuilds var `Swimming` och `AFK` skrivbara och gällde bara lokalt. Som kärnparametrar är de skrivskyddade och når andra spelare via rörelseflaggorna. `IsAnimatorEnabled` är en ny parameter.

## Kärnvärden på andra spelares klienter [#how-core-values-reach-other-players]

Bärarens rörelsepaket innehåller `MovementX`, `MovementY`, `GestureLeft` och `GestureRight` som flyttal, `Emote` och `Toggle` som en byte vardera samt `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` och `AFK` som flaggbitar. Varje mottagande klient skriver värdena till sin kopia av avataren i varje bildruta.

Övriga värden beräknas av varje mottagare utifrån det lokala tillståndet. Det gäller `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` och `IsAnimatorEnabled`.

Vid en dödsanimation från stridssystemet väntar mottagarna med att tillämpa `Grounded` och `Emote` från rörelsepaketet tills animationen är klar.

:::note[Kommer i public-nightly]
Sedan build 27075534 (2026-12-02) bortser mottagarna från den bit för `CancelEmote` som fortfarande skickas i bärarens rörelsepaket. Varje mottagare beräknar i stället `CancelEmote` utifrån om en emote spelas upp på avataren och om spelaren rör sig. Parametern hör därmed till de värden som beräknas lokalt.
:::

## Prefixet `#` för lokala parametrar [#local-only--prefix]

Spelet behandlar varje parameter med `#` först i namnet som lokal.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Varken lokala parametrar eller `Trigger`-parametrar synkroniseras, så de tar inga bitar ur AAS-budgeten. Använd prefixet `#` för menytillstånd, felsökningsreglage och andra värden som bara ska finnas på den egna klienten.

## Synkronisering av övriga parametrar via AAS [#everything-else-aas-sync]

Advanced Avatar Settings synkroniserar parametrar som varken är lokala, utlösarparametrar eller kärnparametrar och som inte styrs av en animationskurva. Det förutsätter att Advanced Avatar Settings är aktiverat i `CVRAvatar` (`avatarUsesAdvancedSettings`) och att parametern ryms inom budgeten på 3200 bitar. Villkoren beskrivs närmare i [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/).

## Åtkomst från skript [#scripting-view]

För Lua-skript finns en del av kärnvärdena i `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)). Dit hör `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` och `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` och `VelocityX/Y/Z` ingår inte i `Player.Core`. Om parametrarna är deklarerade på avataren kan de läsas därifrån med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.
