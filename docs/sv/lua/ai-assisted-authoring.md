---
title: "AI-stöd för Lua-skript"
description: "En systemprompt, referenssidor att ge modellen och en checklista inför publicering som hjälper Claude, Gemini, ChatGPT och lokala modeller att hålla sig till ChilloutVR:s faktiska Lua-API."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Språkmodeller skriver som standard vanlig Lua. När de saknar kunskap om CVR:s API hittar de på ett eget och tar till funktioner som `io.open`, `socket.http` eller `os.execute`. Tre vanor hjälper modellen att hålla sig till spelets API. Klistra in reglerna nedan i systemprompten, låt modellen använda referenssidorna och stäm av varje anrop mot [bindningskatalogen](/lua/api/bindings/) inför publicering.

## Systemprompt [#system-prompt]

Textblocket nedan läggs där verktyget tar emot systemprompten, exempelvis i ett projekt i Claude, en Gem i Gemini, anpassade instruktioner i ChatGPT eller på raden `SYSTEM` i en Modelfile för Ollama. Det ger precis det sammanhang som behövs för att undvika de flesta påhittade funktioner.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Referenssidor för modellen [#pages-to-give-the-model]

Modellen kan få i uppgift att hämta följande sidor, eller så kan innehållet klistras in direkt i konversationen.

| Sida | Underlag för modellen |
| --- | --- |
| `/lua/api/bindings/` och de länkade modulsidorna | Alla typer som Lua har tillgång till, grupperade efter modul som laddas med `require()`, med vanliga medlemmar för varje typ. |
| `/lua/api/context-and-permissions/` | Vad ett skript får ändra och vem som kör det. Utan denna information skriver modellen anrop som misslyckas vid körning och stoppar skriptet. |
| `/lua/api/globals/` | Namnen på de globala variabler och funktioner som faktiskt finns. |
| `/lua/api/events/` | Händelsefunktionernas namn och argument. |
| `/lua/api/storage/` | Stöd för lagring mellan körningar så att modellen inte tar till `io.open`. |
| `/lua/security/` | Lämpligt underlag att klistra in om modellen försöker ”kryptera” ett hårdkodat lösenord. |
| `/lua/examples/` och `/lua/recipes/` | Praktiska exempel på fungerande lösningar. |

Om verktyget har stöd för webbsökning eller webbhämtning (Claude med webbhämtning, Gemini med förankring i webbkällor eller ChatGPT med webbläsning) kan modellen få i uppgift att öppna dessa adresser och använda sidorna i stället för att förlita sig på sina träningsdata.

## Inställningar för olika verktyg [#tool-notes]

| Verktyg | Användning |
| --- | --- |
| Claude | Lägg textblocket i instruktionerna för ett projekt. Be modellen öppna referenssidorna innan den skriver kod och bara lägga till kommentarer där skälet till koden behöver förklaras. |
| Gemini | Lägg textblocket i en Gem. Gemini återgår snabbare till vanlig Lua, så upprepa reglerna i långa konversationer. |
| ChatGPT | Använd anpassade instruktioner eller ett projekt. Resonemangsmodeller fungerar bra om de först får lista vilka bindningar de tänker använda. |
| Lokala modeller | Håll textblocket i Modelfile kort och formulera reglerna som påståenden. Små modeller tenderar att hitta på API:er. Det hjälper att dela upp uppgiften i två omgångar där modellen först planerar och sedan skriver koden. |

## Mall för skriptuppdrag [#request-template]

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Om modellen först listar moduler och händelser och inväntar en bekräftelse kan de flesta påhittade API:er upptäckas innan de hamnar i koden.

## Vanliga misstag [#common-mistakes]

| Misstag | Följd eller lösning |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ingen av modulerna går att ladda eftersom Lua saknar nätverksstöd. |
| `io.open`, `os.execute` | Finns inte. Använd `Storage` för lagring mellan körningar och `UnityEngine.Time` eller `os.time()` för tidsvärden. |
| `pcall` / `xpcall` | Finns inte. `error` och `assert` finns, men felen går inte att fånga upp och stoppar därför skriptet. Kontrollera värdena före anrop, exempelvis med `IsValid`. |
| `debug.*`, `load`, `loadstring` | Funktionerna är inte tillgängliga. |
| Globala namn med gemener i stället för versaler eller namn som inte finns (`players`, `boundObjects`, `PublicBin`) | De riktiga namnen finns under [Globala variabler och funktioner](/lua/api/globals/). |
| Långa loopar eller korutiner för tidtagning | Varje händelseanrop har en tidsgräns på en sekund. Överskrids gränsen stoppas skriptet. Räkna i stället tiden i `Update()` med `UnityEngine.Time.deltaTime`. |
| Ändringar av Unity-objekt eller spelobjekt med monkey patching | Objekten är userdata, och `setmetatable` fungerar bara på tabeller. |

## Checklista inför publicering [#checklist-before-you-ship]

1. Kontrollera att varje `require(...)` gäller en av de åtta moduler som går att ladda.
2. Kontrollera att varje typ som skriptet använder finns på bindningssidorna och att alla medlemmar som saknas i referensen har provats i spelet. Sidorna listar de vanligaste medlemmarna. Ett anrop till en medlem som inte finns ger ett fel som visas i Lua-konsolen.
3. Begränsa körningen på skriptets översta nivå till deklarationer och händelsefunktioner, och definiera alla händelsefunktioner där som globala funktioner.
4. Se till att inga hemligheter är hårdkodade (se [Säkerhet](/lua/security/)).
5. Villkora anrop som bara får göras av ägaren med `IsWornByMe` eller `IsSpawnedByMe`.
6. Kontrollera att skriptet bara skriver till avsedda lagringsnycklar, eftersom data i det privata lagringsutrymmet finns kvar mellan sessioner.

## När modellen inte kommer vidare [#when-the-model-is-stuck]

Ge modellen exakta typ- och medlemsnamn från bindningssidorna, exempelvis `UnityEngine.Camera` med `fieldOfView` eller `Player.TeleportPlayerTo` med dess argumentlista. Ett verkligt namn ger modellen betydligt bättre vägledning än en beskrivning.

Be modellen beskriva hur skriptets funktion kan kontrolleras i spelet innan den skriver det. Om inte heller det hjälper kan en annan modell prövas, eftersom olika modeller har olika kunskapsluckor.

## Vidare läsning [#see-also]

[Lua-konfiguration](/lua/getting-started/), [API-referens](/lua/api/), [Kontext och behörigheter](/lua/api/context-and-permissions/) och [Säkerhetsråd](/lua/security/).
