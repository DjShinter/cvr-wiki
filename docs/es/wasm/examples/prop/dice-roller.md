---
title: "Prop de dado"
description: Un prop de dado que solo puede tirar quien lo generó y cuyo resultado ven todos los jugadores de la instancia.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

El dado tiene un número configurable de caras y sirve como ejemplo sencillo de cómo mantener el mismo estado de un prop para todos los jugadores. Solo quien lo generó puede tirar el dado. El resultado se difunde con `Reliable` y los demás clientes lo aceptan únicamente si procede de ese jugador. Si un cliente carga su copia del prop más tarde, le pide a quien lo generó el valor de la cara que muestra el dado. El script usa `WasmUtils.GetOwnerContext()` para determinar si el jugador local generó el prop.

## Configuración de la escena (raíz del prop) [#scene-setup-prop-root]

La raíz del prop debe ser un GameObject con un componente `DiceRoller` y un hijo con un `TextMeshProUGUI` asignado a `faceLabel` para mostrar el resultado de la tirada. Si hacen falta mensajes de estado, se puede asignar otro texto de TMP a `statusLabel`.

Para tirar el dado, se añade un `Button` cuyo evento `OnClick ()` llame a `Roll()` o un `CVRInteractable` con una operación `MethodCall` que haga la misma llamada. Como destino de un UnityEvent, `Roll` debe ser `public` y llevar el atributo `[ExternallyVisible]`. El motivo se explica en [Reconexión de eventos de Unity](../../unity-events-rewiring.md).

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

Se escribe el nombre completo `UnityEngine.Random` porque `using System;` introduce también `System.Random` en el mismo ámbito.

## Protocolo de mensajes [#message-protocol]

| Etiqueta | Nombre | Remitente y destino | Datos del mensaje |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De quien generó el dado a todos los clientes o solo al que lo solicitó | Número de la cara como `int` |
| 2 | `MSG_REQUEST` | De otro jugador a quien generó el dado | Ninguno |

## Autoridad de quien generó el dado [#why-spawner-authoritative]

Aunque el prop está presente en la escena de cada cliente, solo quien lo generó debe cambiar su estado. Si cada cliente hiciera su propia tirada, los jugadores verían resultados distintos. Al hacer una sola tirada en el cliente que generó el prop y difundir el resultado, todos ven el mismo número. La comprobación del remitente al recibir el mensaje impide que otros jugadores falsifiquen la tirada.

## Resincronización de los clientes que cargan el prop más tarde [#late-viewer-re-sync]

Si un jugador entra a la instancia después de una tirada, su copia del prop se carga después de la de quien lo generó, por lo que el resultado se difunde antes de que exista la VM que tendría que recibirlo. El cliente recién llegado solicita el resultado, de modo que quien generó el prop no tiene que adivinar cuándo puede enviárselo. En `Start`, el cliente que no generó el prop envía `MSG_REQUEST` al ID de red de quien lo generó, que responde con `MSG_RESULT` solo al remitente. Como la solicitud sale de la VM que acaba de cargar el prop, solo puede llegar una vez que esa VM está lista para recibir la respuesta.

## Consejos y errores comunes [#tips-and-common-mistakes]

Para saber si el jugador local generó el prop, se usa `WasmUtils.GetOwnerContext()`. Con cada `MSG_RESULT` recibido, se comprueba que el remitente coincida con `Prop.GetCurrentProp().GetSpawner()`, ya que omitir esa comprobación en cualquier mensaje que cambie el estado permite que otros jugadores lo modifiquen. También se validan los datos del mensaje, de modo que el manejador descarta los valores de cara que quedan fuera de `1..sides`. Para eventos puntuales como las tiradas, corresponde usar `Reliable`. Cada tirada la inicia el jugador, por lo que se envía un solo mensaje por tirada y se evita el envío en cada `Update`. La respuesta a una solicitud se dirige solo al remitente con `new short[] { sender.GetNetworkId() }`.

`prop.Destroy()` exige el contexto de propietario `Self`, así que solo puede llamarlo la VM de quien generó el prop. Si otro cliente hace la llamada, se lanza una excepción.

La sobrecarga de `Random.Range` para enteros incluye `min` y excluye `max`. Así, `Random.Range(1, 7)` devuelve un número del 1 al 6, lo que explica el uso de `sides + 1` en el ejemplo.

## Validador de scripts [#validator]

Para validar el ejemplo, se pega `DiceRoller.cs` en el [validador de scripts](../../validator.mdx) y se selecciona el contexto **Prop**. El script también supera la validación en **World**, ya que no usa funciones exclusivas de mundos.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Tirada de varios dados | Se tiran N dados y se envían los resultados en un `byte[]`. `BufferWriter.Write(byte[])` incluye la longitud del arreglo. |
| Dado con física | Se sustituye la tirada por clic por un dado sujeto a la física y se lee la cara superior cuando se detiene. |
| Animación de la tirada | La etiqueta alterna entre valores durante 200 ms antes de mostrar el resultado. |
| Historial de tiradas | Los 10 últimos resultados se guardan en un búfer circular y se muestran en una segunda etiqueta. |

## Código fuente completo [#full-source]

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

El [contexto de prop](/wasm/examples/prop/) describe las funciones disponibles, [Eventos](../../events.md#prop-events) recoge las firmas de los eventos de props y [Red](../../networking.md) explica `SendType` y cómo se indican los destinatarios.
