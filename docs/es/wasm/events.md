---
title: Eventos
description: "Eventos que reciben los scripts WASM de ChilloutVR: firmas, cuándo y dónde se emiten, eventos de Unity que nunca se emiten y orden de ejecución."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Un script recibe un evento si define un método con el nombre y la firma correspondientes, del mismo modo que Unity llama a `Update` en un `MonoBehaviour`. Esta página recoge todos los eventos que envía el juego, cuándo y dónde se emiten, y los eventos de Unity que se compilan pero nunca se ejecutan en ChilloutVR.

## Recepción de eventos en el script [#how-your-script-receives-events]

Para recibir un evento se define un método de instancia con el nombre y los parámetros exactos de las tablas siguientes. El método puede ser `private`. Si se marca con `override`, no se compila. Un método con el nombre correcto pero con otros tipos de parámetros se compila, aunque la llamada falla durante la ejecución y aparece un error en el registro. Por eso es importante copiar las firmas tal como se indican.

Los métodos de eventos pueden definirse en una clase base compartida por varios scripts. En ese caso deben ser `protected`, ya que durante la compilación no es posible llamar a un método `private` de la clase base y se produce el error `CS0122`.

Los eventos no se sincronizan en red. Cada cliente los emite para su propia copia del contenido y las tablas indican en qué clientes se emite cada evento. Salvo que se indique lo contrario, todos los eventos se emiten en scripts de mundos, props y avatares. Sin embargo, los scripts de avatar no pueden llamar a la mayor parte de la API desde estos métodos (véase [Scripts de avatar](permissions.md#avatar-scripts)). El juego omite los eventos que ningún script del contenido define, con una excepción. Mientras haya algún script habilitado en el contenido, el juego llama al módulo para `Update`, `LateUpdate`, `FixedUpdate` y los tres eventos `Post`, aunque ningún script los defina.

## Eventos del ciclo de vida [#lifecycle-events]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `Awake` | `void Awake()` | Una vez, cuando el objeto se activa por primera vez. Todos los scripts del contenido ya tienen los valores del Inspector. |
| `OnEnable` | `void OnEnable()` | Cada vez que se habilita el componente en un objeto activo. |
| `Start` | `void Start()` | Una vez, antes del primer `Update` de un script habilitado. |
| `OnDisable` | `void OnDisable()` | Cada vez que se deshabilita el componente o se desactiva su objeto, y antes de `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Cuando se destruye el objeto o se elimina el contenido. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | En el juego, una vez al cargar el contenido, justo después de aplicar los valores del Inspector y antes de `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | En el editor de Unity, durante la compilación, justo antes de guardar los valores del Inspector. Nunca en el juego. |

[Ciclo de vida del script](runtime-lifecycle.md) muestra el orden completo y qué ocurre cuando se elimina el contenido. En [Serialización](serialization.md#running-code-around-serialization) hay un ejemplo de los dos eventos de serialización.

## Eventos de fotograma [#frame-events]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `Update` | `void Update()` | Una vez por fotograma. |
| `LateUpdate` | `void LateUpdate()` | Una vez por fotograma, después de la animación. |
| `FixedUpdate` | `void FixedUpdate()` | En cada paso de física, cero o más veces por fotograma. La duración del paso depende del ajuste de frecuencia de fotogramas del jugador o de la frecuencia de actualización del visor de VR, por lo que debe leerse `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Cuando el juego y todos los demás scripts han terminado `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Después de `LateUpdate`, cuando el juego ya ha calculado la pose de todos los jugadores para ese fotograma. Es el momento de leer las posiciones finales de los huesos y de la vista. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Después de cada paso de física, cuando ya se han ejecutado todos los `FixedUpdate`. |
| `OnInputReady` | `void OnInputReady()` | Una vez por fotograma, cuando el juego ha recopilado las entradas. En este evento se lee `CVRInput`. Las sustituciones de entradas que se establecen aquí solo se aplican si proceden de scripts de mundos (véase [Entradas de CVR](api/cvr-input.md)). |

Los eventos de fotograma llegan a todos los scripts habilitados en objetos activos, en todos los clientes.

## Eventos de física [#physics-events]

Unity envía estos eventos a los scripts del GameObject que tiene el colisionador o del GameObject que tiene el `Rigidbody` al que pertenece el colisionador. Al igual que en Unity, también llegan a los scripts deshabilitados.

| Evento | Firma | Emisión en la versión actual del juego |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Sí, para colisionadores que no pertenecen a ningún jugador ni prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Sí, para los mismos colisionadores, en cada paso de física mientras permanecen dentro. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Sí, para los mismos colisionadores. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Sí, para colisionadores que no pertenecen a ningún jugador ni prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Sí, para los mismos colisionadores. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Sí, para los mismos colisionadores. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` y la misma firma para los demás | Nunca. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` y la misma firma para los demás | Nunca. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Nunca. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Nunca. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Nunca. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Nunca. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Nunca. |

Cuando el colisionador de un jugador o de cualquier objeto dentro de un prop entra en contacto con el colisionador del script, el juego envía los [eventos de jugadores](#player-events) o los [eventos de props](#prop-events) que se describen más abajo. Para ese contacto no se emite `OnTriggerEnter` ni `OnCollisionEnter`.

## Eventos de renderizado [#rendering-events]

| Evento | Firma | Emisión en la versión actual del juego |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Sí, en el objeto con el renderizador, cuando alguna cámara empieza a verlo. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Sí, cuando ninguna cámara lo ve ya. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Sí, por cada cámara que va a renderizar el objeto. |
| `OnRenderObject` | `void OnRenderObject()` | Sí, después de que una cámara haya renderizado la escena. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` y la misma firma para los demás | Nunca. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Nunca. |

Los eventos de renderizado se ejecutan una vez por cámara y en un mismo fotograma pueden renderizarse las vistas de varias cámaras (espejos, cámara portátil). Conviene que los manejadores hagan el mínimo trabajo posible.

## Eventos de animación, audio y transformación [#animation-audio-and-transform-events]

| Evento | Firma | Emisión en la versión actual del juego |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Sí, en el objeto con el `Animator`. Al igual que en Unity, el Animator deja entonces de aplicar automáticamente el movimiento de raíz. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Nunca. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Nunca. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Nunca. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Nunca. |

## Eventos del ratón [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` y `OnMouseDrag` se compilan, pero nunca se emiten en ningún tipo de contenido, tanto en modo escritorio como en VR. Para responder a los clics se puede usar un `Button` de la interfaz o un CVR Interactable que llame a un método del script (véase [Llamadas a scripts desde eventos de Unity](unity-events-rewiring.md)). Otra opción es leer `CVRInput` y lanzar un rayo desde el script (véase la [Guía de scripts de props](prop-scripting.md#raycasting-from-a-prop)).

## Eventos de jugadores [#player-events]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | En todos los clientes, cuando un jugador entra en la instancia. Un script de mundo lo recibe también para el jugador local y para todos los jugadores que ya estaban en la instancia, porque el cliente carga el mundo antes de conectarse a la instancia. Un script de prop o avatar solo lo recibe para los jugadores que entran después de que se haya cargado el contenido. Para obtener los demás jugadores se usa `Player.GetAllPlayers()` en `Start`, omitiendo los que ya se hayan registrado. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | En todos los clientes, cuando un jugador sale, y para el jugador local cuando el cliente se desconecta de la instancia. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | En todos los clientes, cuando cualquier jugador reaparece. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Cuando el colisionador de un jugador entra en un volumen de activación del mismo GameObject que el script, en cada cliente donde Unity detecta la entrada. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | En cada paso de física mientras el jugador permanece dentro. Para que se emita, el script debe definir también `OnTriggerStay(Collider)`, aunque sea un método vacío. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Cuando el jugador sale del volumen de activación. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Cuando el colisionador de un jugador choca con un colisionador del GameObject del script. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Mientras dura el contacto. El script debe definir también `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Cuando termina el contacto. |

Los tres primeros llegan a todos los scripts habilitados que los definen. Los eventos de activación y de colisión solo llegan al script del GameObject con el que se produjo el contacto, y no indican cuál de sus colisionadores intervino. Si es necesario distinguir las zonas, cada una debe estar en un GameObject distinto. Es posible que el jugador al que corresponde el `Player` recibido ya haya salido cuando se use la referencia, por lo que el manejador debe empezar con `if (player == null) return;`.

## Eventos de props [#prop-events]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | En todos los clientes, cuando termina de generarse cualquier prop en la instancia. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | En todos los clientes, cuando se elimina cualquier prop. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Cuando un colisionador de un prop entra en un volumen de activación del GameObject del script. `other` es el colisionador del prop. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Mientras permanece dentro. El script debe definir también `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Cuando sale. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Cuando un colisionador de un prop choca con un colisionador del GameObject del script. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Mientras dura el contacto. El script debe definir también `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Cuando termina el contacto. |

Este script de activación para un mundo o un prop responde al contacto con jugadores, props y cualquier otro objeto.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Eventos de portales [#portal-events]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | En todos los clientes, cuando aparece un portal en la instancia. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | En todos los clientes, cuando se cierra un portal. |

## Propietario de la instancia y mensajes de red [#instance-owner-and-network-messages]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | En todos los clientes, cuando el servidor del juego notifica un cambio de propietario de la instancia. |

No se debe usar `OnInstanceOwnerChange` ni `Networking.GetInstanceOwner()` para escoger el cliente con autoridad. En la versión actual del juego, `GetInstanceOwner()` no devuelve un jugador real y el evento solo comunica los cambios que anuncia el servidor, por lo que es posible que un script nunca llegue a saber quién es el propietario. En [Comunicación en red](networking.md#authority-patterns) se explica el patrón que sí funciona.

Los mensajes de red carecen de un método de evento propio. El script debe suscribirse a `Networking.OnReceiveMessage` de forma explícita y cancelar la suscripción cuando se destruya.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

El delegado se invoca por cada mensaje que recibe el contenido, aunque el script suscrito esté deshabilitado. En [Comunicación en red](networking.md) se explican los envíos, los límites y el caso de los jugadores que entran más tarde.

## Evento de permisos del mundo [#world-permissions-event]

| Evento | Firma | Cuándo se emite |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` o `void OnWorldPermissionsChanged(WorldPermissions permissions)` | En scripts de mundos. Una vez al cargar el mundo con las opciones guardadas por el jugador y cada vez que este aplica cambios. En la versión actual del juego también lo recibe la copia local del avatar de quien lo lleva. Los props y las copias de un avatar en los clientes de otros jugadores nunca lo reciben (véase [Permisos del mundo](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` llega a todos los scripts del mundo, estén habilitados o no. El módulo no captura las excepciones lanzadas durante este evento. Una excepción termina la llamada y deja una `TrapException` en el registro, por lo que hay que capturarlas dentro del manejador. En [Permisos del mundo](world-permissions.md) se explican la solicitud de permisos y sus campos.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Eventos que nunca se ejecutan [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` y `OnApplicationPause(bool)` tienen implementaciones vacías en `WasmBehaviour`, por lo que definirlos no tiene efecto. Los callbacks del editor, como `OnValidate`, `Reset` y `OnDrawGizmos`, se ejecutan en el componente dentro del editor de Unity, donde el script es un componente normal, pero nunca en el juego.

## Orden de ejecución [#execution-order]

`[DefaultExecutionOrder]` se compila, pero no tiene efecto en el CCK actual. La compilación asigna el mismo orden a todos los scripts, por lo que no se puede depender de un orden concreto de ejecución entre scripts para un mismo evento. Esto se aplica a los eventos de fotograma, los eventos `Post`, `OnInputReady`, `OnInstanceOwnerChange` y los eventos de jugadores, props y portales que llegan a todos los scripts. También se aplica a `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` y los eventos de activación y de colisión, que Unity invoca por objeto. Tampoco hay un orden establecido entre los scripts y los sistemas del juego o los de otro contenido. Cuando un script debe ejecutarse antes que otro, el primero puede llamar al segundo, o bien se puede realizar la segunda parte en un evento `Post`, que se ejecuta cuando todos los scripts han completado la fase correspondiente. En este ejemplo para un mundo o un prop, el script gestor llama directamente a los scripts dependientes.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Si un script lanza una excepción durante uno de los eventos compartidos y no la captura, los scripts a los que aún no les había llegado el turno se quedan sin recibir ese evento en el fotograma (véase [Ejecución de scripts](architecture.md#when-your-script-throws)).

## Llamadas a métodos del script desde eventos de Unity [#calling-your-methods-from-unity-events]

En un mundo o un prop, un `Button`, `Toggle` o `Slider` de la interfaz o un CVR Interactable puede llamar a un método del script mediante una conexión en el Inspector. El método debe ser `public`, llevar el atributo `[ExternallyVisible]` y no recibir argumentos o recibir uno de tipo `int`, `float`, `string`, `bool` o `UnityEngine.Object`. Los eventos de animación no pueden llamarlo directamente. En [Llamadas a scripts desde eventos de Unity](unity-events-rewiring.md) se explica cómo configurarlo y qué comprobar si la llamada no tiene efecto.

## Páginas relacionadas [#related]

[Ciclo de vida del script](runtime-lifecycle.md) presenta estos eventos en orden, desde la carga hasta la eliminación del contenido. [Permisos y control de acceso](permissions.md) explica por qué una llamada dentro de un evento puede lanzar una excepción y [Rendimiento](performance.md) ayuda a reducir el costo de los eventos de fotograma.
