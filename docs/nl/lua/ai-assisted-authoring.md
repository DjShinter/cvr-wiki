---
title: "Scripts schrijven met AI"
description: "Houd Claude, Gemini, ChatGPT of lokale modellen bij de bestaande Lua-API van ChilloutVR met een systeemprompt, naslagpagina's en een checklist voor publicatie."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Taalmodellen schrijven standaard gewoon Lua. Als ze de CVR-API niet kennen, verzinnen ze er een en grijpen ze al snel naar `io.open`, `socket.http` of `os.execute`. Neem daarom drie dingen op in je werkwijze. Plak het blok met beperkingen hieronder in de systeemprompt, verwijs het model naar de naslagpagina's en controleer vóór publicatie elke aanroep in het [bindingsoverzicht](/lua/api/bindings/).

## Systeemprompt

Zet het blok hieronder op de plek waar je tool de systeemprompt verwacht. Dat kan in de instructies van een Claude-project, in een Gem van Gemini, in de aangepaste instructies van ChatGPT of op de `SYSTEM`-regel van een Ollama Modelfile. Dit is de kortste instructie die de meeste verzonnen functies voorkomt.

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

## Naslagpagina's voor het model

Laat het model deze pagina's ophalen of plak de inhoud zelf in het gesprek.

| Pagina | Wat het model hier vindt |
| --- | --- |
| `/lua/api/bindings/` en de gelinkte modulepagina's | Alle typen die Lua kan gebruiken, per module die je met `require()` laadt. |
| `/lua/api/context-and-permissions/` | De toegangsregels. Zonder die regels schrijft het model aanroepen die tijdens het uitvoeren een uitzondering geven. |
| `/lua/api/globals/` | De namen van de beschikbare globale variabelen. |
| `/lua/api/events/` | De namen en argumenten van de gebeurtenisfuncties. |
| `/lua/api/storage/` | Hoe je gegevens tussen sessies bewaart, zodat het model niet naar `io.open` grijpt. |
| `/lua/security/` | Handig om mee te geven als het model een hardgecodeerd wachtwoord probeert te 'versleutelen'. |
| `/lua/examples/` en `/lua/recipes/` | Uitgewerkte voorbeelden van gangbare oplossingen. |

Als je tool webpagina's kan ophalen (Claude met webtoegang, Gemini met grounding of ChatGPT met webtoegang), laat hem dan deze URL's openen. Zo hoeft het model niet af te gaan op wat het tijdens de training heeft geleerd.

## Aanpak per tool

| Tool | Aanpak |
| --- | --- |
| Claude | Zet het blok in de projectinstructies. Vraag Claude vóór het schrijven de naslagpagina's te openen en alleen commentaar toe te voegen waar de reden voor de code niet vanzelf spreekt. |
| Gemini | Zet het blok in een Gem. Gemini valt sneller terug op standaard-Lua, dus herhaal de beperkingen in lange gesprekken. |
| ChatGPT | Gebruik aangepaste instructies of een project. Bij redeneermodellen helpt het om eerst te vragen welke bindings ze willen gebruiken. |
| Lokale modellen | Houd de instructies in het Modelfile kort en direct. Kleine modellen verzinnen sneller API's. Vraag daarom eerst om een plan en daarna om de code. |

## Sjabloon voor je verzoek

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

Laat het model eerst opsommen welke modules en gebeurtenissen het wil gebruiken en wachten op je bevestiging. Zo merk je de meeste verzonnen API's op voordat ze in de code terechtkomen.

## Veelgemaakte fouten

| Fout | Wat er gebeurt of wat je kunt doen |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Geen van deze modules laadt, want Lua heeft hier geen netwerkondersteuning. |
| `io.open`, `os.execute` | Niet beschikbaar. Gebruik `Storage` om gegevens te bewaren en `UnityEngine.Time` of `os.time()` voor tijd. |
| `pcall` / `error` | De bibliotheek voor foutafhandeling wordt niet geladen. Controleer waarden vóór een aanroep, bijvoorbeeld met `IsValid`. |
| `debug.*`, `load`, `loadstring` | Niet beschikbaar. |
| Globale namen in kleine letters of verzonnen namen (`players`, `boundObjects`, `PublicBin`) | De juiste namen staan onder [Globale variabelen](/lua/api/globals/). |
| Lange coroutines voor timing | Het script reageert op gebeurtenissen. Gebruik voor timing liever timers in `Update()`. |
| Gebonden typen tijdens het uitvoeren aanpassen | Unity- en CVR-objecten met een wrapper zijn userdata. Een aanroep van `setmetatable` op zo'n object mislukt. |

## Checklist voor publicatie

1. Elke aanroep van `require(...)` verwijst naar een van de acht modules die je kunt laden.
2. Elke methodeaanroep staat in het bindingsoverzicht. Geef het model het script en de pagina met bindings en laat het alles markeren wat het niet kan terugvinden.
3. Op het hoogste niveau staan alleen declaraties en gebeurtenisfuncties.
4. Er staan geen hardgecodeerde geheimen in het script (zie [Beveiliging](/lua/security/)).
5. Aanroepen die alleen de eigenaar mag doen, zijn afgeschermd met `IsWornByMe` of `IsSpawnedByMe`.
6. Het script schrijft alleen naar de opslagsleutels die je wilt gebruiken, want gegevens in de privéopslag blijven tussen sessies bewaard.

## Als het model vastloopt

Geef het model de naam van de wrapperklasse. Op de pagina's over bindings staan klassen zoals `_LUAINSTANCE_ScriptedCamera`. Met een concrete naam vindt het model sneller de juiste informatie dan met alleen een beschrijving.

Vraag het model vóór het schrijven hoe je in het spel kunt controleren of het script werkt. Helpt dat ook niet, probeer dan een ander model. Elk model loopt tegen andere dingen aan.

## Zie ook

[Aan de slag](/lua/getting-started/), de [API-naslag](/lua/api/), [Context en rechten](/lua/api/context-and-permissions/) en het [beveiligingsadvies](/lua/security/).
