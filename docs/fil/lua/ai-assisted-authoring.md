---
title: "Paggawa ng Script sa Tulong ng AI"
description: "System prompt, mga pahinang ipababasa sa model at talaan ng mga dapat suriin bago mag-release upang API lamang ng ChilloutVR para sa Lua ang gamitin ng Claude, Gemini, ChatGPT o mga lokal na model."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Karaniwang sumusulat sa standard Lua ang mga language model. Kapag hindi pamilyar ang model sa API ng CVR, nag-iimbento ito ng sariling API at gumagamit ng mga function gaya ng `io.open`, `socket.http` o `os.execute`. Tatlong gawain ang makatutulong upang masunod nito ang API ng laro. I-paste sa system prompt ang block ng mga limitasyon sa ibaba, ipabasa sa model ang mga pahina ng reperensiya at suriin ang bawat tawag batay sa [Katalogo ng mga Binding](/lua/api/bindings/) bago i-release ang script.

## System prompt [#system-prompt]

Ilagay ang block sa ibaba sa bahaging ginagamit ng tool bilang system prompt, gaya ng Claude project, Gemini Gem, custom instructions ng ChatGPT o linyang `SYSTEM` ng Ollama Modelfile. Ito ang pinakamaikling context na sapat upang maiwasan ang karamihan sa mga iniimbentong feature.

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

## Mga reperensiya para sa model [#pages-to-give-the-model]

Ipabasa sa model ang mga pahinang ito o direktang i-paste ang nilalaman ng mga ito sa usapan.

| Pahina | Laman at gamit |
| --- | --- |
| `/lua/api/bindings/` at ang mga naka-link na pahina ng module | Lahat ng type na magagamit sa Lua, ayon sa module na nilo-load ng `require()`, kasama ang karaniwang mga member ng mga ito. |
| `/lua/api/context-and-permissions/` | Mga bagay na maaaring baguhin ng script at kung sino ang nagpapatakbo nito. Kung wala ito, sumusulat ang model ng mga tawag na nabibigo sa runtime at nagpapatigil sa script. |
| `/lua/api/globals/` | Mga aktuwal na pangalan ng mga global. |
| `/lua/api/events/` | Mga pangalan ng mga event function at ang mga argument ng mga ito. |
| `/lua/api/storage/` | Pagpapanatili ng data sa pagitan ng mga session, upang maiwasang gumamit ang model ng `io.open`. |
| `/lua/security/` | Mainam itong i-paste kapag sinusubukan ng model na "i-encrypt" ang password na direktang nakasulat sa code. |
| `/lua/examples/` at `/lua/recipes/` | Mga halimbawang nagpapakita ng wastong paraan ng pagsulat ng code. |

Kung kayang mag-browse ng tool (Claude na may web fetch, Gemini na may grounding, ChatGPT na may browsing), ipabukas dito ang mga URL na ito sa halip na umasa ito sa natutuhan sa training.

## Mga tagubilin ayon sa tool [#tool-notes]

| Tool | Mga tagubilin |
| --- | --- |
| Claude | Ilagay ang block sa mga tagubilin ng project. Ipabukas ang mga URL ng reperensiya bago ito magsulat, at ipalagay lamang ang mga comment kapag hindi agad malinaw ang dahilan ng code. |
| Gemini | Gumamit ng Gem para sa block. Mas mabilis bumalik sa standard Lua ang Gemini, kaya ulitin ang mga limitasyon kapag mahaba ang usapan. |
| ChatGPT | Gumamit ng custom instructions o project. Maayos ang resulta ng mga reasoning model kung ipalilista muna ang mga binding na balak gamitin ng mga ito. |
| Mga lokal na model | Panatilihing maikli at tuwiran ang mga pahayag sa block sa Modelfile. Madalas mag-imbento ng API ang maliliit na model, kaya nakatutulong ang prompt na may dalawang yugto, "magplano, saka magsulat". |

## Template ng kahilingan [#request-template]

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

Sa pagpapalista muna ng mga module at event sa model at pagpapahintay nito ng kumpirmasyon, natutukoy ang karamihan sa mga inimbentong API bago pa maisama sa code.

## Mga karaniwang pagkakamali [#common-mistakes]

| Pagkakamali | Epekto o tamang paraan |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Walang maglo-load sa mga ito dahil walang networking sa Lua ng laro. |
| `io.open`, `os.execute` | Hindi available. Gamitin ang `Storage` para mapanatili ang data sa pagitan ng mga session at ang `UnityEngine.Time` o `os.time()` para sa oras. |
| `pcall` / `xpcall` | Hindi available. May `error` at `assert`, pero walang makakahawak sa mga error na inilalabas ng mga ito, kaya humihinto ang script. Suriin muna ang mga value (halimbawa gamit ang `IsValid`) bago tumawag. |
| `debug.*`, `load`, `loadstring` | Hindi available. |
| Mga global na puro maliliit ang titik o inimbento ang pangalan (`players`, `boundObjects`, `PublicBin`) | Nakalista ang mga aktuwal na pangalan sa [Mga Global](/lua/api/globals/). |
| Mahahabang loop o coroutine para sa timing | May limitasyong 1 segundo ang bawat tawag sa event at humihinto ang script kapag nalampasan ito. Sukatin ang lumipas na oras sa `Update()` gamit ang `UnityEngine.Time.deltaTime`. |
| Pag-monkey-patch sa mga object ng Unity o ng laro | Userdata ang mga ito at sa mga table lamang gumagana ang `setmetatable`. |

## Talaan ng mga dapat suriin bago ang release [#checklist-before-you-ship]

1. Tiyaking isa sa walong module na maaaring i-load ang ginagamit sa bawat `require(...)`.
2. Tiyaking nakalista sa mga pahina ng binding ang bawat type na ginagamit ng script at nasubukan na sa laro ang bawat member na hindi makita roon. Karaniwang mga member lamang ang nakalista sa mga pahinang iyon. Naglalabas ng error na makikita sa Lua console kapag gumamit ng member na hindi umiiral.
3. Tiyaking mga declaration at event function lamang ang tumatakbo sa top level at ang bawat event function ay global na tinukoy roon.
4. Tiyaking walang secret na direktang nakasulat sa code (tingnan ang [Gabay sa Seguridad para sa mga Creator](/lua/security/)).
5. Lagyan ng pagsusuri gamit ang `IsWornByMe` o `IsSpawnedByMe` ang mga tawag na para lamang sa may-ari.
6. Tiyaking sa mga nilalayong storage key lamang nagsusulat ng data ang script, dahil nananatili ang data sa private bin sa pagitan ng mga session.

## Mga problema sa pagsulat ng model [#when-the-model-is-stuck]

Ibigay ang eksaktong pangalan ng type at member mula sa mga pahina ng binding, halimbawa ang `UnityEngine.Camera` kasama ang `fieldOfView`, o ang `Player.TeleportPlayerTo` kasama ang listahan ng mga argument nito. Mas madaling makahanap ng tamang batayan ang model kapag may aktuwal na pangalan kaysa sa paglalarawan lamang.

Bago ipasulat ang script, itanong sa model kung paano masusuri sa loob ng laro kung gumagana ang script. Kung hindi rin ito nakatulong, sumubok ng ibang model dahil magkakaiba ang mga detalyeng nakakaligtaan ng bawat isa.

## Mga kaugnay na pahina [#see-also]

[Pagsisimula sa Lua](/lua/getting-started/), [Reperensiya ng Lua API](/lua/api/), [Context at mga Pahintulot](/lua/api/context-and-permissions/) at [Gabay sa Seguridad para sa mga Creator](/lua/security/).
