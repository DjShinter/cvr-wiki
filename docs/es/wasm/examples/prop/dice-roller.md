---
title: "Objeto generable: dado"
description: Un dado generable que solo puede lanzar quien lo generó. Todos los jugadores de la instancia ven el mismo resultado.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Este dado con un número configurable de caras muestra cómo mantener el mismo estado de un objeto generable para todos los jugadores. Solo puede lanzar el dado quien lo generó. El resultado se difunde con `Reliable` y los demás clientes solo aceptan mensajes de ese jugador. Si un cliente carga su copia del objeto más tarde, le pide a quien lo generó el valor de la cara actual. El script usa `WasmUtils.GetOwnerContext()` para saber si el jugador local generó el dado.

## Configuración de la escena (raíz del objeto generable)

Necesitas un GameObject como raíz del objeto generable, con un componente `DiceRoller`, un `TextMeshProUGUI` hijo para `faceLabel` que muestre el número de la tirada y, si quieres mostrar mensajes de estado, un texto de TMP para `statusLabel`.

Agrega un `Button` cuyo evento `OnClick ()` llame a `Roll()` o un `CVRInteractable` con una operación `MethodCall` que haga esa misma llamada. `Roll` es `public` y lleva `[ExternallyVisible]`, como requiere todo método al que llame un UnityEvent (consulta [Reconexión de eventos de Unity](../../unity-events-rewiring.md)).

## Partes clave del código

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Se usa el nombre completo `UnityEngine.Random` porque `using System;` también hace que `System.Random` esté disponible en ese ámbito.

## Protocolo de mensajes

| Etiqueta | Nombre | De quién a quién | Datos del mensaje |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De quien generó el dado a todos o solo a quien lo solicitó | Valor de la cara como `int` |
| 2 | `MSG_REQUEST` | De otro jugador a quien generó el dado | Ninguno |

## Por qué la autoridad recae en quien generó el dado

Cada cliente tiene una copia del objeto en su escena, pero solo quien lo generó debe cambiar su estado. Si cada cliente lanzara el dado por su cuenta, cada jugador podría ver un número distinto. Al dejar que solo tire el dado quien lo generó y difundir el resultado, todos ven el mismo valor. Comprobar el remitente al recibirlo impide que otros jugadores falsifiquen una tirada.

## Resincronización al incorporarse más tarde

Si alguien entra a la instancia después de una tirada, el resultado ya se habrá difundido antes de que se cargue el objeto en su cliente y se cree su VM. Su propio cliente solicita el resultado cuando está listo. En `Start`, el cliente que no generó el objeto envía `MSG_REQUEST` al ID de red de quien lo generó. Ese jugador responde con `MSG_RESULT` solo al remitente. Como la solicitud sale de la VM que acaba de cargar el objeto, solo puede llegar cuando esa VM ya está lista para recibir la respuesta.

## Consejos y errores comunes

Usa `WasmUtils.GetOwnerContext()` para comprobar si el jugador local generó el objeto. Cada vez que recibas `MSG_RESULT`, verifica que el remitente coincida con `Prop.GetCurrentProp().GetSpawner()`. Si omites esa comprobación en algún mensaje que cambia el estado, otros jugadores podrán modificarlo. Valida también los datos del mensaje. El manejador descarta cualquier valor fuera de `1..sides`. Usa `Reliable` para eventos puntuales como las tiradas. Cada tirada la inicia el usuario, así que basta con un envío por tirada. Evita enviar el resultado en cada `Update`. Al responder a una solicitud, usa `new short[] { sender.GetNetworkId() }` para enviar la respuesta solo al remitente.

`prop.Destroy()` requiere el contexto de propietario `Self`. Solo puede llamarlo la VM de quien generó el objeto. En los demás clientes, la llamada lanza una excepción.

Fíjate en los límites de `Random.Range`. La sobrecarga para enteros incluye `min` y excluye `max`. Por ejemplo, `Random.Range(1, 7)` devuelve valores del 1 al 6. Por eso el ejemplo usa `sides + 1`.

## Validador de scripts

Pega `DiceRoller.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **Prop**. El script también pasa la validación en **World**, ya que no usa funciones exclusivas de mundos.

## Cómo ampliar el ejemplo

| Ampliación | Cómo hacerla |
| --- | --- |
| Tirada de varios dados | Lanza N dados y envía los resultados como un `byte[]`. `BufferWriter.Write(byte[])` agrega la longitud. |
| Dado con física | Sustituye el lanzamiento al pulsar el botón por un dado con física. Lee la cara superior cuando se detenga. |
| Animación de la tirada | Cambia el valor de la etiqueta durante 200 ms antes de mostrar el resultado. |
| Historial de tiradas | Guarda los últimos 10 resultados en un búfer circular y muéstralos en una segunda etiqueta. |

## Código fuente completo

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Páginas relacionadas

En [Contexto de objeto generable](/wasm/examples/prop/) se explica qué puede hacer el script. Consulta [Eventos](../../events.md#prop-events) para ver las firmas de los eventos de objetos generables y [Red](../../networking.md) para ver cómo usar `SendType` y elegir los destinatarios.
