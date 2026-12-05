---
title: Red
description: Cómo envían mensajes de bytes los scripts de WASM de CVR a otros jugadores y cómo el juego agrupa los mensajes, aplica los límites de envío y los descarta.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Con `Networking.SendMessage`, un script se comunica con sus copias en otros clientes. Pone los datos del mensaje en cola para todos los demás jugadores o para una lista de IDs de red. En cada ciclo de red, CVR empaqueta la cola de cada VM en mensajes de la red de mods. Cada VM dispone de una tasa sostenida de 8 KB/s, un límite de ráfaga de 32 KB y una cola de 256 KB. Un mensaje puede contener como máximo 8113 bytes.

La API está en ambos enlazadores, así que puedes usarla en mundos, objetos generables y avatares. En la versión actual del juego, los mensajes de la copia del avatar de quien lo lleva nunca llegan a las demás copias (consulta [Agrupación y envío de la cola](#batching-and-flushing)).

## API del módulo

En el módulo, la API está en `WasmScripting.Networking` (`WasmScripting.Networking`):

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Los datos de los mensajes se suelen empaquetar con [BufferWriter y BufferReader](api/buffer-reader-writer.md).

## Importaciones del anfitrión

Todas estas funciones pertenecen al módulo `CVR` y provienen de `NetworkingBindings`. Ninguna llama a `CheckAccess`.

| Importación | Firma | Notas |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` es un arreglo de IDs de red de tipo `short`. Si su longitud es 0, el mensaje se difunde a todos. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Consulta [Límites de tamaño](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | En esta versión la función es provisional y devuelve el identificador sin procesar `0`. El módulo recibe un objeto envolvente de tipo `Player` que no representa a ningún jugador real. Consulta [Patrones de autoridad](#authority-patterns) para saber qué usar. |
| `Networking_get_Ping_1` | `() -> i32` | Latencia en ms de la conexión con el servidor del juego. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Devuelve 0 en esta versión. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Tiempo Unix actual en ms menos el tiempo de inicio. En esta versión equivale al tiempo Unix actual. |

El módulo procesa el indicador `loopback` internamente. El anfitrión nunca lo recibe.

## Modos de entrega

Los modos vienen de la enumeración `SendType`:

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

El anfitrión solo distingue entre envío con garantía de entrega y envío sin garantía. `Reliable` usa la entrega garantizada y los otros dos modos envían sin garantía. Usa `Reliable` para eventos puntuales, como terminar una vuelta o pulsar un botón. Usa `Unreliable` para estados que cambian con frecuencia y de los que solo importa el valor más reciente. Si importa el orden de los datos enviados sin garantía de entrega, añade tu propio número de secuencia.

## Envío

`WasmNetworkManager.SendMessage` descarta el mensaje sin avisar en cuatro casos. Ocurre cuando el cliente no puede enviar en ese momento (`TempNetworkManager.CanSendMessage()` es falso), cuando los datos más los 15 bytes de cabecera superan los 8128 bytes, cuando la cola de la VM superaría los 262144 bytes o cuando especificas una lista de destinatarios y ninguno de sus IDs corresponde a un jugador remoto conocido.

El juego quita el ID de tu cliente de las listas de destinatarios. Si la lista tiene más de 28 jugadores, la divide y pone varias copias del mensaje en cola.

## Agrupación y envío de la cola

`FlushMessages` se ejecuta en la fase `Initialization` del bucle de Unity y hace lo siguiente para cada VM:

1. Reduce el contador de bytes enviados a razón de 8192 bytes por segundo.
2. Espera hasta el siguiente envío, `1 / MetaPort.SystemTickRate` segundos después del anterior.
3. Vacía toda la cola si el cliente no puede enviar.
4. Agrupa en un lote los mensajes consecutivos de la cola que tengan la misma garantía de entrega y los mismos destinatarios. Cada lote admite hasta 8128 bytes, con 11 bytes de cabecera del lote y 4 bytes por mensaje.
5. Retiene el lote si al enviarlo el contador superaría los 32768 bytes contabilizados y deja de procesar la cola en ese ciclo.

Cada lote lleva el `NetworkId` de la VM y solo se entrega a la VM con el mismo ID en los demás clientes. El ID es un hash del nombre del objeto raíz del contenido (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` en `Assembly-CSharp.dll`). La raíz de cada mundo u objeto generable tiene el mismo nombre en todos los clientes, así que el ID coincide entre copias.

En la versión actual del juego, los IDs de las copias de un avatar pueden diferir. La raíz del avatar es el objeto del jugador del que cuelga. En los demás clientes ese objeto se llama como el ID de usuario de quien lleva el avatar. En el cliente de quien lo lleva, se llama `_PLAYERLOCAL` y, cuando se carga el avatar, su etiqueta ya ha cambiado de `Player` a `LocalPlayer`. Por eso esa copia nunca pasa por la rama que usa el ID de usuario y acaba con un ID distinto al de todas las demás. Los otros clientes descartan los mensajes que envía el avatar de quien lo lleva, o los entregan al script del avatar del propio receptor si lo tiene. Los mensajes dirigidos a la copia de quien lleva el avatar nunca llegan. Las copias en los clientes de dos jugadores que lo ven sí comparten un ID y pueden comunicarse entre ellas. Si necesitas sincronizar en red la lógica de un avatar, ponla en un objeto generable acoplado, como en el ejemplo [Mostrar y ocultar un accesorio](/wasm/examples/avatar/accessory-toggle/).

## Recepción

En el cliente receptor, el juego busca la VM por su `NetworkId`, obtiene el `Player` correspondiente al remitente y llama una vez por mensaje a la función `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` que exporta el módulo. Esa función dispara `Networking.OnReceiveMessage` dentro del módulo:

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

El cliente receptor ignora los mensajes de jugadores que todavía no conoce.

## Límites de tamaño

Estas son las constantes de `WasmNetworkManager`:

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Tasa sostenida por VM |
| `MaxBytesSendSpike` | 32768 | Límite de ráfaga del contador de bytes enviados |
| `MaxBytesQueued` | 262144 | Capacidad de la cola por VM |
| `MaxBatchBytes` | 8128 | Tamaño máximo del lote. Los datos de un mensaje pueden ocupar como máximo 8113 bytes. |

`WillMessageBeDropped(size)` devuelve verdadero si el mensaje desbordaría la cola o si se cumple `size + 15 > 8128`. La comprobación del contador de ráfaga se hace por separado. Consulta `NetworkCloggedPercentage()` y reduce los envíos mientras el valor siga alto. El valor puede superar 1.

Si envías mensajes con frecuencia, procura que sean pequeños y envíalos sin garantía de entrega. Divide los datos que superen unos 8 KB en fragmentos con etiquetas para que el receptor los vuelva a ensamblar. Omite las actualizaciones prescindibles mientras aumente `NetworkCloggedPercentage()`.

## Destinatarios

Para indicar el destinatario, usa el ID de red de tipo `short` que devuelve `Player.GetNetworkId()`. Puedes enumerar los jugadores con `Player.GetAllPlayers()` o `Player.GetRemotePlayers()`. Si la lista de IDs está vacía o es nula, el mensaje se difunde a todos los demás jugadores de la instancia. Para que el remitente también reciba su propio mensaje, pasa `loopback: true`.

## Patrones de autoridad

El patrón más simple consiste en que un solo jugador tenga autoridad para modificar el estado compartido. Los demás solo lo leen. En un mundo, el propietario de la instancia sería el candidato natural, pero `Networking.GetInstanceOwner()` es una función provisional en la versión actual del juego. La función del anfitrión en `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) devuelve el identificador sin procesar `0`. El módulo recibe un objeto envolvente de tipo `Player` que no representa a un jugador real, así que `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca es verdadero en ningún cliente. `OnInstanceOwnerChange` solo se dispara cuando cambia el propietario. Hasta entonces, el script no recibe ninguna indicación de quién lo es.

Deja que cada cliente elija por su cuenta al mismo jugador con autoridad. `Player.GetAllPlayers()` enumera los jugadores remotos y el jugador local. El servidor asigna los IDs de red, así que son iguales en todos los clientes. Elige al jugador con el ID de red más bajo y todos los clientes coincidirán sin enviar un solo mensaje:

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Antes de modificar el estado local, comprueba `IsAuthority()`. Al recibir el estado, acéptalo solo si se cumple `sender == GetAuthority()`. En `OnPlayerJoined`, el jugador con autoridad envía el estado actual a quien acaba de entrar. En `OnPlayerLeft`, es posible que el jugador que se va todavía aparezca en `GetAllPlayers()`, así que pásalo como `ignore`. Si tenía la autoridad, el jugador con el siguiente ID más bajo pasa la comprobación de inmediato y vuelve a difundir el estado que tiene para que todos sigan sincronizados. `GetAllPlayers()` devuelve los jugadores en un orden distinto en cada cliente. Para asignar equipos o determinar el orden de los turnos, ordena o compara por ID de red. Los ejemplos [Contador sincronizado en red](examples/06-networked-counter.md), [Juego por turnos](examples/world/turn-based.md) y [RPG sincronizado en red](examples/world/networked-rpg.md) muestran el patrón completo.

En un objeto generable, quien lo generó es su propietario natural. Comprueba si es el jugador local con `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. En el lado receptor, compara el remitente con `Prop.GetCurrentProp().GetSpawner()`.

El segundo patrón consiste en que cada jugador escriba solo su propio estado. Tiene un costo bajo, pero pueden darse condiciones de carrera, así que incluye una marca de tiempo o un número de secuencia. El tercero consiste en enviar acciones puntuales con garantía de entrega y dejar que cada cliente las aplique por su cuenta.

Elijas el patrón que elijas, los scripts de objetos generables y avatares se ejecutan en todos los clientes que tienen cargado el contenido. En un objeto generable, comprueba `WasmUtils.GetOwnerContext()` si solo debe enviar mensajes quien lo generó. En un avatar, esa llamada devuelve `None` en la versión actual del juego. Para identificar el cliente de quien lo lleva, compara `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject`.

## Objetos generables

En la versión actual del juego, la comunicación en red de una VM de un objeto generable usa el mismo código de `WasmScripting.WasmNetworkManager` y las mismas constantes que una VM de mundo. Las importaciones no comprueban el acceso, así que tanto la copia de quien generó el objeto como las de quienes lo ven pueden enviar mensajes.

| Pregunta | Respuesta en la versión actual del juego |
| --- | --- |
| Límites de envío | Se aplican a cada VM y, por tanto, a cada instancia cargada del objeto generable. La tasa sostenida es de 8192 bytes por segundo, la ráfaga admite 32768 bytes, la cola admite 262144 bytes y cada mensaje admite 8113 bytes. |
| Quién recibe los mensajes | Las copias de la misma instancia del objeto en otros clientes. El lote incluye el `NetworkId` de la VM, un hash del nombre de la raíz de contenido. |
| Jugadores que llegan más tarde | El anfitrión no guarda un historial para reenviar mensajes. Cada copia solo recibe los mensajes que se envían a partir del momento en que se carga. Pide el estado a quien generó el objeto en `Start`. |
| Movimiento del objeto | El juego sincroniza los objetos generables por separado, sin pasar por `WasmNetworkManager` ni consumir estos límites. Aún falta confirmar si ese sistema detecta que la raíz se movió solo por acción de un script. Algunos creadores indican que se sincroniza cuando el objeto también ejecuta un `CVRParameterStream` en el cliente de quien lo generó. Haz una prueba antes de depender de ese comportamiento. |
| Descarte sin aviso | `SendMessage` termina sin dar error si el cliente no puede enviar, si el mensaje supera los 8113 bytes, si la cola superaría los 262144 bytes o si todos los IDs de la lista corresponden a tu cliente o a jugadores desconocidos. Al desconectarte, el juego vacía la cola. |

Como todas las copias pueden enviar mensajes, comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` antes de enviar un mensaje que requiera autoridad. Al recibirlo, compara el remitente con `Prop.GetCurrentProp().GetSpawner()`. El ejemplo [Tirada de dados](examples/prop/dice-roller.md) hace ambas comprobaciones.

## Código fuente

| Fuente | Contenido |
| --- | --- |
| `NetworkingBindings` | Importaciones del anfitrión |
| `WasmNetworkManager` | Cola, agrupación en lotes, límites y recepción de mensajes |
| `SendType` | Modos de entrega |
| `WasmScripting.Networking` | API del módulo |

## Temas relacionados

[BufferWriter y BufferReader](api/buffer-reader-writer.md) explica cómo empaquetar los datos de los mensajes. [Eventos](events.md) incluye `OnPlayerJoined` y `OnPlayerLeft`, que permiten gestionar la transferencia de autoridad. [Límites](limits.md) reúne todos los límites en una página.
