---
title: "Lua-skripting med KI"
description: "Systeminstruks, sider til modellen og sjekkliste før publisering for å holde Claude, Gemini, ChatGPT og lokale modeller til ChilloutVRs Lua-API."
tags: [lua, ai, workflow]
sourceHash: "daa3eaee8c67"
---

Språkmodeller skriver som regel standard Lua. Hvis de ikke kjenner CVR-API-et, finner de på funksjoner og tyr gjerne til kall som `io.open`, `socket.http` eller `os.execute`. Tre vaner hjelper modellen med å holde seg til API-et: legg begrensningene nedenfor inn i systeminstruksen, gi modellen referansesidene og kontroller alle kall mot [bindingsoversikten](/lua/api/bindings/) før du publiserer.

## Systeminstruks [#system-prompt]

Legg denne tekstblokken inn på stedet der verktøyet tar imot systeminstrukser, enten i et Claude-prosjekt, en Gemini Gem, egendefinerte instruksjoner i ChatGPT eller på `SYSTEM`-linjen i en Modelfile for Ollama. Blokken gir modellen den nødvendige minimumskonteksten for å unngå de fleste oppdiktede funksjonene.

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

## Referansesider for modellen [#pages-to-give-the-model]

Be modellen hente disse sidene eller lim dem selv inn i samtalen.

| Side | Innhold |
| --- | --- |
| `/lua/api/bindings/` og modulsidene den lenker til | Alle typer Lua har tilgang til, sortert etter modulen som lastes med `require()`, med de vanligste medlemmene. |
| `/lua/api/context-and-permissions/` | Hva skriptet har lov til å endre, og hvem som kjører det. Uten denne informasjonen skriver modellen kall som mislykkes under kjøring og stopper skriptet. |
| `/lua/api/globals/` | De faktiske navnene på globale verdier. |
| `/lua/api/events/` | Navn og argumenter for hendelsesfunksjonene. |
| `/lua/api/storage/` | Varig lagring, slik at modellen unngår å bruke `io.open`. |
| `/lua/security/` | Nyttig å lime inn hvis modellen prøver å «kryptere» et hardkodet passord. |
| `/lua/examples/` og `/lua/recipes/` | Eksempler på ferdig utarbeidede løsninger. |

Hvis verktøyet har tilgang til nettet (Claude med netthenting, Gemini med nettkilder, ChatGPT med nettlesing), be modellen åpne disse nettadressene fremfor å stole på det den lærte under treningen.

## Oppsett etter verktøy [#tool-notes]

| Verktøy | Råd |
| --- | --- |
| Claude | Legg inn blokken i instruksjonene for et prosjekt. Be modellen åpne referansesidene før den skriver kode, og bare skrive kommentarer der begrunnelsen ellers er uklar. |
| Gemini | Legg blokken i en Gem. Gemini faller raskere tilbake på vanlig Lua, så gjenta begrensningene ved lengre samtaler. |
| ChatGPT | Bruk egendefinerte instruksjoner eller et prosjekt. Resonneringsmodeller fungerer godt hvis du først ber dem liste opp bindingene de planlegger å bruke. |
| Lokale modeller | Formuler korte, klare regler i tekstblokken i Modelfile. Små modeller har en tendens til å finne på API-er, og det hjelper å dele instruksen i to trinn, først planlegging og deretter skriving av koden. |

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

Ved å be modellen liste opp moduler og hendelser først og vente på bekreftelsen din, kan du oppdage de fleste oppdiktede API-ene før modellen bruker dem i kode.

## Vanlige feil [#common-mistakes]

| Feil | Konsekvens eller fremgangsmåte |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ingen av modulene kan lastes fordi Lua ikke har nettverkstilgang. |
| `io.open`, `os.execute` | Utilgjengelige. Bruk `Storage` til varig lagring og `UnityEngine.Time` eller `os.time()` til tidsmåling. |
| `pcall` / `xpcall` | Utilgjengelige. Funksjonene `error` og `assert` finnes, men feilene de utløser, kan ikke fanges opp og stopper derfor skriptet. Kontroller heller verdiene før kallet, for eksempel med `IsValid`. |
| `debug.*`, `load`, `loadstring` | Utilgjengelige. |
| Globale navn med liten forbokstav eller oppdiktede navn (`players`, `boundObjects`, `PublicBin`) | De faktiske navnene står på siden [Globale verdier](/lua/api/globals/). |
| Lange løkker eller korutiner til tidsstyring | Hvert hendelseskall har en tidsgrense på ett sekund, og skriptet stopper hvis grensen overskrides. Mål heller tiden i `Update()` med `UnityEngine.Time.deltaTime`. |
| Endring av Unity- eller spillobjekters oppførsel under kjøring | Objektene er av typen userdata, og `setmetatable` virker bare på tabeller. |

## Sjekkliste før publisering [#checklist-before-you-ship]

1. Kontroller at hvert kall til `require(...)` gjelder én av de åtte tilgjengelige modulene.
2. Sjekk at alle typene skriptet bruker, står på bindingssidene, og prøv ut alle medlemmer du ikke finner der, i spillet. Sidene viser de vanligste medlemmene, uten å dekke alle. Hvis et medlem ikke finnes, får du en feilmelding i Lua-konsollen.
3. Kontroller at bare deklarasjoner og hendelsesfunksjoner kjører på toppnivå, og at alle hendelsesfunksjonene er definert som globale funksjoner der.
4. Sjekk at skriptet ikke inneholder hardkodede hemmeligheter (se [Sikkerhet](/lua/security/)).
5. Sjekk at alle kall som krever eierskap, er beskyttet med `IsWornByMe` eller `IsSpawnedByMe`.
6. Kontroller at skriptet bare skriver til de tiltenkte lagringsnøklene, fordi data i det private lageret bevares mellom økter.

## Hjelp til en modell som står fast [#when-the-model-is-stuck]

Gi modellen nøyaktige navn på typer og medlemmer fra bindingssidene, for eksempel `UnityEngine.Camera` med `fieldOfView`, eller `Player.TeleportPlayerTo` med listen over argumenter. Et konkret navn gir modellen et langt sikrere holdepunkt enn en beskrivelse.

Be modellen forklare hvordan du kan kontrollere i spillet at skriptet virker, før den skriver det. Prøv en annen modell hvis dette heller ikke hjelper, siden ulike modeller har forskjellige svakheter.

## Relaterte sider [#see-also]

[Kom i gang](/lua/getting-started/), [API-referansen](/lua/api/), [Kontekst og tillatelser](/lua/api/context-and-permissions/) og [Sikkerhetsråd](/lua/security/).
