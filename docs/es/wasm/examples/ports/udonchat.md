---
title: Adaptación de UdonChat
description: Adaptación del controlador principal y el manejador de eventos de UdonChat a CVR WASM. Usa llamadas directas a métodos y envíos explícitos por la red en lugar del despacho por nombre de EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

La mecánica principal de UdonChat se puede trasladar directamente a CVR WASM. El script lee un `InputField`, difunde un mensaje de chat y lo muestra en un registro. En WASM, los scripts pueden llamar directamente a los métodos de otros scripts. La adaptación usa una referencia y una llamada al método en lugar del bus UdonStringEvent del paquete (`EventReceiver.SendEvent(name, payload)`). El teclado integrado de CVR permite introducir texto en el mundo sin adaptar los 13 scripts que registran las pulsaciones.

## Qué se puede adaptar

| Script de UdonChat | Estado de la adaptación |
| --- | --- |
| `ChatController` | Adaptado (`ChatController.cs`) |
| `ChatEventHandler` | Adaptado (`ChatEventHandler.cs`), con llamadas directas y sin bus de eventos |
| `UdonLogger` + `LoggerButtons` | Adaptados en `UdonChatLog.cs`, con un búfer circular más sencillo |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Se sustituyeron por llamadas directas |
| `InWorldKeyboardManager` + 12 scripts de teclado | Usa el teclado integrado de CVR |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Quedaron fuera de la adaptación porque solo sirven para la interfaz del teclado |

## Estrategia de adaptación

### Del despacho por nombre de EventReceiver a las llamadas directas

UdonSharp carece de una API general de punteros a funciones o delegados que permita llamar a métodos entre comportamientos. Por eso, UdonChat despacha cada llamada mediante el nombre del método como cadena.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

En WASM, guarda una referencia y llama al método directamente.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Red

Para difundir el mensaje se llama a `Networking.SendMessage` con `loopback: true`. Así, quien lo envía también lo recibe y puede mostrarlo en su registro. El mensaje contiene `[byte tag, string text]`. `BufferWriter.Write(string)` agrega el indicador de valor nulo y el prefijo de longitud, y `BufferReader.Read(out string)` los lee. El nombre del autor se obtiene del argumento `sender` de la función de recepción. Como el nombre no se toma de los datos enviados, nadie puede publicar con el nombre de otra persona. Los clientes que reciben el mensaje también limitan el texto a `maxMessageLength`.

### Filtro de palabras bloqueadas

La adaptación conserva el filtro. Normaliza sustituciones habituales de letras por números (`1→i`, `3→e`, etc.), convierte el texto a minúsculas y busca cada palabra bloqueada con `IndexOf(..., OrdinalIgnoreCase)`. Todo esto ocurre en el cliente de quien envía el mensaje, antes de difundirlo.

## Configuración

1. Crea un Canvas con un `InputField` en el espacio del mundo para escribir, un `Text` para el registro y un `Button` para enviar.
2. Agrega `ChatController` junto al `InputField`. Conecta `input` al `InputField` y `receiver` al `ChatEventHandler` del paso 4. Rellena el arreglo `badWords` en el Inspector.
3. Configura el evento OnClick del botón de envío para que llame a `ChatController.OnSendClicked`.
4. Agrega `ChatEventHandler` a un GameObject del mismo nivel y conecta su campo `logger` a un `UdonChatLog`.
5. En `UdonChatLog`, conecta `output` al `Text` del registro.

## Código fuente

La adaptación consta de [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) y [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
