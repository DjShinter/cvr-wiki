---
title: "Creación de scripts con ayuda de IA"
description: "Prompt de sistema, páginas de referencia y comprobaciones para que Claude, Gemini, ChatGPT y los modelos locales se ajusten a la API de Lua de ChilloutVR antes de publicar un script."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Los modelos de lenguaje generan código en Lua estándar por defecto y, cuando desconocen la API de CVR, se inventan una y recurren a funciones como `io.open`, `socket.http` u `os.execute`. Para que el código se ajuste a la API, conviene incorporar al prompt de sistema las restricciones del bloque siguiente, facilitar al modelo las páginas de referencia y cotejar cada llamada con el [catálogo de enlaces de la API](/lua/api/bindings/) antes de publicar el script.

## Prompt de sistema [#system-prompt]

El bloque siguiente se añade donde la herramienta recibe las instrucciones de sistema, ya sea en un proyecto de Claude, en un Gem de Gemini, en las instrucciones personalizadas de ChatGPT o en la línea `SYSTEM` de un Modelfile de Ollama. Aporta el contexto mínimo para evitar la mayoría de las invenciones del modelo sobre la API.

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

## Páginas de referencia para el modelo [#pages-to-give-the-model]

Se puede pedir al modelo que abra estas páginas o pegar su contenido directamente en la conversación.

| Página | Información para el modelo |
| --- | --- |
| `/lua/api/bindings/` y las páginas enlazadas de cada módulo | Catálogo completo de los tipos disponibles en Lua, agrupados por el módulo que se carga con `require()`. |
| `/lua/api/context-and-permissions/` | Reglas de acceso que el modelo necesita para evitar llamadas que lancen excepciones durante la ejecución. |
| `/lua/api/globals/` | Nombres exactos de las variables globales disponibles. |
| `/lua/api/events/` | Nombres de las funciones de evento y argumentos que reciben. |
| `/lua/api/storage/` | Mecanismo de persistencia para que el modelo guarde datos sin recurrir a `io.open`. |
| `/lua/security/` | Referencia que conviene pegar en la conversación si el modelo intenta «cifrar» una contraseña escrita directamente en el código. |
| `/lua/examples/` y `/lua/recipes/` | Patrones de uso ilustrados con ejemplos completos. |

Si la herramienta puede consultar la web, como Claude con acceso a páginas web, Gemini con respuestas basadas en fuentes web o ChatGPT con navegación, conviene pedirle que abra estas URL para que pueda consultar la documentación directamente y evitar que la respuesta dependa de lo aprendido durante el entrenamiento.

## Uso según la herramienta [#tool-notes]

| Herramienta | Indicaciones |
| --- | --- |
| Claude | El bloque se añade a las instrucciones de un proyecto. Conviene pedir a Claude que abra las URL de referencia antes de escribir el código y que solo añada comentarios cuando el motivo de una decisión no sea evidente. |
| Gemini | El bloque se añade a un Gem. Como Gemini tiende a volver antes a Lua estándar, conviene repetir las restricciones en las conversaciones largas. |
| ChatGPT | El bloque se añade a las instrucciones personalizadas o a un proyecto. Los modelos de razonamiento suelen dar buenos resultados si primero se les pide que enumeren los enlaces de la API que prevén usar. |
| Modelos locales | El bloque del Modelfile debe ser breve y formular las restricciones de forma declarativa. Como los modelos pequeños tienden a inventar API, ayuda pedirles que planifiquen el trabajo primero y escriban el código después. |

## Plantilla de solicitud [#request-template]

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

Si el modelo enumera primero los módulos y los eventos que prevé usar y espera a que se confirme la lista, se puede detectar la mayoría de los elementos inventados de la API antes de que aparezcan en el código.

## Errores comunes [#common-mistakes]

| Error | Comportamiento |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua no ofrece acceso a la red, por lo que ninguna de estas llamadas carga un módulo. |
| `io.open`, `os.execute` | Estas funciones no están disponibles. Para guardar datos se usa `Storage` y, para consultar el tiempo, `UnityEngine.Time` u `os.time()`. |
| `pcall` / `error` | Como la biblioteca de gestión de errores no se carga, se comprueban los valores antes de invocar la función, por ejemplo con `IsValid`. |
| `debug.*`, `load`, `loadstring` | Funciones no disponibles. |
| Nombres de variables globales en minúscula o inventados (`players`, `boundObjects`, `PublicBin`) | Los nombres disponibles figuran en [Variables globales](/lua/api/globals/). |
| Corrutinas de larga duración para controlar cuándo se ejecuta una acción | Como el script se rige por eventos, los temporizadores en `Update()` se ajustan mejor a su funcionamiento. |
| Modificación de tipos expuestos durante la ejecución | Las clases envolventes exponen los objetos de Unity y CVR como valores userdata de Lua, por lo que falla cualquier llamada a `setmetatable` sobre ellos. |

## Comprobaciones antes de publicar [#checklist-before-you-ship]

1. Verificar que cada llamada a `require(...)` indique uno de los ocho módulos que se pueden cargar.
2. Comprobar que todos los métodos invocados figuren en la referencia de enlaces de la API. Para detectar llamadas que el modelo no pueda verificar, volver a pasarle el script junto con la página de referencia y pedirle que las señale.
3. Limitar el nivel superior a las declaraciones y las funciones de evento.
4. Comprobar que no haya secretos escritos directamente en el código, según se explica en [Seguridad](/lua/security/).
5. Comprobar que las llamadas reservadas al propietario estén protegidas con `IsWornByMe` o `IsSpawnedByMe`.
6. Verificar que el script solo escriba en las claves de almacenamiento previstas, ya que los datos del almacén privado se conservan entre sesiones.

## ¿Qué hacer si el modelo no logra resolver la solicitud? [#when-the-model-is-stuck]

Conviene indicar el nombre exacto de la clase envolvente, ya que el modelo la identifica con más facilidad por su nombre que por una descripción. Las páginas de enlaces de la API incluyen nombres como `_LUAINSTANCE_ScriptedCamera`.

Antes de que el modelo escriba el script, se le puede pedir que explique cómo comprobar su funcionamiento en el juego. Si tampoco así se resuelve la solicitud, conviene probar otro modelo, pues cada uno tiene limitaciones distintas.

## Referencias relacionadas [#see-also]

[Primeros pasos](/lua/getting-started/), [Referencia de la API](/lua/api/), [Contexto y permisos](/lua/api/context-and-permissions/) y [Guía de seguridad](/lua/security/).
