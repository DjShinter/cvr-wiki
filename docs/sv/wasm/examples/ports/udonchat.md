---
title: Portering av UdonChat
description: En portering av UdonChats huvudskript och händelsehanterare till CVR WASM där direkta metodanrop och uttryckliga nätverksanrop ersätter de strängbaserade anropen via EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChats kärnfunktion kan porteras direkt till CVR WASM. Skriptet läser text från ett `InputField`, sänder ut den som ett chattmeddelande och visar meddelandet i loggen. Eftersom WASM-skript kan anropa varandras metoder direkt ersätts paketets händelsebuss UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) med en referens och ett metodanrop. CVR har redan stöd för textinmatning, så porteringen utelämnar tangentbordet i världen och dess 13 skript för att hålla reda på tangenttryckningar.

## Porteringsstatus för UdonChats skript [#what-ports-and-what-doesnt]

| Skript i UdonChat | Utfall i porteringen |
| --- | --- |
| `ChatController` | Ingår som `ChatController.cs`. |
| `ChatEventHandler` | Ingår som `ChatEventHandler.cs` och anropas direkt, utan händelsebuss. |
| `UdonLogger` och `LoggerButtons` | Ersätts av en enklare ringbuffert i `UdonChatLog.cs`. |
| `EventEmitter` och `EventReceiver` (UdonStringEvent) | Utelämnas eftersom direkta metodanrop ersätter händelsebussen. |
| `InWorldKeyboardManager` och 12 tangentbordsskript | Utelämnas till förmån för det inbyggda tangentbordet. |
| `PlayerTracker`, `GenericButton*` och `KeyEventListener` | Utelämnas eftersom skripten bara används av tangentbordets gränssnitt. |

## Metodanrop och meddelandehantering [#port-strategy]

### Direkta metodanrop i stället för namnuppslag i EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

Eftersom UdonSharp saknar generellt stöd för funktionspekare och delegater vid anrop mellan skriptkomponenter väljer UdonChat metod utifrån ett namn som skickas som sträng.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM räcker det med en referens till den andra skriptkomponenten för att kunna anropa metoden direkt.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Utsändning och mottagning av chattmeddelanden [#networking]

Skriptet sänder ut meddelandet med ett uttryckligt anrop till `Networking.SendMessage` där `loopback: true` gör att avsändaren också får meddelandet och kan visa det i sin logg. Meddelandet har formatet `[byte tag, string text]`. När `BufferWriter.Write(string)` skriver texten läggs en nullflagga och ett längdprefix till, som `BufferReader.Read(out string)` sedan läser in. Mottagaren tar avsändarens namn från argumentet `sender` i återanropet, så ett namn i meddelandedata kan inte användas för att utge sig för att vara någon annan. Mottagaren kortar också av texten till högst `maxMessageLength`.

### Filter för blockerade ord [#bad-word-filter]

Porteringen behåller ordfiltret, som återställer vanliga leet-varianter (`1→i`, `3→e` och så vidare), gör om texten till gemener och söker efter varje blockerat ord med `IndexOf(..., OrdinalIgnoreCase)`. Hela kontrollen sker på avsändarens klient före utsändningen.

## Koppling mellan komponenter [#wiring]

1. Skapa en Canvas i världskoordinater med ett `InputField` för textinmatning, en `Text` för loggen och en `Button` för att skicka meddelanden.
2. Placera `ChatController` på samma GameObject som `InputField`. Koppla fältet `input` till `InputField` och fältet `receiver` till `ChatEventHandler` enligt steget nedan. Ange de blockerade orden i arrayen `badWords` i Inspector.
3. Koppla OnClick på knappen som skickar meddelandet till `ChatController.OnSendClicked`.
4. Placera `ChatEventHandler` på ett GameObject med samma förälder och ställ in fältet `logger` så att det pekar på en `UdonChatLog`.
5. Ställ in `UdonChatLog` så att fältet `output` pekar på loggens `Text`.

## Källkod [#source]

Porteringen består av [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) och [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
