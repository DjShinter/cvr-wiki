---
title: "Paggawa ng Script sa Tulong ng AI"
description: "System prompt, mga reperensiya at checklist para makasulat ang Claude, Gemini, ChatGPT o mga lokal na model ng mga script na gumagamit lamang ng API ng ChilloutVR para sa Lua."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Karaniwang sumusulat sa standard Lua ang mga language model. Kapag hindi pamilyar ang model sa API ng CVR, nag-iimbento ito ng mga tawag o gumagamit ng mga function gaya ng `io.open`, `socket.http` o `os.execute`. Para API lamang ng laro ang magamit ng model, i-paste sa system prompt ang mga limitasyon sa ibaba, ipabasa rito ang mga reperensiya at tiyaking nasa [Katalogo ng mga Binding](/lua/api/bindings/) ang bawat tawag bago i-release ang script.

## System prompt [#system-prompt]

Ilagay ang block sa ibaba sa bahaging ginagamit ng tool bilang system prompt, gaya ng mga tagubilin ng Claude project, Gemini Gem, custom instructions ng ChatGPT o linyang `SYSTEM` ng Ollama Modelfile. Ito ang pinakamaikling tagubiling sapat para maiwasan ang karamihan sa mga iniimbentong feature.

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

## Mga reperensiya para sa model [#pages-to-give-the-model]

Ipabukas sa model ang mga pahinang ito o i-paste mismo sa usapan ang nilalaman ng mga ito.

| Pahina | Laman at gamit |
| --- | --- |
| `/lua/api/bindings/` at ang mga naka-link na pahina ng module | Kumpletong talaan ng mga type na magagamit sa Lua, ayon sa module na nilo-load ng `require()`. |
| `/lua/api/context-and-permissions/` | Mga patakaran sa access na kailangan ng model para makaiwas sa mga tawag na naglalabas ng exception sa runtime. |
| `/lua/api/globals/` | Eksaktong mga pangalan ng mga global. |
| `/lua/api/events/` | Mga pangalan ng mga event function at ang kani-kanilang argument. |
| `/lua/api/storage/` | Pagpapanatili ng data sa pagitan ng mga session para maiwasang gumamit ang model ng `io.open`. |
| `/lua/security/` | I-paste ang pahinang ito kung sinusubukan ng model na i-encrypt ang password na direktang nakasulat sa code. |
| `/lua/examples/` at `/lua/recipes/` | Mga halimbawang nagpapakita kung paano isulat ang code para sa mga karaniwang gawain. |

Kung kayang magbukas ng mga pahina sa web ang tool (Claude na may web fetch, Gemini na may grounding o ChatGPT na may browsing), ipabukas dito ang mga URL upang direktang sumangguni sa mga reperensiya sa halip na umasa sa natutuhan sa training.

## Mga tagubilin ayon sa tool [#tool-notes]

| Tool | Mga tagubilin |
| --- | --- |
| Claude | Idagdag ang block sa mga tagubilin ng project. Ipabukas sa Claude ang mga URL ng reperensiya bago ito magsulat ng code, at ipalagay lamang ang comment kapag hindi agad malinaw kung bakit kailangan ang code. |
| Gemini | Ilagay ang block sa isang Gem. Dahil mas mabilis bumalik sa standard Lua ang Gemini, ulitin ang mga limitasyon kapag humahaba ang usapan. |
| ChatGPT | Ilagay ang block sa custom instructions o sa isang project. Mas maayos ang resulta sa reasoning model kung ipalilista muna rito ang mga binding na balak nitong gamitin. |
| Mga lokal na model | Sa Modelfile, banggitin nang maikli at tuwiran ang mga limitasyon. Madalas mag-imbento ng API ang maliliit na model, kaya makatutulong ang prompt na naghihiwalay sa dalawang yugto, ang pagpaplano at ang pagsulat. |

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

Ipalista muna sa model ang mga module at event na gagamitin nito at sabihing maghintay ng kumpirmasyon bago magsulat. Sa ganitong paraan, matutukoy ang karamihan sa mga inimbentong API bago pa mapasama sa code.

## Mga karaniwang pagkakamali [#common-mistakes]

| Pagkakamali | Epekto o tamang paraan |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Hindi maglo-load ang alinman sa mga module na ito dahil walang networking sa Lua ng laro. |
| `io.open`, `os.execute` | Hindi magagamit ang mga function na ito. Para mapanatili ang data sa pagitan ng mga session, gamitin ang `Storage`. Para sa oras, gamitin ang `UnityEngine.Time` o `os.time()`. |
| `pcall` / `error` | Hindi naka-load ang library para sa paghawak ng mga error, kaya suriin muna ang mga value bago tumawag, halimbawa gamit ang `IsValid`. |
| `debug.*`, `load`, `loadstring` | Hindi magagamit ang mga ito. |
| Mga global na puro maliliit ang titik o inimbento ang pangalan (`players`, `boundObjects`, `PublicBin`) | Gamitin ang mga eksaktong pangalan sa [Mga Global](/lua/api/globals/). |
| Mahahabang coroutine para sa timing | Dahil tumatakbo ang script bilang tugon sa mga event, mas angkop ang mga timer sa `Update()`. |
| Pag-monkey-patch sa mga type na may binding | Mabibigo ang `setmetatable` sa mga Unity at CVR object na may wrapper dahil userdata ang mga ito. |

## Checklist bago ang release [#checklist-before-you-ship]

1. Tiyaking isa sa walong suportadong module ang nilo-load ng bawat `require(...)`.
2. Tiyaking nakalista sa reperensiya ng mga binding ang bawat method na tinatawag ng script. I-paste muli sa model ang script kasama ang pahina ng mga binding, at ipatukoy ang anumang tawag na hindi nito mahanapan ng batayan sa reperensiya.
3. Tiyaking mga declaration at event function lamang ang tumatakbo sa top level.
4. Tiyaking walang secret na direktang nakasulat sa code (tingnan ang [Seguridad](/lua/security/)).
5. Lagyan ng pagsusuri gamit ang `IsWornByMe` o `IsSpawnedByMe` ang mga tawag na para lamang sa may-ari.
6. Tiyaking sa mga itinakdang storage key lamang nagsusulat ang script dahil nananatili ang data sa private bin sa pagitan ng mga session.

## Ano ang gagawin kapag hindi makausad ang model sa pagsulat ng script? [#when-the-model-is-stuck]

Ibigay ang eksaktong pangalan ng wrapper class na nakalista sa mga pahina ng binding, gaya ng `_LUAINSTANCE_ScriptedCamera`. Mas madaling matukoy ng model ang tamang class kung may eksaktong pangalan itong pagbabatayan sa halip na paglalarawan lamang.

Bago ipasulat ang script, itanong muna sa model kung paano malalaman sa loob ng laro kung gumagana ang script. Kung hindi pa rin ito nakatulong, sumubok ng ibang model dahil magkakaiba ang mga detalyeng nakakaligtaan ng bawat isa.

## Mga kaugnay na pahina [#see-also]

[Pagsisimula sa Lua](/lua/getting-started/), [Reperensiya ng Lua API](/lua/api/), [Context at mga Pahintulot](/lua/api/context-and-permissions/) at [Gabay sa Seguridad para sa mga Creator](/lua/security/).
