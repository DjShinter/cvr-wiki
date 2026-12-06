---
title: "Lua-skripting med KI"
description: "Systeminstruks, referansesider og sjekkliste for å holde Claude, Gemini, ChatGPT og lokale modeller til Lua-API-et i ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Språkmodeller tar som regel utgangspunkt i standard Lua, og når de ikke kjenner CVR-API-et, kan de finne på et eget og foreslå kall som `io.open`, `socket.http` og `os.execute`. Legg begrensningene nedenfor i systeminstruksen og gi modellen referansesidene, slik at den har det den trenger for å holde seg til API-et. Kontroller hvert kall mot [bindingsoversikten](/lua/api/bindings/) før du publiserer.

## Systeminstruks [#system-prompt]

Legg inn tekstblokken der verktøyet tar imot systeminstrukser, for eksempel i et Claude-prosjekt, i en Gemini Gem, i de egendefinerte instruksjonene i ChatGPT eller på `SYSTEM`-linjen i en Modelfile for Ollama. Den gir modellen akkurat nok kontekst til å unngå de fleste oppdiktede funksjonene.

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

## Referansesider for modellen [#pages-to-give-the-model]

La modellen hente sidene, eller lim dem selv inn i samtalen.

| Side | Innhold |
| --- | --- |
| `/lua/api/bindings/` og de tilhørende modulsidene | Alle typene Lua kan bruke, ordnet etter hvilken modul skriptet laster med `require()`. |
| `/lua/api/context-and-permissions/` | Tilgangsmodellen, som hjelper modellen å unngå kall som kaster unntak under kjøring. |
| `/lua/api/globals/` | De gyldige navnene på globale verdier. |
| `/lua/api/events/` | Hendelsesfunksjonene med navn og argumenter. |
| `/lua/api/storage/` | Varig lagring, slik at modellen bruker API-et for lagring fremfor `io.open`. |
| `/lua/security/` | Sikkerhetsråd som er relevante når modellen prøver å «kryptere» et hardkodet passord. |
| `/lua/examples/` og `/lua/recipes/` | Gjennomarbeidede eksempler på løsninger som kan brukes i egne skript. |

Hvis verktøyet kan hente nettsider, for eksempel Claude med netthenting, Gemini med nettkilder eller ChatGPT med nettlesing, ber du modellen åpne nettadressene. Da kan den bruke referansene direkte fremfor å støtte seg på det den lærte under treningen.

## Oppsett etter verktøy [#tool-notes]

| Verktøy | Råd |
| --- | --- |
| Claude | Legg tekstblokken i prosjektinstruksjonene, og be modellen åpne referansesidene før den skriver kode. Be om kommentarer bare der grunnen til et valg ellers er uklar. |
| Gemini | Bruk en Gem til systeminstruksen. Siden Gemini raskere faller tilbake på standard Lua, bør du gjenta begrensningene i lange samtaler. |
| ChatGPT | Legg systeminstruksen i de egendefinerte instruksjonene eller i et prosjekt. Resonneringsmodeller gir gode resultater hvis du først ber dem oppgi hvilke bindinger de vil bruke. |
| Lokale modeller | Hold tekstblokken i Modelfile kort, og formuler reglene som klare utsagn. Små modeller har lett for å finne på API-er, så det hjelper å be om en plan før de skriver koden. |

## Forespørselsmal [#request-template]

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

Be modellen oppgi hvilke moduler den vil laste og hvilke hendelsesfunksjoner den vil definere. Når den venter på bekreftelsen din, kan du fange opp de fleste oppdiktede API-ene før de havner i koden.

## Vanlige feil [#common-mistakes]

| Feil | Konsekvens eller fremgangsmåte |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua har ingen nettverkstilgang, så ingen av de tre modulene kan lastes. |
| `io.open`, `os.execute` | Kjøremiljøet mangler begge funksjonene. Bruk `Storage` til varig lagring og `UnityEngine.Time` eller `os.time()` til tidsmåling. |
| `pcall` / `error` | Kjøremiljøet laster ikke biblioteket for feilhåndtering. Forebygg feil ved å kontrollere verdiene før funksjonskallet, for eksempel med `IsValid`. |
| `debug.*`, `load`, `loadstring` | Kjøremiljøet gir ingen tilgang til disse delene av Lua. |
| Globale navn med liten forbokstav eller navn modellen har funnet på (`players`, `boundObjects`, `PublicBin`) | Bruk navnene som står under [Globale verdier](/lua/api/globals/). |
| Lange korutiner for tidsstyring | Tidsur i `Update()` passer bedre fordi skriptet er hendelsesdrevet. |
| Endring av typer med binding under kjøring | Lua behandler innpakkede Unity- og CVR-objekter som userdata, så kall til `setmetatable` på slike objekter mislykkes. |

## Sjekkliste før publisering [#checklist-before-you-ship]

1. Kontroller at hvert kall til `require(...)` laster én av de åtte tilgjengelige modulene.
2. Sjekk at alle metodekallene står i bindingsreferansen. Gi modellen skriptet sammen med bindingssiden, og be den merke hvert kall den ikke finner i referansen.
3. Kontroller at bare deklarasjoner og hendelsesfunksjoner ligger på toppnivå i skriptet.
4. Kontroller at skriptet er fritt for hardkodede hemmeligheter (se [Sikkerhet](/lua/security/)).
5. Sjekk at skriptet kontrollerer `IsWornByMe` eller `IsSpawnedByMe` før hvert kall som krever eierskap.
6. Kontroller at skriptet bare skriver til de tiltenkte lagringsnøklene, siden data i det private lageret blir liggende mellom økter.

## Hva kan du gjøre når modellen står fast? [#when-the-model-is-stuck]

Gi modellen navnet på innpakningsklassen, for eksempel `_LUAINSTANCE_ScriptedCamera` fra bindingsoversikten. Et konkret klassenavn gir modellen et sikrere holdepunkt enn en beskrivelse av klassen.

Før modellen skriver skriptet, ber du den forklare hvordan du kan kontrollere i spillet at skriptet virker. Hvis det heller ikke hjelper, kan du prøve en annen modell, siden ulike modeller gjerne overser forskjellige ting.

## Relaterte sider [#see-also]

[Kom i gang](/lua/getting-started/), [API-referansen](/lua/api/), [Kontekst og tillatelser](/lua/api/context-and-permissions/) og [Sikkerhetsråd](/lua/security/).
