---
title: "Skriv Lua-skript med KI"
description: "Slik får du Claude, Gemini, ChatGPT eller lokale modeller til å holde seg til Lua-API-et i ChilloutVR, med en systeminstruks, referansesider og en sjekkliste før publisering."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Språkmodeller skriver som regel standard Lua. Når de ikke kjenner CVR-API-et, finner de gjerne på et eget eller tyr til funksjoner som `io.open`, `socket.http` og `os.execute`. Lim inn begrensningene nedenfor i systeminstruksen, gi modellen referansesidene og sjekk hvert kall mot [Bindingsoversikten](/lua/api/bindings/) før du publiserer.

## Systeminstruks

Legg inn blokken nedenfor der verktøyet ditt tar imot systeminstrukser. Det kan være i et Claude-prosjekt, en Gemini Gem, de egendefinerte instruksjonene i ChatGPT eller på `SYSTEM`-linjen i en Ollama Modelfile. Denne korte instruksen er nok til å hindre de fleste oppdiktede funksjonene.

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

## Sider du kan gi modellen

Be modellen hente disse sidene, eller lim dem inn i samtalen selv.

| Side | Hva modellen får vite |
| --- | --- |
| `/lua/api/bindings/` og modulsidene den lenker til | Alle typene Lua har tilgang til, gruppert etter hvilken modul du laster med `require()`. |
| `/lua/api/context-and-permissions/` | Hvilke tilganger skriptet har. Uten denne oversikten skriver modellen gjerne kall som gir unntak når skriptet kjører. |
| `/lua/api/globals/` | Navnene på de globale verdiene som faktisk finnes. |
| `/lua/api/events/` | Navnene på hendelsesfunksjonene og argumentene de tar. |
| `/lua/api/storage/` | Hvordan du lagrer data mellom økter, så modellen slipper å ty til `io.open`. |
| `/lua/security/` | Nyttig når modellen prøver å «kryptere» et hardkodet passord. |
| `/lua/examples/` og `/lua/recipes/` | Eksempler på løsninger du kan bruke i egne skript. |

Hvis verktøyet ditt kan hente nettsider, be det åpne disse nettadressene. Det gjelder blant annet Claude med netthenting, Gemini med nettkilder og ChatGPT med nettlesing. Da slipper modellen å basere seg bare på det den lærte under treningen.

## Råd for ulike verktøy

| Verktøy | Råd |
| --- | --- |
| Claude | Legg blokken i prosjektinstruksjonene. Be Claude åpne referansesidene før den skriver, og bare kommentere koden der hensikten ellers er uklar. |
| Gemini | Legg blokken i en Gem. Gemini faller raskere tilbake til standard Lua, så gjenta begrensningene i lange samtaler. |
| ChatGPT | Bruk egendefinerte instruksjoner eller et prosjekt. Resonneringsmodeller fungerer godt hvis du først ber dem oppgi hvilke bindinger de vil bruke. |
| Lokale modeller | Hold blokken i Modelfile kort, og formuler den som klare regler. Små modeller finner gjerne på API-er. Be modellen planlegge først og skrive koden etterpå. |

## Mal for forespørsler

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

Hvis du ber modellen oppgi modulene og hendelsene først og vente på bekreftelse, kan du luke ut de fleste oppdiktede API-ene før de havner i koden.

## Vanlige feil

| Feil | Hva som skjer eller hva du kan gjøre |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ingen av modulene lastes, for Lua har ingen nettverkstilgang. |
| `io.open`, `os.execute` | Disse finnes ikke. Bruk `Storage` til å lagre data mellom økter og `UnityEngine.Time` eller `os.time()` til tidsmåling. |
| `pcall` / `error` | Biblioteket for feilhåndtering er ikke lastet. Sjekk verdiene før du kaller funksjonen, for eksempel med `IsValid`, så du unngår feilen. |
| `debug.*`, `load`, `loadstring` | Disse finnes ikke. |
| Globale navn med liten forbokstav eller oppdiktede navn (`players`, `boundObjects`, `PublicBin`) | Du finner de faktiske navnene under [Globale verdier](/lua/api/globals/). |
| Lange korutiner for tidsstyring | Skriptet er hendelsesdrevet, så tidsur i `Update()` passer bedre. |
| Endring av bundne typer under kjøring | Unity- og CVR-objektene som Lua får tilgang til, er userdata. Kall til `setmetatable` på dem mislykkes. |

## Sjekkliste før publisering

1. Hvert kall til `require(...)` bruker én av de åtte modulene som kan lastes.
2. Hvert metodekall finnes i bindingsreferansen. Lim inn skriptet og bindingssiden i samtalen, og be modellen merke kall den ikke finner igjen.
3. På toppnivå har du bare deklarasjoner og hendelsesfunksjoner.
4. Skriptet inneholder ingen hardkodede hemmeligheter (se [Sikkerhet](/lua/security/)).
5. Kall som krever at du er eier, sjekker først `IsWornByMe` eller `IsSpawnedByMe`.
6. Skriptet skriver bare til lagringsnøklene du har tenkt å bruke. Data i det private lageret blir liggende mellom økter.

## Når modellen står fast

Gi modellen navnet på innpakningsklassen. På sidene om bindinger finner du klasser som `_LUAINSTANCE_ScriptedCamera`. Et faktisk klassenavn gir modellen mer å gå etter enn en beskrivelse.

Før modellen skriver skriptet, be den forklare hvordan du kan sjekke i spillet at det virker. Hvis det heller ikke hjelper, prøv en annen modell. De har ulike blindsoner.

## Se også

[Kom i gang](/lua/getting-started/), [API-referansen](/lua/api/), [Kontekst og tillatelser](/lua/api/context-and-permissions/) og [Sikkerhetsråd](/lua/security/).
