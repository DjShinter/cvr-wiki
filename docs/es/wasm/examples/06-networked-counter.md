---
title: "06: Contador sincronizado en red"
description: "Un contador para toda la instancia en el que el jugador con el ID de red más bajo tiene la autoridad y envía actualizaciones con Reliable. BufferWriter empaqueta los datos y BufferReader los lee."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Esta variante del contador de clics mantiene el mismo recuento para todos los jugadores de la instancia. Solo el jugador con autoridad modifica `count` y difunde el nuevo valor, y los demás clientes aplican las actualizaciones que reciben de ese jugador con `Reliable`. El script usa `Networking.SendMessage` y `Networking.OnReceiveMessage` para enviar y recibir los mensajes, `BufferWriter` y `BufferReader` para empaquetar y leer los datos, y `OnPlayerLeft` para transferir la autoridad.

## Configuración de la escena (contexto de mundo) [#scene-setup-world-context]

La escena se configura como en [02: Contador de clics](02-click-counter.md), con un Canvas, uno o dos componentes Button y un `TextMeshProUGUI` que muestra el recuento. Los botones se conectan a `OnClicked` y a `OnResetClicked`, y se añade el componente `NetworkedCounter` en lugar de `ClickCounter`.

## Código [#code]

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

El código está en `examples/06_NetworkedCounter.cs`.

## Patrón de autoridad [#the-authority-pattern]

Los dos fallos más difíciles de resolver en un script sincronizado en red tienen que ver con quién puede actualizar el estado. Cuando todos los clientes pueden modificarlo, las escrituras pueden entrar en conflicto, el estado puede divergir entre clientes o el resultado puede depender de qué escritura se aplique en último lugar. El segundo fallo se da cuando los demás clientes aceptan mensajes de actualización enviados por un cliente sin autoridad.

Para evitar ambos problemas, el script reserva la escritura del estado a un solo jugador. Aunque `Networking.GetInstanceOwner()` parece la opción más directa para identificarlo, en la versión actual del juego es una implementación provisional que no devuelve ningún jugador real, por lo que la comparación con `LocalPlayer.PlayerObject` nunca da un resultado verdadero en ningún cliente. Cada cliente determina por su cuenta quién tiene la autoridad mediante `GetAuthority`, que recorre `Player.GetAllPlayers()` (jugadores remotos y jugador local) y devuelve al jugador con el ID de red más bajo. Como el servidor asigna los mismos ID para todos los clientes, estos eligen al mismo jugador sin intercambiar mensajes. El orden de la lista puede variar entre clientes, de modo que el script compara los ID en vez de elegir la primera entrada.

La elección del jugador con autoridad determina el comportamiento del script en cuatro casos.

1. `OnClicked` y `OnResetClicked` solo modifican el recuento en el cliente con autoridad. Si `IsAuthority()` devuelve falso, ambos métodos terminan sin hacer cambios, de modo que las pulsaciones en los demás clientes no tienen efecto.
2. Al recibir un mensaje, `HandleMessage` comprueba que `sender` coincida con el jugador que devuelve `GetAuthority()` y descarta el mensaje si no coincide.
3. Cuando entra un jugador, el cliente con autoridad difunde el recuento actual en `OnPlayerJoined` para que el recién llegado reciba el valor.
4. Cuando sale un jugador, `OnPlayerLeft` llama a `IsAuthority(player)` y pasa al jugador que se va como argumento `ignore`, ya que todavía podría figurar en la lista durante el evento. El cliente que asume la autoridad difunde su valor en ese momento para que todos vuelvan a tener el mismo recuento.

## Serialización con BufferWriter y BufferReader [#serialization-with-bufferwriter-and-bufferreader]

En el formato de transmisión, la etiqueta precede al recuento.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` toma un arreglo de la reserva compartida de arreglos reutilizables y la declaración `using var` se encarga de devolverlo tras el envío. `Networking.SendMessage(BufferWriter, ...)` solo envía los bytes escritos hasta ese momento (`writer.Span`). En el cliente receptor, `BufferReader` es una estructura de tipo `ref struct` que lee directamente del `Span<byte>` proporcionado por el anfitrión, sin copiar los datos. El formato de empaquetado se documenta en [BufferReader y BufferWriter](../api/buffer-reader-writer.md).

El byte reservado para la etiqueta permite ampliar el protocolo sin romper la compatibilidad con los lectores existentes, ya que el manejador ignora las etiquetas que desconoce. Así se pueden definir nuevos mensajes, como `MSG_RESET = 2` y `MSG_SNAPSHOT = 3`.

## Selección de SendType [#sendtype-choice]

Como los clics son eventos discretos, el script usa `SendType.Reliable` para garantizar que todos los clientes reciban cada actualización en orden. Para un flujo continuo, como una posición que se envía en cada fotograma, se usa `SendType.Unreliable` o `SendType.UnreliableSequenced`.

## Modelo de permisos [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` y `LocalPlayer.PlayerObject` están disponibles en mundos y props, donde funcionan sin comprobaciones de acceso. El tráfico saliente está sujeto a un límite de envío por VM. En [Red](../networking.md) se detallan los límites, los tipos de envío y la forma de indicar los destinatarios.

## Variantes del ejemplo [#extending-it]

Un contador por jugador no requiere autoridad central. Basta con usar un `Dictionary<short, int>` cuya clave sea el valor de `Player.GetNetworkId()` y hacer que cada jugador difunda su propio recuento.

Cuando entra alguien, el script difunde el recuento a toda la instancia, algo que tiene poco costo para un solo entero. Si hay más datos que sincronizar, el cliente con autoridad puede enviar `MSG_COUNT` solo a `new short[] { player.GetNetworkId() }` en `OnPlayerJoined(Player player)`. Como el mundo aún podría estar cargándose en el cliente que acaba de entrar, es más fiable que ese cliente solicite el valor desde su propio `Start`.

Si se producen muchos clics seguidos, se pueden agrupar con `Time.time` para reducir el número de mensajes. Si la interfaz debe reflejar el clic antes de recibir la confirmación, los demás clientes pueden enviar una solicitud de clic al cliente con autoridad, que aplica el cambio y difunde el resultado.

[Eventos](../events.md) documenta `OnPlayerJoined`, `OnPlayerLeft` y el delegado `Networking.OnReceiveMessage`, mientras que [Red](../networking.md) describe con más detalle el patrón de autoridad.
