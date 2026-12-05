---
title: "Skriv Lua-skript med AI-stöd"
description: "Håll Claude, Gemini, ChatGPT och lokala modeller till ChilloutVR:s Lua-API med en systemprompt, referenssidor och en checklista inför publicering."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Språkmodeller skriver vanlig Lua som standard. När de saknar kunskap om CVR:s API hittar de på anrop och tar till funktioner som `io.open`, `socket.http` eller `os.execute`. Lägg in reglerna nedan i systemprompten, ge modellen referenssidorna och stäm av varje anrop mot [Bindningskatalogen](/lua/api/bindings/) innan du publicerar.

## Systemprompt

Lägg in blocket där verktyget tar emot sin systemprompt, till exempel i ett projekt i Claude, en Gem i Gemini, anpassade instruktioner i ChatGPT eller på raden `SYSTEM` i en Modelfile för Ollama. Det räcker för att modellen ska undvika de flesta påhittade funktioner.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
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
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Sidor att ge modellen

Be modellen hämta sidorna eller klistra själv in dem i konversationen.

| Sida | Vad modellen får veta |
| --- | --- |
| `/lua/api/bindings/` och de länkade modulsidorna | Alla typer som Lua kan använda, ordnade efter vilken modul du laddar med `require()`. |
| `/lua/api/context-and-permissions/` | Åtkomstreglerna. Utan dem kan modellen skriva anrop som kastar undantag vid körtid. |
| `/lua/api/globals/` | De faktiska namnen på globala variabler och funktioner. |
| `/lua/api/events/` | Namnen på händelsefunktionerna och deras argument. |
| `/lua/api/storage/` | Hur du sparar data mellan sessioner, så att modellen slipper ta till `io.open`. |
| `/lua/security/` | Bra att klistra in om modellen försöker ”kryptera” ett hårdkodat lösenord. |
| `/lua/examples/` och `/lua/recipes/` | Konkreta exempel att utgå från. |

Om verktyget kan hämta webbsidor, som Claude med webbhämtning, Gemini med webbkällor eller ChatGPT med webbläsning, be det öppna adresserna. Då behöver modellen inte förlita sig på det den lärde sig under träningen.

## Inställningar för olika verktyg

| Verktyg | Så gör du |
| --- | --- |
| Claude | Lägg blocket i projektets instruktioner. Be Claude öppna referenssidorna innan den skriver kod och lägga till kommentarer bara där syftet med koden är svårt att förstå. |
| Gemini | Lägg blocket i en Gem. Gemini återgår snabbare till vanlig Lua, så upprepa reglerna i långa konversationer. |
| ChatGPT | Använd anpassade instruktioner eller ett projekt. Resonemangsmodeller fungerar bra om du först ber dem lista bindningarna de tänker använda. |
| Lokala modeller | Håll blocket i Modelfile kort och formulera reglerna som påståenden. Små modeller hittar ofta på API:er. Dela upp uppgiften så att modellen först gör en plan och sedan skriver koden. |

## Mall för en förfrågan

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

Be modellen att först lista sina moduler och händelser och vänta på ditt godkännande. Då kan du upptäcka de flesta påhittade API:er innan de hamnar i koden.

## Vanliga misstag

| Misstag | Vad som händer |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Inget av anropen laddar någon modul eftersom Lua saknar nätverksstöd. |
| `io.open`, `os.execute` | Funktionerna saknas. Använd `Storage` för att spara data och `UnityEngine.Time` eller `os.time()` för tidsvärden. |
| `pcall` / `error` | Biblioteket för felhantering laddas inte. Kontrollera värdena, till exempel med `IsValid`, innan du gör anropet. |
| `debug.*`, `load`, `loadstring` | Funktionerna saknas. |
| Globala namn med felaktiga gemener eller påhittade namn (`players`, `boundObjects`, `PublicBin`) | De faktiska namnen står i [Globala variabler och funktioner](/lua/api/globals/). |
| Korutiner som kör länge för att hålla reda på tid | Skriptet är händelsestyrt, så tidtagning i `Update()` passar bättre. |
| Ändra bundna typer vid körtid | Unity- och CVR-objekten är omslutna som userdata. Anrop till `setmetatable` på dem misslyckas. |

## Checklista inför publicering

1. Kontrollera att varje `require(...)` laddar en av de åtta tillgängliga modulerna.
2. Kontrollera att varje metodanrop finns i bindningsreferensen. Klistra in skriptet tillsammans med bindningssidan och be modellen markera allt den inte hittar där.
3. Kontrollera att bara deklarationer och händelsefunktioner ligger på skriptets översta nivå.
4. Kontrollera att skriptet är fritt från hårdkodade hemligheter (se [Säkerhet](/lua/security/)).
5. Skydda anrop som bara ägaren får göra med `IsWornByMe` eller `IsSpawnedByMe`.
6. Kontrollera att skriptet bara skriver till de lagringsnycklar du avser. Data i det privata lagringsutrymmet finns kvar mellan sessioner.

## När modellen kör fast

Ge modellen namnet på omslagsklassen. Bindningssidorna listar klasser som `_LUAINSTANCE_ScriptedCamera`. Det faktiska klassnamnet hjälper modellen att hitta rätt bättre än en beskrivning.

Fråga hur du kan kontrollera i spelet att skriptet fungerar, innan modellen skriver det. Prova en annan modell om det fortfarande kärvar. Modellerna har olika kunskapsluckor.

## Se även

[Kom igång](/lua/getting-started/), [API-referens](/lua/api/), [Kontext och behörigheter](/lua/api/context-and-permissions/) och [Säkerhetsråd](/lua/security/).
