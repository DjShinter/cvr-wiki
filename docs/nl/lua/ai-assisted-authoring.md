---
title: "Scriptontwikkeling met AI"
description: "Een systeemprompt, naslagpagina's en een publicatiechecklist voor Lua-scripts die Claude, Gemini, ChatGPT of lokale modellen schrijven met de bestaande API van ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Zonder nadere instructies schrijven taalmodellen standaard-Lua. Als een model de CVR-API niet kent, verzint het zelf een API en grijpt het naar namen als `io.open`, `socket.http` en `os.execute`. Neem de onderstaande beperkingen op in de systeemprompt, geef het model de naslagpagina's en controleer vóór publicatie elke aanroep aan de hand van het [bindingsoverzicht](/lua/api/bindings/).

## Systeemprompt [#system-prompt]

Neem het onderstaande blok op in de systeemprompt van het hulpmiddel, bijvoorbeeld in de instructies van een Claude-project, in een Gemini Gem, in de aangepaste instructies van ChatGPT of op de `SYSTEM`-regel van een Ollama Modelfile. Het blok geeft het model net genoeg context om de meeste verzonnen functies te voorkomen.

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

## Naslagpagina's voor het model [#pages-to-give-the-model]

Laat het model de volgende pagina's ophalen of plak de inhoud in het gesprek.

| Pagina | Naslag voor het model |
| --- | --- |
| `/lua/api/bindings/` en de bijbehorende modulepagina's | Alle typen die in Lua beschikbaar zijn, per module die met `require()` kan worden geladen. |
| `/lua/api/context-and-permissions/` | Het toegangsmodel. Zonder die informatie schrijft het model aanroepen die bij uitvoering een uitzondering opleveren. |
| `/lua/api/globals/` | De exacte namen van de globale variabelen. |
| `/lua/api/events/` | Per gebeurtenis de functienaam en de bijbehorende argumenten. |
| `/lua/api/storage/` | De API voor opslag tussen sessies, zodat het model daarvoor geen `io.open` gebruikt. |
| `/lua/security/` | Voeg deze pagina toe als het model een hardgecodeerd wachtwoord probeert te ‘versleutelen’. |
| `/lua/examples/` en `/lua/recipes/` | Gangbare oplossingen, uitgewerkt in voorbeelden. |

Laat het model deze URL's openen zodra het hulpmiddel webpagina's kan ophalen, zoals Claude of ChatGPT met webtoegang en Gemini met grounding. Zo baseert het model zich op de naslagpagina's in plaats van op zijn trainingsgegevens.

## Aanpak per hulpmiddel [#tool-notes]

| Hulpmiddel | Aanpak |
| --- | --- |
| Claude | Neem het blok op in de projectinstructies. Vraag Claude de naslagpagina's te openen voordat het code schrijft en alleen commentaar toe te voegen als het niet duidelijk is waarom de code nodig is. |
| Gemini | Neem het blok op in een Gem en herhaal de beperkingen in langere gesprekken, omdat Gemini sneller terugvalt op standaard-Lua. |
| ChatGPT | Neem het blok op in de aangepaste instructies of in een project. Vraag een redeneermodel eerst de bindings te noemen die het wil gebruiken. |
| Lokale modellen | Formuleer de beperkingen in het Modelfile kort en stellig. Omdat kleine modellen eerder API's verzinnen, helpt het om eerst een plan te vragen en pas daarna de code. |

## Verzoeksjabloon [#request-template]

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

Laat het model eerst de modules en gebeurtenissen noemen en op bevestiging wachten, zodat de meeste verzonnen API's opvallen voordat ze in de code terechtkomen.

## Veelgemaakte fouten [#common-mistakes]

| Fout | Gevolg of oplossing |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua laadt geen van deze modules, omdat de Lua-API geen netwerkondersteuning biedt. |
| `io.open`, `os.execute` | Beide functies ontbreken. Gebruik `Storage` voor permanente opslag en `UnityEngine.Time` of `os.time()` om de tijd op te vragen. |
| `pcall` / `error` | Lua laadt de bibliotheek voor foutafhandeling niet. Controleer daarom de waarden vóór de aanroep, bijvoorbeeld met `IsValid`. |
| `debug.*`, `load`, `loadstring` | Geen van deze functies is beschikbaar. |
| Kleine letters of verzonnen namen bij globale variabelen (`players`, `boundObjects`, `PublicBin`) | Raadpleeg [Globale variabelen](/lua/api/globals/) voor de exacte schrijfwijze en de beschikbare namen. |
| Langlopende coroutines voor timing | Omdat scripts op gebeurtenissen reageren, passen timers in `Update()` beter bij die werkwijze. |
| Typen met een binding tijdens het uitvoeren aanpassen | Unity- en CVR-objecten met een wrapper zijn userdata, waardoor een aanroep van `setmetatable` op zo'n object mislukt. |

## Publicatiechecklist [#checklist-before-you-ship]

1. Controleer of elke aanroep van `require(...)` een van de acht beschikbare modules laadt.
2. Controleer elke methodeaanroep aan de hand van het bindingsoverzicht. Geef het model het script samen met die pagina en laat het alles markeren wat het niet in de naslag kan terugvinden.
3. Beperk de code op het hoogste niveau tot declaraties en gebeurtenisfuncties.
4. Controleer het script op hardgecodeerde geheimen (zie [Veilig Lua-scripts schrijven](/lua/security/)).
5. Scherm aanroepen die alleen voor de eigenaar zijn toegestaan af met `IsWornByMe` of `IsSpawnedByMe`.
6. Beperk schrijfacties tot de beoogde opslagsleutels, want gegevens in de privéopslag blijven tussen sessies bewaard.

## Wat helpt als het model vastloopt? [#when-the-model-is-stuck]

Geef het model de naam van de wrapperklasse. De bindingspagina's vermelden namen als `_LUAINSTANCE_ScriptedCamera`, waarmee het model meer houvast heeft dan met een beschrijving alleen.

Vraag het model vóór het schrijven hoe de werking van het script in het spel kan worden gecontroleerd. Probeer een ander model als ook dat onvoldoende helpt, want modellen hebben verschillende blinde vlekken.

## Verwante onderwerpen [#see-also]

[Aan de slag met Lua](/lua/getting-started/), [Lua API-naslag](/lua/api/), [Context en rechten](/lua/api/context-and-permissions/) en [Veilig Lua-scripts schrijven](/lua/security/).
