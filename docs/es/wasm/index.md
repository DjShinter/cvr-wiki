---
title: Scripts de WASM
description: Ejecución aislada de scripts de C# como módulos WebAssembly en ChilloutVR con Wasmtime, con recursos sobre arquitectura, creación de scripts, permisos, API y ejemplos.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

ChilloutVR ejecuta los scripts de C# como módulos WebAssembly en el entorno de ejecución integrado de Wasmtime. El CCK los compila con las herramientas NativeAOT de la versión preliminar de .NET 10 y con WASI SDK 25, y el cliente carga un módulo por raíz de contenido, sea un mundo, un prop o un avatar. Los scripts de mundo disponen de toda la API, mientras que los de props y avatares usan un subconjunto que excluye la creación de objetos, los ajustes globales y los servicios de mundo.

La documentación de esta sección toma como referencia el CCK 4.0.3-Preview.2-WASM (módulo de WASM 0.0.86) y la compilación public-scripting del 8 de diciembre de 2026 (ID 27217775), que corresponde a la versión estable 2026.4.0 con soporte para scripts.

> El contenido con WASM ya se ejecuta tanto en public-scripting, que sigue la versión estable del juego, como en public-nightly, aunque el CCK con el que se compila ese contenido sigue en pruebas cerradas. Está previsto que WASM sustituya a Lua como sistema de scripts de ChilloutVR. La API disponible y las herramientas de compilación siguen cambiando de una versión del CCK a otra.

## Scripts de mundo, prop y avatar [#world-prop-and-avatar-scripts]

| | Mundo | Prop | Avatar |
| --- | --- | --- | --- |
| Enlazador del anfitrión | Enlazador de mundos | Enlazador de props | Enlazador de props |
| Presupuesto de cómputo por llamada | 10 a 200 ms | 2 a 50 ms | 2 a 50 ms |
| Creación de objetos mediante `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` y la mayoría de las sobrecargas de `new Texture2D` | Sí | No | No |
| Ajustes globales de renderizado, física, tiempo y calidad | Sí | No | No |
| `Input`, shaders de cómputo, `Graphics` (salvo una sobrecarga de `DrawMeshInstanced`) | Sí | No | No |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Sí | No | No |
| API de Player, Prop, Portal, Networking y LocalPlayer | Sí | Sí | Solo miembros sin comprobación de acceso (los métodos de lectura y `Networking`) |
| Miembros de Unity con comprobación de acceso (casi todos, incluido `transform.position`) | Sí | Sí, si la comprobación permite el acceso al objeto de destino | No, la llamada lanza una excepción |
| Contexto de propietario | `Any` | `Self` en el cliente de quien generó el prop, `Other` en el resto | `None` en esta versión |

Un script de prop o de avatar que incluya una llamada exclusiva de mundos se compila y se carga, pero esa llamada no tiene efecto. En la versión actual del juego, los avatares tienen una restricción adicional, pues cada llamada a un miembro con comprobación de acceso lanza una excepción. En Unity, solo `Debug.Log*`, `Object.ToString` y `Object.GetHashCode` quedan exentos de esa comprobación. En total, un script de avatar puede usar unos 137 miembros enlazados, en su mayoría métodos de lectura de CVR. Las páginas de [Arquitectura](architecture.md) y [Permisos](permissions.md) detallan estas restricciones.

La [Guía de scripts para props](/wasm/prop-scripting/) reúne lo necesario para empezar a escribir scripts para este tipo de contenido. Detalla qué llamadas admite un prop, cómo apuntar y lanzar rayos desde el punto de vista del jugador, cómo detectar clics y qué llamadas no tienen efecto ni generan avisos.

## Comprobaciones antes de escribir código [#before-you-write-code]

Un script puede compilar aunque utilice miembros de Unity que carecen de enlace o que solo están disponibles en mundos. Al ejecutarse, la llamada puede devolver `0`, `false`, un vector cero o una referencia distinta de `null` que falla en el primer intento de usarla. Ninguno de estos casos deja un error en el registro. Antes de recurrir a un miembro, conviene comprobar su disponibilidad en la [Referencia de tipos](/wasm/api/types/) o en el [Explorador de enlaces de la API](/wasm/api/bindings-surface/), y consultar la página del tipo de contenido en cuestión para saber si el miembro se comporta como en Unity. La tabla reúne los casos que más confunden a los creadores y a los asistentes de IA.

| Pregunta | Comportamiento en la versión actual del juego |
| --- | --- |
| ¿Puede un prop leer la entrada del mouse o del teclado? | `UnityEngine.Input` es exclusivo de mundos. Para leer la entrada desde un prop se usa `CVR.CVRInput`. En modo escritorio, el botón izquierdo del mouse corresponde a `InteractRight` y el derecho a `GripRight`. Véase [Entrada de CVR](/wasm/api/cvr-input/). |
| ¿Se emiten `OnMouseDown` y los demás eventos `OnMouse*`? | El juego no emite estos eventos para ningún tipo de contenido. Véase [Eventos](/wasm/events/). |
| ¿Puede un prop lanzar rayos? | Sí, los props tienen acceso a todas las consultas de `Physics`, incluidas las sobrecargas con `Ray` y `QueryTriggerInteraction`. Solo los mundos pueden modificar `Physics.gravity`. |
| ¿Qué punto de vista usa un prop para apuntar? | Se toma como origen `Camera.main`, que es de solo lectura, o `LocalPlayer.PlayerObject.GetViewPoint()` si la cámara no está disponible. |
| ¿En qué cliente se procesa la entrada? | Aunque todos los clientes ejecutan el script, este solo debe procesar la entrada si se cumple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, es decir, en el cliente de quien generó el prop. |
| ¿Puede un prop crear objetos o agregar componentes? | En los props, las llamadas a `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)` y `new Mesh()`, así como las de los constructores de texturas, ejecutan implementaciones vacías. Los objetos y componentes deben quedar incorporados al prop para que el script pueda activarlos o desactivarlos según sea necesario. La creación de objetos pequeños que contienen valores, como `new MaterialPropertyBlock()` y `new Keyframe(...)`, sí funciona. También funcionan `new PhysicMaterial()` y la sobrecarga de ocho argumentos de `new Texture2D(...)`, que el juego enlaza para props mediante las importaciones de compatibilidad con Unity 2022. |
| ¿A qué miembros puede llamar un script de avatar? | Solo están disponibles los miembros sin comprobación de acceso, entre ellos los métodos de lectura de CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` y los de `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` y `Debug.Log*`. En la versión actual, el acceso a cualquier otro miembro, incluidos `transform.position` y `SetActive`, lanza `WasmAccessDeniedException`. Como `GetOwnerContext()` devuelve `None` y los mensajes de la copia del script que se ejecuta en el cliente de quien lleva el avatar nunca llegan a los demás, la lógica visible para otros jugadores o sincronizada en red debe ir en un prop acoplado al avatar. Véase [Mostrar y ocultar accesorios](/wasm/examples/avatar/accessory-toggle/). |
| ¿Está disponible `Rigidbody.velocity`? | Sí, en mundos y props. El juego registra las importaciones de compatibilidad con Unity 2022 en ambos enlazadores, de modo que los nombres que ofrece el módulo del CCK dan acceso a los miembros correspondientes de Unity 6. Así, `velocity` permite leer y escribir `linearVelocity`, mientras que `drag` y `angularDrag` corresponden a `linearDamping` y `angularDamping`. El mismo mecanismo permite usar `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` y unos 60 miembros más. Para modificar valores con estos miembros o llamar a `GetInstanceID`, el objeto de destino debe pertenecer al contenido del script. En avatares, estas llamadas lanzan una excepción, como cualquier otra llamada sujeta a una comprobación de acceso. Véase [API no expuesta](/wasm/api/not-exposed/#unity-2022-names). |
| ¿Puede un script controlar un componente CVR Wheel Hub Controller? | El control directo no está disponible porque los componentes de vehículos del CCK carecen de enlaces de WASM. Se pueden controlar sus entradas mediante un Animator, leer la rapidez con un CVR Parameter Stream o controlar `WheelCollider` desde el script. Véase [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| ¿Puede un mundo guardar archivos? | Sí, puede usar `FileStorage` una vez que el usuario concede `FileStorageApiAllowed`. En la versión actual del juego, para crear un archivo también se necesita `FileStorageReadRawFiles`. El modo de prueba del editor usa una versión más reciente del código de almacenamiento, por lo que el fallo pasa inadvertido durante esas pruebas. Véase [Almacenamiento de archivos](/wasm/file-storage/#differences-in-the-current-game-build). |
| ¿Reciben los jugadores que entran más tarde los mensajes enviados antes de su llegada? | Quienes se incorporan más tarde no reciben los mensajes anteriores, por lo que el script debe solicitar el estado actual al propietario en `Start`. Véase [Red](/wasm/networking/). |

## Copias de las páginas en texto plano [#reading-these-pages-as-plain-text]

Para obtener la copia en Markdown de una página, se añade `.md` a su dirección, como en https://cvr.wiki/wasm/events.md o https://cvr.wiki/wasm/prop-scripting.md. La dirección habitual devuelve la misma copia si se solicita con `Accept: text/markdown`. El archivo https://cvr.wiki/llms.txt enumera todas las páginas y los archivos https://cvr.wiki/wasm/llms-full.txt y https://cvr.wiki/wasm/api/llms-full.txt reúnen secciones completas, cada una en un solo archivo. Estas copias permiten recuperar el contenido cuando una herramienta solo muestra un resumen de la página renderizada u omite los bloques de código.

## Organización de esta sección [#how-this-section-is-organized]

### Primeros pasos [#start-here]

Con la guía de [Inicio rápido](/wasm/quickstart/) se puede poner en marcha un script de «Hello, world!» en cinco minutos. Para trabajar con una herramienta de IA, la guía de [Creación de scripts con ayuda de IA](/wasm/ai-assisted-authoring/) explica el procedimiento y el [Generador de prompts](/wasm/prompt-builder/) permite preparar las instrucciones para el asistente.

### Conceptos [#concepts]

| Página | Contenido |
| --- | --- |
| [Convenciones de la API](/wasm/api-conventions/) | API basada en métodos, espacios de nombres y criterios para nombrar miembros. |
| [Arquitectura](/wasm/architecture/) | Integración de Wasmtime, enlazadores de mundos y props, y un almacén de Wasmtime por cada raíz de contenido. |
| [Ciclo de vida durante la ejecución](/wasm/runtime-lifecycle/) | Carga e instanciación del módulo, despacho de eventos y liberación de recursos. |
| [Creación de scripts](/wasm/authoring/) | Creación de subclases de `WasmBehaviour`, detección de eventos y uso de `CCKWasmProjectDescriptor`. |
| [Eventos](/wasm/events/) | Eventos de Unity, de física y del juego. |
| [Permisos](/wasm/permissions/) | Reparto de funciones entre enlazadores y comprobaciones de propietario y de alcance. |
| [Permisos del mundo](/wasm/world-permissions/) | Funciones sujetas a la autorización del usuario (identidad, almacenamiento y dominios HTTP). |
| [Serialización](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` y valores predeterminados. |
| [Límites](/wasm/limits/) | Presupuesto de cómputo, protecciones y cuotas. |
| [Reconexión de eventos de Unity](/wasm/unity-events-rewiring/) | Invocación del script desde `Button.onClick`. |

Para diagnosticar fallos están disponibles [Solución de problemas](/wasm/troubleshooting/), [Errores del compilador y depuración de scripts](/wasm/errors-and-debugging/) y el [Validador de scripts](/wasm/validator/). Para adaptar scripts de VRChat, la página [Equivalencias entre UdonSharp y CVR WASM](/wasm/udonsharp-mapping/) recoge las correspondencias.

### Compilación [#build]

El [Proceso de compilación](/wasm/build-pipeline/) describe la generación de `WasmModule.csproj`, la fase en la que se ejecuta `dotnet publish` y la instalación de las herramientas cuando se necesitan.

### Entrada y salida [#io]

La página de [Red](/wasm/networking/) explica `SendType`, la agrupación de mensajes en lotes, los presupuestos de envío y las sondas. La de [Almacenamiento de archivos](/wasm/file-storage/) describe cómo se organizan los archivos de cada mundo como pares clave-valor y cómo se aplica la cuota.

### Rendimiento [#performance]

La página de [Rendimiento](/wasm/performance/) trata el costo de las llamadas entre el módulo y el anfitrión y explica cómo reutilizar datos, agrupar operaciones en lotes y reducir las asignaciones de memoria.

### Referencia de la API [#api-reference]

La [Referencia de la API](/wasm/api/) sirve de punto de partida.

| Página | Contenido |
| --- | --- |
| [Explorador de enlaces de la API](/wasm/api/bindings-surface/) | Catálogo de tipos de Unity con enlace, con indicación de cuáles son exclusivos de mundos. |
| [Funciones del anfitrión de CVR](/wasm/api/cvr-bindings/) | Funciones del módulo de importación `CVR`, entre ellas `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movimiento del jugador local y su interacción con la física. |
| [API de UnityEngine](/wasm/api/unity-surface/) | Generación, reparto y protección de los enlaces de Unity. |
| [API no expuesta](/wasm/api/not-exposed/) | Funciones que el entorno aislado no ofrece y alternativas disponibles. |

### Ejemplos [#examples]

El [índice de ejemplos](/wasm/examples/) reúne colecciones específicas para [avatares](/wasm/examples/avatar/), [props](/wasm/examples/prop/) y [mundos](/wasm/examples/world/), además de [adaptaciones de UdonSharp](/wasm/examples/ports/). La sección [Ejemplos de la comunidad](/wasm/community-examples/) recopila scripts de otros creadores.

## Código de referencia [#reference-sources]

En el juego, el espacio de nombres `WasmScripting` de `Assembly-CSharp.dll` contiene la máquina virtual, los enlaces y las protecciones del entorno de ejecución del anfitrión. El espacio de nombres `ABI_RC.Systems.WasmScripting` contiene la conexión con el sistema de carga de contenido y la página de permisos. Los enlaces generados para Unity se agrupan bajo `WasmScripting.Bindings.*`.

En el CCK, el código del editor y de las herramientas de compilación se incorpora a `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). En `Assembly-CSharp.dll` se compilan la copia del entorno de ejecución, los atributos, las enumeraciones, las implementaciones vacías y los enlaces, principalmente en los espacios de nombres `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` y `CVR`.

Wasmtime se distribuye con el CCK en `Assets/CVR.CCK.Wasm/Wasmtime/`. La carpeta contiene `CVR.Wasmtime.dll` y los entornos de ejecución nativos para `win-x64` y `android-aarch64`.
