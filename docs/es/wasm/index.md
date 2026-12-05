---
title: Scripts de WASM
description: Cómo ejecuta ChilloutVR tus scripts de C# como módulos de WebAssembly en un entorno aislado con Wasmtime, y dónde consultar la arquitectura, la creación de scripts, los permisos, la referencia de la API y los ejemplos.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR ejecuta tus scripts de C# como módulos de WebAssembly dentro de un entorno de ejecución Wasmtime integrado. El CCK los compila con las herramientas NativeAOT de la versión preliminar de .NET 10 y con WASI SDK 25. El cliente carga un módulo por raíz de contenido, es decir, uno por mundo, objeto generable o avatar. Los mundos tienen acceso a toda la API. Los objetos generables y los avatares usan un conjunto más reducido que excluye la creación de objetos, los ajustes globales y los servicios de mundo.

Esta sección describe CCK 4.0.3-Preview.2-WASM (módulo de WASM 0.0.86) y la versión del juego del 28 de noviembre de 2026 en la rama public-scripting (ID de compilación 27001621).

> El contenido con WASM ya funciona en la rama public-scripting, que sigue la versión estable, y en public-nightly, pero el CCK con WASM que lo compila sigue en pruebas cerradas. Está previsto que WASM sustituya a Lua para los scripts de CVR. Tanto la API disponible como las herramientas de compilación siguen cambiando entre versiones del CCK.

## Scripts de mundo, de objeto generable y de avatar

| | Mundo | Objeto generable | Avatar |
| --- | --- | --- | --- |
| Enlazador del anfitrión | Enlazador de mundos | Enlazador de objetos generables | Enlazador de objetos generables |
| Presupuesto de cómputo por llamada | 10 a 200 ms | 2 a 50 ms | 2 a 50 ms |
| Creación de objetos con `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture` | Sí | No | No |
| Ajustes globales de renderizado, física, tiempo y calidad | Sí | No | No |
| `Input`, shaders de cómputo, `Graphics` | Sí | No | No |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Sí | No | No |
| API de Player, Prop, Portal, Networking y LocalPlayer | Sí | Sí | Solo miembros sin comprobación de acceso (los métodos de lectura y `Networking`) |
| Miembros de Unity con comprobación de acceso (casi todos, incluido `transform.position`) | Sí | Sí, en los destinos que permite la comprobación | No, lanzan una excepción |
| Contexto de propietario | `Any` | `Self` en el cliente de quien lo generó, `Other` en los demás | `None` en esta versión |

Si haces una llamada exclusiva de mundos desde un objeto generable o un avatar, el script compila y se carga, pero la llamada no hace nada. En la versión actual del juego, un script de avatar lanza una excepción al usar cualquier miembro con comprobación de acceso. En Unity, los únicos miembros sin esa comprobación son `Debug.Log*`, `Object.ToString` y `Object.GetHashCode`. En un avatar funcionan unos 137 miembros enlazados, en su mayoría métodos de lectura de CVR. Consulta [Arquitectura](architecture.md) y [Permisos](permissions.md).

Si vas a escribir un script para un objeto generable, empieza con la [Guía de scripts para objetos generables](/wasm/prop-scripting/). Ahí puedes ver qué llamadas admite un objeto generable, cómo apuntar y lanzar un rayo desde el punto de vista del jugador, cómo detectar clics y qué llamadas no hacen nada ni avisan de ello.

## Antes de escribir código

Algunos miembros de Unity carecen de enlace y otros son exclusivos de mundos. Puedes compilar un script que use uno de ellos. Al ejecutar esa llamada, puede devolverte `0`, `false`, un vector cero o una referencia distinta de `null` que falla la primera vez que la usas. Ninguno de estos casos deja un error en el registro. Antes de usar un miembro, consulta su página en la [Referencia de tipos](/wasm/api/types/) o búscalo en el [Explorador de enlaces de la API](/wasm/api/bindings-surface/). Lee también la página de tu tipo de contenido para saber si el miembro se comporta como en Unity. La tabla recoge las dudas en las que más se equivocan los creadores y los asistentes de IA.

| Pregunta | Respuesta en la versión actual del juego |
| --- | --- |
| ¿Puede un objeto generable leer el mouse o el teclado? | `UnityEngine.Input` es exclusivo de mundos. Lee `CVR.CVRInput`. En modo escritorio, el botón izquierdo del mouse corresponde a `InteractRight` y el derecho a `GripRight`. Consulta [Entrada de CVR](/wasm/api/cvr-input/). |
| ¿Se disparan `OnMouseDown` y los demás eventos `OnMouse*`? | No, en ningún tipo de contenido. Consulta [Eventos](/wasm/events/). |
| ¿Puede un objeto generable lanzar un rayo? | Sí. Todas las consultas de `Physics` están enlazadas para los objetos generables, incluidas las sobrecargas con `Ray` y `QueryTriggerInteraction`. Solo cambiar `Physics.gravity` es exclusivo de mundos. |
| ¿Desde dónde apunta un objeto generable? | Desde `Camera.main`, que admite solo lectura, o desde `LocalPlayer.PlayerObject.GetViewPoint()` si la cámara no está disponible. |
| ¿Quién ejecuta el código de entrada? | Todos los clientes ejecutan el script. Procesa la entrada solo si se cumple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. La condición es verdadera únicamente en el cliente de quien generó el objeto. |
| ¿Puede un objeto generable crear objetos o agregar componentes? | No. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` y todos los constructores de texturas son implementaciones vacías en un objeto generable. Incluye todo en el objeto generable y actívalo o desactívalo según haga falta. Los objetos pequeños que contienen valores, como `new MaterialPropertyBlock()` y `new Keyframe(...)`, sí funcionan. |
| ¿Qué puede llamar un script de avatar? | Solo los miembros sin comprobación de acceso. Esto incluye los métodos de lectura de CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` y los de `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` y `Debug.Log*`. Todo lo demás, incluidos `transform.position` y `SetActive`, lanza `WasmAccessDeniedException` en la versión actual. `GetOwnerContext()` devuelve `None` y los mensajes de la copia de quien lleva el avatar nunca llegan a los demás clientes. Pon la lógica visible para otros jugadores o sincronizada en red en un objeto generable unido al avatar. Consulta [Mostrar y ocultar accesorios](/wasm/examples/avatar/accessory-toggle/). |
| ¿Funciona `Rigidbody.velocity`? | No. La versión actual del juego retiró los nombres de Unity 2022 que aún ofrece el módulo del CCK (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` y unos 110 más). Los nombres de Unity 6, como `linearVelocity`, tampoco están enlazados. Las llamadas compilan, pero no hacen nada y devuelven valores predeterminados, incluso en mundos. Lee la velocidad con `rb.GetPointVelocity(rb.worldCenterOfMass)` y cámbiala con `AddForce(..., ForceMode.VelocityChange)`. Consulta [API no expuesta](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| ¿Puede un script controlar un CVR Wheel Hub Controller? | Los componentes de vehículos del CCK carecen de enlaces de WASM. Usa un Animator para controlar sus entradas, lee la rapidez con un CVR Parameter Stream o controla `WheelCollider` desde el script. Consulta [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| ¿Puede un mundo guardar archivos? | Sí, con `FileStorage` cuando el usuario concede `FileStorageApiAllowed`. En la versión actual del juego también hace falta `FileStorageReadRawFiles` para crear archivos. El editor, al probar el script, usa código de almacenamiento más reciente, en el que este fallo ya no se presenta. Consulta [Almacenamiento de archivos](/wasm/file-storage/#differences-in-the-current-game-build). |
| ¿Reciben los jugadores que entran tarde los mensajes de red anteriores? | No. Pide al propietario el estado actual en `Start`. Consulta [Red](/wasm/networking/). |

## Cómo leer estas páginas como texto plano

Cada página tiene una copia en Markdown en la misma dirección con `.md` al final, por ejemplo https://cvr.wiki/wasm/events.md o https://cvr.wiki/wasm/prop-scripting.md. Si solicitas la dirección habitual con `Accept: text/markdown`, recibes la misma copia. https://cvr.wiki/llms.txt lista todas las páginas, y https://cvr.wiki/wasm/llms-full.txt y https://cvr.wiki/wasm/api/llms-full.txt reúnen secciones enteras en un solo archivo. Usa estas copias si una herramienta solo te devuelve un resumen de la página renderizada u omite los bloques de código.

## Organización de esta sección

### Primeros pasos

Con [Inicio rápido](/wasm/quickstart/) puedes poner en marcha un script de «Hello, world!» en cinco minutos. Si quieres ayuda de una herramienta de IA, lee [Creación de scripts con ayuda de IA](/wasm/ai-assisted-authoring/) y usa el [Generador de prompts](/wasm/prompt-builder/).

### Conceptos

| Página | Qué explica |
| --- | --- |
| [Convenciones de la API](/wasm/api-conventions/) | API basada en métodos, espacios de nombres y convenciones de nombres. |
| [Arquitectura](/wasm/architecture/) | Integración de Wasmtime, enlazadores de mundos y objetos generables, y un almacén de Wasmtime por raíz de contenido. |
| [Ciclo de vida durante la ejecución](/wasm/runtime-lifecycle/) | Carga, instanciación, despacho de eventos y liberación de recursos. |
| [Creación de scripts](/wasm/authoring/) | Cómo crear una subclase de `WasmBehaviour`, cómo se detectan los eventos y para qué sirve `CCKWasmProjectDescriptor`. |
| [Eventos](/wasm/events/) | Eventos de Unity, de física y del juego. |
| [Permisos](/wasm/permissions/) | Qué ofrece cada enlazador y cómo se comprueban el propietario y el alcance. |
| [Permisos del mundo](/wasm/world-permissions/) | Funciones que requieren autorización del usuario (identidad, almacenamiento y dominios HTTP). |
| [Serialización](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` y valores predeterminados. |
| [Límites](/wasm/limits/) | Presupuesto de cómputo, protecciones y cuotas. |
| [Reconexión de eventos de Unity](/wasm/unity-events-rewiring/) | Cómo llega `Button.onClick` a tu script. |

Si algo falla, consulta [Solución de problemas](/wasm/troubleshooting/), [Errores de compilación y depuración](/wasm/errors-and-debugging/) y el [Validador de scripts](/wasm/validator/). Si vienes de VRChat, lee [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/).

### Compilación

[Proceso de compilación](/wasm/build-pipeline/) explica cómo se genera `WasmModule.csproj`, qué hace el paso `dotnet publish` y cómo se instalan las herramientas cuando hacen falta.

### Entrada y salida

[Red](/wasm/networking/) explica `SendType`, cómo se agrupan los mensajes en lotes, los presupuestos de envío y las sondas. [Almacenamiento de archivos](/wasm/file-storage/) explica cómo guarda archivos cada mundo en un almacén de pares clave-valor y cómo funcionan las cuotas.

### Rendimiento

[Rendimiento](/wasm/performance/) explica el costo de las llamadas entre el módulo y el anfitrión, el uso de cachés, la agrupación en lotes y cómo reducir las asignaciones de memoria.

### Referencia de la API

Empieza por la [Referencia de la API](/wasm/api/).

| Página | Qué explica |
| --- | --- |
| [Explorador de enlaces de la API](/wasm/api/bindings-surface/) | Todos los tipos de Unity enlazados, con los exclusivos de mundos señalados. |
| [Funciones del anfitrión de CVR](/wasm/api/cvr-bindings/) | El módulo de importación `CVR` (`Player_fn_GetUserId_1` y las demás funciones). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movimiento y física del jugador local. |
| [API de UnityEngine](/wasm/api/unity-surface/) | Cómo se generan, se reparten y se protegen los enlaces de Unity. |
| [API no expuesta](/wasm/api/not-exposed/) | Qué funciones quedan fuera del entorno aislado y qué puedes usar en su lugar. |

### Ejemplos

El [índice de ejemplos](/wasm/examples/) reúne ejemplos por contexto para [avatares](/wasm/examples/avatar/), [objetos generables](/wasm/examples/prop/) y [mundos](/wasm/examples/world/), además de [adaptaciones de UdonSharp](/wasm/examples/ports/). En [Ejemplos de la comunidad](/wasm/community-examples/) encontrarás scripts de otros creadores.

## Código de referencia

En el juego, el entorno de ejecución del anfitrión está en el espacio de nombres `WasmScripting` de `Assembly-CSharp.dll` (la máquina virtual, los enlaces y las protecciones) y en `ABI_RC.Systems.WasmScripting` (la conexión con el sistema de carga de contenido y la página de permisos). Los enlaces de Unity que se generan quedan en `WasmScripting.Bindings.*`.

En el CCK, el código del editor y de compilación se compila en `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). La copia del entorno de ejecución, los atributos, las enumeraciones, las implementaciones vacías y los enlaces se compilan en `Assembly-CSharp.dll`, principalmente en los espacios de nombres `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` y `CVR`.

El CCK incluye Wasmtime en `Assets/CVR.CCK.Wasm/Wasmtime/`, con `CVR.Wasmtime.dll` y los entornos de ejecución nativos para `win-x64` y `android-aarch64`.
