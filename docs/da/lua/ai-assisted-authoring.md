---
title: "Lua-scriptudvikling med AI"
description: "Systemprompt, referencesider og en tjekliste før udgivelse, så Claude, Gemini, ChatGPT eller lokale modeller holder sig til ChilloutVRs faktiske Lua-API."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Sprogmodeller skriver som udgangspunkt almindelig Lua. Hvis de ikke kender CVR-API'et, finder de selv på et API og bruger funktioner som `io.open`, `socket.http` eller `os.execute`. Tre vaner hjælper med at holde modellen på sporet. Indsæt nedenstående begrænsninger i systemprompten, henvis modellen til referencesiderne, og kontrollér hvert kald i [bindingskataloget](/lua/api/bindings/) før udgivelse.

## Systemprompt [#system-prompt]

Indsæt blokken nedenfor dér, hvor værktøjet har sin systemprompt, f.eks. i et Claude-projekt, en Gem i Gemini, ChatGPTs brugerdefinerede instruktioner eller på `SYSTEM`-linjen i en Ollama Modelfile. Det er den kortest mulige beskrivelse, der forhindrer modellen i at finde på de fleste funktioner, der ikke findes.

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

## Referencesider til modellen [#pages-to-give-the-model]

Bed modellen hente følgende sider, eller indsæt selv indholdet i samtalen.

| Side | Hvad modellen får ud af siden |
| --- | --- |
| `/lua/api/bindings/` og de tilknyttede modulsider | Alle typer, Lua har adgang til, grupperet efter det modul, der indlæses med `require()`, samt deres almindeligt anvendte medlemmer. |
| `/lua/api/context-and-permissions/` | Hvad et script må ændre, og hvem der kører det. Uden disse oplysninger skriver modellen kald, der mislykkes under kørsel og stopper scriptet. |
| `/lua/api/globals/` | De faktiske globale navne. |
| `/lua/api/events/` | Hændelsesfunktionernes navne og argumenter. |
| `/lua/api/storage/` | Vedvarende lagring, så modellen undgår at bruge `io.open`. |
| `/lua/security/` | Relevant at indsætte, hvis modellen forsøger at »kryptere« en adgangskode, der står direkte i koden. |
| `/lua/examples/` og `/lua/recipes/` | Gennemarbejdede eksempler på løsninger. |

Hvis værktøjet har webadgang (Claude med webhentning, Gemini med grounding eller ChatGPT med webadgang), så bed modellen åbne disse adresser, så den kan tage udgangspunkt i referencesiderne frem for sin træningsviden.

## Opsætning i de enkelte værktøjer [#tool-notes]

| Værktøj | Opsætning og brug |
| --- | --- |
| Claude | Indsæt blokken i projektets instruktioner. Bed modellen åbne referencesiderne, før den skriver kode, og kun skrive kommentarer, når begrundelsen ikke er indlysende. |
| Gemini | Brug en Gem til blokken. Gemini vender hurtigere tilbage til almindelig Lua, så gentag begrænsningerne i lange samtaler. |
| ChatGPT | Brug brugerdefinerede instruktioner eller et projekt. Modeller, der er beregnet til ræsonnering, fungerer godt, hvis de først skal angive de bindinger, de vil bruge. |
| Lokale modeller | Hold blokken i Modelfile kort og formuler den i entydige udsagn. Små modeller har tendens til at finde på API'er. Det hjælper at bruge en prompt, hvor modellen først planlægger og derefter skriver koden. |

## Skabelon til opgavebeskrivelsen [#request-template]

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

Når modellen først skal angive moduler og hændelser og vente på din godkendelse, kan du opdage de fleste opdigtede API'er, før de ender i koden.

## Almindelige fejl [#common-mistakes]

| Fejl | Virkning og løsning |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ingen af modulerne kan indlæses, fordi Lua ikke har netværksadgang. |
| `io.open`, `os.execute` | Funktionerne er ikke tilgængelige. Brug `Storage` til vedvarende lagring og `UnityEngine.Time` eller `os.time()` til at aflæse tiden. |
| `pcall` / `xpcall` | Funktionerne er ikke tilgængelige. `error` og `assert` findes, men deres fejl kan ikke opfanges, så de stopper scriptet. Kontrollér i stedet værdierne (f.eks. med `IsValid`), før kaldet foretages. |
| `debug.*`, `load`, `loadstring` | Funktionerne er ikke tilgængelige. |
| Globale navne med små begyndelsesbogstaver eller opdigtede navne (`players`, `boundObjects`, `PublicBin`) | De faktiske navne står på siden [Globale værdier](/lua/api/globals/). |
| Lange løkker eller korutiner til tidsstyring | Hvert hændelseskald må højst vare 1 sekund. Overskrides grænsen, stopper scriptet. Mål i stedet den forløbne tid i `Update()` med `UnityEngine.Time.deltaTime`. |
| Ændring af Unity-objekter eller spilobjekters funktionalitet under kørsel | Objekterne er userdata, og `setmetatable` virker kun på tabeller. |

## Tjekliste før udgivelse [#checklist-before-you-ship]

1. Kontrollér, at hvert `require(...)` indlæser et af de otte tilgængelige moduler.
2. Kontrollér, at alle typer, scriptet bruger, findes på bindingssiderne, og afprøv alle medlemmer, du ikke kan finde der, i spillet. Siderne viser de almindeligt anvendte medlemmer, men ikke alle. Et medlem, der ikke findes, udløser en fejl, som vises i Lua-konsollen.
3. Sørg for, at kun deklarationer og hændelsesfunktioner kører på øverste niveau i scriptet, og at alle hændelsesfunktioner er defineret som globale funktioner på dette niveau.
4. Kontrollér, at der ikke står hemmeligheder direkte i koden (se [Sikkerhed](/lua/security/)).
5. Beskyt kald, der er forbeholdt ejeren, med en betingelse, der bruger `IsWornByMe` eller `IsSpawnedByMe`.
6. Kontrollér, at scriptet kun skriver til de tilsigtede lagernøgler, fordi data i det private lager bevares mellem sessioner.

## Hvorfor når modellen ikke frem til en løsning? [#when-the-model-is-stuck]

Giv modellen præcise type- og medlemsnavne fra bindingssiderne, f.eks. `UnityEngine.Camera` med `fieldOfView` eller `Player.TeleportPlayerTo` med dens argumentliste. Et konkret navn giver modellen et langt bedre udgangspunkt end en beskrivelse.

Bed modellen forklare, hvordan scriptet kan kontrolleres i spillet, før den skriver koden. Hvis det heller ikke hjælper, så prøv en anden model, da forskellige modeller har svært ved forskellige opgaver.

## Relaterede sider [#see-also]

[Introduktion til Lua](/lua/getting-started/), [API-reference](/lua/api/), [Kontekst og tilladelser](/lua/api/context-and-permissions/) og [Sikkerhed](/lua/security/).
