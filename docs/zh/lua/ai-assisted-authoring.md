---
title: "AI 辅助编写 Lua 脚本"
description: "通过系统提示词、供模型查阅的页面和发布前检查清单，确保 Claude、Gemini、ChatGPT 或本地模型使用 ChilloutVR 实际支持的 Lua API。"
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

语言模型通常按照标准 Lua 编写代码，对 CVR API 不熟悉时还会编造接口，例如尝试使用 `io.open`、`socket.http` 或 `os.execute`。养成三个习惯有助于模型正确编写脚本：将下方的约束加入系统提示词，指明可查阅的参考页面，并在发布前对照[绑定目录](/lua/api/bindings/)核实每项调用。

## 系统提示词 [#system-prompt]

将以下内容放入所用工具的系统提示词，例如 Claude 项目、Gemini Gem、ChatGPT 自定义指令或 Ollama Modelfile 中的 `SYSTEM` 行。这段简短的上下文足以避免模型编造大多数不存在的功能。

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

## 供模型查阅的页面 [#pages-to-give-the-model]

让模型获取以下页面，也可以直接把页面内容粘贴到对话中。

| 页面 | 可提供给模型的信息 |
| --- | --- |
| `/lua/api/bindings/` 及其链接的模块页面 | 按 `require()` 加载的模块分类，列出 Lua 可访问的所有类型及其常用成员。 |
| `/lua/api/context-and-permissions/` | 脚本可修改哪些内容，以及脚本在哪些玩家端运行。缺少这些信息时，模型可能写出在运行时失败并导致脚本停止的调用。 |
| `/lua/api/globals/` | 实际可用的全局名称。 |
| `/lua/api/events/` | 事件函数的名称和参数。 |
| `/lua/api/storage/` | 数据持久化的方式，避免模型尝试使用 `io.open`。 |
| `/lua/security/` | 模型尝试给硬编码的密码「加密」时，可将此页面粘贴到对话中。 |
| `/lua/examples/` 和 `/lua/recipes/` | 可实际使用的脚本写法和示例。 |

如果所用工具支持浏览网页，例如具有网页读取功能的 Claude、可基于检索结果作答的 Gemini 或支持网页浏览的 ChatGPT，可以要求模型直接打开这些 URL，避免仅凭训练时获得的信息作答。

## 各工具的提示词设置 [#tool-notes]

| 工具 | 使用说明 |
| --- | --- |
| Claude | 将约束放入项目指令。要求模型在编写前打开参考 URL，只在代码用途不明显时添加注释。 |
| Gemini | 使用 Gem 保存约束。Gemini 更容易回到标准 Lua 的写法，因此在较长的对话中应重申约束。 |
| ChatGPT | 使用自定义指令或项目。对于推理模型，先让其列出计划使用的绑定，通常能获得较好的结果。 |
| 本地模型 | 在 Modelfile 中以简短的陈述句写明约束。小模型容易编造 API，将提示分为先制定计划、再编写代码两个阶段会有所帮助。 |

## 脚本编写请求模板 [#request-template]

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

要求模型先列出将加载的模块和将使用的事件，收到确认后再编写脚本，就能在编造的 API 被写入代码前发现大部分问题。

## 常见错误 [#common-mistakes]

| 错误用法 | 实际行为及处理方式 |
| --- | --- |
| `require("socket")`、`require("http")`、`require("CVR.Network")` | Lua 环境没有网络通信功能，因此这三个模块都无法加载。 |
| `io.open`、`os.execute` | 不可用。使用 `Storage` 持久化数据，使用 `UnityEngine.Time` 或 `os.time()` 获取时间。 |
| `pcall` / `xpcall` | 不可用。虽然存在 `error` 和 `assert`，但无法捕获它们产生的错误，因此会导致脚本停止。应在调用前先检查值，例如使用 `IsValid`。 |
| `debug.*`、`load`、`loadstring` | 不可用。 |
| 使用小写或编造的全局名称（`players`、`boundObjects`、`PublicBin`） | 实际名称列于[全局名称](/lua/api/globals/)。 |
| 使用长时间运行的循环或协程计时 | 每次事件调用的时间上限为 1 秒，超出后脚本会停止。应在 `Update()` 中借助 `UnityEngine.Time.deltaTime` 累计时间。 |
| 在运行时改写 Unity 或游戏对象的行为 | 这些对象属于 userdata，而 `setmetatable` 只适用于表。 |

## 发布前检查清单 [#checklist-before-you-ship]

1. 确认每处 `require(...)` 加载的都是八个受支持的模块之一。
2. 确认脚本使用的所有类型均列在绑定页面中，并在游戏内测试所有无法在这些页面中查到的成员。页面只列出常用成员，如果调用不存在的成员就会产生错误，该错误会显示在 Lua 控制台中。
3. 确认脚本顶层只运行声明和事件函数，且所有事件函数都是在顶层定义的全局函数。
4. 确认没有硬编码的机密信息（参见[脚本安全指南](/lua/security/)）。
5. 确认仅限所有者执行的调用均以 `IsWornByMe` 或 `IsSpawnedByMe` 为执行条件。
6. 确认脚本只写入预定的存储键，因为私有存储区的数据会跨会话保留。

## 模型无法确定接口时的处理方法 [#when-the-model-is-stuck]

从绑定页面中找出确切的类型名和成员名交给模型，例如 `UnityEngine.Camera` 的 `fieldOfView`，或 `Player.TeleportPlayerTo` 及其参数列表。提供真实名称比描述功能更能帮助模型选准接口。

编写脚本前，先要求模型说明如何在游戏内验证脚本能否正常工作。如果仍无法解决问题，可以尝试另一个模型，因为不同模型容易遗漏的内容也不同。

## 另请参阅 [#see-also]

[Lua 入门](/lua/getting-started/)、[Lua API 参考](/lua/api/)、[上下文与权限](/lua/api/context-and-permissions/)和[脚本安全指南](/lua/security/)。
