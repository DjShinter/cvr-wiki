---
title: Comunicación en red
description: Envío de mensajes binarios entre las copias de un script de mundo, prop o avatar en los clientes de otros jugadores, destinatarios, modos de entrega, límites de tamaño y tasa de envío, elección de autoridad, jugadores que entran más tarde y validación de los datos recibidos.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "435f8db0950c"
---

Cada jugador de una instancia ejecuta su propia copia del script y los cambios que hace cada copia no se comparten automáticamente. `Networking.SendMessage` envía bytes desde una copia a las del mismo script en los clientes de los demás jugadores, y `Networking.OnReceiveMessage` permite recibir los mensajes que envían esas otras copias. El creador decide qué datos enviar, quién controla cada parte del estado y cómo poner al día a los jugadores que entran más tarde. Funciona de la misma manera en mundos, props y avatares, sin necesidad de permisos, con una particularidad para los avatares que se explica en [Scripts de avatar](#avatar-scripts).

## API [#the-api]

En el juego, los miembros de `CVR.Networking` son estáticos, y `SendType` también pertenece al espacio de nombres `CVR`. En la copia del CCK con la que Unity compila los scripts, ambos pertenecen a `WasmScripting`. Por eso, los scripts que se comunican en red deben incluir `using CVR;` y `using WasmScripting;` al principio y omitir los nombres completos de estos espacios al usar sus miembros.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Miembro | Función |
| --- | --- |
| `SendMessage` | Pone en cola los bytes destinados a las otras copias. La sobrecarga de `BufferWriter` envía los datos escritos hasta el momento. No devuelve ningún valor ni lanza una excepción si se descarta un mensaje. |
| `OnReceiveMessage` | Se invoca una vez por cada mensaje que llega, con el jugador que lo envió. |
| `WillMessageBeDropped(size)` | Devuelve `true` si un mensaje de `size` bytes es demasiado grande o desbordaría la cola en ese momento. |
| `NetworkCloggedPercentage()` | Proporción del límite de ráfaga que se ha consumido, de 0 a 1. |
| `Ping` | Latencia de la conexión del jugador local con el servidor del juego, en milisegundos. |
| `GetServerStartTime()` | Devuelve 0 en la versión actual del juego. |
| `GetServerUptime()` | En la versión actual del juego, devuelve el tiempo Unix actual en milisegundos según el reloj de cada jugador, por lo que no se puede usar como reloj compartido. |
| `GetInstanceOwner()` | Implementación provisional en la versión actual del juego. Devuelve un objeto que no representa a un jugador real. Véase [Patrones de autoridad](#authority-patterns). |

Para empaquetar y desempaquetar los datos de los mensajes se usan [BufferWriter y BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` indica cuántos bytes se han escrito, mientras que `Length` indica el tamaño del búfer subyacente, que suele ser mayor. Por tanto, para medir el tamaño de un mensaje se usa `Position`.

## Envío y recepción [#sending-and-receiving]

El script se suscribe al evento en `Start` y cancela la suscripción en `OnDestroy`. Cada mensaje empieza con un byte de etiqueta que permite al receptor identificar los datos que siguen:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` es un único canal para todo el contenido. Cada comportamiento de un mundo que se suscriba recibe todos los mensajes que llegan al mundo, otra razón para incluir el byte de etiqueta. Cada prop o avatar tiene su propio canal, independiente del canal del mundo.

El span `message` solo es válido mientras se ejecuta el manejador, ya que la memoria que ocupa se libera cuando este devuelve el control. Los datos necesarios deben leerse de inmediato o conservarse en una copia mediante `message.ToArray()`. Si el manejador lanza una excepción, el juego la captura, la registra y omite los demás manejadores de ese mensaje. Si el cliente receptor aún no conoce al jugador que envió el mensaje, lo descarta antes de entregarlo al script.

## Destinatarios de los mensajes [#who-receives-a-message]

Los mensajes se dirigen al mismo contenido en los otros clientes de la instancia: al script del mundo en el caso de un mundo, y a las copias de ese prop generado en el caso de un prop. Si se genera dos veces el mismo prop, cada uno de ellos está separado y no recibe los mensajes del otro.

| `playerIds` | Destinatarios |
| --- | --- |
| `null` o un arreglo vacío | Todos los demás jugadores de la instancia que tengan el contenido cargado y ejecuten su script. |
| ID de red de `Player.GetNetworkId()` | Solo los jugadores indicados. Primero se eliminan el ID del jugador local y los de aquellos que no están en la instancia. Si no queda ninguno, se descarta el mensaje. Si hay más de 28 ID, se envían varias copias del mensaje y cada una consume parte del presupuesto. |

Si el filtro de contenido Scripts de un cliente ha eliminado el script del avatar o del prop, ese cliente carece de una copia a la que entregar el mensaje y no recibe nada (véase [Quién ejecuta el código](runtime-lifecycle.md#who-runs-your-code)). Conviene diseñar el prop o el avatar para que conserve un aspecto y funcionamiento aceptables incluso sin el script.

La copia local solo recibe el mensaje si se pasa `loopback: true`. Esta opción invoca el manejador local de inmediato dentro de `SendMessage`, con `LocalPlayer.PlayerObject` como remitente, incluso si se descarta el mensaje para todos los demás.

## Entrega con o sin garantía [#reliable-or-unreliable]

| `SendType` | Entrega en la versión actual del juego |
| --- | --- |
| `Reliable` | Entrega garantizada del juego. Se usa para eventos y estados que deben llegar al destinatario, como la pulsación de un botón, el resultado de una ronda o el estado para un jugador que acaba de entrar. |
| `Unreliable` | Entrega sin garantía. Un mensaje puede perderse. Se usa para actualizaciones frecuentes en las que cada una sustituye a la anterior, como una posición que se envía varias veces por segundo. |
| `UnreliableSequenced` | Se envía exactamente igual que `Unreliable`. El juego no ordena los mensajes por secuencia. |

Si el orden de los datos importa en un envío sin garantía de entrega, el script debe incluir un contador en cada mensaje e ignorar los que sean anteriores a los datos que ya tiene.

## Límites de tamaño y tasa de envío [#size-and-rate-limits]

Cada copia cargada de un contenido tiene su propio presupuesto, tanto el mundo como cada prop generado y cada avatar.

| Límite | Valor | Efecto al superarlo |
| --- | --- | --- |
| Tamaño del mensaje | 8113 bytes de datos | Se descarta el mensaje al llamar a `SendMessage`, sin generar un error ni un mensaje en el registro. |
| Tasa sostenida | 8 KB por segundo | Los mensajes esperan en la cola hasta que vuelve a haber presupuesto disponible. |
| Límite de ráfaga | 32 KB | El envío también se detiene hasta que se repone el presupuesto. |
| Cola | 256 KB | Los mensajes nuevos se descartan al llamar a `SendMessage`, sin aviso. |

Los mensajes en espera conservan su orden, por lo que una acumulación de actualizaciones frecuentes también retrasa los eventos con garantía de entrega que se pongan en cola después. `WillMessageBeDropped(size)` avisa de antemano de las condiciones de la primera y la última fila de la tabla. Para controlar el consumo del límite de ráfaga, se consulta `NetworkCloggedPercentage()` y se omiten las actualizaciones prescindibles mientras el valor sea alto. La cola también se vacía cuando el jugador se desconecta o se descarga el contenido.

Conviene usar mensajes pequeños sin garantía de entrega para las actualizaciones frecuentes, enviar el estado cuando cambie en lugar de hacerlo en cada fotograma y dividir los datos de más de unos 8 KB en fragmentos numerados que el receptor pueda recomponer.

## Agrupación y envío de la cola [#batching-and-flushing]

`SendMessage` solo pone el mensaje en cola. Una vez por ciclo de red (40 veces por segundo, salvo que la instancia funcione a otra frecuencia), el juego envía los mensajes pendientes y agrupa los consecutivos que comparten modo de entrega y destinatarios en lotes de hasta unos 8 KB. Cada mensaje supone 4 bytes adicionales y cada lote otros 11 bytes, que cuentan para el presupuesto.

Cada lote se dirige al mismo contenido en los otros clientes mediante el nombre de su objeto raíz. Como los mundos y los props tienen la misma raíz en todos los clientes, sus copias se encuentran entre sí.

### Scripts de avatar [#avatar-scripts]

En la versión actual del juego, este mecanismo falla al localizar las copias de un avatar. El avatar está bajo el objeto del jugador que lo lleva en la jerarquía. En los clientes remotos, el objeto tiene como nombre el ID de usuario de ese jugador, pero en su propio cliente se llama `_PLAYERLOCAL`. Por eso, la copia de quien lleva el avatar tiene una dirección distinta de las demás. Los mensajes que envía esa copia nunca llegan a las otras y los dirigidos a ella tampoco llegan. Las copias en los clientes de dos jugadores que ven el avatar sí comparten dirección y pueden comunicarse.

Cada cliente asigna ese mismo nombre a su propio objeto de jugador. Por eso, cuando la copia de quien lleva el avatar envía mensajes, en cada cliente remoto los recibe el avatar que lleva el jugador de ese cliente, si tiene scripts, aunque sea un avatar distinto. Por tanto, un script de avatar suscrito a `OnReceiveMessage` puede recibir mensajes de los avatares de otros jugadores. Cada mensaje de avatar debe empezar con una etiqueta exclusiva de ese avatar, y el receptor debe comprobar la longitud e ignorar los mensajes que no reconozca. Si un avatar necesita lógica sincronizada en red, puede incluirse en un prop que el avatar genere, como en el ejemplo [Mostrar y ocultar un accesorio](/wasm/examples/avatar/accessory-toggle/).

## Patrones de autoridad [#authority-patterns]

La forma más sencilla de gestionar el estado compartido es asignar autoridad a un solo jugador para modificarlo, mientras los demás solo lo leen. En un mundo, el candidato natural sería el propietario de la instancia, pero en la versión actual del juego `Networking.GetInstanceOwner()` devuelve un objeto que no representa a ningún jugador real, por lo que `GetInstanceOwner() == LocalPlayer.PlayerObject` es falso en todos los clientes. `OnInstanceOwnerChange` tampoco resuelve el problema, ya que solo se emite cuando cambia el propietario y hasta entonces el script carece de esa información.

Una solución consiste en que cada cliente elija por su cuenta al mismo jugador como autoridad. `Player.GetAllPlayers()` enumera a todos los jugadores remotos y al jugador local. Como el servidor asigna los ID de red, coinciden en todos los clientes. Al elegir al jugador con el ID de red más bajo, todos los clientes llegan al mismo resultado sin intercambiar un solo mensaje:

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Antes de modificar el estado, se comprueba `IsAuthority()`. Al recibir el estado, solo se acepta si se cumple `sender == GetAuthority()`. En `OnPlayerLeft` el jugador que sale todavía puede aparecer en la lista, por lo que se pasa como argumento `ignore`. Si tenía la autoridad, el jugador con el siguiente ID más bajo pasa la comprobación de inmediato y envía el estado del que dispone para que todos sigan sincronizados. Como el orden de `GetAllPlayers()` varía entre clientes, la asignación de roles como equipos o turnos debe hacerse ordenando o comparando los ID de red y prescindiendo de la posición en la lista.

| Contenido | Quién debe tener la autoridad | Comprobación |
| --- | --- | --- |
| Mundo | El jugador con el ID de red más bajo | Las funciones auxiliares del ejemplo anterior. |
| Prop | El jugador que lo generó | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` en el cliente de quien lo generó. Al recibir, se compara `sender` con `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Quien lleva el avatar, con la particularidad descrita antes | `WasmUtils.GetOwnerContext()` devuelve `None` para los avatares en la versión actual del juego, por lo que se compara `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject`. |

Hay otros dos patrones que se adaptan mejor a ciertos tipos de estado. Si cada jugador modifica únicamente su propia entrada (su puntuación, su asiento), no hace falta una autoridad. Cada jugador envía su propio valor y los receptores solo aceptan una entrada del jugador al que pertenece. Si los jugadores envían acciones puntuales («sumar un punto»), estas se envían con garantía de entrega al jugador con autoridad, que las aplica en el orden en que llegan y devuelve el resultado. El ejemplo del final de la página emplea ese patrón.

## Jugadores que entran más tarde [#late-joiners]

Los mensajes previos no se vuelven a enviar. Un cliente que entra en la instancia o una copia de un prop que se carga más tarde solo recibe los mensajes enviados después de la carga. Los mensajes que llegan para un contenido que el cliente aún no ha cargado se descartan. Por tanto, alguien debe enviar el estado actual cuando entra un jugador nuevo.

En un mundo, el jugador con autoridad lo hace en `OnPlayerJoined`, que se ejecuta en todos los clientes que ya están en la instancia cuando entra alguien, como muestra la función auxiliar anterior. La copia de un prop en el cliente del nuevo jugador suele cargarse un momento después, demasiado tarde para recibir ese envío. En ese caso, la copia que se carga más tarde puede enviar una solicitud desde `Start` al jugador que generó el prop, y este responde al remitente. El ejemplo de prop de más abajo muestra cómo hacerlo.

## Validación de los datos recibidos [#checking-what-you-receive]

Cualquier jugador de la instancia que tenga cargado el contenido puede enviarle cualquier secuencia de bytes. Por tanto, se deben validar los datos de entrada de todos los mensajes.

| Comprobación | Motivo |
| --- | --- |
| Remitente | Solo se acepta el estado compartido del jugador con autoridad o del que generó el prop, y la entrada propia de cada jugador únicamente de ese jugador. |
| Longitud y etiqueta | `BufferReader` lanza `IndexOutOfRangeException` («Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.») si el mensaje es más corto de lo esperado. Se comprueba `Remaining` antes de leer o se hacen las lecturas dentro de `try`/`catch (Exception)`. |
| Cada valor | Los números se restringen al intervalo utilizado y se rechazan los índices que queden fuera de los arreglos. No se deben reservar arreglos ni cadenas de texto a partir de una cantidad indicada en el mensaje sin fijar un límite. |
| Acciones permitidas para el mensaje | Un mensaje nunca debe conceder al remitente algo que este no tenga permitido obtener. |

## Pruebas [#testing]

Los mundos que se ejecutan mediante Build & Test funcionan sin conexión. El juego desconecta al jugador antes de cargar el mundo y lo sitúa en una instancia de prueba local (en los detalles de la instancia aparece «You are currently in a local test instance.»). Nadie más puede entrar y los mensajes enviados no salen del cliente. Las pruebas de comunicación en red deben hacerse en el mundo subido.

Se utilizan dos clientes en la misma instancia, el segundo con otra cuenta. Conviene registrar cada envío y recepción junto con el ID de red del remitente (`sender.GetNetworkId()`) y probar los casos que provocan fallos en los scripts sincronizados en red: la entrada de un jugador después de que cambie el estado, la salida del jugador con autoridad, un prop generado antes de que llegue el segundo cliente y, en los scripts de avatar, si la copia de quien lo lleva llega a participar en la comunicación.

## Ejemplos [#examples]

Este script de mundo mantiene una puntuación compartida. Cualquier jugador puede pulsar el botón. El jugador con autoridad aplica el cambio, envía la nueva puntuación a todos, pone al día a quienes entran más tarde y transfiere la autoridad cuando sale.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Este script de prop permite al jugador que lo generó alternar entre objetos hijos. Solo su copia modifica el estado y las copias que se cargan más tarde le solicitan ese estado.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Los ejemplos [Contador sincronizado en red](examples/06-networked-counter.md), [Juego por turnos](examples/world/turn-based.md), [RPG sincronizado en red](examples/world/networked-rpg.md) y [Tirada de dados](examples/prop/dice-roller.md) emplean los mismos patrones en scripts más completos.

## Páginas relacionadas [#related]

[BufferWriter y BufferReader](api/buffer-reader-writer.md) explica cómo empaquetar los datos de los mensajes, [Eventos](events.md) enumera `OnPlayerJoined` y `OnPlayerLeft`, [Scripts de props](prop-scripting.md) explica la relación entre el jugador que generó el prop y las demás copias, y [Límites](limits.md) reúne todos los presupuestos en una sola página.
