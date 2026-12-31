---
title: "06: Contador sincronizado en red"
description: "Contador compartido en una instancia: el jugador con el ID de red más bajo tiene autoridad y envía actualizaciones Reliable empaquetadas con BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Esta variante del contador de clics comparte su valor con todos los jugadores de la instancia. Un solo jugador, el que tiene la autoridad, modifica `count` y lo envía a todos los demás. Cada cliente aplica las actualizaciones que recibe de ese jugador. El ejemplo usa `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` y `BufferReader`, y muestra cómo transferir la autoridad cuando ese jugador sale de la instancia. Está pensado para mundos.

## Configuración de la escena [#scene-setup]

La escena se configura de la misma manera que en [02: Contador de clics](02-click-counter.md), con un Canvas en el espacio del mundo, uno o dos componentes Button y un `TextMeshProUGUI` para mostrar el recuento, pero se añade el componente `NetworkedCounter` en lugar de `ClickCounter`. Se arrastra la etiqueta a `Display` y se conectan los botones a `OnClicked` y `OnResetClicked`.

## Código [#code]

Este script es para mundos. También funciona en un prop.

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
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
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

El script también se puede descargar desde [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Patrón de autoridad [#the-authority-pattern]

Hay dos fallos típicos en los scripts sincronizados en red. Cuando todos los clientes modifican el estado, las escrituras entran en conflicto y los valores de los distintos clientes acaban divergiendo. El otro fallo se produce cuando los demás clientes aceptan actualizaciones enviadas por un cliente sin autoridad.

Para evitar ambos problemas, el script reserva la escritura del estado a un solo jugador. Aunque `Networking.GetInstanceOwner()` parece la opción más directa, en la versión actual del juego no devuelve ningún jugador real, por lo que al compararlo con `LocalPlayer.PlayerObject` el resultado nunca es verdadero en ningún cliente. Cada cliente determina por su cuenta quién tiene la autoridad. `GetAuthority` recorre `Player.GetAllPlayers()` (los jugadores remotos y el jugador local) y devuelve al jugador con el ID de red más bajo. Como el servidor asigna los ID de red y estos son iguales en todos los clientes, cada cliente elige al mismo jugador sin enviar ningún mensaje. El orden de la lista varía entre clientes, por lo que el script compara los ID y no se limita a tomar la primera entrada.

Cuatro partes del código dependen de esta elección.

1. Las escrituras locales están restringidas. `OnClicked` y `OnResetClicked` terminan sin hacer cambios salvo que `IsAuthority()` devuelva verdadero, por lo que pulsar los botones en cualquier otro cliente no tiene efecto.
2. Se comprueban los mensajes entrantes. `HandleMessage` descarta cualquier mensaje cuyo `sender` no coincida con el resultado de `GetAuthority()`. El propio juego asigna `sender`, por lo que un cliente no puede hacerse pasar por otro.
3. Los jugadores que entran reciben el valor. `OnPlayerJoined` se ejecuta en todos los clientes cuando entra un jugador, incluido el cliente de ese jugador. El jugador con autoridad envía el recuento actual para que lo reciba quien acaba de entrar.
4. La transferencia de autoridad vuelve a sincronizar el estado. `OnPlayerLeft` llama a `IsAuthority(player)` pasando el jugador que sale como `ignore`, ya que todavía puede figurar en la lista mientras se ejecuta el evento. El cliente que asume la autoridad envía inmediatamente su recuento para que todos adopten ese valor.

## Empaquetado del mensaje [#packing-the-message]

En el mensaje, un byte de etiqueta precede al recuento.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` escribe valores de tipos primitivos en un búfer de bytes que toma de una reserva compartida. La declaración `using var` devuelve el búfer a la reserva después de enviar el mensaje. `Networking.SendMessage(BufferWriter, ...)` solo envía los bytes escritos hasta ese momento. En el cliente receptor, `BufferReader` recupera los valores en el mismo orden a partir del `Span<byte>` que recibe el manejador. Si se intenta leer más allá del final del búfer, se lanza `IndexOutOfRangeException`. El formato se documenta en [BufferReader y BufferWriter](../api/buffer-reader-writer.md).

El byte de etiqueta permite ampliar el protocolo sin romper la compatibilidad con el código anterior. Se pueden añadir mensajes que usen `MSG_RESET = 2`, `MSG_SNAPSHOT = 3`, etc., y el manejador ignora las etiquetas que desconoce.

## Selección del tipo de envío [#choosing-a-send-type]

Las pulsaciones de los botones son eventos discretos, por lo que el script pasa `SendType.Reliable` para que todos los clientes reciban cada actualización en orden. Si se omite el argumento, `SendMessage` usa `SendType.Unreliable`. Para flujos continuos, como una posición enviada en cada fotograma, las opciones adecuadas son `Unreliable` o `UnreliableSequenced`.

## Límites [#limits]

Todos los scripts del mundo o de una misma copia generada de un prop comparten un presupuesto de envío de unos 8 KB por segundo, con ráfagas de hasta 32 KB. Los mensajes que superan los 8113 bytes se descartan sin generar un error. El remitente solo recibe su propio mensaje si se pasa `loopback: true`. En [Red](../networking.md) se detallan los límites y las reglas para indicar los destinatarios.

## Compatibilidad por tipo de contenido [#where-it-works]

Tanto los mundos como los props pueden usar `Networking`. En un prop, cada copia del mismo prop generado se comunica con las demás copias. En un avatar, los mensajes de quien lo lleva nunca llegan a los demás jugadores en la versión actual del juego ([Ejemplos en avatares](avatar/index.md)).

## Pruebas [#test-it]

Build & Test solo carga el mundo en el cliente local, por lo que es necesario subir el mundo y entrar en la misma instancia desde dos clientes (con otro jugador o una segunda cuenta).

1. Pulsar los botones en ambos clientes. Solo las pulsaciones en el cliente con autoridad cambian el número y ambas etiquetas muestran el mismo valor.
2. Hacer que entre un tercer jugador o volver a entrar con el segundo cliente. La etiqueta del recién llegado muestra de inmediato el recuento actual.
3. Hacer que salga el jugador con autoridad. El cliente que queda asume la autoridad, conserva el recuento y sus pulsaciones empiezan a funcionar.

Si las etiquetas muestran valores distintos, conviene buscar excepciones en `HandleMessage` en el registro del juego de cada cliente ([Registros del juego](/logs/)).

## Variantes del ejemplo [#extending-it]

Un contador por jugador no requiere autoridad. Basta con usar un `Dictionary<short, int>` cuya clave sea `Player.GetNetworkId()` y hacer que cada jugador envíe su propio valor.

Cuando entra alguien, el script envía el recuento a todos los jugadores, algo que tiene poco costo para un solo entero. Si hay más datos que sincronizar, el jugador con autoridad puede enviar `MSG_COUNT` solo a `new short[] { player.GetNetworkId() }` en `OnPlayerJoined(Player player)`. Como el mundo aún puede estar cargándose en el cliente que acaba de entrar, es más fiable que ese cliente solicite el valor desde su propio `Start`.

Si se producen muchos clics seguidos, se pueden agrupar usando `Time.time` para reducir el número de mensajes. Para que todos puedan pulsar los botones, se puede hacer que los demás clientes envíen una solicitud de clic al cliente con autoridad, que aplica el cambio y envía el resultado.

En [Eventos](../events.md) se documentan `OnPlayerJoined`, `OnPlayerLeft` y el delegado `Networking.OnReceiveMessage`, y en [Red](../networking.md) se explica con más detalle el patrón de autoridad.
