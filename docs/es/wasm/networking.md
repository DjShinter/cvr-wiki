---
title: Comunicación en red
description: Envío de mensajes binarios desde scripts de WASM de CVR, agrupación en lotes y condiciones en las que el juego limita o descarta los envíos.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Un script se comunica con sus copias en otros clientes mediante `Networking.SendMessage`, que pone en cola los bytes del mensaje para todos los demás jugadores o para los que figuren en una lista de IDs de red. En cada ciclo de red, CVR empaqueta los mensajes pendientes de cada VM en mensajes de la red de mods. Cada VM admite una tasa sostenida de 8 KB/s, ráfagas de hasta 32 KB y una cola de 256 KB, con un límite de 8113 bytes por mensaje.

Como la API está disponible en ambos enlazadores, se puede usar desde mundos, props y avatares. En la versión actual del juego, los mensajes que envía la copia del avatar en el cliente de quien lo lleva nunca llegan a las demás copias. El motivo se explica en [Agrupación y envío de la cola](#batching-and-flushing).

## API del módulo [#guest-api]

La API de red del módulo se expone mediante `WasmScripting.Networking`.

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

Para empaquetar y leer los datos de los mensajes de `WasmScripting.Networking`, se suelen usar [BufferWriter y BufferReader](api/buffer-reader-writer.md).

## Importaciones del anfitrión [#host-imports]

El módulo `CVR` expone estas funciones de `NetworkingBindings`, que se ejecutan sin llamar a `CheckAccess`.

| Importación | Firma | Comportamiento |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | El arreglo `ids` contiene IDs de red de tipo `short`. Con una longitud de 0, el mensaje se difunde a todos los demás jugadores. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Condiciones de descarte en [Límites de tamaño](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | En esta versión, la implementación provisional devuelve el identificador sin procesar `0`, por lo que el módulo recibe un objeto de tipo `Player` que no representa a ningún jugador real. [Patrones de autoridad](#authority-patterns) explica cómo elegir a un jugador en su lugar. |
| `Networking_get_Ping_1` | `() -> i32` | Latencia de la conexión con el servidor del juego, en ms. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Valor de retorno de 0 en esta versión. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Resta el tiempo de inicio al tiempo Unix actual en ms. Como el inicio vale 0 en esta versión, el resultado coincide con el tiempo Unix actual. |

El indicador `loopback` se procesa íntegramente en el módulo, sin llegar al anfitrión.

## Modos de entrega [#delivery-modes]

La enumeración `SendType` define los modos de entrega.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

El anfitrión distingue únicamente entre mensajes con garantía de entrega y mensajes sin ella. Solo `Reliable` garantiza la entrega, mientras que los otros dos modos se comportan igual. Para eventos puntuales, como el fin de una vuelta o la pulsación de un botón, se usa `Reliable`. Si el estado cambia con frecuencia y solo importa el valor más reciente, basta con `Unreliable`. Cuando el orden de los datos importa en un envío sin garantía de entrega, el script debe incluir su propio número de secuencia.

## Envío de mensajes [#sending]

`WasmNetworkManager.SendMessage` descarta el mensaje sin aviso si el cliente no puede enviarlo en ese momento (`TempNetworkManager.CanSendMessage()` devuelve falso), si los datos y los 15 bytes de cabecera suman más de 8128 bytes o si añadir el mensaje haría que la cola de la VM superara los 262144 bytes. También lo descarta si se indica una lista de destinatarios y ninguno de sus IDs corresponde a un jugador remoto conocido.

El juego excluye al cliente local de la lista de destinatarios y, si la lista supera los 28 jugadores, la divide y pone en cola una copia del mensaje por grupo.

## Agrupación y envío de la cola [#batching-and-flushing]

`FlushMessages` procesa cada VM durante la fase `Initialization` del bucle de Unity.

1. Resta del contador de bytes enviados el equivalente a 8192 bytes por segundo.
2. Espera hasta que hayan transcurrido `1 / MetaPort.SystemTickRate` segundos desde el último envío de la cola.
3. Descarta todos los mensajes pendientes si el cliente no puede enviar.
4. Reúne en un lote los mensajes consecutivos de la cola que compartan destinatarios y garantía de entrega. El límite de 8128 bytes por lote incluye 11 bytes de cabecera y 4 bytes adicionales por mensaje.
5. Si el lote haría que el contador superara los 32768 bytes, aplaza su envío y deja de procesar la cola hasta el próximo ciclo.

Cada lote lleva el `NetworkId` de la VM emisora y solo se entrega a la VM que tenga ese mismo ID en los demás clientes. Como ID se usa un hash del nombre del objeto raíz del contenido (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` en `Assembly-CSharp.dll`). La raíz de un mundo o un prop se llama igual en todos los clientes, por lo que sus copias comparten el ID.

La diferencia entre los IDs de las copias de un avatar en la versión actual del juego puede dar lugar a fallos de entrega. La raíz del avatar es el objeto del jugador bajo el que está en la jerarquía. En los clientes remotos, el nombre de ese objeto coincide con el ID de usuario de quien lleva el avatar. En su propio cliente, en cambio, el objeto se llama `_PLAYERLOCAL` y su etiqueta ya ha cambiado de `Player` a `LocalPlayer` cuando se carga el avatar. Por eso, el juego no toma la rama de código que usa el ID de usuario y asigna a esa copia un ID diferente al de las demás. Los clientes remotos descartan los mensajes que envía esa copia o los entregan al script del avatar del propio receptor, si lo hay. Tampoco llegan los mensajes dirigidos a la copia del cliente de quien lleva el avatar, aunque las copias de dos jugadores que lo ven sí pueden comunicarse porque comparten ID. Si la lógica de un avatar debe sincronizarse por red, se puede trasladar a un prop acoplado al avatar, como en [Mostrar y ocultar un accesorio](/wasm/examples/avatar/accessory-toggle/).

## Recepción de mensajes [#receiving]

Para cada mensaje, el cliente receptor localiza la VM por su `NetworkId`, obtiene el objeto `Player` del remitente y llama una sola vez a `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`. Esta función, que exporta el módulo, emite `Networking.OnReceiveMessage` dentro del propio módulo.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Si el cliente receptor aún no conoce al jugador que envió el mensaje, lo ignora.

## Límites de tamaño [#size-budget]

Las constantes de `WasmNetworkManager` fijan los límites de envío.

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Tasa de envío sostenida por VM |
| `MaxBytesSendSpike` | 32768 | Límite de ráfaga aplicado al contador de bytes enviados |
| `MaxBytesQueued` | 262144 | Capacidad máxima de la cola de envío de cada VM |
| `MaxBatchBytes` | 8128 | Tamaño máximo del lote, con hasta 8113 bytes de datos en un solo mensaje |

`WillMessageBeDropped(size)` devuelve verdadero cuando añadir el mensaje haría que se desbordara la cola o cuando se cumple `size + 15 > 8128`. La función no comprueba el contador de ráfaga. Para seguir ese contador se consulta `NetworkCloggedPercentage()`, cuyo valor puede superar 1. Mientras siga alto, conviene reducir los envíos.

Para los envíos frecuentes, conviene usar mensajes pequeños sin garantía de entrega. Si los datos superan unos 8 KB, se dividen en fragmentos etiquetados para que el receptor pueda recomponer el mensaje. Mientras aumente `NetworkCloggedPercentage()`, conviene omitir las actualizaciones prescindibles.

## Destinatarios [#addressing]

Los destinatarios se identifican por el ID de red de tipo `short` que devuelve `Player.GetNetworkId()`. La lista de jugadores se obtiene con `Player.GetAllPlayers()` o `Player.GetRemotePlayers()`. Si la lista de IDs es nula o está vacía, el mensaje se difunde a todos los demás jugadores de la instancia. El remitente solo recibe su propio mensaje si se pasa `loopback: true`.

## Patrones de autoridad [#authority-patterns]

En el patrón más sencillo, un solo jugador tiene autoridad para modificar el estado compartido y los demás se limitan a leerlo. En un mundo, el candidato natural sería el propietario de la instancia, pero la versión actual del juego usa una implementación provisional para `Networking.GetInstanceOwner()`. La función del anfitrión en `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) devuelve el identificador sin procesar `0`, de modo que el módulo recibe un objeto de tipo `Player` que no representa a un jugador real y `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca da verdadero en ningún cliente. Como `OnInstanceOwnerChange` solo se emite cuando cambia el propietario, el script carece de esa información hasta que se produce un cambio.

Una forma de lograr que todos los clientes elijan por separado al mismo jugador consiste en aplicar el mismo criterio a la lista de `Player.GetAllPlayers()`, que incluye al jugador local y a los remotos. Puesto que el servidor asigna los IDs de red y estos coinciden en todos los clientes, elegir al jugador con el ID más bajo permite acordar quién tiene la autoridad sin intercambiar mensajes.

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

El script solo modifica el estado local si `IsAuthority()` devuelve verdadero, y los receptores solo aceptan el estado si se cumple `sender == GetAuthority()`. Al ejecutarse `OnPlayerJoined`, quien tiene la autoridad envía el estado actual al jugador que acaba de entrar. En `OnPlayerLeft`, el jugador que sale todavía puede figurar en `GetAllPlayers()`, por lo que se pasa como argumento `ignore`. Si tenía la autoridad, el jugador con el siguiente ID más bajo pasa la comprobación de inmediato y vuelve a difundir el estado del que dispone para que todos sigan sincronizados. Dado que `GetAllPlayers()` devuelve los jugadores en distinto orden según el cliente, para asignar roles como el equipo o el turno se ordenan o se comparan sus IDs de red sin tener en cuenta la posición en la lista. Los ejemplos [Contador sincronizado en red](examples/06-networked-counter.md), [Juego por turnos](examples/world/turn-based.md) y [RPG sincronizado en red](examples/world/networked-rpg.md) muestran cómo aplicar el patrón completo.

En un prop se puede prescindir de esa elección, puesto que el propietario es quien lo generó. La expresión `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` comprueba si se trata del jugador local, y el receptor identifica al propietario comparando el remitente con `Prop.GetCurrentProp().GetSpawner()`.

En el segundo patrón, cada jugador modifica únicamente su propio estado. El costo es bajo, pero pueden darse condiciones de carrera, por lo que se incluye una marca de tiempo o un número de secuencia. El tercer patrón envía acciones puntuales con garantía de entrega para que cada cliente las aplique por su cuenta.

En cualquiera de los tres patrones, los scripts de props y avatares se ejecutan en todos los clientes que tengan cargado el contenido. Si solo debe enviar mensajes el jugador que generó el prop, el script comprueba `WasmUtils.GetOwnerContext()` antes de enviarlos. En un avatar, esa llamada devuelve `None` en la versión actual del juego, de modo que se compara `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject` para saber si el cliente local corresponde a quien lo lleva.

## Props [#props]

En la versión actual del juego, las VM de los props usan el mismo código de `WasmScripting.WasmNetworkManager` y las mismas constantes que las de los mundos. Como las importaciones no comprueban el acceso, pueden enviar mensajes tanto la copia del jugador que generó el prop como las de quienes lo ven.

| Aspecto | Comportamiento en la versión actual del juego |
| --- | --- |
| Límites de envío | Se aplican por VM y, por tanto, por instancia cargada del prop. La tasa sostenida es de 8192 bytes por segundo, el límite de ráfaga es de 32768 bytes y se admiten hasta 262144 bytes en cola y 8113 bytes por mensaje. |
| Destinatarios | Las copias de la misma instancia del prop en otros clientes. Para encontrarlas, el lote lleva el `NetworkId` de la VM, que se obtiene del hash del nombre de la raíz de contenido. |
| Jugadores que entran más tarde | Como el anfitrión no guarda un historial, los mensajes anteriores no se reenvían y cada copia solo recibe los que se envían después de que se cargue. El script puede pedir el estado en `Start` al jugador que generó el prop. |
| Movimiento del prop | El juego sincroniza los props mediante un sistema aparte que no pasa por `WasmNetworkManager` ni queda sujeto a estos límites. Aún no se ha confirmado que ese sistema detecte el movimiento de la raíz cuando solo interviene un script. Algunos creadores indican que el movimiento se sincroniza si el prop también ejecuta un `CVRParameterStream` en el cliente de quien lo generó, por lo que conviene comprobarlo antes de basarse en ese comportamiento. |
| Descarte sin aviso | `SendMessage` devuelve el control sin indicar un error si el cliente no puede enviar, si el mensaje supera los 8113 bytes, si añadirlo haría que la cola rebasara los 262144 bytes o si todos los IDs de la lista corresponden al cliente local o a jugadores desconocidos. Si el cliente se desconecta, el juego vacía la cola. |

Como cualquier copia puede enviar mensajes, los que requieren autoridad solo se envían si se cumple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. El receptor, por su parte, compara el remitente con `Prop.GetCurrentProp().GetSpawner()`. El ejemplo [Tirada de dados](examples/prop/dice-roller.md) incluye ambas comprobaciones.

## Código fuente [#source]

| Tipo | Función |
| --- | --- |
| `NetworkingBindings` | Funciones que el módulo importa del anfitrión |
| `WasmNetworkManager` | Gestión de la cola, los lotes, los límites de envío y la recepción de mensajes |
| `SendType` | Enumeración de los modos de entrega |
| `WasmScripting.Networking` | API de red del módulo |

## Temas relacionados [#related]

La página [BufferWriter y BufferReader](api/buffer-reader-writer.md) explica cómo empaquetar los datos de los mensajes. La referencia de [Eventos](events.md) recoge `OnPlayerJoined` y `OnPlayerLeft`, que intervienen en la transferencia de autoridad, y [Límites](limits.md) reúne todos los límites en una sola página.
