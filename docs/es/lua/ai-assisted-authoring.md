---
title: "Creación de scripts con ayuda de IA"
description: "Prompt de sistema, páginas de referencia y comprobaciones previas a la publicación para que Claude, Gemini, ChatGPT y los modelos locales se ajusten a la API real de Lua de ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Por defecto, los modelos de lenguaje escriben código en Lua estándar. Cuando desconocen la API de CVR, tienden a inventar funciones y a recurrir a otras como `io.open`, `socket.http` u `os.execute`. Para evitarlo, conviene adoptar tres hábitos: incorporar el bloque de restricciones que figura a continuación al prompt de sistema, proporcionar al modelo las páginas de referencia y cotejar cada llamada con el [catálogo de enlaces de la API](/lua/api/bindings/) antes de publicar el script.

## Prompt de sistema [#system-prompt]

El siguiente bloque se añade al apartado que la herramienta utiliza como prompt de sistema, ya sea en un proyecto de Claude, un Gem de Gemini, las instrucciones personalizadas de ChatGPT o la línea `SYSTEM` de un Modelfile de Ollama. Contiene el contexto mínimo necesario para evitar que el modelo invente la mayoría de esas funciones.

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

## Páginas de referencia para el modelo [#pages-to-give-the-model]

Se puede pedir al modelo que consulte estas páginas o pegar su contenido directamente en la conversación.

| Página | Información para el modelo |
| --- | --- |
| `/lua/api/bindings/` y las páginas enlazadas de los módulos | Todos los tipos a los que puede acceder Lua, agrupados por módulo de `require()`, junto con sus miembros habituales. |
| `/lua/api/context-and-permissions/` | Qué puede modificar un script y quién lo ejecuta. Sin esta información, el modelo escribe llamadas que fallan durante la ejecución y detienen el script. |
| `/lua/api/globals/` | Los nombres reales de las variables globales. |
| `/lua/api/events/` | Los nombres de las funciones de evento y los argumentos que reciben. |
| `/lua/api/storage/` | El mecanismo de persistencia, para evitar que el modelo recurra a `io.open`. |
| `/lua/security/` | Conviene incluir esta página cuando el modelo intenta «cifrar» una contraseña escrita directamente en el código. |
| `/lua/examples/` y `/lua/recipes/` | Patrones de uso con ejemplos desarrollados. |

Si la herramienta puede consultar la web (Claude con acceso a páginas web, Gemini con respuestas basadas en fuentes web o ChatGPT con navegación), conviene pedirle que abra estas URL en lugar de depender de lo aprendido durante su entrenamiento.

## Uso según la herramienta [#tool-notes]

| Herramienta | Indicaciones |
| --- | --- |
| Claude | Se añade el bloque a las instrucciones de un proyecto. Conviene pedir al modelo que consulte las URL de referencia antes de escribir y que añada comentarios solo cuando el motivo de una decisión no resulte evidente. |
| Gemini | Se utiliza un Gem para el bloque. Gemini tiende a volver antes a Lua estándar, por lo que conviene repetir las restricciones en conversaciones largas. |
| ChatGPT | Se utilizan las instrucciones personalizadas o un proyecto. Los modelos de razonamiento suelen funcionar bien si primero se les pide que enumeren los enlaces de la API que tienen previsto utilizar. |
| Modelos locales | Conviene mantener un bloque breve y declarativo en el Modelfile. Los modelos pequeños tienden a inventar API, y ayuda formular la solicitud en dos fases, primero la planificación y después la escritura del código. |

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

Pedir al modelo que enumere primero los módulos y los eventos y espere a que se confirme la lista permite detectar la mayoría de las API inventadas antes de que aparezcan en el código.

## Errores comunes [#common-mistakes]

| Error | Comportamiento |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ninguna de estas llamadas carga un módulo, porque Lua no dispone de acceso a la red. |
| `io.open`, `os.execute` | No están disponibles. Para la persistencia se utiliza `Storage` y, para consultar el tiempo, `UnityEngine.Time` u `os.time()`. |
| `pcall` / `xpcall` | No están disponibles. Existen `error` y `assert`, pero no hay forma de capturar los errores que generan, por lo que detienen el script. Se deben comprobar los valores (por ejemplo, con `IsValid`) antes de realizar la llamada. |
| `debug.*`, `load`, `loadstring` | No están disponibles. |
| Nombres de variables globales en minúsculas o inventados (`players`, `boundObjects`, `PublicBin`) | Los nombres reales figuran en [Variables globales](/lua/api/globals/). |
| Bucles largos o corrutinas para controlar tiempos | Cada llamada a un evento tiene un límite de 1 segundo. Si se supera, el script se detiene. Para medir el tiempo transcurrido se utiliza `Update()` con `UnityEngine.Time.deltaTime`. |
| Modificación de objetos de Unity o del juego durante la ejecución (monkey patching) | Son valores userdata y `setmetatable` solo funciona con tablas. |

## Comprobaciones antes de publicar [#checklist-before-you-ship]

1. Verificar que cada llamada a `require(...)` corresponda a uno de los ocho módulos que se pueden cargar.
2. Comprobar que todos los tipos que utiliza el script figuren en las páginas de enlaces de la API y que se hayan probado en el juego los miembros que no aparezcan en ellas. Estas páginas enumeran los miembros habituales, aunque no todos, y cualquier miembro inexistente genera un error visible en la consola de Lua.
3. Limitar el código que se ejecuta en el nivel superior a las declaraciones y las funciones de evento, y comprobar que todas las funciones de evento sean globales y se definan en ese nivel.
4. Comprobar que no haya secretos escritos directamente en el código (véase [Seguridad](/lua/security/)).
5. Comprobar que las llamadas reservadas al propietario estén protegidas con `IsWornByMe` o `IsSpawnedByMe`.
6. Verificar que el script solo escriba en las claves de almacenamiento previstas, porque los datos del almacén privado se conservan entre sesiones.

## Dificultades del modelo [#when-the-model-is-stuck]

Conviene facilitar al modelo los nombres exactos de los tipos y miembros que aparecen en las páginas de enlaces de la API, por ejemplo `UnityEngine.Camera` con `fieldOfView`, o `Player.TeleportPlayerTo` con su lista de argumentos. Un nombre real orienta al modelo mucho mejor que una descripción.

Antes de que escriba el script, se le puede pedir que explique cómo comprobar en el juego que funciona. Si esto tampoco ayuda, conviene probar otro modelo, ya que cada uno tiene limitaciones distintas.

## Referencias relacionadas [#see-also]

[Primeros pasos](/lua/getting-started/), [Referencia de la API](/lua/api/), [Contexto y permisos](/lua/api/context-and-permissions/) y [Guía de seguridad](/lua/security/).
