---
title: "Lua-scriptudvikling med AI"
description: "Systemprompt, referencesider og en tjekliste før udgivelse, så kode fra Claude, Gemini, ChatGPT eller lokale modeller holder sig til ChilloutVRs Lua-API."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Sprogmodeller skriver som udgangspunkt almindelig Lua, og hvis de ikke kender CVR-API'et, finder de ofte på et API og foreslår kald som `io.open`, `socket.http` eller `os.execute`. Indsæt begrænsningerne nedenfor i systemprompten, henvis modellen til referencesiderne, og kontrollér hvert kald i [bindingskataloget](/lua/api/bindings/), inden scriptet udgives.

## Systemprompt [#system-prompt]

Indsæt blokken nedenfor som systemprompt i et Claude-projekt, en Gem i Gemini, ChatGPTs brugerdefinerede instruktioner eller på `SYSTEM`-linjen i en Ollama Modelfile. Blokken giver modellen den nødvendige baggrund i kortest mulig form og forebygger de fleste forslag til funktioner, der ikke findes.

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

## Referencesider til modellen [#pages-to-give-the-model]

Bed modellen hente siderne nedenfor, eller indsæt sidernes indhold i samtalen.

| Side | Indhold og anvendelse |
| --- | --- |
| `/lua/api/bindings/` og de tilknyttede modulsider | Alle de typer, Lua har adgang til, grupperet efter det modul, der indlæses med `require()`. |
| `/lua/api/context-and-permissions/` | Adgangsmodellen, som hjælper modellen med at undgå kald, der udløser undtagelser under kørsel. |
| `/lua/api/globals/` | De præcise navne, der er tilgængelige globalt. |
| `/lua/api/events/` | Hændelsesfunktionernes navne og argumenter. |
| `/lua/api/storage/` | Vejledning i vedvarende lagring, så modellen undgår at foreslå `io.open`. |
| `/lua/security/` | Sikkerhedsregler, som er relevante, hvis modellen foreslår at »kryptere« en adgangskode, der står direkte i koden. |
| `/lua/examples/` og `/lua/recipes/` | Eksempler, der viser, hvordan almindelige opgaver løses. |

Hvis værktøjet kan hente websider, f.eks. Claude eller ChatGPT med webadgang eller Gemini med grounding, så bed det om at åbne adresserne, så det kan basere svaret på referencesiderne uden at skulle støtte sig til det, modellen har lært under træningen.

## Opsætning i de enkelte værktøjer [#tool-notes]

| Værktøj | Opsætning og brug |
| --- | --- |
| Claude | Indsæt blokken i projektets instruktioner, og bed Claude om at åbne referencesiderne, før modellen skriver kode. Bed også modellen om kun at tilføje kodekommentarer, hvor begrundelsen ikke fremgår af koden. |
| Gemini | Indsæt blokken i en Gem. Gentag begrænsningerne i lange samtaler, fordi Gemini hurtigere vender tilbage til almindelig Lua. |
| ChatGPT | Indsæt blokken i de brugerdefinerede instruktioner eller i et projekt. Hvis modellen er beregnet til ræsonnering, fungerer det godt først at bede den angive, hvilke bindinger den vil bruge. |
| Lokale modeller | Brug korte, entydige udsagn i blokken i Modelfile. Små modeller har tendens til at finde på API'er, så bed først modellen lægge en plan og derefter skrive koden. |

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

Bed modellen angive de moduler og hændelser, den vil bruge, og vente på din godkendelse. På den måde kan du opdage de fleste forslag til API'er, der ikke findes, før modellen bruger dem i koden.

## Almindelige fejl [#common-mistakes]

| Fejl | Forklaring |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua har ingen netværksadgang, så ingen af disse moduler kan indlæses. |
| `io.open`, `os.execute` | Lua stiller ikke disse funktioner til rådighed. Gem data med `Storage`, og aflæs tiden med `UnityEngine.Time` eller `os.time()`. |
| `pcall` / `error` | Da biblioteket til fejlhåndtering ikke er indlæst, skal værdierne kontrolleres, før scriptet foretager kaldet, f.eks. med `IsValid`. |
| `debug.*`, `load`, `loadstring` | Disse funktioner er ikke tilgængelige. |
| Globale navne med lille begyndelsesbogstav eller navne, der ikke findes (`players`, `boundObjects`, `PublicBin`) | De korrekte navne står på siden [Globale værdier](/lua/api/globals/). |
| Lange korutiner til tidsstyring | Da scriptet er hændelsesstyret, egner `Update()` sig bedre til at styre timere. |
| Ændring af bundne typer under kørsel | Kald til `setmetatable` på Unity- og CVR-objekter med en wrapper mislykkes, fordi objekterne er userdata. |

## Tjekliste før udgivelse [#checklist-before-you-ship]

1. Kontrollér, at hvert kald til `require(...)` angiver et af de otte moduler, Lua kan indlæse.
2. Kontrollér, at alle metodekald findes i bindingskataloget, ved at give modellen scriptet og bindingssiden og bede den udpege de kald, den ikke kan finde i referencen.
3. Sørg for, at kun deklarationer og hændelsesfunktioner kører på øverste niveau i scriptet.
4. Kontrollér, at koden ikke indeholder fast kodede hemmeligheder (se [Sikkerhed](/lua/security/)).
5. Kontrollér, at scriptet bruger `IsWornByMe` eller `IsSpawnedByMe` som betingelse for kald, der kun er tilladt for ejeren.
6. Kontrollér, at scriptet kun skriver til de tilsigtede lagernøgler, da data i det private lager bevares mellem sessionerne.

## Hvorfor når modellen ikke frem til en løsning? [#when-the-model-is-stuck]

Giv modellen det præcise navn på wrapperklassen, f.eks. `_LUAINSTANCE_ScriptedCamera` fra bindingskataloget, så den har et mere entydigt opslag end en beskrivelse af klassen.

Bed modellen forklare, hvordan du kan kontrollere i spillet, at scriptet virker, før den skriver koden. Hvis det heller ikke hjælper, kan det være værd at prøve en anden model, da modellerne har svært ved forskellige opgaver.

## Relaterede sider [#see-also]

[Introduktion til Lua](/lua/getting-started/), [API-reference](/lua/api/), [Kontekst og tilladelser](/lua/api/context-and-permissions/) og [Sikkerhed](/lua/security/).
