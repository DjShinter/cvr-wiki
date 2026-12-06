---
title: "AI 辅助编写 Lua 脚本"
description: "通过系统提示词、API 参考页面和发布前检查清单，将 Claude、Gemini、ChatGPT 或本地模型生成的脚本限制在 ChilloutVR 实际支持的 Lua API 范围内。"
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

语言模型默认按标准 Lua 编写脚本，不熟悉 CVR API 时往往会自行编造接口，也可能调用 `io.open`、`socket.http` 或 `os.execute` 等不可用的接口。将下文的约束加入系统提示词，让模型阅读参考页面，并在发布前对照[绑定目录](/lua/api/bindings/)逐一核对脚本中的调用。

## 系统提示词 [#system-prompt]

将下文的约束设为系统提示词，可写入 Claude 的项目指令、Gemini 的 Gem、ChatGPT 的自定义指令，或 Ollama Modelfile 中的 `SYSTEM` 行。这段提示词只保留必要的上下文，足以避免模型编造大多数不存在的功能。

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

## 供模型查阅的参考页面 [#pages-to-give-the-model]

让模型直接读取下列页面，也可以将页面内容粘贴到对话中。

| 页面 | 参考内容 |
| --- | --- |
| `/lua/api/bindings/` 及其链接的各模块页面 | 按 `require()` 加载的模块列出 Lua 可访问的全部类型。 |
| `/lua/api/context-and-permissions/` | Lua 的访问规则，供模型避开会在运行时抛出异常的调用。 |
| `/lua/api/globals/` | 游戏实际提供的全局名称。 |
| `/lua/api/events/` | 事件函数的名称和参数。 |
| `/lua/api/storage/` | 持久化数据的方式，供模型在需要保存数据时查阅，以免误用 `io.open`。 |
| `/lua/security/` | 模型若试图给硬编码的密码「加密」，可将该页面的内容粘贴到对话中。 |
| `/lua/examples/` 和 `/lua/recipes/` | 脚本示例和常用写法。 |

对于能读取网页的工具，例如启用了网页读取功能的 Claude、可依据检索结果作答的 Gemini 或启用了网页浏览功能的 ChatGPT，可让模型直接打开这些页面，以免它仅凭训练时获得的信息作答。

## 各工具的提示词设置 [#tool-notes]

| 工具 | 用法 |
| --- | --- |
| Claude | 将约束写入项目指令，要求模型先打开参考页面再编写代码，并且只在代码的用意不明确时添加注释。 |
| Gemini | 将约束写入 Gem。Gemini 更容易在对话中转回标准 Lua 的写法，因此对话较长时需要重申约束。 |
| ChatGPT | 将约束写入自定义指令或项目。使用推理模型时，先让它列出准备使用的绑定，通常效果更好。 |
| 本地模型 | 在 Modelfile 中用简短的陈述句写明约束。小模型容易编造 API，可要求模型先列出计划，再编写代码。 |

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

要求模型先列出将加载的模块和将定义的事件函数，待确认后再编写脚本，通常就能在模型把编造的 API 写入代码前发现问题。

## 常见错误 [#common-mistakes]

| 错误用法 | 行为与处理方式 |
| --- | --- |
| `require("socket")`、`require("http")`、`require("CVR.Network")` | ChilloutVR 的 Lua 环境不提供网络功能，因此这些模块均无法加载。 |
| `io.open`、`os.execute` | 这两个函数均不可用。需要持久化数据时使用 `Storage`，需要获取时间时使用 `UnityEngine.Time` 或 `os.time()`。 |
| `pcall`／`error` | 游戏不会加载错误处理库，因此应先检查值，再执行调用，例如用 `IsValid` 判断值是否有效。 |
| `debug.*`、`load`、`loadstring` | 游戏不提供这些接口。 |
| 将全局名称写成小写，或使用了不存在的名称（`players`、`boundObjects`、`PublicBin`） | 实际可用的名称见[全局对象](/lua/api/globals/)。 |
| 使用长时间运行的协程计时 | Lua 脚本由事件驱动，因此更适合在 `Update()` 中更新计时器。 |
| 在运行时改写已绑定类型的行为 | Lua 将包装后的 Unity 和 CVR 对象视为 userdata，因此对这些对象调用 `setmetatable` 会失败。 |

## 发布前检查清单 [#checklist-before-you-ship]

1. 核对每处 `require(...)`，确保加载的是八个受支持的模块之一。
2. 对照绑定参考逐一核对方法调用，并将脚本连同绑定页面发给模型，让它标出无法在文档中找到对应绑定的调用。
3. 检查脚本顶层，确保其中只有声明和事件函数的定义。
4. 检查脚本，确认其中没有硬编码的机密信息（参见[脚本安全指南](/lua/security/)）。
5. 核对仅限所有者执行的调用，确认均以 `IsWornByMe` 或 `IsSpawnedByMe` 为执行条件。
6. 检查脚本写入的存储键，确保只写入预定的键，因为私有存储区的数据会保留到后续会话。

## 为什么模型仍无法确定应使用的 API？ [#when-the-model-is-stuck]

从绑定文档中查找对应包装类的名称，例如 `_LUAINSTANCE_ScriptedCamera`，并把类名交给模型。直接提供实际类名，比描述类的用途更有助于模型找到对应的接口。

让模型在动笔前先说明如何在游戏中验证脚本是否正常工作。如果仍无进展，可以换用其他模型，因为各模型容易遗漏或误判的地方不同。

## 另请参阅 [#see-also]

[Lua 入门](/lua/getting-started/)、[Lua API 参考](/lua/api/)、[上下文与权限](/lua/api/context-and-permissions/)和[脚本安全指南](/lua/security/)。
