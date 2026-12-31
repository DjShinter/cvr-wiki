---
title: Adaptación de UdonChat
description: "Controlador y manejador de eventos de UdonChat adaptados a ChilloutVR WASM: llamadas directas y red explícita en lugar de despacho por cadenas."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

La mecánica principal de UdonChat se puede trasladar directamente a CVR WASM. Consiste en leer un `InputField`, difundir el mensaje de chat y mostrarlo en un registro. Como los scripts de WASM pueden llamar directamente a los métodos de otros scripts, la adaptación sustituye el bus de eventos UdonStringEvent del paquete (`EventReceiver.SendEvent(name, payload)`) por una referencia y una llamada al método. El sistema de teclado dentro del mundo queda fuera de la adaptación porque CVR ofrece entrada de texto de forma nativa y adaptar sus 13 scripts de seguimiento de pulsaciones no aportaría nada.

## Alcance de la adaptación [#what-ports-and-what-doesnt]

| Script de UdonChat | Estado de la adaptación |
| --- | --- |
| `ChatController` | Adaptado (`ChatController.cs`) |
| `ChatEventHandler` | Adaptado (`ChatEventHandler.cs`), con llamadas directas y sin bus de eventos |
| `UdonLogger` + `LoggerButtons` | Adaptados en `UdonChatLog.cs`, con un búfer circular más sencillo |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Eliminados porque las llamadas directas sustituyen al bus |
| `InWorldKeyboardManager` + 12 scripts de teclado | Fuera de la adaptación. Se usa el teclado integrado |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Fuera de la adaptación por ser específicos del funcionamiento de la interfaz del teclado |

## Estrategia de adaptación [#port-strategy]

### Llamadas directas en lugar del despacho por nombre de EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp carece de una API genérica de punteros a funciones o delegados para realizar llamadas entre comportamientos, por lo que UdonChat selecciona los métodos mediante cadenas con sus nombres.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

En WASM basta con mantener una referencia para llamar al método directamente.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Red [#networking]

Para difundir el mensaje se llama explícitamente a `Networking.SendMessage` con `loopback: true`, de modo que el remitente también recibe su propio mensaje y lo muestra en el registro. Los datos del mensaje tienen el formato `[byte tag, string text]`. `BufferWriter.Write(string)` añade el indicador de valor nulo y el prefijo de longitud, que `BufferReader.Read(out string)` recupera al leerlos. El nombre del autor se obtiene del argumento `sender` de la función de recepción, en vez de los datos del mensaje, por lo que nadie puede publicar bajo el nombre de otro jugador. Los receptores también limitan el texto a `maxMessageLength`.

### Filtro de palabras bloqueadas [#bad-word-filter]

La adaptación conserva el filtro. Normaliza las sustituciones habituales de números por letras propias del leet (`1→i`, `3→e`, etc.), convierte el texto a minúsculas y busca cada palabra bloqueada con `IndexOf(..., OrdinalIgnoreCase)`. Todas estas operaciones tienen lugar en el cliente del remitente antes de difundir el mensaje.

## Configuración [#wiring]

1. Crear un Canvas con un `InputField` en el espacio del mundo para escribir, un `Text` para el registro y un `Button` para enviar el mensaje.
2. Añadir `ChatController` junto al `InputField`. Vincular `input` al `InputField` y `receiver` al `ChatEventHandler` (véase el paso 4) y rellenar el arreglo `badWords` en el Inspector.
3. Conectar el evento OnClick del botón de envío a `ChatController.OnSendClicked`.
4. Añadir `ChatEventHandler` a un GameObject hermano y conectar su campo `logger` a un `UdonChatLog`.
5. Vincular, en el `UdonChatLog`, el campo `output` al `Text` del registro.

## Pruebas [#test-it]

El chat es un script de mundo. Para probarlo, se sube el mundo y se entra con dos clientes. Al escribir un mensaje en uno de ellos y pulsar el botón de envío, el mensaje aparece en el registro de ambos clientes con el nombre de usuario del remitente. Se prueba una palabra de `badWords` para comprobar que nunca llegue al otro cliente.

## Código fuente [#source]

La adaptación consta de [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) y [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
