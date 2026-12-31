---
title: Referencia de la API
description: "API WASM de CVR: llamadas, cómo leer la disponibilidad en mundos, props y avatares en las páginas de tipos, objetos modificables y llamadas denegadas."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "39eabaf4caf3"
---

Además de C# puro, los scripts `WasmBehaviour` tienen acceso a tres conjuntos de funciones: la API de ChilloutVR, las funciones auxiliares de `WasmScripting` y gran parte de la API de Unity. En esta página se explica qué incluye cada conjunto, cómo interpretar la disponibilidad en las páginas de tipos, qué objetos se pueden modificar y qué ocurre cuando una llamada no funciona en el contexto del script.

Esta sección corresponde al CCK 4.0.3-Preview.2-WASM (módulo WASM del CCK 0.0.86) y a la versión public-scripting del juego del 31 de diciembre de 2026 (ID de compilación 27800895).

## API disponibles [#what-you-can-call]

| Conjunto | Espacios de nombres | Contenido | Documentación |
| --- | --- | --- | --- |
| API de ChilloutVR | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, además de `Networking` y `SendType` (en `CVR` en la build y en `WasmScripting` en Unity, por lo que se deben importar ambos espacios de nombres) | [API de CVR](cvr-bindings.md) |
| Funciones auxiliares para scripts | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` y los atributos de serialización y de eventos | [API de CVR](cvr-bindings.md), [BufferReader y BufferWriter](buffer-reader-writer.md), [Atributos disponibles](available-attributes.md) |
| API de Unity | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Unos 320 tipos que abarcan transformaciones, física, renderizado, audio, animación, interfaces de usuario, texto y navegación | [API de UnityEngine](unity-surface.md), [Referencia de tipos](/wasm/api/types/), [Enlaces de la API](bindings-surface.mdx) |
| C# puro | `System` y el resto de .NET | Operaciones matemáticas, cadenas, colecciones, LINQ y tipos de valor de Unity, como `Vector3`, `Quaternion` y `Color` | Se ejecuta dentro del propio script sin consultar al juego, por lo que funciona en cualquier tipo de contenido |

El resto de las funciones, como `Application`, `PlayerPrefs` o las corrutinas, no están disponibles. La página [API no expuesta](not-exposed.md) recoge las ausencias más habituales y las alternativas.

## Código compatible con Unity y con la build [#write-code-that-compiles-in-unity-and-in-the-build]

Cada script se compila dos veces. Unity lo compila con la copia de la API que incluye el CCK, lo que permite editarlo y asignar valores a sus campos en el Inspector. Cuando se genera la build, el CCK vuelve a compilarlo con la API que ejecuta el juego, la del módulo WASM del CCK 0.0.86. Esta segunda compilación es la decisiva, ya que ambas API presentan diferencias.

| En Unity | En la build | Solución |
| --- | --- | --- |
| Miembros de Unity sin enlaces, como `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | No existen. La compilación falla, normalmente con CS0103, CS0117, CS0246 o CS1061 | Omitirlos del código. Los atributos exclusivos de Unity se pueden incluir dentro de `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` y `SendType` están en `WasmScripting` | Están en `CVR` | Incluir `using CVR;` y `using WasmScripting;` y usar los nombres cortos |
| Existe `WasmAccessDeniedException` | No existe con ese nombre | Capturar `Exception` (véase [Excepciones que se pueden capturar](#errors-you-can-catch)) |
| `CVRFile.Bytes` es un `byte[]` | Es un `Span<byte>` | Tratar el valor como un span |
| Existe `CVR.CVRCamera` | No existe | Evitar su uso (véase [Cámaras de CVR](cvr-camera.md)) |
| No existen `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` | Existen | Incluir el código que los utiliza dentro de `#if CVR_SCRIPTING_ENVIRONMENT`. El único método operativo es `CVRUtils.CrashVM()` (véase [Límites](../limits.md#what-a-call-that-runs-over-does)) |
| `CVRLayers` está en `ABI_RC.Core` | Es `CVR.CVRLayers` | Usar los números de capa de la página [Capas](/cck/layers#the-layer-table) |

Hay un conflicto de nombres en ambos entornos. Con `using CVR;` y `using UnityEngine;` juntos, `Avatar` puede referirse a `CVR.Avatar` o a `UnityEngine.Avatar`. Es necesario escribir `CVR.Avatar` para evitar el error de compilación CS0104.

La compilación también define uno de los símbolos `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` o `CVR_SCRIPTING_CONTEXT_AVATAR` según el tipo de contenido. Así, `#if CVR_SCRIPTING_CONTEXT_WORLD` permite excluir el código exclusivo de mundos de una build de prop. Unity no define ninguno de ellos y `WasmUtils.GetObjectContext()` proporciona la misma información durante la ejecución.

`CVR_SCRIPTING_ENVIRONMENT` se define en todas las builds y nunca en Unity, de modo que `#if CVR_SCRIPTING_ENVIRONMENT` oculta a Unity los nombres exclusivos de la build y `#if !CVR_SCRIPTING_ENVIRONMENT` excluye de la build el código exclusivo de Unity (véase [Símbolos de compilación](../authoring.md#compile-defines)).

## Interpretación de las páginas de tipos [#reading-a-type-page]

Cada tipo enlazado tiene una página en la [Referencia de tipos](/wasm/api/types/). Cada miembro lleva tres etiquetas, una para scripts de mundo, otra para scripts de prop y otra para scripts de avatar.

| Etiqueta | Significado |
| --- | --- |
| Works | La llamada se ejecuta. La columna Access indica qué objetos acepta |
| Limited | En este contexto solo funcionan algunas sobrecargas, solo la lectura o solo la escritura |
| Does nothing | El miembro es exclusivo de mundos. En un prop o avatar compila, pero no hace nada y devuelve un valor predeterminado |
| Throws | La llamada lanza una excepción en este contexto. En avatares ocurre con todos los miembros sujetos a una comprobación de acceso |

| Access | Significado |
| --- | --- |
| none | No se comprueba el acceso, por lo que también funciona en scripts de avatar |
| any target | Acepta cualquier objeto. Nunca lanza una excepción en mundos y props y siempre la lanza en avatares |
| own or other content | Acepta objetos de contenido propio y ajeno presentes en la escena. Si se utiliza un recurso de tipo prefab, lanza una excepción |
| own content only | Lanza una excepción si el objeto no pertenece al contenido propio |
| spawner's copy only | En un prop, solo puede realizar la llamada la copia del script que se ejecuta para el jugador que lo generó. Los scripts de mundo siempre superan esta comprobación |

Las condiciones de lectura y escritura de una misma propiedad suelen diferir. La lectura de `Transform.position` admite objetos de contenido ajeno, mientras que la escritura exige contenido propio. El catálogo de [enlaces de la API](bindings-surface.mdx) permite consultar esta misma información sobre todos los miembros en una sola búsqueda y ver si el juego conserva cada tipo de componente en avatares, props y mundos.

## Contenido propio [#your-own-content]

La mayoría de las llamadas que acceden a un objeto comprueban primero a qué contenido pertenece.

| Ubicación del script | Contenido propio |
| --- | --- |
| Un mundo | Todos los objetos de la escena del mundo, incluidos los que el script crea en ella |
| Un prop | El objeto raíz del prop y todos sus descendientes |
| Un avatar | Ningún objeto utilizable en la versión actual del juego, como se explica más adelante |

El resto se considera contenido ajeno e incluye a los jugadores y sus avatares, otros props, los portales y los objetos del propio juego. Por lo general, se puede leer el contenido ajeno, pero al intentar modificarlo se lanza una excepción. Toda llamada que utilice un recurso de tipo prefab que no esté en una escena se rechaza, incluso si solo lee datos o utiliza `Instantiate`. Para generar copias en un mundo, se puede mantener un objeto de plantilla desactivado en la escena e instanciarlo. Los miembros estáticos, como `Physics.Raycast` o `Time.time`, carecen de objeto de destino, de modo que solo dependen del contexto en el que se ejecuta el script.

Los scripts de prop se ejecutan en todos los clientes que tienen cargado el prop y cuyo filtro de contenido Scripts permite su ejecución (de forma predeterminada, el cliente del jugador que lo generó y los de sus amigos). La copia del script que se ejecuta en el equipo de quien generó el prop tiene el contexto de propietario, y ciertas llamadas, como `Prop.Destroy()`, están reservadas para ella. `WasmUtils.GetOwnerContext()` permite identificar el contexto de cada copia. Los scripts de mundo también se ejecutan en todos los clientes y siempre superan las comprobaciones de propietario.

Los scripts de avatar se cargan y ejecutan, pero la versión actual del juego no les asigna propietario, por lo que toda llamada sujeta a una comprobación de acceso lanza una excepción. Esto incluye todos los miembros de Unity salvo `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` y `Object.GetHashCode`, así como todas las llamadas de CVR que modifican algo. Siguen funcionando C# puro, la mayoría de los métodos de lectura de CVR (excepto `Player.GetUserId()` y `GetUsername()`), `Networking`, `CVRInput` y las comprobaciones con `== null`. Las páginas de tipos indican la disponibilidad de cada miembro.

Para comprobar el acceso antes de modificar un objeto, se llama a `WasmUtils.GetScopeContext(obj)`. Devuelve `Self` para contenido propio, `ExternalContent` para cualquier otro contenido y `None` para un recurso de tipo prefab. Este script de mundo o prop gira el objeto asignado solo si pertenece al mismo mundo o prop.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

El modo Play Mode de Unity no permite comprobar estas restricciones. En el editor, el CCK considera todos los objetos contenido propio y todos los scripts propietarios, por lo que las llamadas que lanzan una excepción en el juego pueden funcionar allí. Los scripts de mundo se pueden probar en el juego mediante Build & Test. En la versión actual del juego, Build & Test no genera props. Para probar uno, es necesario subirlo, generarlo y comprobarlo también desde un segundo cliente que no lo haya generado. El segundo cliente solo ejecuta el script del prop si su jugador es amigo de quien lo generó o tiene el filtro Scripts de props configurado en Show.

## Fallos de llamadas según el contexto [#when-a-call-does-not-work-where-you-are]

Hay cuatro situaciones posibles y solo la primera se manifiesta durante la compilación de la build.

| Resultado | Cuándo ocurre | Qué se observa |
| --- | --- | --- |
| La compilación falla | El miembro no existe en la API de la build | Un error de C# en la salida de compilación del CCK, normalmente CS0103, CS0117, CS0246 o CS1061, aunque Unity haya compilado el script |
| La llamada no hace nada | Un script de prop o avatar llama a un miembro exclusivo de mundos | No aparece ningún error. Los números devuelven 0, los valores `bool` son falsos y las estructuras tienen todos los campos a cero. Los miembros de Unity devuelven `null` para cadenas y arreglos, mientras que los de CVR, como `FileStorage`, devuelven valores vacíos. Si la llamada debe devolver un objeto, devuelve `null` o una referencia distinta de `null` que no corresponde a un objeto real. Al usarla, se lanza una excepción con el mensaje `Handle resolves to ..., expected ...` o la llamada actúa sobre otro objeto del contenido propio |
| La llamada lanza una excepción | Falla una comprobación de acceso, se alcanza un límite o el miembro carece de implementación | Una excepción con el mensaje del juego, como los que se describen más adelante |
| Se interrumpe el script | Una llamada excede su presupuesto de tiempo | Véase [Límites](../limits.md) |

El código compartido que puede ejecutarse en un prop debe consultar `WasmUtils.GetObjectContext()` antes de llamar a un miembro exclusivo de mundos, ya que después de la llamada nada indica que no haya hecho efecto.

### Excepciones que se pueden capturar [#errors-you-can-catch]

Estos son los mensajes más habituales.

| Mensaje | Causa |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Se ha intentado modificar un objeto de contenido ajeno |
| `... requires Self or ExternalContent scope, the target object is None.` | El objeto es un recurso de tipo prefab |
| `... requires Any owner context, this script runs as None.` | Un script de avatar ha llamado a un miembro sujeto a una comprobación de acceso |
| `... requires Self owner context, this script runs as Other.` | Una copia de un prop que no corresponde a quien lo generó ha llamado a un miembro exclusivo del propietario |
| `The method or operation is not implemented.` | El miembro existe, pero aún carece de implementación (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` y otros | Se ha alcanzado un límite de seguridad (véase [Límites y reglas de seguridad](unity-surface.md#limits-and-safety-rules)) |
| `File Storage API is currently not permitted. ...` | El jugador no ha concedido el permiso de almacenamiento de archivos |

La primera palabra de los mensajes de acceso identifica al miembro según la nomenclatura del juego, por ejemplo, `Transform_set_position_1` para el método de escritura de `Transform.position`.

Lo que recibe el bloque `catch` depende de cómo se haya compilado el script. En una build normal (Build & Test o subida de contenido), todos los errores que comunica el juego llegan como una `WasmScripting.WasmRemoteException` con el mensaje correspondiente de la tabla. Ese tipo solo existe en la build, por lo que Unity no puede compilar un `catch` para él. En una build de depuración (modo Play Mode de Unity o depuración habilitada en `CCKWasmProjectDescriptor`), el CCK envuelve toda excepción lanzada dentro de un `try` antes de que llegue al bloque `catch`, incluidos los errores del propio código del script. En ese caso, `e.Message` no contiene el mensaje real (la excepción que lo envuelve carece de mensaje propio y, salvo que se haya habilitado la reflexión, muestra algo parecido a `Exception_WasThrown, ...`), y la excepción real está en `e.InnerException`. Por eso es necesario capturar `Exception` en lugar de un tipo específico y leer `e.GetBaseException().Message`, como en el ejemplo anterior. Un bloque `catch` con un tipo específico, como `catch (IndexOutOfRangeException)`, captura la excepción en una build normal, pero nunca en una de depuración.

El juego también escribe en su registro una línea como `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` junto con la excepción completa, tanto si el script la captura como si no. Las excepciones sin capturar también se registran (las que proceden de `OnWorldPermissionsChanged` aparecen como `TrapException`, véase [Permisos del mundo](../world-permissions.md#when-your-script-learns-the-answer)). En un evento que se envía a todos los scripts del contenido a la vez, como `Update`, una excepción sin capturar también pone fin al evento para el resto. Los comportamientos del mismo mundo o prop que aún esperaban recibir `Update` se quedan sin esa llamada durante el fotograma.

### Referencias a objetos [#objects-you-hold]

Los objetos que devuelve la API son referencias a objetos del juego, guardadas en una tabla del script en el cliente local. Para comprobarlas se utiliza `== null`, que consulta al juego si el objeto sigue existiendo. `is null`, `?.` y `??` solo examinan la variable de C#. Un objeto destruido se compara como igual a `null` y las llamadas sobre él lanzan una excepción.

Una referencia solo tiene sentido dentro del mismo script y en el mismo cliente, por lo que nunca se debe guardar en el almacenamiento de archivos ni enviar en un mensaje de red. Se puede enviar un valor estable, como `Player.GetNetworkId()` o el índice de un arreglo de objetos del contenido propio. Los arreglos que devuelve la API, por ejemplo, `Player.GetAllPlayers()` o `GetComponents<T>()`, son copias que se crean en el momento de la llamada. Para obtener datos actualizados, hay que volver a realizar la llamada. Conviene guardar en campos los datos recuperados para no tener que consultarlos en cada fotograma (véase [Rendimiento](../performance.md)).

Todo el código del script se ejecuta en el hilo principal del juego, dentro del evento que lo invoca. La reflexión está desactivada salvo que se habilite en `CCKWasmProjectDescriptor`, lo que aumenta considerablemente el tamaño del módulo.

## Documentación por área [#where-to-find-each-area]

| Operación | Página |
| --- | --- |
| Buscar jugadores, props, avatares y portales | [API de CVR](cvr-bindings.md) |
| Mover al jugador local o cambiar la velocidad, el salto o la gravedad | [LocalPlayer.CharacterController](character-controller.md) |
| Leer o sustituir las entradas del jugador | [Entrada de CVR](cvr-input.md) |
| Ocultar props u otros jugadores | [Ajustes del mundo](world-settings.md) |
| Usar la cámara del jugador o las cámaras del contenido propio | [Cámaras de CVR](cvr-camera.md) |
| Enviar datos a otros jugadores | [Red](../networking.md) y [BufferReader y BufferWriter](buffer-reader-writer.md) |
| Guardar datos entre visitas | [Almacenamiento de archivos](../file-storage.md) y [Permisos del mundo](../world-permissions.md) |
| Asignar valores a campos en el Inspector o llamar a métodos desde botones | [Atributos disponibles](available-attributes.md) y [Serialización](../serialization.md) |
| Reaccionar a la entrada de jugadores, los activadores y las entradas de los controles | [Eventos](../events.md) |
| Usar tipos de Unity y conocer sus límites | [API de UnityEngine](unity-surface.md) |
| Consultar por qué falta un miembro | [API no expuesta](not-exposed.md) |
| Consultar un miembro específico | [Referencia de tipos](/wasm/api/types/) o [Enlaces de la API](bindings-surface.mdx) |
