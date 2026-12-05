---
title: "06: Contador sincronizado en red"
description: Un contador compartido por toda la instancia. El jugador con el ID de red más bajo tiene la autoridad y envía actualizaciones Reliable que se empaquetan con BufferWriter y se leen con BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Este ejemplo parte del contador de clics y comparte su valor con todos los jugadores de la instancia. El jugador que tiene la autoridad modifica `count` y difunde el valor. Los demás clientes aplican las actualizaciones `Reliable` que reciben de ese jugador. El script usa `Networking.SendMessage` y `Networking.OnReceiveMessage`, empaqueta y lee los datos con `BufferWriter` y `BufferReader`, y transfiere la autoridad mediante `OnPlayerLeft`.

## Configuración de la escena (contexto de mundo)

Configura la escena como en [02: Contador de clics](02-click-counter.md), con un Canvas, uno o dos componentes Button y un `TextMeshProUGUI` para mostrar el recuento. Conecta los botones a `OnClicked` y a `OnResetClicked`, y agrega el componente `NetworkedCounter` en lugar de `ClickCounter`.

## Código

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

El archivo fuente es `examples/06_NetworkedCounter.cs`.

## Patrón de autoridad

En los scripts sincronizados en red hay dos problemas difíciles de resolver. Si todos pueden cambiar el estado, aparecen conflictos, los clientes pueden acabar con valores distintos o una escritura puede sobrescribir otra según cuál llegue al final. Si los clientes sin autoridad difunden mensajes, los demás podrían aceptar actualizaciones que no les corresponden.

El script evita ambos problemas al permitir que un solo jugador escriba el estado. `Networking.GetInstanceOwner()` parece la opción más directa, pero en la versión actual del juego es una implementación vacía que no devuelve ningún jugador real, así que la comparación con `LocalPlayer.PlayerObject` nunca da verdadero. Cada cliente determina por su cuenta quién tiene la autoridad. `GetAuthority` recorre `Player.GetAllPlayers()`, que incluye a los jugadores remotos y al jugador local, y devuelve a quien tenga el ID de red más bajo. El servidor asigna esos ID y todos los clientes ven los mismos, así que llegan al mismo resultado sin enviarse mensajes. El orden de la lista sí puede variar entre clientes, por eso el script compara los ID en vez de elegir al primero.

Cuatro partes del código dependen de esa elección.

1. Solo se permiten escrituras locales en el cliente con autoridad. `OnClicked` y `OnResetClicked` terminan de inmediato si `IsAuthority()` da falso. En los demás clientes, pulsar el botón no tiene efecto.
2. Se comprueban los mensajes entrantes. `HandleMessage` descarta cualquier mensaje cuyo `sender` no coincida con `GetAuthority()`.
3. Quienes se incorporan reciben el valor. En `OnPlayerJoined`, el jugador con autoridad difunde el recuento actual para que lo reciba quien acaba de entrar.
4. Al transferir la autoridad se vuelve a sincronizar el recuento. `OnPlayerLeft` llama a `IsAuthority(player)` y pasa como `ignore` al jugador que se va, porque aún podría figurar en la lista mientras se ejecuta el evento. El cliente que asume la autoridad difunde su valor de inmediato, de modo que todos terminan con el mismo recuento.

## Serialización con BufferWriter y BufferReader

Este es el formato de transmisión.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` toma prestado su arreglo de un conjunto compartido de arreglos reutilizables. La declaración `using var` lo devuelve una vez enviado el mensaje. `Networking.SendMessage(BufferWriter, ...)` envía solo los bytes escritos hasta ese momento (`writer.Span`). En el cliente receptor, `BufferReader` es una `ref struct` que lee directamente del `Span<byte>` que le pasa el anfitrión, sin copiar los datos. [BufferReader y BufferWriter](../api/buffer-reader-writer.md) documenta el formato de empaquetado.

El byte de etiqueta te permite ampliar el protocolo sin que dejen de funcionar los lectores. Puedes definir más adelante mensajes como `MSG_RESET = 2` y `MSG_SNAPSHOT = 3`. El manejador ignora las etiquetas que no reconoce.

## Elección de SendType

Cada clic es un evento discreto, así que se usa `SendType.Reliable` para que todos los clientes reciban todas las actualizaciones en orden. Para flujos continuos, como el envío de una posición en cada fotograma, usa `SendType.Unreliable` o `SendType.UnreliableSequenced`.

## Modelo de permisos

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` y `LocalPlayer.PlayerObject` están disponibles en los enlaces de la API para mundos y objetos generables y no hacen comprobaciones de acceso. Cada VM tiene un límite de tráfico saliente. En [Red](../networking.md) puedes consultar los límites, los tipos de envío y cómo indicar los destinatarios.

## Cómo ampliar el ejemplo

Si quieres un contador por jugador, puedes prescindir de la autoridad. Usa un `Dictionary<short, int>` con `Player.GetNetworkId()` como clave y haz que cada jugador difunda su propio valor.

El script envía el recuento a todos cuando alguien entra. Para un solo entero, el costo es bajo. Si necesitas sincronizar más datos, haz que el jugador con autoridad envíe `MSG_COUNT` solo a `new short[] { player.GetNetworkId() }` en `OnPlayerJoined(Player player)`. Es posible que el mundo todavía se esté cargando en el cliente que se incorpora. Para que el envío sea más fiable, haz que ese cliente solicite el valor desde su propio `Start`.

Si los jugadores pulsan muy rápido, usa `Time.time` para agrupar los clics seguidos y enviar menos mensajes. Si quieres que la interfaz refleje el clic antes de recibir la confirmación, deja que los otros clientes envíen un aviso de clic al jugador con autoridad para que aplique el cambio y difunda el resultado.

En [Eventos](../events.md) se documentan `OnPlayerJoined`, `OnPlayerLeft` y el delegado `Networking.OnReceiveMessage`. En [Red](../networking.md) se explica el patrón de autoridad con más detalle.
