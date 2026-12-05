---
title: Portering av UdonChat
description: UdonChats centrala styrlogik och händelsehanterare porterade till CVR WASM, med direkta metodanrop och uttryckliga nätverksanrop i stället för EventReceiver som väljer metod efter strängnamn.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChats grundfunktion går att portera direkt till CVR WASM. Skriptet läser ett `InputField`, sänder ut ett chattmeddelande och visar det i en logg. WASM-skript kan anropa varandras metoder direkt, så porteringen ersätter paketets händelsebuss UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) med en referens och ett metodanrop. CVR har inbyggd textinmatning, så världstangentbordets 13 skript för att hantera tangenttryckningar behövs inte.

## Vad går att portera?

| Skript från UdonChat | Status |
| --- | --- |
| `ChatController` | Porterat (`ChatController.cs`) |
| `ChatEventHandler` | Porterat (`ChatEventHandler.cs`), anropas direkt utan händelsebuss |
| `UdonLogger` + `LoggerButtons` | Porterade som `UdonChatLog.cs`, en enklare ringbuffert |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Borttagna eftersom direkta anrop ersätter händelsebussen |
| `InWorldKeyboardManager` + 12 tangentbordsskript | Inte porterade. Använd det inbyggda tangentbordet |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Inte porterade. De hör till tangentbordets gränssnitt |

## Så fungerar porteringen

### Från strängnamn i EventReceiver till direkta anrop

UdonSharp har inget allmänt stöd för funktionspekare eller delegater vid anrop mellan skriptkomponenter. Därför väljer UdonChat metod med hjälp av namn som skickas som strängar.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM sparar du en referens och anropar metoden direkt.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Nätverk

Skriptet sänder ut meddelandet med ett uttryckligt anrop till `Networking.SendMessage` med `loopback: true`. Då får även avsändaren sitt eget meddelande och kan visa det i loggen. Meddelandet innehåller `[byte tag, string text]`. `BufferWriter.Write(string)` lägger till en nullflagga och ett längdprefix, och `BufferReader.Read(out string)` läser tillbaka dem. Avsändarens namn hämtas från argumentet `sender` i återanropet för mottagning, så ingen kan skriva under någon annans namn. Mottagarna kortar också av texten till `maxMessageLength`.

### Filter för blockerade ord

Filtret finns kvar. Det normaliserar vanliga leet-ersättningar (`1→i`, `3→e` och så vidare), gör om texten till gemener och söker efter varje blockerat ord med `IndexOf(..., OrdinalIgnoreCase)`. Allt sker lokalt hos avsändaren innan meddelandet sänds ut.

## Koppla komponenterna

1. Skapa en Canvas med ett `InputField` i världskoordinater för textinmatning, en `Text` för loggen och en `Button` för att skicka.
2. Lägg till `ChatController` bredvid `InputField`. Koppla `input` till `InputField` och `receiver` till `ChatEventHandler` (se nedan). Fyll i arrayen `badWords` i Inspector.
3. På knappen som skickar meddelandet kopplar du OnClick till `ChatController.OnSendClicked`.
4. Lägg `ChatEventHandler` på ett GameObject med samma förälder och koppla dess fält `logger` till en `UdonChatLog`.
5. Koppla `UdonChatLog` så att dess fält `output` pekar på loggens `Text`.

## Källa

Porteringen finns i [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) och [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
