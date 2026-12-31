---
title: "Scriptontwikkeling met AI"
description: "Een systeemprompt, naslagpagina's en een publicatiechecklist om Claude, Gemini, ChatGPT of lokale modellen uitsluitend de bestaande Lua-API van ChilloutVR te laten gebruiken."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Taalmodellen schrijven standaard gewone Lua-code. Als ze de CVR-API niet kennen, verzinnen ze een eigen API of grijpen ze naar functies als `io.open`, `socket.http` of `os.execute`. Drie gewoonten helpen dit te voorkomen. Neem het onderstaande blok met beperkingen op in de systeemprompt, verwijs het model naar de naslagpagina's en controleer vóór publicatie elke aanroep aan de hand van het [bindingsoverzicht](/lua/api/bindings/).

## Systeemprompt [#system-prompt]

Neem het onderstaande blok op in de systeemprompt van het gebruikte hulpmiddel. Dat kan bijvoorbeeld in een Claude-project, een Gemini Gem, de aangepaste instructies van ChatGPT of op de regel `SYSTEM` in een Ollama Modelfile. Deze beknopte context volstaat om de meeste verzonnen functies te voorkomen.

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

## Naslagpagina's voor het model [#pages-to-give-the-model]

Laat het model de volgende pagina's ophalen of plak de inhoud ervan rechtstreeks in het gesprek.

| Pagina | Informatie voor het model |
| --- | --- |
| `/lua/api/bindings/` en de gekoppelde modulepagina's | Alle typen die vanuit Lua bereikbaar zijn, ingedeeld per module van `require()`, met hun gangbare API-elementen. |
| `/lua/api/context-and-permissions/` | Wat een script mag wijzigen en wie het uitvoert. Zonder deze informatie schrijft het model aanroepen die bij uitvoering mislukken en het script stoppen. |
| `/lua/api/globals/` | De bestaande globale namen. |
| `/lua/api/events/` | De namen van gebeurtenisfuncties en hun argumenten. |
| `/lua/api/storage/` | Permanente opslag, zodat het model geen `io.open` gebruikt. |
| `/lua/security/` | Voeg deze pagina toe als het model een hardgecodeerd wachtwoord probeert te 'versleutelen'. |
| `/lua/examples/` en `/lua/recipes/` | Uitgewerkte voorbeelden van gangbare oplossingen. |

Als het hulpmiddel webpagina's kan openen, zoals Claude met webtoegang, Gemini met grounding of ChatGPT met webtoegang, laat het dan deze URL's openen zodat het zich op de actuele pagina's baseert in plaats van op de trainingsgegevens.

## Aanpak per hulpmiddel [#tool-notes]

| Hulpmiddel | Aanpak |
| --- | --- |
| Claude | Plaats het blok in de instructies van een project. Vraag Claude de naslagpagina's te openen voordat het begint te schrijven en uitsluitend commentaar toe te voegen als de reden voor de code niet voor de hand ligt. |
| Gemini | Maak een Gem met het blok. Gemini valt sneller terug op standaard-Lua, dus herhaal de beperkingen tijdens lange gesprekken. |
| ChatGPT | Gebruik aangepaste instructies of een project. Bij redeneermodellen werkt het goed om eerst te vragen welke bindings ze van plan zijn te gebruiken. |
| Lokale modellen | Formuleer het blok in het Modelfile kort en stellig. Kleine modellen verzinnen eerder API's. Een prompt die eerst een plan en daarna de code vraagt, helpt daarbij. |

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

Laat het model eerst de modules en gebeurtenissen opsommen en wachten op bevestiging. Zo worden de meeste verzonnen API's ontdekt voordat ze in de code belanden.

## Veelgemaakte fouten [#common-mistakes]

| Fout | Gevolg of oplossing |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Geen van deze modules kan worden geladen, omdat Lua geen netwerkondersteuning heeft. |
| `io.open`, `os.execute` | Niet beschikbaar. Gebruik `Storage` voor permanente opslag en `UnityEngine.Time` of `os.time()` om de tijd op te vragen. |
| `pcall` / `xpcall` | Niet beschikbaar. `error` en `assert` bestaan wel, maar de fouten zijn niet op te vangen, waardoor het script stopt. Controleer daarom de waarden vóór een aanroep (bijvoorbeeld met `IsValid`). |
| `debug.*`, `load`, `loadstring` | Niet beschikbaar. |
| Globale namen met kleine letters of verzonnen namen (`players`, `boundObjects`, `PublicBin`) | Zie [Globale variabelen](/lua/api/globals/) voor de bestaande namen. |
| Lange lussen of coroutines voor tijdmetingen | Voor elke aanroep van een gebeurtenisfunctie geldt een limiet van één seconde. Bij overschrijding stopt het script. Houd de verstreken tijd bij in `Update()` met `UnityEngine.Time.deltaTime`. |
| Unity- of spelobjecten tijdens het uitvoeren aanpassen via monkey patching | Deze objecten zijn userdata en `setmetatable` werkt alleen op tabellen. |

## Publicatiechecklist [#checklist-before-you-ship]

1. Controleer of elke aanroep van `require(...)` een van de acht beschikbare modules gebruikt.
2. Controleer of elk type dat het script gebruikt op de bindingpagina's staat en of elk API-element dat daar niet te vinden is in het spel is getest. De pagina's vermelden de gangbare API-elementen, dus niet allemaal. Een niet-bestaand API-element veroorzaakt een fout die in de Lua-console verschijnt.
3. Laat op het hoogste niveau van het bestand alleen declaraties en gebeurtenisfuncties toe. Definieer elke gebeurtenisfunctie daar als globale functie.
4. Controleer op hardgecodeerde geheimen (zie [Veilig Lua-scripts schrijven](/lua/security/)).
5. Scherm aanroepen die uitsluitend voor de eigenaar zijn toegestaan af met `IsWornByMe` of `IsSpawnedByMe`.
6. Laat het script uitsluitend naar de beoogde opslagsleutels schrijven, omdat gegevens in de privéopslag tussen sessies bewaard blijven.

## Hulp wanneer het model vastloopt [#when-the-model-is-stuck]

Geef het model de exacte namen van typen en API-elementen uit de bindingpagina's, bijvoorbeeld `UnityEngine.Camera` met `fieldOfView`, of `Player.TeleportPlayerTo` met de bijbehorende argumentenlijst. Een bestaande naam geeft het model veel meer houvast dan alleen een beschrijving.

Vraag vóór het schrijven van het script hoe de werking ervan in het spel te controleren is. Probeer een ander model als dit ook niet helpt, aangezien modellen verschillende blinde vlekken hebben.

## Verwante onderwerpen [#see-also]

[Aan de slag met Lua](/lua/getting-started/), de [Naslag voor de Lua-API](/lua/api/), [Context en rechten](/lua/api/context-and-permissions/) en [Veilig Lua-scripts schrijven](/lua/security/).
