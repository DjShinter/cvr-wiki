---
title: "用 AI 辅助编写 Lua 脚本"
description: "用系统提示词、参考页面和发布前检查清单，让 Claude、Gemini、ChatGPT 或本地模型只使用 ChilloutVR 实际提供的 Lua API。"
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

语言模型默认会写标准 Lua。遇到不熟悉的 CVR API 时，它们可能会凭空编造接口，或者用上 `io.open`、`socket.http` 或 `os.execute`。要让模型用对接口，把下面的约束贴进系统提示词，让模型阅读参考页面，并在发布前对照[绑定目录](/lua/api/bindings/)逐一核对调用。

## 系统提示词

把下面这段文字放在工具的系统提示词里，例如 Claude 项目的指令、Gemini 的 Gem、ChatGPT 的自定义指令，或 Ollama Modelfile 的 `SYSTEM` 行。这些基本约束足以避免模型编造大部分功能。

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

## 给模型的参考页面

让模型读取这些页面，或者自己把页面内容贴到对话里。

| 页面 | 模型能从中查到什么 |
| --- | --- |
| `/lua/api/bindings/` 及其中链接的模块页面 | Lua 能访问的所有类型，按 `require()` 加载的模块分类。 |
| `/lua/api/context-and-permissions/` | 访问规则。不了解这些规则，模型写出的调用可能会在运行时抛出异常。 |
| `/lua/api/globals/` | 实际可用的全局名称。 |
| `/lua/api/events/` | 事件函数名及其参数。 |
| `/lua/api/storage/` | 如何持久化数据，避免模型用上 `io.open`。 |
| `/lua/security/` | 如果模型想给硬编码的密码「加密」，就把这页贴给它。 |
| `/lua/examples/` 和 `/lua/recipes/` | 可以参考的实际写法。 |

如果你的工具能浏览网页，例如 Claude 的网页读取功能、Gemini 的 grounding 或 ChatGPT 的浏览功能，就让它直接打开这些地址，避免只凭训练时学到的内容回答。

## 各工具的用法

| 工具 | 用法 |
| --- | --- |
| Claude | 把这段约束放进项目指令。让它先打开参考网址再写代码，只有在代码的用意不明显时才加注释。 |
| Gemini | 把这段约束放进 Gem。Gemini 比较容易写回标准 Lua，对话较长时记得重申约束。 |
| ChatGPT | 使用自定义指令或项目。如果用的是推理模型，可以先让它列出打算使用的绑定。 |
| 本地模型 | 在 Modelfile 里用简短直白的句子写清约束。小模型容易编造 API，可以让它分两步完成，先列计划，再写代码。 |

## 请求模板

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

先让模型列出要用的模块和事件，等你确认后再动笔。这样通常能在编造的 API 被写进代码之前发现问题。

## 常见错误

| 错误写法 | 实际情况 |
| --- | --- |
| `require("socket")`、`require("http")`、`require("CVR.Network")` | Lua 不提供网络功能，这些模块都加载不了。 |
| `io.open`、`os.execute` | 这两个函数不可用。用 `Storage` 持久化数据，用 `UnityEngine.Time` 或 `os.time()` 获取时间。 |
| `pcall`／`error` | 错误处理库没有加载。调用前先检查值，例如用 `IsValid` 确认值有效。 |
| `debug.*`、`load`、`loadstring` | 这些都不可用。 |
| 把全局名称写成小写，或凭空编造名称（`players`、`boundObjects`、`PublicBin`） | 到[全局对象](/lua/api/globals/)查实际名称。 |
| 用长时间运行的协程来计时 | 脚本由事件驱动，用 `Update()` 中的计时器更合适。 |
| 在运行时修改已绑定类型的行为 | 封装后的 Unity 和 CVR 对象是 userdata，对它们调用 `setmetatable` 会失败。 |

## 发布前检查清单

1. 确认每处 `require(...)` 加载的都是八个可用模块之一。
2. 确认每个方法调用都能在绑定参考中查到。把脚本和绑定页面一起发回给模型，让它标出查不到出处的调用。
3. 确认脚本顶层只有声明和事件函数。
4. 确认没有硬编码的机密信息（参见[安全](/lua/security/)）。
5. 确认只允许所有者执行的调用都先检查 `IsWornByMe` 或 `IsSpawnedByMe`。
6. 确认脚本只写入你指定的存储键，因为私有存储区中的数据会跨会话保留。

## 模型卡住时

把包装类的名称告诉它。绑定页面列出了 `_LUAINSTANCE_ScriptedCamera` 等包装类，直接给出实际类名，比描述类的用途更能帮模型找到对应接口。

写脚本前，先问模型怎样在游戏中验证脚本是否正常工作。如果它还是答不上来，可以换个模型试试，各个模型不熟悉的地方不同。

## 另请参阅

[入门](/lua/getting-started/)、[API 参考](/lua/api/)、[上下文与权限](/lua/api/context-and-permissions/)和[安全指南](/lua/security/)。
