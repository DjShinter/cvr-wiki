---
title: "AI-stöd för Lua-skript"
description: "En systemprompt, referenssidor och en checklista som hjälper Claude, Gemini, ChatGPT och lokala modeller att hålla sig till ChilloutVR:s Lua-API inför publicering."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Språkmodeller utgår från vanlig Lua, och när de inte känner till CVR:s API hittar de på egna anrop eller tar till funktioner som `io.open`, `socket.http` eller `os.execute`. Systemprompten nedan och referenssidorna hjälper modellen att hålla sig till spelets API. Inför publicering behöver varje anrop ändå stämmas av mot [bindningskatalogen](/lua/api/bindings/).

## Systemprompt [#system-prompt]

Textblocket hör hemma där verktygets systemprompt anges, exempelvis i projektinstruktionerna i Claude, i en Gem i Gemini, bland de anpassade instruktionerna i ChatGPT eller på raden `SYSTEM` i en Modelfile för Ollama. Det innehåller det minsta sammanhang som behövs för att förebygga de flesta påhittade funktioner.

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

## Referenssidor för modellen [#pages-to-give-the-model]

Modellen kan antingen få i uppgift att hämta sidorna eller få sidornas innehåll inklistrat i konversationen.

| Sida | Underlag för modellen |
| --- | --- |
| `/lua/api/bindings/` och de länkade modulsidorna | Alla typer som Lua kan använda, grupperade efter den modul som laddas med `require()`. |
| `/lua/api/context-and-permissions/` | Åtkomstregler som modellen behöver för att undvika anrop som kastar undantag vid körning. |
| `/lua/api/globals/` | Korrekta namn på globala variabler och funktioner. |
| `/lua/api/events/` | Vilka händelsefunktioner som finns och vilka argument de tar. |
| `/lua/api/storage/` | Stöd för lagring mellan körningar, så att modellen kan spara data utan `io.open`. |
| `/lua/security/` | Underlag att klistra in i konversationen om modellen försöker ”kryptera” ett hårdkodat lösenord. |
| `/lua/examples/` och `/lua/recipes/` | Färdiga exempel på återanvändbara lösningar. |

Om verktyget har stöd för webbhämtning i Claude, förankring i webbkällor i Gemini eller webbläsning i ChatGPT kan det få i uppgift att öppna adresserna och använda sidorna som underlag i stället för att förlita sig på träningsdata.

## Inställningar för olika verktyg [#tool-notes]

| Verktyg | Användning |
| --- | --- |
| Claude | Textblocket läggs i projektets instruktioner. Claude får sedan i uppgift att öppna referenssidorna innan koden skrivs och bara kommentera kod där syftet behöver förklaras. |
| Gemini | Textblocket läggs i en Gem. Eftersom Gemini snabbare återgår till vanlig Lua behöver reglerna upprepas i långa konversationer. |
| ChatGPT | Textblocket läggs bland de anpassade instruktionerna eller i ett projekt. Resonemangsmodeller fungerar bra när de först får lista vilka bindningar de tänker använda. |
| Lokala modeller | I en Modelfile bör textblocket vara kort och reglerna formuleras som påståenden. Små modeller tenderar att hitta på API:er, och det hjälper att dela upp uppgiften så att modellen först planerar och sedan skriver koden. |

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

De flesta påhittade API:er kan upptäckas innan de hamnar i koden om modellen först listar modulerna och händelserna och sedan inväntar ett godkännande.

## Vanliga misstag [#common-mistakes]

| Misstag | Följd eller lösning |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Eftersom Lua saknar nätverksstöd går ingen av modulerna att ladda. |
| `io.open`, `os.execute` | Funktionerna är inte tillgängliga. Data kan sparas med `Storage` och tidsvärden hämtas med `UnityEngine.Time` eller `os.time()`. |
| `pcall` / `error` | Eftersom biblioteket för felhantering inte laddas behöver värdena kontrolleras före anropet, till exempel med `IsValid`, i stället för att felen fångas upp i efterhand. |
| `debug.*`, `load`, `loadstring` | De här funktionerna är inte tillgängliga. |
| Globala namn med gemener där versaler krävs eller påhittade namn (`players`, `boundObjects`, `PublicBin`) | Korrekta namn finns under [Globala variabler och funktioner](/lua/api/globals/). |
| Långvariga korutiner för tidtagning | Eftersom skriptet är händelsestyrt passar det bättre att sköta tidtagningen i `Update()`. |
| Ändringar av typer med bindning vid körning | Unity- och CVR-objekt med omslag representeras som userdata i Lua, så försök att ändra deras metatabell med `setmetatable` misslyckas. |

## Checklista inför publicering [#checklist-before-you-ship]

1. Kontrollera att varje anrop till `require(...)` gäller en av de åtta moduler som går att ladda.
2. Stäm av varje metodanrop mot bindningsreferensen. Klistra in skriptet och bindningssidan i konversationen och be modellen markera alla anrop som den inte hittar i referensen.
3. Begränsa körningen på skriptets översta nivå till deklarationer och händelsefunktioner.
4. Se till att inga hemligheter är hårdkodade (se [Säkerhet](/lua/security/)).
5. Villkora alla anrop som bara ägaren får göra med `IsWornByMe` eller `IsSpawnedByMe`.
6. Kontrollera att skriptet bara skriver till de avsedda lagringsnycklarna, eftersom data i det privata lagringsutrymmet finns kvar mellan sessioner.

## Vad kan göras när modellen inte kommer vidare? [#when-the-model-is-stuck]

Bindningssidorna listar omslagsklasser som `_LUAINSTANCE_ScriptedCamera`. Modellen har lättare att hitta rätt om den får det exakta klassnamnet än om den bara får en beskrivning.

Innan modellen skriver skriptet kan den få beskriva hur det går att kontrollera i spelet att skriptet fungerar. Om det inte heller hjälper kan en annan modell fungera bättre, eftersom modellerna har olika kunskapsluckor.

## Vidare läsning [#see-also]

[Lua-konfiguration](/lua/getting-started/), [API-referens](/lua/api/), [Kontext och behörigheter](/lua/api/context-and-permissions/) och [Säkerhetsråd](/lua/security/).
