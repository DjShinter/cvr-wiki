---
title: "Escribir scripts con ayuda de la IA"
description: "Cómo hacer que Claude, Gemini, ChatGPT o los modelos locales usen la API de Lua de ChilloutVR: un prompt de sistema, páginas de referencia y comprobaciones antes de publicar."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Los modelos de lenguaje escriben Lua estándar de forma predeterminada. Si desconocen la API de CVR, se la inventan y recurren a elementos como `io.open`, `socket.http` u `os.execute`. Para evitarlo, pega el bloque de restricciones de abajo en el prompt de sistema, dale al modelo las páginas de referencia y comprueba cada llamada en el [catálogo de enlaces de la API](/lua/api/bindings/) antes de publicar.

## Prompt de sistema

Pega el siguiente bloque donde tu herramienta reciba las instrucciones de sistema. Puede ser un proyecto de Claude, un Gem de Gemini, las instrucciones personalizadas de ChatGPT o la línea `SYSTEM` de un Modelfile de Ollama. Este es el contexto mínimo para evitar que el modelo invente la mayoría de las funciones.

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

## Páginas de referencia para el modelo

Pide al modelo que abra estas páginas o pégalas tú en la conversación.

| Página | Qué le aporta al modelo |
| --- | --- |
| `/lua/api/bindings/` y las páginas de los módulos enlazados | Todos los tipos a los que Lua puede acceder, agrupados por el módulo que se carga con `require()`. |
| `/lua/api/context-and-permissions/` | Las reglas de acceso. Sin ellas, el modelo escribe llamadas que lanzan excepciones durante la ejecución. |
| `/lua/api/globals/` | Los nombres de las variables globales que sí existen. |
| `/lua/api/events/` | Los nombres y argumentos de las funciones de evento. |
| `/lua/api/storage/` | Cómo guardar datos persistentes sin recurrir a `io.open`. |
| `/lua/security/` | Pégala si el modelo intenta «cifrar» una contraseña escrita directamente en el código. |
| `/lua/examples/` y `/lua/recipes/` | Ejemplos completos de soluciones habituales. |

Si tu herramienta puede consultar la web (Claude con acceso web, Gemini con fuentes web o ChatGPT con navegación), pídele que abra estas URL. Así podrá consultar la referencia directamente.

## Ajustes según la herramienta

| Herramienta | Indicaciones |
| --- | --- |
| Claude | Pega el bloque en las instrucciones de un proyecto. Pídele que abra las URL de referencia antes de escribir y que comente el código solo cuando el motivo de una decisión no sea evidente. |
| Gemini | Pon el bloque en un Gem. Gemini vuelve a usar Lua estándar con más facilidad, así que repite las restricciones en conversaciones largas. |
| ChatGPT | Usa las instrucciones personalizadas o un proyecto. Con los modelos de razonamiento, conviene pedir primero una lista de los enlaces de la API que piensan usar. |
| Modelos locales | Escribe instrucciones breves y directas en el Modelfile. Los modelos pequeños tienden a inventar API. Ayuda pedirles que primero hagan un plan y luego escriban el código. |

## Plantilla de solicitud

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

Pídele al modelo que enumere primero los módulos y eventos y que espere tu confirmación. Así puedes detectar la mayoría de las funciones inventadas antes de que lleguen al código.

## Errores comunes

| Error | Qué sucede |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ninguno de estos módulos se carga porque Lua no tiene acceso a la red. |
| `io.open`, `os.execute` | Estas funciones no están disponibles. Usa `Storage` para guardar datos persistentes y `UnityEngine.Time` u `os.time()` para consultar el tiempo. |
| `pcall` / `error` | La biblioteca de manejo de errores no se carga. Comprueba los valores antes de llamar a una función, por ejemplo con `IsValid`. |
| `debug.*`, `load`, `loadstring` | Estas funciones no están disponibles. |
| Variables globales en minúscula o inventadas (`players`, `boundObjects`, `PublicBin`) | Consulta los nombres correctos en [Variables globales](/lua/api/globals/). |
| Corrutinas largas para controlar el tiempo | El script funciona por eventos, así que conviene controlar el tiempo con temporizadores en `Update()`. |
| Modificar tipos enlazados durante la ejecución | Los objetos de Unity y CVR que exponen las clases envolventes son datos de usuario de Lua (userdata). Si intentas aplicarles `setmetatable`, la llamada falla. |

## Comprobaciones antes de publicar

1. Comprueba que cada llamada a `require(...)` use uno de los ocho módulos disponibles.
2. Comprueba que todos los métodos que llamas aparezcan en la referencia de enlaces de la API. Vuelve a darle al modelo el script junto con la página de referencia y pídele que señale cualquier llamada que no pueda verificar.
3. Deja solo declaraciones y funciones de evento en el nivel superior.
4. Evita escribir secretos directamente en el código. Consulta [Seguridad](/lua/security/).
5. Protege las llamadas reservadas al propietario con `IsWornByMe` o `IsSpawnedByMe`.
6. Comprueba que el script escriba solo las claves de almacenamiento que quieres modificar. Los datos del almacén privado se conservan entre sesiones.

## Si el modelo se atasca

Dale el nombre de la clase envolvente. Las páginas de enlaces de la API enumeran clases como `_LUAINSTANCE_ScriptedCamera`. Con el nombre exacto, el modelo puede identificar la clase con más facilidad que con una descripción.

Antes de que escriba el script, pregúntale cómo comprobarías en el juego que funciona. Si eso tampoco ayuda, prueba con otro modelo. Cada uno tiene dificultades distintas.

## Véase también

[Primeros pasos](/lua/getting-started/), [Referencia de la API](/lua/api/), [Contexto y permisos](/lua/api/context-and-permissions/) y [Guía de seguridad](/lua/security/).
