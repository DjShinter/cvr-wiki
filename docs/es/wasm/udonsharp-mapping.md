---
title: Equivalencias entre UdonSharp y CVR WASM
description: "Guía para creadores de VRChat que quieran adaptar a CVR WASM las clases base, los eventos, la lógica de red, la propiedad y la entrada de sus scripts de UdonSharp."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Si vienes de VRChat, puedes aprovechar gran parte de lo que ya sabes de UdonSharp. UdonSharp compila un subconjunto de C# a código de bytes de Udon para VRChat. CVR WASM admite más características de C#, compila a WebAssembly con NativeAOT y ejecuta el módulo en Wasmtime. En ambos casos, creas una subclase de un comportamiento base y tienes una API del estilo de `Player`, eventos de jugadores, objetos generables y mundos, y mensajes de red.

En Udon, los campos se sincronizan automáticamente. En WASM, tú envías mensajes para compartir el estado. Además, WASM admite genéricos, LINQ, herencia, try/catch y serialización binaria, características que Udon no ofrece. Usa las tablas para adaptar tus scripts por partes.

La comparación se basa en UdonSharp (https://github.com/vrchat-community/UdonSharp) y, del lado de CVR, en las clases con implementaciones vacías de `CVR` y `WasmScripting` (`Assembly-CSharp.dll`) incluidas en el paquete CCK Wasm.

## Arquitectura general

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Clase base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (debe ser `partial`) |
| Entorno de ejecución | VM de Udon (propia, basada en una pila) | Wasmtime 34 con interrupción por épocas |
| Características del lenguaje | Subconjunto de C# sin genéricos, LINQ ni try/catch, y con escaso soporte para delegados | C# completo mediante NativeAOT, con genéricos, LINQ, try/catch y operaciones asíncronas en un solo hilo |
| Resultado de la compilación | Ensamblado de Udon guardado en un `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Cantidad de scripts por objeto | Un `UdonSharpBehaviour` por componente | Una VM por raíz de contenido (avatar, objeto generable o mundo), compartida por varios comportamientos |
| Reflexión | Emulada mediante implementaciones vacías que genera el compilador | Desactivada de forma predeterminada (`<IlcDisableReflection>true</IlcDisableReflection>`). Puedes activarla por proyecto. |
| Hilos | Un solo hilo | Un solo hilo (los hilos de WASM están desactivados) |

Para conocer estos detalles en CVR, consulta [Arquitectura](architecture.md), [Ciclo de vida durante la ejecución](runtime-lifecycle.md) y [Creación de un script de WASM](authoring.md).

## Equivalencia entre las clases base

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

Recuerda usar `partial` en todas las subclases de `WasmBehaviour`. El generador de código fuente añade otra declaración parcial de la clase con el código de serialización (consulta [Creación de un script de WASM](authoring.md#create-a-behaviour)).

## Conceptos

| Concepto | UdonSharp | CVR WASM |
| --- | --- | --- |
| Jugador local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Jugadores remotos | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nombre visible del jugador | `player.displayName` | `player.GetUsername()` |
| ID de usuario persistente | `player.userId` (obsoleto en la API pública, puede cambiar entre sesiones) | `player.GetUserId()`, requiere el permiso de mundo `AccessUserIdentity` |
| ID de red | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Mundo o escena | `VRC.SDKBase.Utilities.IsValid(...)` | Desde un script de mundo, la escena siempre tiene el alcance «Self». Los métodos de lectura del mundo están en `CVR.World`. |
| Comprobar si eres el propietario | `Networking.IsOwner(gameObject)` o `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | La propiedad no se asigna a cada GameObject. En un mundo, cada cliente elige al mismo jugador como autoridad, el que tiene el ID de red más bajo (consulta [Patrones de autoridad](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` no devuelve ningún jugador real en la versión actual del juego. En un objeto generable, usa `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para identificar a quien lo generó. |
| Transferir la propiedad | `Networking.SetOwner(player, gameObject)` | No hay un equivalente integrado. Si usas el patrón del ID de red más bajo, la autoridad se transfiere automáticamente en `OnPlayerLeft` cuando se va el jugador que la tenía. |
| Escribir en el registro | `Debug.Log(...)` | `Debug.Log(...)` (enlazado manualmente por `WasmScripting.Bindings.Manual.DebugLinks`) |

La API completa de jugadores está en [Player en Funciones del anfitrión de CVR](api/cvr-bindings.md#player). Consulta [Permisos y control de acceso](permissions.md) para ver las reglas de propiedad y alcance.

## Manejadores de eventos

| Evento de UdonSharp | Equivalente en CVR WASM | Notas |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mismos nombres | WASM también ofrece `PostUpdate`, `PostLateUpdate` y `PostFixedUpdate`, que se ejecutan después de los sistemas de Unity y CVR (consulta [Orden de ejecución](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mismos nombres | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Cambia el tipo del parámetro. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Fíjate en el sufijo `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR pasa un solo argumento, así que el evento no te dice qué activador se disparó. Usa `OnTriggerEnter(Collider)` de Unity para manejar cada activador por separado (consulta [Eventos de jugador](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Igual | Es el mismo evento de física de Unity y se comporta igual. |
| `OnCollisionEnter(Collision)` | Igual | |
| `OnPickup`, `OnDrop` (VRCPickup) | Sin equivalente directo | En CVR, conecta `CVRPointer` o `CVRInteractable` mediante llamadas persistentes de UnityEvent. |
| `OnPreSerialization`, `OnDeserialization` | Sin equivalente | Udon sincroniza automáticamente. En CVR, envía y recibe mensajes explícitamente con `Networking.SendMessage` / `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Existe `OnInstanceOwnerChange(CVR.Player)`, pero `Networking.GetInstanceOwner()` no devuelve ningún jugador real en la versión actual del juego. Elige como autoridad al jugador con el ID de red más bajo y transfiérela en `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Con `CVRInput`, consulta `CVRInput.GetButtonDown(CVRButton.Jump)` en `Update` o suscríbete a `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Sin equivalente directo | Lee `LocalPlayer.PlayerObject.GetCurrentHeight()` y calcula tú la diferencia con el valor anterior. |
| `OnStationEntered(VRCPlayerApi)` | Sin equivalente directo | CVR usa componentes de silla o asiento y carece de una API integrada de estaciones. |
| `VRCPlayerApi.IsUserInVR()` | Sin enlace directo. `LocalPlayer.GetPlaySpaceOffset()` sirve para hacer una estimación porque `PlayerSetup.GetPlayerPlaySpaceOffset` devuelve `Vector3.zero` cuando `isUsingVr == false`. En modo escritorio siempre da cero. En VR da un valor distinto de cero cuando el jugador se desplaza en su espacio de juego, pero también puede dar cero si el jugador permanece justo en el centro del área de seguimiento. |

El catálogo completo de eventos de CVR está en [Eventos](events.md).

## Red

La mayor diferencia entre ambos sistemas está en cómo sincronizan el estado entre clientes.

### Estado sincronizado en red con Udon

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

Udon se encarga del formato de transmisión, de decidir cuándo serializar y de sincronizar a los jugadores que entran más tarde. En CVR, tú escribes esa parte.

### Estado sincronizado en red con CVR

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

Tú diseñas el protocolo, eliges el SendType y compruebas que el remitente tenga autoridad. El equipo de ChilloutVR lo considera una ventaja porque puedes prever el uso de ancho de banda y controlar cuándo se envían los datos, aunque tengas que escribir más código. El ejemplo del [contador sincronizado en red](examples/06-networked-counter.md) muestra una versión completa. [BufferReader y BufferWriter](api/buffer-reader-writer.md) explica cómo empaquetar los datos y [Red](networking.md) detalla los presupuestos y las reglas de descarte.

### Modelo de propiedad

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Alcance de la propiedad | Por cada `GameObject` | Sin propiedad integrada por objeto. Tu script elige una autoridad para toda la instancia. |
| Asumir la propiedad | `Networking.SetOwner(player, gameObject)` | La autoridad se asigna al jugador con el ID de red más bajo. |
| Ceder la propiedad | Automática al desconectarte | Automática al desconectarte. El jugador con el siguiente ID de red más bajo toma el relevo en `OnPlayerLeft`. |
| Consultar la propiedad | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Usa tus propias funciones auxiliares `GetAuthority()` / `IsAuthority()` con `Player.GetAllPlayers()`. |
| Evento de transferencia | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Pasa el jugador que se va como jugador que debes ignorar. |

CVR tiene un propietario de la instancia, pero la API de scripts no permite consultarlo en la versión actual del juego. `Networking.GetInstanceOwner()` es una implementación provisional que no devuelve ningún jugador real y `OnInstanceOwnerChange` solo se ejecuta cuando cambia el propietario, así que ninguno sirve para determinar la autoridad. En [Patrones de autoridad](networking.md#authority-patterns) se explica la función auxiliar que los sustituye con el patrón del ID de red más bajo. Los ID de red coinciden en todos los clientes, pero el orden de `Player.GetAllPlayers()` puede variar. Nunca asignes roles según la posición en esa lista.

Para saber si tú generaste un objeto, comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. En el cliente actual, el contexto de propietario de los scripts de avatar es `None` (consulta [Permisos y control de acceso](permissions.md)).

### Eventos personalizados entre clientes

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

Para enviar el mensaje solo al jugador con autoridad, obtén ese jugador con tu función auxiliar `GetAuthority()` y pasa `new short[] { owner.GetNetworkId() }` como `playerIds`.

## Entrada

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (funciona en U#, aunque VRC lo restringe) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Eventos de entrada de VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lee `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` y otros valores desde `Update`. |
| Valores de entrada mediante `UdonInputEventArgs.floatValue` | Escribe con `CVRInput.SetMovement(...)`. Solo surte efecto desde scripts de mundo. |

En [Entrada de CVR](api/cvr-input.md) se explica el modelo de memoria con doble búfer y qué scripts pueden escribir en él.

## Almacenamiento

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Guardado persistente del mundo | Sin soporte integrado. Como recurso, puedes usar URL/VRCString con servicios externos. | `WasmScripting.FileStorage` es exclusivo de los mundos, con cuota por mundo y cifrado en disco. |
| Persistencia por jugador | Sin soporte integrado | Usa el mismo método y separa los datos dentro de tu archivo de guardado con `Player.GetUserId()`. |
| Estado durante la sesión | Campos `[UdonSynced]` | `[WasmSerialized]` en campos privados y `Networking.SendMessage` para sincronizar entre clientes. |

El almacenamiento de CVR facilita la persistencia dentro de un mismo mundo. Consulta [Almacenamiento de archivos](file-storage.md) y los ejemplos de [juego incremental pasivo](examples/world/idle.md) y [RPG](examples/world/rpg.md).

## HTTP y entrada o salida externa

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Solicitudes web | `VRCImageDownloader` / `VRCStringDownloader`, con límites y restricciones por dominio | En esta versión no hay ninguna función HTTP del anfitrión. Los permisos de mundo `HttpApiAllowed` y `HttpAllowedDomains` ya se guardan. Consulta [Permisos de mundo](world-permissions.md). |
| Cargar texturas desde una URL | `VRCImageDownloader.DownloadImage` | Todavía no se puede. Incluye las texturas en el mundo. |
| Sockets sin procesar | No es posible | No es posible |

## Características del lenguaje

| Característica | UdonSharp | CVR WASM |
| --- | --- | --- |
| Genéricos (`List<T>`, `Dictionary<K,V>`) | Soporte parcial, limitado a los genéricos integrados | Soporte completo mediante NativeAOT |
| LINQ | Sin soporte | Soporte completo |
| `try` / `catch` / `finally` | Limitado o desactivado | Soporte completo. Las excepciones cruzan el límite de WASM y llegan al anfitrión. |
| `async` / `await` | Sin soporte | C# los admite, con un solo hilo. Las continuaciones se ejecutan en la misma invocación. |
| Clases personalizadas que no son comportamientos | Mediante `[System.Serializable]`, con reglas específicas | Añade `[WasmSerialized]` a la clase. Los campos se serializan según las reglas habituales. |
| Interfaces | Sin soporte | Admitidas |
| Herencia | Solo subclases directas de `UdonSharpBehaviour`, sin tipos abstractos intermedios | Cadena de herencia arbitraria, con tipos abstractos intermedios incluidos |
| `struct` | Soporte parcial | Soporte completo, incluidas las estructuras de solo lectura y las estructuras de registro |
| Delegados / `Action` / `Func` | Sin soporte | Admitidos |
| Unsafe y punteros | Sin soporte | Sin soporte. WASM los bloquea y carece de punteros directos. |
| Reflexión | Emulada solo para `GetProgramVariable` / `SendCustomEvent` | Desactivada de forma predeterminada (`IlcDisableReflection=true`). Puedes activarla por proyecto. |
| `Span<T>` / `ReadOnlySpan<T>` | Sin soporte | Soporte completo. Se usan en todo el entorno aislado. |

Como regla general, si te encuentras con una limitación en UdonSharp, lo más probable es que la versión en C# estándar funcione en WASM. El caso inverso es menos común.

## Atributos

| Atributo de UdonSharp | Equivalente en CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Sin equivalente. Sincroniza los datos con mensajes de red explícitos. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | No aplica. |
| `[FieldChangeCallback("PropertyName")]` | Implementa el comportamiento con una propiedad que encapsule el campo y ejecute las acciones adicionales en su método de escritura. |
| `[RecursiveMethod]` | No hace falta. WASM admite la recursión normal. |
| `[SerializeField]` | Funciona igual que en Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Se admiten, pero se eliminan del módulo WASM salvo que añadas `UNITY_EDITOR_ATTRIBUTES` a los símbolos del preprocesador del proyecto. Consulta [Atributos disponibles](api/available-attributes.md). |
| `[ExternallyVisible]` | Obligatorio para cualquier método que el anfitrión invoque por su nombre, como las escuchas persistentes de UnityEvent (Button.onClick, etc.), `CVRInteractable` y los eventos de animación. Si omites el atributo, la llamada no hace nada ni da errores. Los eventos del ciclo de vida (`Start`, `Update`, ...) y del juego (`OnPlayerJoined`, `OnPlayerLeft`, ...) se buscan por su nombre en las enumeraciones y no lo necesitan. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Patrones comunes de adaptación

### Contador con sincronización manual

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

En CVR, hay una sola autoridad y es el jugador con el ID de red más bajo.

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

El ejemplo del [contador sincronizado en red](examples/06-networked-counter.md) contiene la versión completa en CVR para que puedas compararlas.

### Marcador con la lista de jugadores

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

`Player.GetAllPlayers()` funciona en mundos, objetos generables y avatares. Si mantienes una lista, actualízala con los eventos de juego `OnPlayerJoined` / `OnPlayerLeft` para evitar consultarla repetidamente.

### Estaciones y sillas

Udon incluye estaciones (`VRCStation`). En CVR, usa los componentes de silla y asiento del CCK (`CVRSeat`) y conéctalos a un `WasmBehaviour` mediante eventos de Unity. El componente se encarga de sentar al jugador y tu script de WASM solo escucha el UnityEvent.

## Funciones que requieren adaptar el código

| Función de Udon | Cómo resolverlo en CVR |
| --- | --- |
| Suavizado de la sincronización de Udon | `[UdonSynced(UdonSyncMode.Linear)]` y `Smooth` interpolan los valores de coma flotante sincronizados. En CVR, interpola los valores con el reloj local y el estado recibido. |
| Capa de interacción de VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR usa los componentes `CVRPointer` / `CVRInteractable` del CCK conectados mediante llamadas persistentes de UnityEvent. |
| Estaciones | CVR no incluye estaciones. Usa los componentes de asiento del CCK. |
| Compatibilidad con Quest en VRChat | Los mismos scripts de WASM se distribuyen en todas las plataformas. |
| Carga desde una URL | CVR aún carece de un enlace HTTP y solo incluye los permisos de mundo correspondientes. Por ahora, incluye en el contenido lo que antes descargabas. |
| `OnPlayerHeldItemPickupDrop` | Sin equivalente. |

## Funciones de CVR que Udon no ofrece

| Función | Qué permite hacer |
| --- | --- |
| `FileStorage` | Conservar datos de guardado por mundo. |
| Soporte amplio de C# | Usar genéricos, LINQ, operaciones asíncronas y try/catch completo. |
| Eventos para fases específicas | Usar `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` después de todos los sistemas de Unity y CVR. |
| `BufferWriter` / `BufferReader` | Empaquetar mensajes de red en un formato binario compacto. |
| API `WorldPermissions` | Solicitar al usuario permisos para acceder a la identidad, usar HTTP o aumentar la cuota de almacenamiento. |
| `CVRInput` con acceso de escritura (solo en scripts de mundo) | Controlar la entrada del jugador local desde un script. |
| Una VM por raíz de contenido | Compartir estado entre cientos de comportamientos de un mundo sin el costo de una VM por componente. |
| Serialización mediante el generador de código fuente | Usar un mecanismo de serialización más compacto que la sincronización de Udon basada en reflexión. |

## ¿Es viable una capa de traducción?

Traducir el código de UdonSharp a WASM de forma automática y literal es poco práctico porque sus entornos de ejecución funcionan de manera distinta. La propiedad por GameObject de Udon carece de un equivalente directo en WASM. La solución depende de si quieres una sola autoridad (el jugador con el ID de red más bajo), que la autoridad recaiga en quien generó el objeto o un modelo distribuido entre pares. Para cada campo `[UdonSynced]`, tienes que decidir con qué frecuencia difundir el estado, si enviar solo los cambios o una instantánea y cómo sincronizar a quienes entren más tarde. Un traductor no puede tomar esas decisiones por ti. Udon tampoco admite genéricos, LINQ ni try/catch, así que llevar a Udon código de WASM que los use puede dejarlo inservible.

Adapta el código a mano con esta guía y los [ejemplos](/wasm/examples/). Encontrarás patrones que ya conoces de Udon, como el contador de clics, el juego por turnos, el estado sincronizado en red y el almacenamiento de archivos. El [validador de scripts](validator.mdx) señala los errores más comunes al adaptar código de UdonSharp, como el acceso a propiedades (`player.displayName` en lugar de `player.GetUsername()`), las llamadas relacionadas con la propiedad y el uso de tipos sin enlace.

## Páginas relacionadas

[Arquitectura](architecture.md) explica cómo está organizado el entorno de ejecución de WASM. [Permisos y control de acceso](permissions.md) describe las diferencias entre enlazadores y las comprobaciones de propietario y alcance. [Eventos](events.md) reúne todos los eventos y sus firmas, y [Red](networking.md) explica cómo enviar y recibir mensajes. En [Ejemplos](/wasm/examples/) tienes patrones listos para probar, y en [API no expuesta](api/not-exposed.md) puedes consultar qué bloquea el entorno aislado de CVR.
