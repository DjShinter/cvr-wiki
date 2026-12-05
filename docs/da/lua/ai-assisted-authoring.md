---
title: "Skriv Lua-scripts med AI"
description: "Sådan får du Claude, Gemini, ChatGPT eller lokale modeller til at holde sig til ChilloutVRs Lua-API. Brug en systemprompt, giv modellen de relevante sider, og gennemgå tjeklisten før udgivelse."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Sprogmodeller skriver som udgangspunkt almindelig Lua. Kender de ikke CVR-API'et, finder de på deres eget og griber efter funktioner som `io.open`, `socket.http` eller `os.execute`. Sæt blokken med begrænsninger ind i systemprompten, henvis modellen til referencesiderne, og tjek hvert kald i [bindingskataloget](/lua/api/bindings/), før du udgiver dit script.

## Systemprompt

Sæt blokken nedenfor ind der, hvor dit værktøj tager imod en systemprompt. Det kan være i et Claude-projekt, en Gemini Gem, ChatGPTs brugerdefinerede instruktioner eller på `SYSTEM`-linjen i en Ollama Modelfile. Blokken giver modellen netop nok baggrund til at undgå de fleste opdigtede funktioner.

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

## Sider du kan give modellen

Bed modellen om at hente disse sider, eller indsæt dem selv i samtalen.

| Side | Hvad modellen får ud af den |
| --- | --- |
| `/lua/api/bindings/` og de tilhørende modulsider | Alle typer, som Lua har adgang til, grupperet efter det modul, du indlæser med `require()`. |
| `/lua/api/context-and-permissions/` | Adgangsreglerne. Uden dem skriver modellen kald, der udløser undtagelser under kørsel. |
| `/lua/api/globals/` | Navnene på de globale værdier, der faktisk findes. |
| `/lua/api/events/` | Navne og argumenter for hændelsesfunktionerne. |
| `/lua/api/storage/` | Sådan gemmer du data mellem sessioner, så modellen ikke griber efter `io.open`. |
| `/lua/security/` | Indsæt siden, hvis modellen forsøger at kryptere en adgangskode, der står direkte i koden. |
| `/lua/examples/` og `/lua/recipes/` | Gennemarbejdede eksempler på almindelige opgaver. |

Hvis dit værktøj kan hente websider, f.eks. Claude med webadgang, Gemini med Grounding eller ChatGPT med webadgang, så bed det om at åbne siderne. Ellers bygger det på, hvad det har lært under træningen.

## Sådan bruger du de enkelte værktøjer

| Værktøj | Fremgangsmåde |
| --- | --- |
| Claude | Sæt blokken ind i projektets instruktioner. Bed Claude om at åbne referencesiderne, før den skriver kode, og kun kommentere koden, hvor begrundelsen ellers er svær at se. |
| Gemini | Sæt blokken ind i en Gem. Gemini falder hurtigere tilbage til almindelig Lua, så gentag begrænsningerne i lange samtaler. |
| ChatGPT | Brug brugerdefinerede instruktioner eller et projekt. Med modeller, der ræsonnerer, får du gode resultater ved først at bede om en liste over de bindinger, de vil bruge. |
| Lokale modeller | Hold blokken i Modelfile kort og præcis. Små modeller har let ved at finde på API'er. Bed dem først lægge en plan og derefter skrive koden. |

## Skabelon til din anmodning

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

Hvis du beder modellen om først at angive sine moduler og hændelser og derefter vente på din godkendelse, kan du fange de fleste opdigtede API'er, før de ender i koden.

## Almindelige fejl

| Fejl | Sådan virker det i spillet |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ingen af modulerne kan indlæses, for Lua har ingen netværksadgang. |
| `io.open`, `os.execute` | Funktionerne findes ikke. Brug `Storage` til at gemme data og `UnityEngine.Time` eller `os.time()` til at aflæse tiden. |
| `pcall` / `error` | Biblioteket til fejlhåndtering er ikke indlæst. Tjek værdierne før kaldet, f.eks. med `IsValid`. |
| `debug.*`, `load`, `loadstring` | Funktionerne findes ikke. |
| Globale værdier med små bogstaver eller opdigtede navne (`players`, `boundObjects`, `PublicBin`) | Du finder de faktiske navne under [Globale værdier](/lua/api/globals/). |
| Lange korutiner til tidsstyring | Scriptet er hændelsesstyret, så det passer bedre at måle tiden i `Update()`. |
| Ændring af bundne typer under kørsel | Unity- og CVR-objekter med en wrapper er userdata. Kald til `setmetatable` på dem fejler. |

## Tjekliste før udgivelse

1. Tjek, at hvert kald til `require(...)` bruger et af de otte moduler, der kan indlæses.
2. Tjek, at hvert metodekald findes i bindingsreferencen. Giv modellen scriptet og bindingssiden, og bed den udpege kald, den ikke kan finde i referencen.
3. Tjek, at kun deklarationer og hændelsesfunktioner ligger på øverste niveau.
4. Tjek, at der ikke ligger hemmeligheder direkte i koden (se [Sikkerhed](/lua/security/)).
5. Tjek, at kald, der kun er tilladt for ejeren, er beskyttet med `IsWornByMe` eller `IsSpawnedByMe`.
6. Tjek, at scriptet kun skriver til de lagernøgler, du har valgt. Data i det private lager bevares mellem sessioner.

## Når modellen sidder fast

Giv modellen navnet på wrapperklassen. Bindingssiderne viser klasser som `_LUAINSTANCE_ScriptedCamera`. Med det præcise klassenavn har modellen nemmere ved at finde den rigtige type ud fra dokumentationen.

Bed modellen forklare, hvordan du kan afprøve scriptet i spillet, før den skriver det. Hjælper det heller ikke, så prøv en anden model. De har typisk svært ved forskellige ting.

## Se også

[Kom godt i gang](/lua/getting-started/), [API-reference](/lua/api/), [Kontekst og tilladelser](/lua/api/context-and-permissions/) og [Sikkerhedsråd](/lua/security/).
