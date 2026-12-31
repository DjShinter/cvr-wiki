---
title: Ciclo de vida del script
description: "Inicio de scripts WASM en ChilloutVR: orden del constructor, Awake, OnEnable y Start, ejecución por fotograma y efectos de eliminación o recarga."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Un script de WASM sigue el orden habitual de Unity (`Awake`, `OnEnable`, `Start` y después los eventos de fotograma), con unos pasos previos que aplican los valores del Inspector. Los scripts de mundo se ejecutan en todos los clientes. Los de avatar y prop solo se ejecutan en los clientes cuyo filtro de contenido Scripts los permite. Esta página describe el ciclo de vida de un script, desde la carga hasta su eliminación, y cómo comprobarlo.

## Inicio de los scripts [#when-your-scripts-start]

| Contenido | Inicio del módulo |
| --- | --- |
| Mundo | Durante la carga de la escena del mundo, antes de que ningún objeto de la escena ejecute `Awake`. |
| Prop | Durante la carga del prop, antes de que aparezca. |
| Avatar | Durante la carga del avatar de un jugador, antes de que aparezca. |

La primera vez que un cliente carga un módulo, lo compila y guarda la copia compilada en su caché para acelerar las siguientes cargas del mismo contenido.

Al iniciarse el módulo, el juego crea de una vez todos los scripts del contenido, tanto los de objetos activos como los de objetos inactivos. Después se ejecutan los callbacks habituales de Unity a medida que se activan los objetos.

1. El juego crea cada objeto de script con `new`, lo que ejecuta su constructor y los inicializadores de campos. Todavía no se han aplicado los valores del Inspector.
2. El juego aplica a cada script, por turno, los valores del Inspector guardados al compilar y llama a su `OnAfterDeserialize` justo después de asignarle sus valores. Es posible que los demás scripts aún no tengan los suyos, por lo que no se deben leer sus campos en `OnAfterDeserialize`.
3. En cada objeto activo se ejecuta `Awake`, seguido de `OnEnable` si el componente está habilitado.
4. Si el componente está habilitado, se ejecuta `Start` antes del primer `Update` del script.
5. Comienzan los eventos de fotograma.

Como los pasos 1 y 2 terminan en todos los scripts antes de que se ejecute ningún `Awake`, en `Awake` se pueden usar sin riesgo las referencias a otros scripts. Sus campos ya contienen los valores del Inspector. Un script de un objeto inactivo pasa por los pasos 1 y 2 durante la carga, pero su `Awake` espera a que el objeto se active por primera vez. En un componente deshabilitado de un objeto activo se ejecuta `Awake`, mientras que `OnEnable` y `Start` esperan a que se habilite. Al deshabilitarlo y volver a habilitarlo, se ejecutan `OnDisable` y `OnEnable`, pero nunca se repiten `Awake` ni `Start`.

El constructor, los inicializadores de campos y `OnAfterDeserialize` son los pasos más delicados, ya que una excepción en cualquiera de ellos detiene todo el módulo (véase [Funcionamiento de los scripts](architecture.md#when-your-script-throws)). Conviene que sean sencillos y reservar el trabajo principal para `Awake` o `Start`.

El siguiente script registra cada paso para poder comprobar el orden de ejecución en el registro del juego.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Eventos de cada fotograma [#every-frame]

Cada script habilitado de un objeto activo recibe los eventos de fotograma que define.

| Evento | Momento |
| --- | --- |
| `FixedUpdate` | Cero o más veces por fotograma, en el paso de física. La duración del paso depende del ajuste de frecuencia de fotogramas del jugador o de la frecuencia de actualización del visor, por lo que se debe leer `Time.fixedDeltaTime` en lugar de dar por hecho que dura 0,02 s. |
| `PostFixedUpdate` | Después de cada paso de física, una vez que el juego y los demás scripts han terminado su `FixedUpdate`. |
| `Update` | Una vez por fotograma. |
| `PostUpdate` | Después de que el juego y los demás scripts hayan terminado `Update`. |
| `LateUpdate` | Una vez por fotograma, después de la animación. |
| `PostLateUpdate` | Después de `LateUpdate`, una vez que el juego ha aplicado la pose de todos los jugadores para ese fotograma. Aquí se pueden leer las posiciones finales de los huesos y del punto de vista. |
| `OnInputReady` | Una vez por fotograma, cuando el juego ha recopilado las entradas de ese fotograma. |

Entre estos eventos llegan los del juego, como `OnPlayerJoined`, `OnPropSpawned` o un mensaje de red, en el momento en que el juego los emite. Los eventos de fotograma y la mayoría de los eventos del juego solo llegan a los scripts habilitados de objetos activos. `OnWorldPermissionsChanged` llega a todos los scripts del mundo y los eventos de activación y colisión llegan también a los scripts deshabilitados, como en Unity. En [Eventos](events.md) se enumeran todos los eventos y cuándo se reciben.

Dentro de un mismo evento, los scripts no se ejecutan en un orden fijo. `[DefaultExecutionOrder]` compila, pero no tiene efecto en el CCK actual (véase [Orden de ejecución](events.md#execution-order)).

## Clientes que ejecutan el código [#who-runs-your-code]

Cada cliente de la instancia carga el mundo y los props y avatares que los filtros de su jugador no bloquean. Los scripts de mundo se ejecutan en todos los clientes. Los de avatar y prop solo se ejecutan donde el filtro de contenido Scripts del jugador los permite. Cada jugador lo configura en Settings, en la pestaña Content Filters, por separado para avatares y props. De forma predeterminada permite ejecutar los scripts del avatar y los props del propio jugador y los de sus amigos, por lo que un jugador que no sea amigo de quien lleva el avatar o de quien generó el prop carece por completo de una copia del script. Si un jugador fuerza la visualización de un avatar mediante la moderación personal, sus scripts se ejecutan en ese cliente independientemente del filtro. Forzar la visualización de un prop no tiene ese efecto. Nunca se filtran los mundos.

La eliminación de un script no genera ningún aviso para el creador ni para el jugador. En ese cliente, el avatar o prop funciona sin el script y no recibe ni envía ninguno de sus mensajes de red, por lo que conviene diseñarlo para que tenga un aspecto y un funcionamiento aceptables sin él. Con Enable Verbose Logging activado en Content Filter (ajustes Experimental), el registro de ese jugador muestra líneas como `Destroying WasmRuntimeBehaviour on <name>.` y `Destroying WasmVMAnchor on <name>.`

Las acciones de la copia de un cliente solo llegan a los demás si se transmiten por [Red](networking.md). `WasmUtils.GetOwnerContext()` permite a cada copia conocer su contexto.

| Contenido | `GetOwnerContext()` en el cliente del propietario | En los demás clientes |
| --- | --- | --- |
| Mundo | `Any` | `Any` |
| Prop | `Self` en el cliente de quien lo generó | `Other` |
| Avatar | `None` en la versión actual del juego, incluso para quien lo lleva | `None` |

En un prop, conviene que la copia de quien lo generó tome las decisiones y las comunique a las demás. En un mundo, todos los clientes ejecutan el mismo script, por lo que el código debe determinar quién tiene autoridad. Lo habitual es elegir al jugador con el ID de red más bajo, un dato que todos los clientes pueden determinar de la misma forma (véase [Patrones de autoridad](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` no devuelve ningún jugador real en la versión actual del juego, por lo que no debe emplearse para este fin.

Un jugador que entra más tarde carga el contenido desde el principio. Su copia empieza en el paso 1 anterior con los valores del Inspector, en lugar de asumir el estado actual de los demás clientes. Por eso, los clientes que entran más tarde deben solicitar el estado actual al jugador con autoridad. En un mundo, también se emite `OnPlayerJoined` por cada jugador que ya estaba en la instancia, porque el cliente carga el mundo antes de conectarse a ella. Los props y avatares se cargan cuando esos jugadores ya existen, de modo que no reciben `OnPlayerJoined` por ellos. Para construir su lista inicial de jugadores se usa `Player.GetAllPlayers()` en `Start`. En ambos casos se omiten los jugadores ya incluidos en la lista.

## Creación de scripts durante la ejecución [#scripts-created-while-running]

Un script de mundo puede copiar objetos con `Instantiate`. Se crea cada script de la copia y se le asignan los valores del Inspector guardados al compilar, en lugar de los valores actuales de los campos del original. Después ejecuta `Awake`, `OnEnable` y `Start`, como cualquier otro script. El original debe ser un objeto del contenido y no un recurso prefab del proyecto.

En la versión actual del juego, `gameObject.AddComponent<MyScript>()` lanza una excepción en los scripts de mundo y prop cuando se usa una clase de script propia (solo funciona en el modo de prueba del CCK en el editor). Se puede añadir el script al objeto en Unity y dejar su componente deshabilitado hasta que sea necesario. Al habilitarlo se ejecuta `OnEnable` y se llama a `Start` antes de su siguiente `Update`.

## Finalización de los scripts [#when-scripts-stop]

Al llamar a `SetActive(false)` en un objeto o asignar `enabled = false` en un script, se ejecuta `OnDisable` y el script deja de recibir eventos de fotograma hasta que vuelve a habilitarse. Al llamar a `Destroy` en un objeto del contenido (en scripts de mundo y prop), se ejecutan `OnDisable` y `OnDestroy` en sus scripts al final del fotograma.

El contenido completo se elimina en los siguientes casos.

| Contenido | Motivo de eliminación |
| --- | --- |
| Prop | Lo elimina quien lo generó, un script que llama a `Prop.Destroy()` o el juego. También se elimina al salir de la instancia. |
| Avatar | Quien lleva el avatar cambia de avatar o sale de la instancia. En el cliente de quien lo ve, también se elimina si el avatar permanece oculto por la distancia o por el límite de avatares visibles de ese jugador durante 60 segundos (valor predeterminado). Al volver a mostrarse, se carga de nuevo desde el paso 1. |
| Mundo | El jugador sale del mundo, entra en otra instancia o vuelve a cargar el mundo. |

Unity destruye entonces los objetos del contenido y el juego elimina el módulo en el mismo paso. En ese momento, `OnDisable` y `OnDestroy` sirven para liberar recursos dentro del propio módulo. Los mensajes que aún están pendientes en la cola de envío se descartan al eliminar el módulo, por lo que cualquier información importante debe comunicarse antes a los demás jugadores. Los valores de los campos, incluidos los campos `static`, se pierden con el módulo. Para conservar datos hasta la siguiente visita, los scripts de mundo deben guardarlos mediante el [Almacenamiento de archivos](file-storage.md).

Al descargarse un mundo, el juego también restablece los ajustes globales que los scripts de mundo pueden haber modificado, como `Time.timeScale`, la gravedad, los ajustes de sombras, los valores globales de shaders y los datos de NavMesh (véase [Límites](limits.md#guards)). Si se vuelve a cargar el mundo, el módulo parte del paso 1 con los valores del Inspector, como en la primera carga. Las decisiones del jugador en el aviso de permisos del mundo se conservan entre visitas (véase [Permisos del mundo](world-permissions.md)).

## Pruebas del ciclo de vida [#testing-the-lifecycle]

Build & Test, en el panel de control del CCK, permite compilar un mundo o avatar y cargarlo en el cliente local de ChilloutVR, donde se ejecuta con las reglas del juego. En la versión actual del juego, Build & Test no genera props, por lo que para probar el script de un prop hay que subirlo y generarlo. El modo de prueba del CCK en el editor de Unity también ejecuta los scripts. En la pestaña Builder del panel de control del CCK, se pulsa el botón con una flecha pequeña a la derecha del menú desplegable Selected Content y se selecciona Test in PlayMode. Para detener la prueba se selecciona Exit PlayMode en el mismo menú. Los mensajes de `Debug.Log` de los scripts aparecen en la Console de Unity, pero allí todos los scripts se ejecutan con el contexto del propietario y acceso completo. Por tanto, un error de acceso o una excepción de un script de avatar en el juego no se manifiestan en el editor.

El contenido de Build & Test solo existe en el cliente local. Un mundo de prueba se carga en una instancia local sin otros jugadores y los demás jugadores nunca reciben un avatar de prueba. Para comprobar cualquier comportamiento que dependa del cliente que ejecuta el código, hay que subir el contenido y entrar en la misma instancia desde un segundo cliente, por ejemplo con otra cuenta o con ayuda de un amigo. Un prop generado devuelve `Self` en el cliente de quien lo generó y `Other` en el otro. Solo el segundo cliente permite observar lo que ve un jugador que entra más tarde. Con el filtro Scripts predeterminado, el cliente de un amigo ejecuta los scripts del avatar y los props, y el de un desconocido no. Para probar las otras copias de los scripts, se usa el cliente de un amigo (o un cliente cuyo filtro Scripts esté en Show). Para comprobar qué ven los demás, se usa el cliente de alguien que no sea amigo o se configura su filtro Scripts en Hide.

Hay que recopilar el registro del juego antes de reiniciarlo, ya que se sustituye cada vez que se abre. En [Errores de compilación y depuración](errors-and-debugging.md) se explica dónde se encuentra y qué líneas conviene buscar.

## Temas relacionados [#related]

[Eventos](events.md) contiene todos los eventos y sus firmas. [Funcionamiento de los scripts](architecture.md) explica qué comparten los scripts y cómo se gestionan las excepciones. [Serialización](serialization.md) indica qué valores del Inspector llegan a los campos y [Red](networking.md) explica cómo mantener sincronizados los clientes.
