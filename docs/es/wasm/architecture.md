---
title: Ejecución de scripts
description: Entorno de ejecución de los scripts de WASM de ChilloutVR, recursos que comparten con otros scripts, representación de las referencias a objetos mediante identificadores, presupuesto de tiempo por llamada y comportamiento ante las excepciones.
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "9c9543a3a044"
---

Al compilar un mundo, un prop o un avatar, el CCK compila todos sus scripts en un único módulo de WebAssembly y el juego ejecuta ese módulo en un entorno aislado junto con el contenido. En esta página se explica qué comparten los scripts, a qué pueden acceder, por qué las referencias a objetos se comportan de forma algo distinta a las de Unity, cuánto puede durar cada llamada y cómo reacciona el juego cuando el código lanza una excepción.

## Un módulo por contenido [#one-module-per-content]

Cada copia cargada de un mundo, prop o avatar dispone de su propia instancia del módulo en ejecución.

| Contenido | Instancias en ejecución |
| --- | --- |
| Mundo | Una en cada cliente mientras el mundo permanezca cargado. |
| Prop | Una por cada prop generado, en cada cliente que lo cargue y permita ejecutar sus scripts. Dos copias del mismo prop no comparten nada. |
| Avatar | Una por cada jugador que lleve el avatar, en cada cliente que cargue el avatar de ese jugador y permita ejecutar sus scripts. |

Todos los scripts de un mismo contenido comparten el módulo. Pueden guardar referencias entre sí en campos, localizarse mediante `GetComponent<T>()`, invocar los métodos públicos de otros scripts y compartir campos `static`. Estas llamadas se resuelven dentro del módulo, por lo que tienen el mismo costo que cualquier otra llamada de C#. Los scripts de contenidos distintos no pueden acceder entre sí. Un prop no puede invocar un script de mundo y `GetComponent<T>()`, cuando recibe un tipo de script, solo encuentra scripts del contenido propio.

El filtro de contenido Scripts de cada jugador determina si los scripts de un avatar o prop se llegan a ejecutar en su cliente. De forma predeterminada, su cliente solo los ejecuta en su propio avatar y sus propios props y en los de sus amigos (véase [Clientes que ejecutan el código](runtime-lifecycle.md#who-runs-your-code)). Los scripts de mundo siempre se ejecutan.

Como cada cliente ejecuta su propia copia, `Start` se ejecuta una vez en cada cliente, los números aleatorios difieren entre clientes y los cambios de un campo solo se producen en el cliente que ejecutó el código. Se debe determinar qué cliente tiene la autoridad (véase [Ciclo de vida del script](runtime-lifecycle.md#who-runs-your-code)) y usar la [comunicación en red](networking.md) para informar a los demás.

## Alcance de los scripts [#what-a-script-can-reach]

Tres reglas determinan si una llamada funciona.

El tipo de contenido determina qué API está disponible. Los scripts de mundo disponen de toda la API. Los scripts de props y avatares cuentan con un conjunto más reducido que excluye la creación de objetos, los ajustes globales, las entradas y los servicios de mundo que se indican más adelante. Una llamada a uno de estos miembros en un prop o avatar se compila y se carga, pero no tiene efecto.

La regla de propiedad determina qué objetos se pueden modificar. La mayoría de los métodos de lectura funcionan sobre cualquier objeto del que el script pueda obtener una referencia, pero los métodos de escritura de propiedades y los métodos de modificación solo funcionan sobre objetos del contenido propio. En [Permisos y control de acceso](permissions.md) se explica esta regla y la excepción que se produce al incumplirla.

Los scripts de avatar son un caso especial en la versión actual del juego. Todos los miembros que comprueban la propiedad del objeto lanzan una excepción, lo que sucede con casi todos los miembros de Unity. Véase [Scripts de avatar](permissions.md#avatar-scripts).

### Llamadas exclusivas de los scripts de mundo [#what-only-world-scripts-can-call]

| Grupo | Miembros |
| --- | --- |
| Entradas y operaciones de GPU | `Input`, `Graphics` (los props conservan la sobrecarga de doce argumentos de `Graphics.DrawMeshInstanced` que termina en `Camera`, `LightProbeUsage` y `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Creación de objetos | `Object.Instantiate`, `GameObject.AddComponent` para componentes de Unity, y constructores como `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, la mayoría de las sobrecargas de `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Ajustes globales | Métodos de escritura de propiedades de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, ajustes de sombras de `QualitySettings`, `Random.InitState`, datos y enlaces de NavMesh, `NavMeshSurface.BuildNavMesh`. |
| Renderizado bajo demanda | `Camera.Render` y sus variantes, búferes de comandos de cámaras, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` y `GetData`. |
| Servicios de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

En la versión actual del juego, intentar añadir uno de los propios scripts con `gameObject.AddComponent<MyScript>()` lanza una excepción en los scripts de mundo y de prop. El registro muestra `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` El script se debe añadir al objeto en Unity, desactivado si hace falta, y se puede activar desde el código. Los detalles de cada tipo se recogen en los [enlaces de la API](api/bindings-surface.mdx).

Una llamada exclusiva de los mundos devuelve un valor predeterminado en un prop o avatar, como `0`, `false`, un vector de ceros o `null`. Si devuelve un objeto, se obtiene una referencia que no es `null`, pero que no apunta a nada útil. La primera llamada que se haga sobre ella falla o actúa sobre un objeto incorrecto. Es preferible excluir estas llamadas de las compilaciones de props y avatares mediante `#if CVR_SCRIPTING_CONTEXT_WORLD` (véase [Creación de scripts de WASM](authoring.md#compile-defines)) en lugar de comprobar el resultado.

## Referencias a objetos mediante identificadores [#object-references-are-handles]

Un `GameObject`, `Transform`, `Player` u otro objeto del juego se representa en el script mediante un identificador pequeño que el juego resuelve en cada llamada. Esto tiene tres consecuencias.

`obj == null` e `if (obj)` consultan al juego si el objeto sigue existiendo. Por tanto, una vez destruido el objeto, `obj == null` es verdadero e `if (obj)` es falso, igual que en Unity. `obj is null`, `obj?.Member` y `obj ?? other` comprueban únicamente la referencia de C# y no detectan que el objeto se ha destruido. Cada comparación con `== null` sobre un objeto del juego implica una llamada al juego, por lo que conviene evitar miles de comprobaciones de este tipo por fotograma.

Dos referencias al mismo objeto se consideran iguales al compararlas con `==`, aunque provengan de llamadas distintas. `ReferenceEquals` no sirve para esta comparación.

Un identificador de objeto solo tiene significado dentro del módulo en ejecución que lo recibió. No se debe guardar con `FileStorage` ni enviar su valor en un mensaje de red. Otro cliente, o incluso el mismo cliente después de volver a cargar el contenido, tendrá identificadores distintos. En su lugar se envía un valor estable, como `player.GetNetworkId()`, el índice de un objeto hijo o un índice en un campo de tipo arreglo.

Este script de prop o de mundo conserva un `Player` durante la ejecución y envía únicamente el ID de red del jugador.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Un solo hilo y una llamada a la vez [#one-thread-one-call-at-a-time]

El juego realiza las llamadas al módulo desde el hilo principal de Unity, una a la vez, y el módulo no dispone de hilos propios. No hacen falta bloqueos de sincronización, pero tampoco es posible esperar dentro de una llamada. `StartCoroutine`, `Invoke` e `InvokeRepeating` no existen y provocan un error de compilación. Un método `async` que debe esperar en un `await` tampoco dispone de ningún mecanismo que reanude su ejecución más tarde, porque el juego solo ejecuta el módulo cuando envía un evento. En su lugar se puede repartir el trabajo entre varios fotogramas desde `Update` mediante temporizadores propios.

Cada llamada enlazada comprueba que se ejecuta en el hilo principal y, de lo contrario, lanza una `InvalidOperationException` con el mensaje `<member> must be called from the main thread.` Esto no ocurre en el código habitual de los eventos.

## Presupuesto de tiempo [#the-time-budget]

Cada llamada al módulo, como un `Update` para todos los scripts o un evento de activación, tiene un límite de tiempo. Este límite se calcula a partir de un presupuesto que se repone con el tiempo.

| | Mundo | Prop o avatar |
| --- | --- | --- |
| Duración máxima de una llamada | 200 ms | 50 ms |
| Límite mínimo al agotar el presupuesto | 10 ms | 2 ms |
| Reposición del presupuesto | 200 ms por segundo | 50 ms por segundo |
| Capacidad del presupuesto | 10 s | 0,5 s |

En promedio, un script de mundo puede consumir el 20 % del tiempo real y uno de prop o avatar, el 5 %. Hasta que se haya ejecutado el primer fotograma del contenido, una llamada puede consumir todo el presupuesto, lo que deja más margen para la carga y las primeras llamadas a `Start`. El tiempo se mide desde que el juego entra en el módulo hasta que retorna la llamada, de modo que también cuenta el tiempo que se pasa dentro de las llamadas al juego. En [Límites](limits.md#compute-budget) se recogen los detalles.

Si una llamada supera el límite, el juego la interrumpe de inmediato. Nada de lo que queda por ejecutar llega a ejecutarse, incluidos los bloques `catch` y `finally`. Los scripts a los que aún no les había llegado el turno en esa llamada lo pierden. El juego registra una `TrapException` y sigue enviando eventos, pero un módulo interrumpido en mitad de la ejecución del código no puede recuperarse. Todas las llamadas posteriores a ese contenido fallan de inmediato con otra `TrapException`, de modo que ninguno de sus scripts vuelve a ejecutarse hasta que se carga de nuevo el contenido. El límite es un tope estricto y superarlo tiene consecuencias que van más allá de perder un fotograma. Si se alcanza mientras el juego crea los scripts y aplica sus valores del Inspector, el juego también deja de enviar eventos (véase más adelante).

## Excepciones en los scripts [#when-your-script-throws]

El efecto de una excepción que el script no captura depende de dónde se origine.

| Origen de la excepción | Resultado |
| --- | --- |
| Un evento individual como `Start`, `OnTriggerEnter` o un método que invoca un botón | La llamada termina, el módulo registra la excepción como un error y el script sigue ejecutándose. |
| Un evento de fotograma como `Update`, `LateUpdate`, `FixedUpdate` o un evento `Post`, o un evento que reciben todos los scripts a la vez, como `OnPlayerJoined`, `OnPropSpawned` u `OnInputReady` | La llamada termina para todos los scripts a la vez. Los scripts a los que aún no les había llegado el turno pierden ese evento en ese fotograma (véase [Orden de ejecución](events.md#execution-order)). Todos se vuelven a ejecutar en la llamada siguiente. |
| Un constructor, un inicializador de campo u `OnAfterDeserialize` | Se detiene todo el módulo. El registro muestra `WasmVM threw a trap exception:` y ningún script del contenido vuelve a recibir eventos hasta que se carga de nuevo el contenido. |

En todos los casos, los componentes permanecen activados y el juego no muestra nada a los jugadores. Conviene proteger el código que pueda fallar mediante `try` y `catch`, y mantener los constructores e inicializadores de campos sencillos, dejando la inicialización para `Awake` o `Start`.

Cuando falla una llamada al juego, por ejemplo, al escribir en un objeto que no pertenece al contenido propio, el juego registra `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` y después lanza una excepción en el script. En la versión actual del juego, esa excepción siempre es una `WasmScripting.WasmRemoteException`, independientemente de la excepción que haya lanzado el juego. Por tanto, un `catch (WasmAccessDeniedException)` nunca podría capturarla. Tampoco se puede compilar, porque en la build de WASM esa clase no está en el espacio de nombres `WasmScripting`, por lo que la compilación del CCK falla con `CS0246`. `WasmRemoteException` solo existe en el módulo, así que la compilación de Unity falla si se hace referencia a ella. Se puede capturar `Exception` y leer su mensaje, que es el del juego, como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` En una build de Debug, cada excepción dentro de un bloque `try` llega al bloque `catch` envuelta en otra excepción (véase [Proceso de compilación](build-pipeline.md#debug-and-release-builds)). Por ello se usa `e.GetBaseException()`, que devuelve la misma excepción en ambas builds.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Para detener el módulo deliberadamente se llama a `CVR.CVRUtils.CrashVM()`. El juego registra `Purposely crashing the WasmVM.` y deja de enviar eventos a ese contenido. La clase solo existe en el módulo, por lo que se debe incluir la llamada dentro de `#if CVR_SCRIPTING_ENVIRONMENT` para evitar que se compile en el editor de Unity.

## Reflexión desactivada [#reflection-is-off]

El CCK compila el módulo sin los metadatos de reflexión para reducir su tamaño. El código que busca tipos o miembros por nombre durante la ejecución, como `Type.GetType`, `GetMethod` o `Activator.CreateInstance`, no funciona. Se puede usar un `switch` o una tabla de delegados, o activar Enable Reflection en el descriptor del proyecto, teniendo en cuenta que el módulo resultante será mucho más grande (véase [Proceso de compilación](build-pipeline.md#project-descriptor)).

## Temas relacionados [#related]

En [Ciclo de vida del script](runtime-lifecycle.md) se explica cuándo se ejecuta cada parte del script, en [Permisos y control de acceso](permissions.md), la regla de propiedad, en [Eventos](events.md), todos los eventos que se pueden recibir, y en [Límites](limits.md), los valores máximos para el tiempo, el almacenamiento y la comunicación en red.
