---
title: "Paggawa ng Script sa Tulong ng AI"
description: "Paano gabayan ang Claude, Gemini, ChatGPT o mga lokal na model na gumamit lang ng totoong ChilloutVR Lua API, mula sa system prompt at mga reperensiya hanggang sa checklist bago i-release ang script."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Standard Lua ang karaniwang sinusulat ng mga language model. Kapag hindi nila alam ang CVR API, nag-iimbento sila ng mga tawag o gumagamit ng gaya ng `io.open`, `socket.http` o `os.execute`. Para manatili sila sa API ng laro, i-paste ang mga limitasyon sa ibaba sa system prompt, ituro sa model ang mga reperensiya, at itapat ang bawat tawag sa [Katalogo ng mga Binding](/lua/api/bindings/) bago mo i-release ang script.

## System prompt

Ilagay ang block sa ibaba kung saan nakalagay ang system prompt ng tool mo, gaya ng instructions ng Claude project, Gemini Gem, custom instructions ng ChatGPT o linyang `SYSTEM` sa Ollama Modelfile. Sapat na ang maikling kontekstong ito para maiwasan ang karamihan sa mga iniimbentong feature.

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

## Mga page na ibibigay sa model

Ipabukas sa model ang mga page na ito o ikaw na mismo ang mag-paste ng mga ito sa usapan.

| Page | Impormasyong makukuha ng model |
| --- | --- |
| `/lua/api/bindings/` at ang mga naka-link na page ng module | Lahat ng type na magagamit sa Lua, ayon sa module na nilo-load ng `require()`. |
| `/lua/api/context-and-permissions/` | Mga patakaran sa access. Kung wala ito, makakasulat ang model ng mga tawag na magdudulot ng error sa runtime. |
| `/lua/api/globals/` | Mga aktuwal na pangalan ng global. |
| `/lua/api/events/` | Mga pangalan at argument ng mga event function. |
| `/lua/api/storage/` | Paano magpanatili ng data sa pagitan ng mga session para hindi gumamit ang model ng `io.open`. |
| `/lua/security/` | I-paste ito kapag sinusubukan ng model na i-encrypt ang password na naka-hardcode sa script. |
| `/lua/examples/` at `/lua/recipes/` | Mga halimbawang puwede mong sundan. |

Kung nakakapagbukas ng web page ang tool mo (Claude na may web fetch, Gemini na may grounding, o ChatGPT na may browsing), ipabukas dito ang mga URL na ito para may direktang reperensiya ito bukod sa natutuhan nito sa training.

## Paggamit sa bawat tool

| Tool | Mga dapat gawin |
| --- | --- |
| Claude | Ilagay ang block sa instructions ng project. Ipabukas ang mga URL ng reperensiya bago ito magsulat, at ipalagay lang ang mga comment kapag hindi halata ang dahilan ng code. |
| Gemini | Gumamit ng Gem para sa block. Mas mabilis bumalik ang Gemini sa standard Lua, kaya ulitin ang mga limitasyon kapag humaba ang usapan. |
| ChatGPT | Gumamit ng custom instructions o project. Kung reasoning model ang gamit mo, ipalista muna rito ang mga binding na balak nitong gamitin. |
| Mga lokal na model | Panatilihing maikli at direkta ang block sa Modelfile. Madalas mag-imbento ng API ang maliliit na model, kaya nakakatulong na pagplanuhin muna ang model bago ito magsulat. |

## Template ng request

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

Ipalista muna sa model ang mga module at event nito at paghintayin ito ng kumpirmasyon mo. Dito mo mahuhuli ang karamihan sa mga inimbentong API bago pa maisama sa code.

## Mga karaniwang pagkakamali

| Pagkakamali | Mangyayari sa laro |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Walang malo-load sa mga ito dahil walang networking ang Lua sa laro. |
| `io.open`, `os.execute` | Wala ang mga ito. Gamitin ang `Storage` para manatili ang data at ang `UnityEngine.Time` o `os.time()` para sa oras. |
| `pcall` / `error` | Hindi naka-load ang library para sa paghawak ng error. Suriin muna ang mga value, halimbawa gamit ang `IsValid`, bago tumawag. |
| `debug.*`, `load`, `loadstring` | Wala ang mga ito. |
| Mga global na puro lowercase o inimbentong pangalan (`players`, `boundObjects`, `PublicBin`) | Nasa [Mga Global](/lua/api/globals/) ang mga aktuwal na pangalan. |
| Mahahabang coroutine para sa timing | Sa mga event tumatakbo ang script, kaya mas bagay ang timer sa `Update()`. |
| Pagmo-monkey-patch ng mga type na may binding | Userdata ang mga Unity at CVR object na may wrapper, kaya papalya ang `setmetatable` sa mga ito. |

## Checklist bago mo i-release ang script

1. Isa sa walong module na puwedeng i-load ang bawat `require(...)`.
2. Nasa reperensiya ng mga binding ang bawat tawag sa method. I-paste ulit sa model ang script kasama ang page ng mga binding at ipatukoy ang anumang hindi nito mahanap doon.
3. Mga declaration at event function lang ang tumatakbo sa top level.
4. Walang naka-hardcode na secret (tingnan ang [Seguridad](/lua/security/)).
5. May check gamit ang `IsWornByMe` o `IsSpawnedByMe` ang mga tawag na para lang sa may-ari.
6. Sa mga storage key na itinakda mo lang nagsusulat ang script, dahil nananatili ang data ng private bin sa pagitan ng mga session.

## Kapag hindi makausad ang model

Ibigay ang pangalan ng wrapper class. Nakalista sa mga page ng binding ang mga class na gaya ng `_LUAINSTANCE_ScriptedCamera`. Mas madaling matukoy ng model ang tinutukoy mo kung may eksaktong pangalan ito.

Bago ito magsulat ng script, itanong kung paano mo masusuri sa laro kung gumagana ang script. Kung kulang pa rin ang sagot, sumubok ng ibang model dahil iba-iba ang mga detalyeng nakakaligtaan ng bawat model.

## Tingnan din

[Pagsisimula](/lua/getting-started/), [Reperensiya ng API](/lua/api/), [Konteksto at mga Pahintulot](/lua/api/context-and-permissions/) at [Gabay sa Seguridad](/lua/security/).
