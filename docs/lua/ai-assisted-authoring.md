---
title: "AI-assisted Authoring"
description: "How to keep Claude, Gemini, ChatGPT or local models inside the real ChilloutVR Lua API: a system prompt, pages to feed the model, and a checklist before you ship."
tags: [lua, ai, workflow]
---

Language models write standard Lua by default, and when they don't know the CVR API they invent one, reaching for things like `io.open`, `socket.http` or `os.execute`. You can keep them on track with three habits: paste the constraint block below into the system prompt, point the model at the reference pages, and check every call against the [Bindings Catalog](/lua/api/bindings/) before you ship.

## System prompt

The block below goes into whatever your tool uses as a system prompt: a Claude project, a Gemini Gem, ChatGPT custom instructions, or the `SYSTEM` line of an Ollama Modelfile. It is the smallest context that stops most invented features.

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

## Pages to give the model

Have the model fetch these pages, or paste them into the conversation yourself.

| Page | What it gives the model |
| --- | --- |
| `/lua/api/bindings/` and the linked module pages | Every type Lua can reach, by `require()` module, with its common members. |
| `/lua/api/context-and-permissions/` | What a script may change and who runs it. Without it the model writes calls that fail at runtime and stop the script. |
| `/lua/api/globals/` | The real global names. |
| `/lua/api/events/` | The event function names and arguments. |
| `/lua/api/storage/` | Persistence, so the model does not reach for `io.open`. |
| `/lua/security/` | Worth pasting when the model tries to "encrypt" a hard-coded password. |
| `/lua/examples/` and `/lua/recipes/` | Worked patterns. |

If your tool can browse (Claude with web fetch, Gemini with grounding, ChatGPT with browsing), tell it to open these URLs instead of relying on what it learned in training.

## Tool notes

| Tool | Notes |
| --- | --- |
| Claude | Put the block in a project's instructions. Ask it to open the reference URLs before writing, and to skip comments unless the reason is not obvious. |
| Gemini | Use a Gem for the block. Gemini drifts back to standard Lua faster, so restate the constraints in long conversations. |
| ChatGPT | Use custom instructions or a project. Reasoning models do well if you first ask them to list the bindings they plan to use. |
| Local models | Keep the block short and declarative in the Modelfile. Small models tend to invent APIs, and a two-pass "plan, then write" prompt helps. |

## Request template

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

Asking the model to list its modules and events first, and to wait for your confirmation, catches most invented APIs before they reach code.

## Common mistakes

| Mistake | What happens instead |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | None of these load, because Lua has no networking. |
| `io.open`, `os.execute` | Not available. Use `Storage` for persistence and `UnityEngine.Time` or `os.time()` for time. |
| `pcall` / `xpcall` | Not available. `error` and `assert` exist, but nothing can catch them, so they stop the script. Check values (for example with `IsValid`) before calling instead. |
| `debug.*`, `load`, `loadstring` | Not available. |
| Lower-case or invented globals (`players`, `boundObjects`, `PublicBin`) | The real names are listed in [Globals](/lua/api/globals/). |
| Long loops or coroutines for timing | Each event call has a 1 second limit, and passing it stops the script. Count time in `Update()` with `UnityEngine.Time.deltaTime` instead. |
| Monkey-patching Unity or game objects | They are userdata, and `setmetatable` only works on tables. |

## Checklist before you ship

1. Every `require(...)` is one of the eight loadable modules.
2. Every type the script uses is on the bindings pages, and every member you can't find there has been tried in game. Those pages list the common members, not all of them, and a member that doesn't exist raises an error that you will see in the Lua console.
3. Only declarations and event functions run at the top level, and every event function is a global defined there.
4. No hard-coded secrets (see [Security](/lua/security/)).
5. Owner-only calls are guarded with `IsWornByMe` or `IsSpawnedByMe`.
6. The script writes only the storage keys you intend, because private bin data survives between sessions.

## When the model is stuck

Give it exact type and member names from the bindings pages, for example `UnityEngine.Camera` with `fieldOfView`, or `Player.TeleportPlayerTo` with its argument list. A real name anchors the model much better than a description.

Before it writes the script, ask it how you would check in game that the script works. If that doesn't help either, try another model, since their blind spots differ.

## See also

[Getting Started](/lua/getting-started/), the [API Reference](/lua/api/), [Context & Permissions](/lua/api/context-and-permissions/) and [Security Guidance](/lua/security/).
