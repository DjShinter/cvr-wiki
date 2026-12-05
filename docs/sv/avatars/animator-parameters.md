---
title: "Animator-parametrar"
description: "Alla Animator-parametrar som ChilloutVR läser eller skriver på en avatar, från de 25 kärnparametrarna och hur de når andra spelare till prefixet # för lokala parametrar och åtkomst från skript."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Spelet styr 25 parametrar i avatarens Animator. De finns i `AvatarDefinitions.CoreParameter`. Om du deklarerar en av dem med rätt namn och typ skriver spelet värdet åt dig. Parametrarna är skrivskyddade för skript, OSC och AAS-menyn. Hos andra spelare kommer värdena antingen från ditt rörelsepaket eller beräknas lokalt. Övriga parametrar synkroniseras via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kärnparametrar

Alla 25 kärnparametrar är skrivskyddade för externa anrop som försöker ändra dem (se [Skrivning till parametrar](/avatars/parameter-setters/)). Spelet skriver till dem via typade egenskaper i `AvatarAnimatorManager`.

| Namn | Typ | Så når värdet andra spelare | Anmärkningar |
| --- | --- | --- | --- |
| `MovementX` | `float` | rörelsepaket | Insignal för rörelse i sidled. För den lokala spelaren multipliceras insignalen med sprintmultiplikatorn och delas sedan med världens sprintmultiplikator. Gång hamnar därmed under `1.0` och sprint når `1.0`. |
| `MovementY` | `float` | rörelsepaket | Insignal för rörelse framåt, med samma skalning. |
| `Grounded` | `bool` | rörelseflagga | Sant när spelaren är på marken, simmar, sitter eller har pausat. |
| `Crouching` | `bool` | rörelseflagga | Om spelaren hukar sig. |
| `Prone` | `bool` | rörelseflagga | Om spelaren ligger ner. |
| `Flying` | `bool` | rörelseflagga | Sant när spelaren flyger eller använder styrning i tyngdlöshet. |
| `Sitting` | `bool` | rörelseflagga | Sant när spelaren sitter på en sittplats. |
| `Swimming` | `bool` | rörelseflagga | Sant när kontrollern använder simanimationen. |
| `GestureLeft` | `float` | rörelsepaket | Vänster handgest. Se [Handgester](/avatars/hand-gestures/). |
| `GestureRight` | `float` | rörelsepaket | Höger handgest. |
| `GestureLeftIdx` | `int` | beräknas lokalt | `Mathf.RoundToInt(GestureLeft)`. Skrivs varje gång `GestureLeft` skrivs. |
| `GestureRightIdx` | `int` | beräknas lokalt | Samma beräkning för höger hand. |
| `Toggle` | `int` | rörelsepaket (byte) | Valt växlingsläge, `0` till `7`. |
| `Emote` | `int` | rörelsepaket (byte) | `0` betyder ingen emote. `1` till `8` spelar upp `Emote1` till `Emote8`. För den lokala spelaren återgår värdet till `0` efter 0,1 s. |
| `CancelEmote` | `bool` | rörelseflagga | Sätts när en emote ska avbrytas. På andra spelares avatarer sätts den också varje gång spelaren rör sig. |
| `AFK` | `bool` | rörelseflagga | Sant när VR:s AFK-detektering är på och spelaren har tagit av sig headsetet, eller när AFK-läget aktiveras manuellt. |
| `IsLocal` | `bool` | beräknas lokalt | `true` på den lokala avataren och `false` på alla kopior hos andra spelare. |
| `IsFriend` | `bool` | beräknas lokalt | Om spelaren som ser avataren är vän med den som bär den. Alltid `false` på den lokala avataren. |
| `DistanceTo` | `float` | beräknas lokalt | Avståndet från den lokala spelaren till avataren i meter. `0` på den lokala avataren. |
| `VisemeIdx` | `int` | beräknas lokalt | Aktuellt visem, `0` till `14`, från mottagarens egen läppsynk. |
| `VisemeLoudness` | `float` | beräknas lokalt | Visemets ljudstyrka. Vid läppsynk med visem är värdet `1 - peak` när visemet är `0` (tystnad). Invertera värdet om du vill ha en kurva som stiger när spelaren talar. Med en enda blendshape eller ett käkben används vikten direkt. |
| `VelocityX` | `float` | beräknas lokalt | Hastighet längs X-axeln i världens koordinater. Den lokala avataren använder kontrollerns hastighet och andra spelares avatarer använder rotens hastighet från nätverket. |
| `VelocityY` | `float` | beräknas lokalt | Hastighet längs Y-axeln (lodrätt) i världens koordinater. |
| `VelocityZ` | `float` | beräknas lokalt | Hastighet längs Z-axeln i världens koordinater. |
| `IsAnimatorEnabled` | `bool` | beräknas lokalt | Sätts till `true` när en annan spelares avatar laddas och till `false` när spelet väljer att inte visa den (utanför synfältet, på grund av avstånd eller på grund av rang). Ge parametern standardvärdet `true`, eftersom spelet aldrig skriver till den på den lokala avataren. |

:::note[Coming in public-nightly]
Sedan bygge 27075534 (2026-12-02) håller spelet en egen kopia av varje kärnvärde och skriver det till Animator när avataren ställs in, när ett klipp har ersatts (sitt- eller dödsanimation), när humanoidavataren på en annan spelares avatar byts ut och när en dold avatar från en annan spelare blir synlig igen. Vid de tillfällena skrivs kontrollerns standardvärden för kärnparametrar över. Kopian börjar med `IsAnimatorEnabled` satt till `true` och `DistanceTo` till `-1`. Den lokala avataren får därför `IsAnimatorEnabled` satt till `true` när den ställs in och behöver inte längre förlita sig på standardvärdet som tabellen rekommenderar.
:::

:::note[Coming in public-nightly]
Sedan bygge 27075534 (2026-12-02) håller spelet reda på `GestureLeftIdx` och `GestureRightIdx` även om kontrollern inte deklarerar parametrarna. Därför rapporterar `Player.Core` i Lua dem alltid. Vid den vanliga uppdateringen varje bildruta beräknas `CancelEmote` för andra spelares avatarer lokalt. Värdet blir `true` bara medan en emote spelas upp och spelaren ger en rörelsesignal, förutsatt att ingen dödsanimation från strid spelas upp. Annars blir det `false`. Tidigare användes bärarens flagga. Spelet tvingar fortfarande värdet till `true` när en annan spelares dolda avatar visas igen, samt i början och slutet av en dödsanimation. Det värdet gäller tills den vanliga uppdateringen körs igen.
:::

### Vad har ändrats?

`Swimming`, `AFK` och `IsAnimatorEnabled` ingår nu bland kärnparametrarna. I tidigare spelbyggen var `Swimming` och `AFK` lokala och gick att skriva till. Nu är de skrivskyddade och når andra spelare via rörelseflaggorna. `IsAnimatorEnabled` är ny.

## Så når kärnvärdena andra spelare

Ditt rörelsepaket innehåller `MovementX`, `MovementY`, `GestureLeft` och `GestureRight` som flyttal, `Emote` och `Toggle` som byte, och `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` och `AFK` som flaggbitar. Varje annan spelares klient skriver värdena till sin kopia av din avatar varje bildruta.

Varje mottagare beräknar själv resten utifrån sitt eget tillstånd. Det gäller `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` och `IsAnimatorEnabled`.

Under en dödsanimation från strid väntar andra spelares klienter med att tillämpa `Grounded` och `Emote` från paketet tills animationen är klar.

:::note[Coming in public-nightly]
Sedan bygge 27075534 (2026-12-02) skickas biten för `CancelEmote` fortfarande i ditt rörelsepaket, men mottagarna tillämpar den inte längre. Varje mottagare beräknar själv `CancelEmote` utifrån om din emote spelas upp och om du rör dig. Parametern hör alltså till de lokalt beräknade värdena ovan.
:::

## Prefixet `#` för lokala parametrar

En parameter vars namn börjar med `#` är lokal.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokala parametrar och `Trigger`-parametrar synkroniseras aldrig och tar inget av AAS-budgeten. Låt namnet börja med `#` för menytillstånd, felsökningsreglage och annat som ska stanna på din klient.

## Synkronisering av övriga parametrar via AAS

En parameter synkroniseras via Advanced Avatar Settings om den varken är lokal, en trigger eller en kärnparameter och inte styrs av en animationskurva. Advanced Avatar Settings måste vara aktiverat på `CVRAvatar` (`avatarUsesAdvancedSettings`) och parametern måste rymmas inom budgeten på 3200 bitar. Se [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/) för detaljer.

## Åtkomst från skript

Lua-skript kan läsa vissa av värdena via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)). Det gäller `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` och `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` och `VelocityX/Y/Z` saknas i `Player.Core`. Om avataren deklarerar dem kan du läsa dem från avataren med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.
