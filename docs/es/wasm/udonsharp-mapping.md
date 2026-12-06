---
title: Equivalencias entre UdonSharp y CVR WASM
description: "Referencia para adaptar scripts de UdonSharp a CVR WASM, con equivalencias para las clases base, los eventos, la comunicación en red, la propiedad y la entrada."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Gran parte de lo que se aprende con UdonSharp en VRChat se puede aplicar a CVR WASM. UdonSharp compila un subconjunto restringido de C# a código de bytes de Udon para VRChat, mientras que CVR WASM admite más características de C#, compila a WebAssembly mediante NativeAOT y ejecuta el módulo en Wasmtime. En ambos casos, los scripts heredan de una clase base de comportamiento y disponen de una API de jugadores como `Player`, eventos de jugadores, props y mundos, y comunicación mediante mensajes de red.

Hay dos diferencias importantes. Udon sincroniza los campos automáticamente, mientras que WASM requiere mensajes explícitos para todo estado compartido. Además, WASM admite genéricos, LINQ, herencia, try/catch y serialización binaria, características que Udon no ofrece. Las equivalencias de las tablas permiten adaptar un script por partes.

Para la comparación se toman como referencia UdonSharp (https://github.com/vrchat-community/UdonSharp) y las clases con implementaciones vacías de `CVR` y `WasmScripting` (`Assembly-CSharp.dll`) que incluye el paquete CCK Wasm.

## Arquitectura de los entornos de ejecución [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Clase base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (debe ser `partial`) |
| Entorno de ejecución | Máquina virtual propia de Udon, basada en una pila | Wasmtime 34 con interrupción por épocas |
| Características del lenguaje | Subconjunto de C# sin genéricos, LINQ ni try/catch y con soporte muy limitado para delegados | C# completo mediante NativeAOT, con genéricos, LINQ y try/catch, y operaciones asíncronas en un solo hilo |
| Resultado de la compilación | Ensamblado de Udon que se guarda en un `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Scripts por objeto | Un `UdonSharpBehaviour` por componente | Una VM por raíz de contenido (avatar, prop o mundo), que comparten varios comportamientos |
| Reflexión | El compilador la emula mediante implementaciones vacías que genera para ello | Desactivada de forma predeterminada (`<IlcDisableReflection>true</IlcDisableReflection>`), con opción de activarla por proyecto |
| Hilos de ejecución | Un solo hilo | Un solo hilo, porque los hilos de WASM están desactivados |

El funcionamiento de CVR se describe con más detalle en [Arquitectura](architecture.md), [Ciclo de vida durante la ejecución](runtime-lifecycle.md) y [Creación de scripts de WASM](authoring.md).

## Clases base equivalentes [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

El detalle que suele pasarse por alto es el modificador `partial`. Las subclases de `WasmBehaviour` lo necesitan porque el generador de código fuente añade otra declaración parcial de la clase con el código necesario para serializarla. Véase [Creación de scripts de WASM](authoring.md#create-a-behaviour).

## Equivalencias básicas de la API [#concepts]

| Concepto | UdonSharp | CVR WASM |
| --- | --- | --- |
| Jugador local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Jugadores remotos | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nombre que se muestra para el jugador | `player.displayName` | `player.GetUsername()` |
| ID de usuario persistente | `player.userId` (obsoleto en la API pública y sin garantía de que se conserve entre sesiones) | `player.GetUserId()`, que requiere el permiso del mundo `AccessUserIdentity` |
| ID de red | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Mundo o escena | `VRC.SDKBase.Utilities.IsValid(...)` | Para un script de mundo, el alcance de la escena siempre es «Self». Los métodos que leen datos del mundo se ofrecen en `CVR.World`. |
| Comprobación de la propiedad | `Networking.IsOwner(gameObject)` o `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | No hay propiedad por GameObject. En un mundo, cada cliente determina por su cuenta quién tiene autoridad y todos eligen al mismo jugador, el del ID de red más bajo (véase [Patrones de autoridad](networking.md#authority-patterns)). En la versión actual del juego, `Networking.GetInstanceOwner()` no devuelve ningún jugador real. Para un prop, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` indica que el cliente es el de quien lo generó. |
| Transferencia de propiedad | `Networking.SetOwner(player, gameObject)` | No hay un mecanismo integrado equivalente. Con el patrón del ID de red más bajo, el relevo se produce automáticamente en `OnPlayerLeft` cuando se va el jugador que tiene la autoridad. |
| Escritura en el registro | `Debug.Log(...)` | `Debug.Log(...)` (con un enlace de la API implementado a mano en `WasmScripting.Bindings.Manual.DebugLinks`) |

La API completa de jugadores se describe en [Player en Funciones del anfitrión de CVR](api/cvr-bindings.md#player), y las reglas de propiedad y alcance figuran en [Permisos](permissions.md).

## Callbacks de eventos [#event-callbacks]

| Evento de UdonSharp | Equivalente en CVR WASM | Notas |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mismos nombres | WASM también ofrece `PostUpdate`, `PostLateUpdate` y `PostFixedUpdate` para ejecutar código después de los sistemas de Unity y CVR, según se describe en [Orden de ejecución](events.md#execution-order). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mismos nombres | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | El parámetro es de otro tipo. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | El nombre en CVR termina en el sufijo `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Como CVR pasa un solo argumento, el evento no identifica el volumen de activación. Para tratar cada activador por separado se usa `OnTriggerEnter(Collider)` de Unity, como se indica en [Eventos de jugadores](events.md#player-events). |
| `OnTriggerEnter(Collider)` | Mismo evento | El evento de física de Unity funciona igual en ambos entornos. |
| `OnCollisionEnter(Collision)` | Mismo evento | |
| `OnPickup`, `OnDrop` (VRCPickup) | Sin equivalente directo | En CVR, la interacción se configura con `CVRPointer` o `CVRInteractable` y llamadas persistentes de UnityEvent. |
| `OnPreSerialization`, `OnDeserialization` | Sin equivalente | Udon sincroniza el estado automáticamente. En CVR, el script envía y recibe los mensajes de forma explícita mediante `Networking.SendMessage` y `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Aunque existe `OnInstanceOwnerChange(CVR.Player)`, en la versión actual del juego `Networking.GetInstanceOwner()` no devuelve ningún jugador real. Por eso se asigna la autoridad al jugador con el ID de red más bajo y se transfiere en `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Con `CVRInput`, se puede leer `CVRInput.GetButtonDown(CVRButton.Jump)` en `Update` o suscribirse a `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Sin equivalente directo | El script lee `LocalPlayer.PlayerObject.GetCurrentHeight()` y calcula la diferencia con el valor anterior. |
| `OnStationEntered(VRCPlayerApi)` | Sin equivalente directo | CVR carece de una API de estaciones integrada y usa componentes de silla o asiento. |
| `VRCPlayerApi.IsUserInVR()` | Sin enlace directo en la API. `LocalPlayer.GetPlaySpaceOffset()` sirve como indicio porque `PlayerSetup.GetPlayerPlaySpaceOffset` devuelve `Vector3.zero` cuando `isUsingVr == false`. Así, el resultado siempre es cero en escritorio y pasa a ser distinto de cero cuando un usuario de VR se desplaza en su espacio de juego. También da cero si el usuario de VR permanece inmóvil justo en el centro del área de seguimiento. |

[Eventos](events.md) reúne el catálogo completo de eventos de CVR.

## Red [#networking]

Las mayores diferencias entre Udon y CVR están en la comunicación en red.

### Sincronización del estado en Udon [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon se encarga del formato de transmisión, de decidir cuándo serializar los datos y de sincronizar a los jugadores que entran más tarde. En CVR, esas tareas se implementan en el script.

### Sincronización del estado en CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

El script debe definir el protocolo, usar el SendType adecuado y comprobar si el remitente tiene autoridad. El equipo de ChilloutVR considera que este control explícito es una ventaja, ya que permite prever el consumo de ancho de banda y evita que haya actividad de red sin que el script la solicite, aunque exija más código repetitivo. El [ejemplo del contador sincronizado en red](examples/06-networked-counter.md) muestra una implementación completa. [BufferReader y BufferWriter](api/buffer-reader-writer.md) describe cómo empaquetar los datos, y [Red](networking.md) detalla los presupuestos y las reglas de descarte.

### Modelo de propiedad [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Alcance de la propiedad | Por `GameObject` | Sin propiedad integrada por objeto. El script elige a un jugador con autoridad sobre toda la instancia. |
| Adquisición de la propiedad | `Networking.SetOwner(player, gameObject)` | No se puede adquirir la propiedad. La autoridad corresponde al jugador con el ID de red más bajo. |
| Pérdida de la propiedad | Automática al desconectarse el propietario | Cuando el jugador con autoridad se desconecta, el jugador con el siguiente ID de red más bajo toma el relevo automáticamente en `OnPlayerLeft`. |
| Consulta de la propiedad | `Networking.GetOwner(gameObject)` o `IsOwner(gameObject)` | El script define funciones auxiliares como `GetAuthority()` e `IsAuthority()` a partir de `Player.GetAllPlayers()`. |
| Evento de transferencia | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, con el jugador que se va como argumento para excluirlo de la elección. |

Aunque CVR tiene un propietario de la instancia, la API de scripts no permite consultarlo en la versión actual del juego. `Networking.GetInstanceOwner()` es una implementación provisional que no devuelve ningún jugador real, y `OnInstanceOwnerChange` solo se emite cuando cambia el propietario. Ninguno de los dos sirve para determinar la autoridad. [Patrones de autoridad](networking.md#authority-patterns) explica cómo sustituirlos por una función auxiliar que elige el ID de red más bajo. Como los ID de red coinciden en todos los clientes pero el orden de `Player.GetAllPlayers()` puede variar, la asignación de roles nunca debe depender de la posición en esa lista.

En un prop, la condición `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` se cumple en el cliente de quien lo generó. En el cliente actual, los scripts de avatar tienen el contexto de propietario `None`, como se explica en [Permisos](permissions.md).

### Eventos personalizados entre clientes [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Para que el mensaje solo llegue al jugador con autoridad, se obtiene ese jugador mediante la función auxiliar `GetAuthority()` y se pasa `new short[] { owner.GetNetworkId() }` como `playerIds`.

## Entrada del jugador [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (se ejecuta en U#, aunque VRC lo restringe) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` o `.WasPressedThisFrame(...)` |
| Eventos de entrada de VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | El script lee `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` y otros valores desde `Update`. |
| Entrada configurada mediante `UdonInputEventArgs.floatValue` | La escritura se hace con `CVRInput.SetMovement(...)` y solo surte efecto desde scripts de mundo. |

[CVR Input](api/cvr-input.md) describe el modelo de memoria con doble búfer e indica qué scripts pueden escribir en ella.

## Almacenamiento [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Guardado persistente del mundo | Sin soporte integrado. URL/VRCString con servicios externos es una solución de compromiso. | `WasmScripting.FileStorage` solo está disponible en mundos, con una cuota por mundo y datos cifrados en disco. |
| Persistencia por jugador | Sin soporte integrado | Se usa el mismo mecanismo, con los datos separados dentro del archivo de guardado según `Player.GetUserId()`. |
| Estado durante la sesión | Campos con `[UdonSynced]` | `[WasmSerialized]` para los campos privados y `Networking.SendMessage` para sincronizar entre clientes. |

El almacenamiento de CVR ofrece una ventaja cuando los datos se deben conservar en un mismo mundo. El mecanismo se explica en [Almacenamiento de archivos](file-storage.md) y se usa en los ejemplos de [juego incremental pasivo](examples/world/idle.md) y [RPG](examples/world/rpg.md).

## HTTP y operaciones externas de entrada y salida [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Solicitudes web | `VRCImageDownloader` y `VRCStringDownloader`, con límites y restricciones por dominio | Esta versión carece de funciones HTTP del anfitrión, aunque ya se guardan los permisos del mundo `HttpApiAllowed` y `HttpAllowedDomains`. Véase [Permisos del mundo](world-permissions.md). |
| Carga de texturas desde una URL | `VRCImageDownloader.DownloadImage` | Todavía no es posible. Las texturas se deben incluir en el mundo. |
| Sockets en modo raw | No disponible | No disponible |

## Características del lenguaje [#language-features]

| Característica | UdonSharp | CVR WASM |
| --- | --- | --- |
| Genéricos (`List<T>`, `Dictionary<K,V>`) | Soporte parcial, solo para genéricos integrados | Soporte completo mediante NativeAOT |
| LINQ | Sin soporte | Soporte completo |
| `try` / `catch` / `finally` | Soporte limitado o desactivado | Soporte completo, incluidas las excepciones que se propagan de WASM al anfitrión. |
| `async` / `await` | Sin soporte | C# los admite, pero la ejecución se limita a un hilo y las continuaciones se ejecutan en la misma invocación. |
| Clases personalizadas que no son comportamientos | Se declaran con `[System.Serializable]` y siguen reglas específicas. | Se marcan con `[WasmSerialized]` y sus campos se serializan según las reglas habituales. |
| Interfaces | Sin soporte | Admitidas |
| Herencia | Solo se admiten subclases directas de `UdonSharpBehaviour`, sin tipos abstractos intermedios. | Se admiten cadenas de herencia arbitrarias, incluso con tipos abstractos intermedios. |
| `struct` | Soporte parcial | Soporte completo, incluidas las estructuras de solo lectura y las estructuras de registro |
| Delegados, `Action` y `Func` | Sin soporte | Admitidos |
| Código no seguro y punteros | Sin soporte | WASM bloquea el código no seguro y carece de punteros directos. |
| Reflexión | Emulada únicamente para `GetProgramVariable` y `SendCustomEvent` | Desactivada de forma predeterminada (`IlcDisableReflection=true`), con opción de activarla por proyecto |
| `Span<T>` / `ReadOnlySpan<T>` | Sin soporte | Soporte completo y uso generalizado en el entorno aislado |

Cuando UdonSharp impone una limitación, la implementación en C# estándar suele funcionar en WASM. El caso inverso es menos frecuente.

## Atributos [#attributes]

| Atributo de UdonSharp | Equivalente en CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | La sincronización se implementa con mensajes de red explícitos, ya que no hay un atributo equivalente. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | No corresponde. |
| `[FieldChangeCallback("PropertyName")]` | El script debe encapsular el campo en una propiedad cuyo método de escritura ejecute las acciones adicionales. |
| `[RecursiveMethod]` | Este atributo no hace falta porque WASM admite la recursión normal. |
| `[SerializeField]` | Tiene el mismo comportamiento que en Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | El módulo WASM admite estos atributos, pero los elimina si no se incluye `UNITY_EDITOR_ATTRIBUTES` entre los símbolos del preprocesador del proyecto. Véase [Atributos disponibles](api/available-attributes.md). |
| `[ExternallyVisible]` | Es obligatorio para cualquier método que el anfitrión invoque por nombre, sea desde una escucha persistente de UnityEvent (Button.onClick, etc.), un `CVRInteractable` o un evento de animación. Sin el atributo, la llamada se omite sin aviso. Los eventos del ciclo de vida (`Start`, `Update`, ...) y los del juego (`OnPlayerJoined`, `OnPlayerLeft`, ...) se detectan por los nombres de las enumeraciones y no requieren el atributo. El mecanismo se explica en [Reconexión de eventos de Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Patrones habituales de adaptación [#common-porting-patterns]

### Contador con sincronización manual [#manual-sync-counter]

Código de Udon

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

En CVR, el jugador con el ID de red más bajo es el único con autoridad.

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

El [ejemplo del contador sincronizado en red](examples/06-networked-counter.md) incluye la implementación completa en CVR para compararla con la de Udon.

### Marcador basado en la lista de jugadores [#player-list-scoreboard]

Código de Udon

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Código de CVR

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` funciona en mundos, props y avatares. Si el script conserva una lista de jugadores, puede actualizarla al recibir los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`, sin tener que consultarla repetidamente.

### Estaciones, sillas y asientos [#station--chair]

Udon incorpora estaciones (`VRCStation`), una función que CVR resuelve con los componentes de silla y asiento del CCK (`CVRSeat`). Estos se conectan a un `WasmBehaviour` mediante UnityEvents. El componente gestiona la acción de sentarse y el script de WASM solo escucha el UnityEvent.

## Funciones sin equivalencia directa [#things-that-dont-port-cleanly]

| Función de Udon | Alternativa en CVR |
| --- | --- |
| Suavizado de la sincronización en Udon | `[UdonSynced(UdonSyncMode.Linear)]` y `Smooth` interpolan los valores de coma flotante sincronizados. Como CVR no ofrece un mecanismo equivalente, el script debe interpolar los valores a partir del reloj local y del estado recibido. |
| Sistema de interacción de VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR configura la interacción con los componentes `CVRPointer` y `CVRInteractable` del CCK y llamadas persistentes de UnityEvent. |
| Estaciones | CVR carece de estaciones integradas. En su lugar se usan los componentes de asiento del CCK. |
| Compatibilidad con Quest en VRChat | Los scripts de WASM se distribuyen de forma idéntica en todas las plataformas, sin variantes por plataforma. |
| Carga desde una URL | CVR ya incluye los permisos del mundo correspondientes, pero todavía carece de enlaces HTTP. Por ahora, los recursos que se descargarían deben incluirse en el paquete de contenido. |
| `OnPlayerHeldItemPickupDrop` | Sin equivalente. |

## Funciones adicionales de CVR [#things-cvr-has-that-udon-doesnt]

| Función | Aplicación |
| --- | --- |
| `FileStorage` | Datos de guardado persistentes por mundo. |
| Compatibilidad amplia con C# | Genéricos, LINQ, operaciones asíncronas y soporte completo de try/catch. |
| Eventos de fin de fase | `PostUpdate`, `PostLateUpdate` y `PostFixedUpdate` se ejecutan después de todos los sistemas de Unity y CVR. |
| `BufferWriter` y `BufferReader` | Empaquetado binario compacto de mensajes de red. |
| API `WorldPermissions` | Capacidades sujetas a aprobación del usuario, como el acceso a la identidad, HTTP y la cuota de almacenamiento. |
| `CVRInput` con acceso de escritura (solo en scripts de mundo) | Control de la entrada del jugador local desde un script. |
| Una VM por raíz de contenido | Un mundo puede coordinar cientos de comportamientos que comparten estado sin el costo de una VM por componente. |
| Serialización mediante un generador de código fuente | Mecanismo de serialización más compacto que la sincronización de Udon basada en reflexión. |

## Viabilidad de una capa de traducción [#is-a-translation-layer-feasible]

Una traducción literal del código de UdonSharp a WASM resulta poco práctica por las diferencias fundamentales entre los entornos de ejecución. La propiedad por GameObject de Udon carece de un equivalente directo en WASM, y la alternativa depende de si el diseño recurre a una sola autoridad (el jugador con el ID de red más bajo), a la autoridad de quien generó el prop o a un modelo distribuido entre pares. Cada campo `[UdonSynced]` exige decisiones que un traductor no puede deducir, como la frecuencia de difusión, el envío de cambios o de una instantánea y la sincronización de quienes entran más tarde. Además, como Udon desactiva los genéricos, LINQ y try/catch, sus scripts nunca usan esas características. Al trasladar código de WASM a Udon, esas dependencias pueden hacer que deje de funcionar.

Con esta guía y los [ejemplos](/wasm/examples/) es viable adaptar el código a mano. Los ejemplos muestran patrones conocidos en Udon, como el contador de clics, el juego por turnos, el estado sincronizado en red y el almacenamiento de archivos. El [Validador de scripts](validator.mdx) señala los errores más comunes al adaptar código de UdonSharp, como el acceso a propiedades (`player.displayName` en lugar de `player.GetUsername()`), las llamadas relativas a la propiedad y los tipos sin enlace.

## Páginas relacionadas [#related]

[Arquitectura](architecture.md) explica cómo se organiza el entorno de ejecución de WASM, y [Permisos](permissions.md) describe las diferencias entre los enlazadores y las comprobaciones de propietario y alcance. [Eventos](events.md) reúne el catálogo completo con sus firmas, y [Red](networking.md) explica el envío y la recepción de mensajes. [Ejemplos](/wasm/examples/) incluye patrones listos para probar en casos habituales de juego, y [API no expuesta](api/not-exposed.md) enumera lo que bloquea el entorno aislado de CVR.
