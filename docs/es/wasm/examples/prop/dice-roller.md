---
title: "Prop de dado"
description: Un prop de dado que tira quien lo generó y cuyo resultado ven todos los jugadores de la instancia.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Este prop de dado tiene un número configurable de caras y sirve como ejemplo breve de cómo mantener el mismo estado de un prop para todos los jugadores. Solo quien lo generó puede tirar el dado. El resultado se envía como mensaje `Reliable` y cada copia solo acepta resultados de quien generó el prop. Los jugadores que cargan su copia más tarde solicitan a ese jugador el número que muestra el dado en ese momento.

## Configuración de la escena [#scene-setup]

1. Crear la raíz del prop con un componente `CVR Spawnable` y añadirle el componente `DiceRoller`.
2. Añadir bajo la raíz un `Canvas` en el espacio del mundo con un `TextMeshProUGUI` para mostrar el número de la cara y arrastrarlo al campo `Face Label`. La segunda etiqueta para `Status Label` es opcional.
3. Configurar `Sides` (valor predeterminado `6`).
4. Añadir un control para que el jugador pueda tirar el dado, ya sea un `Button` del Canvas cuyo evento On Click () llame a `Roll()`, o un `CVR Interactable` en un colisionador con una acción cuya operación Method Call llame a `DiceRoller.Roll`. En ambos casos, `Roll` debe ser `public` y llevar `[ExternallyVisible]` (en [Reconexión de eventos de Unity](../../unity-events-rewiring.md) se explica el motivo).

## Partes clave del código [#code-highlights]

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

Se escribe el nombre completo `UnityEngine.Random` porque `using System;` también introduce `System.Random` en el ámbito.

## Protocolo de mensajes [#message-protocol]

| Etiqueta | Nombre | Remitente y destino | Datos del mensaje |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De quien generó el dado a todos o a quien lo solicitó | Número de la cara como `int` |
| 2 | `MSG_REQUEST` | De otro jugador a quien generó el dado | Ninguno |

## Autoridad de quien generó el dado [#why-the-spawner-decides]

El prop existe en la escena de todos los clientes que lo ven, pero solo quien lo generó debe modificar su estado. Si cada cliente tirara el dado por su cuenta, todos verían números distintos. Al limitar la tirada a quien generó el prop y enviar el resultado, todos ven el mismo número. Además, comprobar el remitente al recibir el mensaje impide que otros jugadores falsifiquen una tirada. Se puede confiar en el remitente porque lo identifica el juego y no se obtiene de los datos del mensaje.

## Jugadores que cargan el dado más tarde [#late-viewers]

Cuando un jugador entra a la instancia después de una tirada, carga el prop más tarde que quien lo generó, de modo que el resultado se envió antes de que existiera su copia. Para evitar tener que adivinar cuándo está listo, es el propio jugador quien solicita el resultado. En `Start`, cada copia ajena a quien generó el prop envía `MSG_REQUEST` al ID de red de ese jugador, que responde con `MSG_RESULT` dirigido únicamente al remitente. Como la solicitud sale de la copia del jugador, solo puede llegar una vez que esa copia está en funcionamiento.

## Contextos compatibles [#where-it-works]

El script está diseñado para un prop. Como no usa funciones exclusivas de mundos, también se compila y ejecuta en un mundo, pero allí `WasmUtils.GetOwnerContext()` devuelve `Any`, `IsSpawner()` es falso en todos los clientes y nadie puede tirar el dado hasta que se sustituya la comprobación de quién generó el prop por un mecanismo propio de autoridad, como en [06: Contador sincronizado en red](../06-networked-counter.md). En un avatar falla en la versión actual del juego ([Ejemplos de scripts para avatares](../avatar/index.md)). En un prop solo se ejecuta para los jugadores cuyo filtro de contenido Scripts permite ejecutar sus scripts. De forma predeterminada, son quien generó el prop y sus amigos. Los demás ven el dado sin el script y nunca ven ninguna tirada.

## Pruebas [#test-it]

Build & Test no genera props en la versión actual del juego (ChilloutVR muestra «Loading local test prop» y no aparece nada), por lo que es necesario subir el prop. Para comprobar que se puede tirar el dado, basta con generarlo en el cliente local. Para probar la sincronización, se entra a la misma instancia desde un segundo cliente con un jugador que sea amigo de quien generó el prop o cuyo filtro Scripts para props esté configurado en Show. De lo contrario, ese cliente carece de una copia del script.

1. Generar el dado en el primer cliente y tirarlo. Ambos clientes muestran la misma cara.
2. Tirar el dado desde el segundo cliente. Su línea de estado muestra «only the spawner can roll» y nada cambia.
3. Hacer que el segundo cliente vuelva a entrar a la instancia. Su copia muestra el último resultado nada más cargarse.

## Consejos y errores comunes [#tips-and-common-mistakes]

Para identificar si el jugador local generó el prop, se usa `WasmUtils.GetOwnerContext()`. Con cada `MSG_RESULT` recibido se comprueba que el remitente coincida con `Prop.GetCurrentProp().GetSpawner()`, ya que omitir esa comprobación en cualquier mensaje que cambie el estado permite que otros jugadores lo modifiquen. También hay que validar los datos del mensaje. El manejador descarta los valores de cara que quedan fuera de `1..sides`. `Reliable` es el tipo de envío adecuado para eventos puntuales como las tiradas. Como cada tirada la inicia el jugador, basta con enviar un mensaje por tirada en lugar de enviarlo en cada `Update`. La respuesta a una solicitud se dirige solo al remitente con `new short[] { sender.GetNetworkId() }`, en lugar de enviarla a todos.

`Prop.Destroy()` solo funciona en el cliente de quien generó el prop. En el cliente de otro jugador lanza una excepción.

Es importante tener en cuenta los límites de `Random.Range`. La sobrecarga para enteros incluye `min` y excluye `max`, por lo que `Random.Range(1, 7)` devuelve un número del 1 al 6. De ahí el uso de `sides + 1` en el ejemplo.

## Validador de scripts [#validator]

Para validar el script, se pega en el [validador de scripts](../../validator.mdx) y se selecciona el contexto Prop. Como no utiliza funciones exclusivas de mundos, también supera la validación en World.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Tirada de varios dados | Se tiran N dados y se envían los resultados en un `byte[]`. `BufferWriter.Write(byte[])` añade la longitud del arreglo. |
| Dado con física | Se sustituye la tirada por clic por un dado sujeto a la física y se lee la cara superior cuando queda en reposo. |
| Animación de la tirada | La etiqueta de la cara alterna entre valores durante 200 ms antes de mostrar el resultado. |
| Historial de tiradas | Se guardan los 10 últimos resultados en un búfer circular y se muestran en una segunda etiqueta. |

## Código fuente completo [#full-source]

El script está diseñado para un prop. También se puede descargar desde [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

## Páginas relacionadas [#related]

El [contexto de prop](/wasm/examples/prop/) ofrece una descripción de las funciones disponibles, [Eventos](../../events.md#prop-events) recoge las firmas de los eventos de props y [Red](../../networking.md) explica en detalle `SendType` y cómo se indican los destinatarios.
