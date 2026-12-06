---
title: Adaptación de UdonChat
description: Adaptación a CVR WASM del controlador principal y el manejador de eventos de UdonChat, con llamadas directas a métodos y envíos explícitos por red en lugar del despacho por nombre de EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

La función principal de UdonChat se puede reproducir directamente en CVR WASM. El script lee el texto de un `InputField`, difunde el mensaje de chat y lo muestra en el registro. Como los scripts de WASM pueden llamar directamente a los métodos de otros scripts, la adaptación sustituye el bus de eventos UdonStringEvent del paquete (`EventReceiver.SendEvent(name, payload)`) por una referencia y una llamada al método. La entrada de texto que ofrece CVR de forma nativa hace innecesario adaptar el teclado del mundo y sus 13 scripts de seguimiento de pulsaciones.

## Alcance de la adaptación [#what-ports-and-what-doesnt]

| Script de UdonChat | Estado de la adaptación |
| --- | --- |
| `ChatController` | Adaptado en `ChatController.cs` |
| `ChatEventHandler` | Adaptado en `ChatEventHandler.cs`, con llamadas directas que prescinden del bus de eventos |
| `UdonLogger` + `LoggerButtons` | Integrados en `UdonChatLog.cs`, que usa un búfer circular más sencillo |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Eliminados. Las llamadas directas sustituyen al bus de eventos |
| `InWorldKeyboardManager` y 12 scripts de teclado | Fuera de la adaptación. Se usa el teclado integrado de CVR |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Fuera de la adaptación porque solo intervienen en el funcionamiento de la interfaz del teclado |

## Estrategia de adaptación [#port-strategy]

### Llamadas directas en lugar del despacho por nombre de EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

Como UdonSharp no ofrece una API genérica de punteros a funciones o delegados para llamar a métodos entre comportamientos, UdonChat despacha las llamadas a partir de cadenas que contienen los nombres.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

En WASM, basta con conservar una referencia al otro comportamiento para llamar al método directamente.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Red [#networking]

El mensaje se difunde mediante una llamada explícita a `Networking.SendMessage` con `loopback: true`, de modo que el remitente también lo recibe y lo muestra en su registro. Los datos del mensaje tienen el formato `[byte tag, string text]`. Al escribir la cadena, `BufferWriter.Write(string)` añade el indicador de valor nulo y el prefijo de longitud, que `BufferReader.Read(out string)` recupera al leerla. Como el nombre del autor se obtiene del argumento `sender` del callback de recepción y no de los datos del mensaje, ningún jugador puede publicar con el nombre de otro. Los clientes receptores también recortan el texto a `maxMessageLength`.

### Filtro de palabras bloqueadas [#bad-word-filter]

La adaptación conserva el filtro original. Antes de difundir el mensaje, el cliente del remitente normaliza sustituciones habituales de números por letras (`1→i`, `3→e`, etc.), pasa el texto a minúsculas y busca cada palabra bloqueada con `IndexOf(..., OrdinalIgnoreCase)`.

## Configuración [#wiring]

1. Crear un Canvas con un `InputField` en el espacio del mundo para escribir el mensaje, un `Text` para el registro y un `Button` para enviarlo.
2. Añadir `ChatController` junto al `InputField` y vincular el campo `input` al `InputField` y `receiver` al `ChatEventHandler` del paso 4. Rellenar el arreglo `badWords` en el Inspector.
3. Configurar el evento OnClick del botón de envío para que invoque `ChatController.OnSendClicked`.
4. Añadir `ChatEventHandler` a un GameObject hermano del que contiene ChatController y asignar al campo `logger` un `UdonChatLog`.
5. Configurar `UdonChatLog` para que el campo `output` apunte al `Text` del registro.

## Código fuente [#source]

La adaptación consta de [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) y [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
