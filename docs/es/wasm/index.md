---
title: Scripts de WASM
description: "Scripts WASM en ChilloutVR: funciones en mundos, props y avatares, ideas erróneas frecuentes y ubicación de guías, API y ejemplos."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

WASM permite incorporar scripts de C# a mundos, props y avatares. Un `WasmBehaviour` se escribe de forma similar a un `MonoBehaviour` de Unity. Al compilar el contenido, el CCK reúne todos sus scripts en un módulo WebAssembly, que el juego ejecuta en un entorno aislado en cada cliente que carga el contenido.

Toda esta sección toma como referencia el CCK 4.0.3-Preview.2-WASM (módulo de WASM 0.0.86) y la versión del juego public-scripting del 2026-12-31 (ID de compilación 27800895).

> Estado actual. El contenido con WASM ya funciona tanto en la rama public-scripting, que sigue la versión estable del juego, como en public-nightly, aunque el CCK con el que se compila sigue en pruebas cerradas. Está previsto que WASM sustituya a Lua como sistema de scripts de CVR. Tanto la API como las herramientas de compilación siguen cambiando entre versiones del CCK.

## Scripts de mundo, prop y avatar [#world-prop-and-avatar-scripts]

| | Mundo | Prop | Avatar |
| --- | --- | --- | --- |
| Duración máxima de una llamada | 200 ms | 50 ms | 50 ms |
| Modificar objetos del propio contenido | Sí | Sí | No, lanza una excepción en la versión actual del juego |
| Leer otros objetos, jugadores y props | Sí | Sí | Solo mediante los métodos de lectura de CVR sin comprobación de acceso |
| Crear objetos (`Instantiate`, `new GameObject`, `new Material`, `AddComponent` de Unity) | Sí | No | No |
| Agregar clases de script propias con `AddComponent<T>()` | No, lanza una excepción en la versión actual del juego | No, lanza una excepción | No |
| Ajustes globales (renderizado, física, tiempo, calidad), `Input`, shaders de cómputo | Sí | No | No |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Sí | No | No |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Sí | Sí | Solo la mayoría de los métodos de lectura y `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` en todos los clientes | `Self` en el cliente de quien generó el prop y `Other` en el resto | `None` |

Una llamada exclusiva de mundos desde un prop o avatar se compila y se carga, pero al ejecutarse no tiene efecto y devuelve un valor predeterminado. Los scripts de avatar tienen restricciones adicionales. En la versión actual del juego, cualquier miembro con comprobación de acceso lanza una excepción en avatares, lo que incluye casi todos los miembros de Unity, incluso `transform.position` y `Time.deltaTime`. En [Funcionamiento de los scripts](architecture.md) y [Permisos de acceso de los scripts](permissions.md) se explican estas reglas.

La [Guía de scripts para props](/wasm/prop-scripting/) es el punto de partida para escribir scripts de este tipo de contenido. Explica a qué miembros puede llamar un prop, cómo apuntar y lanzar rayos desde el punto de vista del jugador, cómo detectar clics y qué llamadas no tienen efecto ni generan avisos.

## Comprobaciones antes de escribir código [#before-you-write-code]

La API no incluye todos los miembros de Unity, y esa limitación puede provocar dos tipos de fallo. Si el módulo del CCK carece de un miembro, la compilación falla, normalmente con `CS1061`, `CS0117`, `CS0103` o `CS0246`. Si un miembro se compila, pero no funciona en el tipo de contenido del script, como una llamada exclusiva de mundos desde un prop, el fallo no genera avisos. La llamada devuelve `0`, `false`, un vector cero, `null` o una referencia a un objeto distinta de `null` que falla al usarla por primera vez. Ninguno de estos casos deja un error en el registro. Antes de emplear un miembro, conviene comprobar su disponibilidad en la página correspondiente de la [Referencia de tipos](/wasm/api/types/) o en el [Explorador de enlaces de la API](/wasm/api/bindings-surface/). La tabla reúne los casos que más confunden a los creadores y a los asistentes de IA.

| Pregunta | Comportamiento en la versión actual del juego |
| --- | --- |
| ¿Puede un prop leer la entrada del mouse o del teclado? | `UnityEngine.Input` es exclusivo de mundos. En un prop se usa `CVR.CVRInput`. En modo escritorio, el botón izquierdo del mouse corresponde a `InteractRight` y el derecho a `GripRight`. Véase [Entrada de CVR](/wasm/api/cvr-input/). |
| ¿Se emiten `OnMouseDown` y los demás eventos `OnMouse*`? | No, en ningún tipo de contenido. Véase [Eventos](/wasm/events/#mouse-events). |
| ¿Puede un prop lanzar rayos? | Sí. Todas las consultas de `Physics` tienen enlace para props, incluidas las sobrecargas con `Ray` y `QueryTriggerInteraction`. Solo la modificación de `Physics.gravity` es exclusiva de mundos. |
| ¿Desde dónde apunta un prop? | Desde `Camera.main` (de solo lectura) o, como alternativa, desde `LocalPlayer.PlayerObject.GetViewPoint()`. |
| ¿En qué clientes se ejecuta el código que procesa la entrada? | En todos los clientes que ejecutan el script. En un mundo son todos los clientes y, en un prop, aquellos cuyo filtro de contenido Scripts lo permite. Para procesar la entrada desde un prop, el script debe comprobar que se cumple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, condición que solo se cumple en el cliente de quien generó el prop. En un mundo, `GetOwnerContext()` devuelve `Any` en todos los clientes, por lo que cada cliente debe leer la entrada de su propio jugador y enviar a los demás los datos que necesiten. |
| ¿Puede un prop crear objetos o agregar componentes? | No puede crear objetos de Unity. Las llamadas a `Instantiate`, `AddComponent` para componentes de Unity, `new GameObject()`, `new Material(...)`, `new Mesh()` y los constructores de texturas no tienen efecto en un prop. Todos los objetos deben quedar incorporados al prop para poder activarlos y desactivarlos desde el script. Los objetos pequeños que contienen valores, como `new MaterialPropertyBlock()` y `new Keyframe(...)`, sí funcionan, al igual que `new PhysicMaterial()` y la sobrecarga de ocho argumentos de `new Texture2D(...)`. Agregar una clase de script propia con `AddComponent<T>()` también lanza una excepción en la versión actual del juego (solo funciona en el modo de prueba del CCK en el editor). Por ello, el script se incorpora al objeto en Unity, desactivado si hace falta, y se activa mediante `enabled`. |
| ¿A qué miembros puede llamar un script de avatar? | Solo a los miembros sin comprobación de acceso, es decir, los métodos de lectura de CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` y los de `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` y `Debug.Log*`. El resto lanza una excepción, incluidos `transform.position`, `SetActive`, `Time.deltaTime` y `Player.GetUsername()`. La lógica que produce efectos visibles o se ejecuta en red debe incorporarse a un prop acoplado. Véanse [Scripts de avatar](/wasm/permissions/#avatar-scripts) y [Mostrar y ocultar accesorios](/wasm/examples/avatar/accessory-toggle/). |
| ¿Se puede capturar `WasmAccessDeniedException`? | No. Todos los errores del juego llegan al script como `WasmScripting.WasmRemoteException` con el mensaje del juego. Se debe capturar `Exception` y leer el mensaje. Véase [Excepciones del script](/wasm/architecture/#when-your-script-throws). |
| ¿Conserva `[WasmSerialized]` un valor entre sesiones? | No. Solo transfiere el valor del editor a la build. Los cambios que realiza el script durante la ejecución no se guardan. Un mundo puede guardar datos mediante `FileStorage`. Véase [Serialización](/wasm/serialization/). |
| ¿Funciona `Rigidbody.velocity`? | Sí, en mundos y props, con su nombre de Unity 2022. Se usan `velocity`, `drag` y `angularDrag`. El módulo del CCK carece de los nombres de Unity 6, `linearVelocity`, `linearDamping` y `angularDamping`, por lo que estos provocan el error `CS1061`. El juego da acceso a los miembros de Unity 6 mediante los nombres anteriores. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` y unos 60 miembros más funcionan del mismo modo. Como ocurre con cualquier miembro de escritura, para modificar sus valores el destino debe formar parte del propio contenido. Véase [API no expuesta](/wasm/api/not-exposed/#unity-2022-names). |
| ¿Puede un script controlar un CVR Wheel Hub Controller? | El control directo no está disponible porque los componentes de vehículos del CCK carecen de enlaces de WASM. Se pueden controlar sus entradas mediante un Animator, leer la rapidez con un CVR Parameter Stream o controlar `WheelCollider` desde el script. Véase [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| ¿Puede un prop modificar en un `AudioSource` las propiedades `priority` o `spatialize`? | No. Los miembros de escritura de ambas propiedades son exclusivos de mundos y no tienen efecto en un prop, aunque sí se pueden leer. `SetSpatializerFloat` no tiene efecto en ningún tipo de contenido y devuelve `false`. El sonido de un prop se puede ajustar con `spatialBlend`, `spread`, `minDistance` y `maxDistance`. Véase [API no expuesta](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| ¿Puede un mundo guardar archivos? | Sí, mediante `FileStorage` cuando el jugador concede `FileStorageApiAllowed`. En la versión actual del juego también se necesita `FileStorageReadRawFiles` para crear un archivo. El modo de prueba del editor ejecuta una versión más reciente del código de almacenamiento, por lo que el fallo pasa inadvertido en esas pruebas. Véase [Almacenamiento de archivos](/wasm/file-storage/#differences-in-the-current-game-build). |
| ¿Reciben los jugadores que entran más tarde los mensajes de red anteriores a su llegada? | No. El script debe solicitar al cliente con autoridad el estado actual en `Start`. Véase [Red](/wasm/networking/). |

## Copias de las páginas en texto plano [#reading-these-pages-as-plain-text]

Cada página dispone de una copia en Markdown en la dirección habitual con la extensión `.md`, por ejemplo https://cvr.wiki/wasm/events.md o https://cvr.wiki/wasm/prop-scripting.md. Una solicitud a la dirección habitual con `Accept: text/markdown` devuelve la misma copia. https://cvr.wiki/llms.txt enumera todas las páginas, mientras que https://cvr.wiki/wasm/llms-full.txt y https://cvr.wiki/wasm/api/llms-full.txt reúnen secciones completas en un solo archivo cada una. Estas copias sirven cuando una herramienta solo devuelve un resumen de la página renderizada u omite los bloques de código.

## Organización de esta sección [#how-this-section-is-organized]

### Primeros pasos [#start-here]

La guía de [Inicio rápido](/wasm/quickstart/) permite poner en marcha un script de «Hello, world!» en pocos minutos. Para trabajar con una herramienta de IA, la guía de [Creación de scripts con ayuda de IA](/wasm/ai-assisted-authoring/) explica el procedimiento y el [Generador de prompts](/wasm/prompt-builder/) permite preparar las instrucciones.

### Conceptos [#concepts]

| Página | Contenido |
| --- | --- |
| [Convenciones de la API](/wasm/api-conventions/) | Métodos de lectura y escritura, espacios de nombres que se deben importar, listas que son copias y miembros cuyo nombre ha cambiado. |
| [Funcionamiento de los scripts](/wasm/architecture/) | Un módulo por contenido, referencias a objetos, presupuesto de tiempo y excepciones. |
| [Ciclo de vida del script](/wasm/runtime-lifecycle/) | Orden de carga, eventos de fotograma, clientes que ejecutan el código, eliminación y recargas. |
| [Creación de scripts](/wasm/authoring/) | Reglas para las clases de script, colaboración entre scripts y símbolos del preprocesador. |
| [Eventos](/wasm/events/) | Todos los eventos, con sus firmas, cuándo se emiten y en qué clientes. |
| [Permisos de acceso de los scripts](/wasm/permissions/) | Acceso al propio contenido, llamada reservada al propietario, llamadas denegadas y límites de los avatares. |
| [Permisos del mundo](/wasm/world-permissions/) | La solicitud en la que los jugadores autorizan el acceso a los ID de usuario, el almacenamiento de archivos y las peticiones web. |
| [Serialización](/wasm/serialization/) | Qué valores del inspector llegan a los campos del script, tipos admitidos y campos UnityEvent. |
| [Límites](/wasm/limits/) | Presupuesto de tiempo, protecciones y cuotas. |
| [Invocación de scripts desde eventos de Unity](/wasm/unity-events-rewiring/) | Invocación de métodos desde botones, casillas, deslizadores y componentes CVR Interactable. |

Para diagnosticar fallos están disponibles [Solución de problemas](/wasm/troubleshooting/), [Errores del compilador y depuración de scripts](/wasm/errors-and-debugging/) y el [Validador](/wasm/validator/). Para adaptar scripts de VRChat, se pueden consultar las [Equivalencias con UdonSharp](/wasm/udonsharp-mapping/).

### Compilación [#build]

El [Proceso de compilación](/wasm/build-pipeline/) explica qué ocurre al pulsar Build & Test o Build & Upload, qué se instala durante la primera compilación, cómo interpretar los errores de compilación y los ajustes del descriptor del proyecto.

### Entrada y salida [#io]

La página de [Red](/wasm/networking/) explica `SendType`, la agrupación de mensajes en lotes, los presupuestos de envío y las sondas. La de [Almacenamiento de archivos](/wasm/file-storage/) describe los archivos y las cuotas de cada mundo.

### Rendimiento [#performance]

La página de [Rendimiento](/wasm/performance/) trata el costo de las llamadas al juego, el uso de la caché, la agrupación de operaciones y la reducción de las asignaciones de memoria.

### Referencia de la API [#api-reference]

La [Introducción a la API](/wasm/api/) sirve de punto de partida.

| Página | Contenido |
| --- | --- |
| [Explorador de enlaces de la API](/wasm/api/bindings-surface/) | Todos los tipos de Unity con enlace, con indicación de los exclusivos de mundos. |
| [API de CVR](/wasm/api/cvr-bindings/) | Todas las llamadas a la API de CVR, con los tipos de contenido en los que funcionan y sus reglas de acceso. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movimiento y física del jugador local. |
| [API de UnityEngine](/wasm/api/unity-surface/) | Qué miembros de Unity tienen enlace y cuáles son exclusivos de mundos. |
| [API no expuesta](/wasm/api/not-exposed/) | Funciones que el entorno aislado no ofrece y alternativas disponibles. |

### Ejemplos [#examples]

El [índice de ejemplos](/wasm/examples/) reúne paquetes de contexto para [avatares](/wasm/examples/avatar/), [props](/wasm/examples/prop/) y [mundos](/wasm/examples/world/), además de [adaptaciones de UdonSharp](/wasm/examples/ports/). En [Ejemplos de la comunidad](/wasm/community-examples/) se recopilan scripts escritos por otros creadores.
