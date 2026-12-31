---
title: Equivalencias entre UdonSharp y WASM de CVR
description: "Referencia para adaptar scripts de VRChat: equivalencias en CVR WASM de clases base, eventos, comunicación en red, propiedad y entradas de UdonSharp."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Gran parte de los conocimientos de UdonSharp adquiridos en VRChat se pueden aplicar en CVR. UdonSharp compila un subconjunto limitado de C# a bytecode de Udon de VRChat, mientras que los scripts de WASM de CVR se compilan a WebAssembly con casi todo C# y el juego los ejecuta en un entorno aislado con un límite de tiempo por llamada. En ambos casos, los scripts heredan de una clase base de comportamiento y disponen de una API similar a `Player`, eventos de jugadores, props y mundos, y mensajería en red.

Hay dos diferencias fundamentales. Udon sincroniza los campos automáticamente, mientras que WASM requiere mensajes explícitos para cualquier estado compartido. WASM también admite genéricos, LINQ, herencia, try/catch y serialización binaria, características que Udon no admite. Las tablas siguientes muestran las equivalencias para adaptar los scripts por partes.

La comparación se basa en UdonSharp (https://github.com/vrchat-community/UdonSharp) y, para CVR, en las clases `CVR` y `WasmScripting` contra las que se compilan los scripts, incluidas en el módulo WASM del CCK.

## Arquitectura general [#high-level-architecture]

| | UdonSharp | WASM de CVR |
| --- | --- | --- |
| Clase base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (debe ser `partial`) |
| Entorno de ejecución | VM de Udon (propia, basada en una pila) | WebAssembly en un entorno aislado con un límite de tiempo por llamada (véase [Límites](limits.md#compute-budget)) |
| Subconjunto del lenguaje | Subconjunto de C# sin genéricos, LINQ, try/catch ni, en general, delegados | C# casi completo con compilación anticipada (genéricos, LINQ, try/catch y operaciones asíncronas en un solo hilo) |
| Resultado de la compilación | Ensamblador de Udon, guardado en un `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Cantidad de scripts por objeto | Un `UdonSharpBehaviour` por componente | Un módulo de scripts por contenido (mundo, prop o avatar), compartido por todos sus comportamientos, con un único presupuesto de tiempo y canal de red |
| Reflexión | Emulada mediante adaptadores generados por el compilador | Desactivada de forma predeterminada. Se activa con `enableReflection` en el `CCKWasmProjectDescriptor`, a costa de aumentar el tamaño del módulo |
| Hilos | Un solo hilo | Un solo hilo, sin hilos de trabajo |

Los apartados [Arquitectura](architecture.md), [Ciclo de vida del script](runtime-lifecycle.md) y [Creación de scripts](authoring.md) explican estos aspectos de CVR con más detalle.

## Equivalencia de clases base [#base-class-mapping]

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

Es habitual olvidar `partial`. Las clases que heredan de `WasmBehaviour` lo requieren porque el CCK genera el resto de la clase, que restaura los valores del Inspector y despacha los eventos (véase [Creación de scripts](authoring.md#create-a-behaviour)).

## Conceptos [#concepts]

| Concepto | UdonSharp | WASM de CVR |
| --- | --- | --- |
| Jugador local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Jugadores remotos | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nombre visible del jugador | `player.displayName` | `player.GetUsername()` |
| ID de usuario persistente | `player.userId` (obsoleto en la versión pública, no es estable entre sesiones) | `player.GetUserId()`, requiere el permiso de mundo `AccessUserIdentity` |
| ID de red | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Objetos destruidos | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` o `obj.IsDestroyed()`. Un script de mundo puede modificar cualquier elemento de la escena de su propio mundo. |
| Comprobación de propietario | `Networking.IsOwner(gameObject)` o `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | No hay propiedad por GameObject. En un mundo, cada cliente elige por su cuenta la misma autoridad, el jugador con el ID de red más bajo (véase [Patrones de autoridad](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego. En un prop, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` identifica a quien lo generó |
| Transferencia de propiedad | `Networking.SetOwner(player, gameObject)` | No hay un equivalente integrado. Con la autoridad basada en el ID de red más bajo, la transferencia ocurre automáticamente en `OnPlayerLeft` cuando sale el jugador con autoridad. |
| Registro | `Debug.Log(...)` | `Debug.Log(...)`, escribe en `Player.log` del juego (véase [Errores de compilación y depuración](errors-and-debugging.md#where-the-log-is)) |

La API completa de jugadores figura en [Player en la página de la API de CVR](api/cvr-bindings.md#player) y las reglas de propiedad y alcance se describen en [Permisos](permissions.md).

## Callbacks de eventos [#event-callbacks]

| Evento de UdonSharp | Equivalente en WASM de CVR | Observaciones |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mismos nombres | WASM también expone `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` para ejecutar código después de los sistemas de Unity y CVR (véase [Orden de ejecución](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mismos nombres | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | El tipo del parámetro es distinto |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | El nombre termina en `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | En CVR recibe un solo argumento, por lo que no indica en qué colisionador entró el jugador, y el evento `OnTriggerEnter(Collider)` de Unity nunca se emite para los colisionadores de los jugadores. Cada zona de activación debe tener su propio GameObject con su propio script (véase [Eventos de jugadores](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Igual | Evento de física de Unity con el mismo comportamiento |
| `OnCollisionEnter(Collision)` | Igual | |
| `OnPickup`, `OnDrop` (VRCPickup) | Sin equivalente directo | En CVR la interacción se configura mediante `CVRPointer` / `CVRInteractable` y llamadas persistentes de UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Sin equivalente | Udon sincroniza automáticamente, mientras que CVR usa llamadas explícitas a `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Existe `OnInstanceOwnerChange(CVR.Player)`, pero `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego. La autoridad debe basarse en el ID de red más bajo y transferirse en `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: se lee `CVRInput.GetButtonDown(CVRButton.Jump)` en `Update` o se realiza una suscripción a `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Sin equivalente directo | El script lee `LocalPlayer.PlayerObject.GetCurrentHeight()` y calcula la diferencia respecto al valor anterior |
| `OnStationEntered(VRCPlayerApi)` | Sin equivalente directo | CVR usa componentes de silla y asiento en lugar de una API de estaciones integrada |
| `VRCPlayerApi.IsUserInVR()` | Sin equivalente directo. `LocalPlayer.GetPlaySpaceOffset()` sirve como aproximación. El juego siempre devuelve un desplazamiento de cero en modo escritorio y uno distinto de cero cuando el usuario de VR se mueve por su espacio de juego. Si permanece inmóvil en el centro exacto del seguimiento, el valor también es cero. |

El catálogo completo de eventos de CVR está en [Eventos](events.md).

## Comunicación en red [#networking]

La comunicación en red es el aspecto en el que más difieren ambos sistemas.

### Estado sincronizado en red en Udon [#networked-state-udons-approach]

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

Udon se encarga del formato de transmisión, la programación de la serialización y la sincronización de los jugadores que entran más tarde. En CVR, el script debe implementar esa parte.

### Estado sincronizado en red en CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

El protocolo, el SendType y la comprobación de que el remitente tiene autoridad se definen en el script. El equipo de ChilloutVR considera que esto es una ventaja porque el uso del ancho de banda es predecible y no hay actividad de red implícita, aunque requiere más código de preparación. El [ejemplo del contador sincronizado en red](examples/06-networked-counter.md) incluye una versión completa. [BufferReader y BufferWriter](api/buffer-reader-writer.md) explica el empaquetado de datos y [Comunicación en red](networking.md) recoge los presupuestos y las reglas de descarte.

### Modelo de propiedad [#ownership-model]

| | UdonSharp | WASM de CVR |
| --- | --- | --- |
| Granularidad | Por `GameObject` | Sin mecanismo integrado, el script elige una autoridad para toda la instancia |
| Adquisición de la propiedad | `Networking.SetOwner(player, gameObject)` | No es posible. La autoridad corresponde a quien tiene el ID de red más bajo |
| Liberación de la propiedad | Implícita al desconectarse | Implícita al desconectarse. El jugador con el siguiente ID de red más bajo asume la autoridad en `OnPlayerLeft` |
| Consulta | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Funciones auxiliares propias `GetAuthority()` / `IsAuthority()` sobre `Player.GetAllPlayers()` |
| Evento de transferencia | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, con el jugador que sale como argumento para excluirlo |

CVR tiene un propietario de instancia, pero la API de scripts no permite consultarlo en la versión actual del juego. `Networking.GetInstanceOwner()` es una implementación provisional que no devuelve un jugador real y `OnInstanceOwnerChange` solo se emite cuando cambia el propietario. Ninguno de los dos sirve para establecer la autoridad. [Patrones de autoridad](networking.md#authority-patterns) explica la función auxiliar que los sustituye, basada en el ID de red más bajo. Los ID de red son iguales en todos los clientes, pero el orden de `Player.GetAllPlayers()` varía, por lo que nunca se deben asignar funciones según la posición en la lista.

Para comprobar si el jugador local generó un prop, se usa `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. En el cliente actual, los scripts de avatar tienen el contexto de propietario `None` (véase [Permisos](permissions.md)).

### Eventos personalizados entre clientes [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Para enviar un mensaje solo a la autoridad, se obtiene el jugador con la función auxiliar `GetAuthority()` y se pasa `new short[] { owner.GetNetworkId() }` como `playerIds`.

## Entradas [#input]

| UdonSharp | WASM de CVR |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (funciona en U#, aunque VRC lo restringe) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, comparado con `WasButtonDown` para detectar una pulsación (`WasPressedThisFrame` también se activa al soltar el botón en el módulo actual del CCK) |
| Eventos de entrada de VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Se leen `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, etc. desde `Update` |
| Escritura de entradas mediante `UdonInputEventArgs.floatValue` | Se escriben con `CVRInput.SetMovement(...)`. Solo surte efecto desde scripts de mundo |

[Entradas de CVR](api/cvr-input.md) explica cuándo se actualizan los valores de entrada y qué scripts pueden escribirlos.

## Almacenamiento [#storage]

| | UdonSharp | WASM de CVR |
| --- | --- | --- |
| Guardado persistente en mundos | Sin mecanismo integrado. Se recurre a URL/VRCString mediante servicios externos | `WasmScripting.FileStorage`: solo para scripts de mundo, con autorización del jugador y dentro de la cuota que este elija |
| Persistencia por jugador | Sin mecanismo integrado | Incluida en el mecanismo anterior. Los archivos se guardan en la computadora de cada jugador, así que cada guardado ya es individual |
| Estado durante la sesión | Campos `[UdonSynced]` | Campos normales que cada cliente conserva por separado, junto con `Networking.SendMessage` para compartirlos |

El almacenamiento de CVR facilita la persistencia dentro de un mismo mundo. Véanse [Almacenamiento de archivos](file-storage.md) y los ejemplos de [Idle](examples/world/idle.md) y [RPG](examples/world/rpg.md).

## HTTP y entrada/salida externa [#http--external-io]

| | UdonSharp | WASM de CVR |
| --- | --- | --- |
| Solicitudes web | `VRCImageDownloader` / `VRCStringDownloader`, con límites y dominios restringidos | No hay API HTTP para scripts en la versión actual del juego. Los permisos de mundo `HttpApiAllowed` y `HttpAllowedDomains` existen, pero solo se guardan. Véase [Permisos de mundo](world-permissions.md). |
| Carga de texturas desde una URL | `VRCImageDownloader.DownloadImage` | Aún no es posible. Las texturas deben incluirse con el mundo |
| Sockets sin procesar | No es posible | No es posible |

## Características del lenguaje [#language-features]

| Característica | UdonSharp | WASM de CVR |
| --- | --- | --- |
| Genéricos (`List<T>`, `Dictionary<K,V>`) | Compatibilidad parcial, solo los integrados y sin genéricos personalizados | Compatibilidad completa (mediante NativeAOT) |
| LINQ | No compatible | Compatibilidad completa |
| `try` / `catch` / `finally` | Limitado o desactivado | Compatibilidad completa. Se captura `Exception` y se lee `e.GetBaseException()`, porque los errores del juego y las builds de Debug cambian el tipo de excepción (véase [Excepciones en los scripts](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | No compatible | Compila, pero todo se ejecuta en un solo hilo, por lo que no permite realizar trabajo en paralelo |
| Clases personalizadas (que no son comportamientos) | Mediante `[System.Serializable]`, con reglas específicas | La clase o estructura debe marcarse con `[System.Serializable]` y `partial`. Todos sus campos deben ser serializables, o se omite el tipo entero (véase [Serialización](serialization.md#your-own-classes-and-structs)). Una clase con `[WasmSerialized]` también compila, pero Unity no muestra ni guarda el campo. |
| Interfaces | No compatible | Compatible |
| Herencia | Solo clases que heredan directamente de `UdonSharpBehaviour` (sin tipos abstractos intermedios) | Cadenas de herencia arbitrarias, incluidos tipos abstractos intermedios |
| `struct` | Parcial | Compatibilidad completa, incluidas las estructuras de solo lectura y las estructuras de registro |
| Delegados / `Action` / `Func` | No compatible | Compatible |
| Código unsafe y punteros | No compatible | Permitido. Los punteros apuntan a la memoria del propio script |
| Reflexión | Emulada solo para `GetProgramVariable` / `SendCustomEvent` | Desactivada de forma predeterminada. Se activa con `enableReflection` en el `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | No compatible | Compatibilidad completa. Los mensajes de red y el contenido de los archivos llegan como spans |

Por lo general, si una limitación de UdonSharp impide usar una característica, es probable que su versión normal de C# funcione en WASM. Lo contrario es menos frecuente.

## Atributos [#attributes]

| Atributo de UdonSharp | Equivalente en WASM de CVR |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Sin equivalente. Se usa comunicación en red explícita |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | No aplicable |
| `[FieldChangeCallback("PropertyName")]` | Se implementa encapsulando el campo en una propiedad cuyo método de escritura ejecute las acciones adicionales |
| `[RecursiveMethod]` | No hace falta, WASM admite la recursión normal |
| `[SerializeField]` | Funciona igual que en Unity. El campo privado aparece en el Inspector y su valor llega al script |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Admitidos, pero se eliminan del módulo WASM si no se añade `UNITY_EDITOR_ATTRIBUTES` a los símbolos del preprocesador del proyecto. Véase [Atributos disponibles](api/available-attributes.md). |
| `[ExternallyVisible]` | Es obligatorio en todo método que el juego invoque por nombre mediante escuchas persistentes de UnityEvent (Button.onClick, etc.) y acciones Method Call de `CVRInteractable`. El método debe ser público, sin argumentos o con un solo argumento de tipo `int`, `float`, `string`, `bool` u `Object`. Sin el atributo, la llamada no tiene efecto ni genera errores. Los eventos de animación no pueden llamar directamente a un script, porque el juego elimina todos los eventos de animación salvo los de una lista reducida integrada. El evento debe llamarse `CustomTrigger` y el objeto del Animator debe tener un `CVRInteractable` con una acción On Custom Trigger que realice un Method Call. Los eventos del ciclo de vida (`Start`, `Update`, ...) y los del juego (`OnPlayerJoined`, `OnPlayerLeft`, ...) se detectan por sus nombres y no requieren el atributo. Véase [Llamadas a scripts desde eventos de Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Patrones habituales de adaptación [#common-porting-patterns]

### Contador con sincronización manual [#manual-sync-counter]

Udon:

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

CVR (una autoridad, el jugador con el ID de red más bajo):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

El [ejemplo del contador sincronizado en red](examples/06-networked-counter.md) explica paso a paso el patrón de autoridad.

### Marcador basado en la lista de jugadores [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` funciona en mundos, props y avatares. Si se conserva una lista de jugadores, se puede actualizar mediante los eventos del juego `OnPlayerJoined` / `OnPlayerLeft` en lugar de consultarla repetidamente.

### Estaciones y sillas [#station--chair]

Udon incorpora estaciones (`VRCStation`), una función para la que CVR dispone de sus propios componentes de silla y asiento (`CVRSeat` del CCK), vinculados a un `WasmBehaviour` mediante UnityEvents. El componente gestiona la acción de sentarse y el script de WASM solo escucha el UnityEvent.

## Funciones sin equivalencia directa [#things-that-dont-port-cleanly]

| Función de Udon | Situación en CVR |
| --- | --- |
| Suavizado de la sincronización en Udon | `[UdonSynced(UdonSyncMode.Linear)]` y `Smooth` interpolan los valores de coma flotante sincronizados. CVR no ofrece un equivalente, por lo que el script debe interpolar a partir de los tiempos locales y del estado recibido. |
| Sistema de interacción de VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR usa los componentes `CVRPointer` / `CVRInteractable` del CCK, conectados mediante llamadas persistentes de UnityEvent. |
| Estaciones | No hay estaciones integradas en CVR. Se usan los componentes de asiento del CCK. |
| Compatibilidad con Quest de VRChat | Los scripts de WASM se distribuyen de forma idéntica en todas las plataformas, sin variantes por plataforma. |
| Carga desde URL | CVR todavía carece de API HTTP para scripts y solo dispone de los indicadores de permisos de mundo correspondientes. Por ahora, los recursos que se descargarían deben incluirse en el paquete de contenido. |
| `OnPlayerHeldItemPickupDrop` | Sin equivalente. |

## Funciones adicionales de CVR [#things-cvr-has-that-udon-doesnt]

| Función | Aplicación |
| --- | --- |
| `FileStorage` | Datos de guardado persistentes por mundo. |
| Compatibilidad amplia con C# | Genéricos, LINQ, operaciones asíncronas y compatibilidad completa con try/catch. |
| Eventos de fin de fase | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, que se ejecutan después de todos los sistemas de Unity y CVR. |
| `BufferWriter` / `BufferReader` | Empaquetado binario compacto de mensajes de red. |
| API `WorldPermissions` | Capacidades que el jugador autoriza por mundo: ID reales de usuario, almacenamiento de archivos y su cuota. |
| `CVRInput` con acceso de escritura (solo en scripts de mundo) | Control de las entradas del jugador local mediante código. |
| Un módulo de scripts por contenido (en vez de uno por componente) | Los comportamientos de un mundo comparten estado directamente, sin un programa independiente por componente. |
| Valores del Inspector incorporados durante la compilación | Los valores de los campos del Inspector llegan al script sin reflexión. |

## Viabilidad de una capa de traducción [#is-a-translation-layer-feasible]

Un traductor literal de código de UdonSharp a WASM resulta poco práctico por las diferencias fundamentales entre los entornos de ejecución. La propiedad por GameObject de Udon carece de un equivalente directo en WASM, y la alternativa adecuada depende de si el diseño recurre a una sola autoridad (el jugador con el ID de red más bajo), a la autoridad de quien generó el prop o a un modelo distribuido entre pares. Cada campo `[UdonSynced]` exige decisiones de diseño que un traductor no puede deducir, como la frecuencia de difusión, el envío de diferencias o de una instantánea y la sincronización de quienes entran más tarde. Además, como Udon desactiva los genéricos, LINQ y try/catch, su código nunca los utiliza. Al adaptar código en el sentido inverso, estas características pueden impedir que funcione.

Con esta guía y los ejemplos es viable adaptar el código a mano. Los [ejemplos](/wasm/examples/) muestran patrones conocidos de Udon, como el contador de clics, el juego por turnos, el estado sincronizado en red y el almacenamiento de archivos. El [validador de scripts](validator.mdx) señala los errores más comunes al adaptar código de UdonSharp, como el acceso a propiedades (`player.displayName` en lugar de `player.GetUsername()`), las llamadas relativas a la propiedad y los tipos sin enlace de la API.

## Páginas relacionadas [#related]

[Arquitectura](architecture.md) explica cómo se organiza el entorno de ejecución de WASM y [Permisos](permissions.md) recoge a qué pueden llamar y acceder los mundos, props y avatares. [Eventos](events.md) reúne el catálogo completo con sus firmas y [Comunicación en red](networking.md) explica el envío y la recepción de mensajes. [Ejemplos](/wasm/examples/) incluye patrones listos para probar en situaciones habituales de juego y [API no expuesta](api/not-exposed.md) enumera lo que bloquea el entorno aislado de CVR.
