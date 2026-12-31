---
title: Portering av UdonChat
description: En portering av UdonChats huvudskript och händelsehanterare till CVR WASM med direkta metodanrop och uttryckliga nätverksanrop i stället för strängbaserade anrop via EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "55636cfb8507"
---

UdonChats grundfunktion kan överföras direkt till CVR WASM. Text läses från ett `InputField`, sänds ut som ett chattmeddelande och visas i en logg. Eftersom WASM-skript kan anropa varandras metoder direkt ersätter porteringen paketets händelsebuss UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) med en referens och ett metodanrop. Tangentbordet i världen utelämnas eftersom CVR har inbyggd textinmatning och de 13 skripten för hantering av tangenttryckningar inte skulle tillföra något.

## Funktionsstöd i porteringen [#what-ports-and-what-doesnt]

| Skript i UdonChat | Porteringsstatus |
| --- | --- |
| `ChatController` | Porterat (`ChatController.cs`) |
| `ChatEventHandler` | Porterat (`ChatEventHandler.cs`), anropas direkt utan händelsebuss |
| `UdonLogger` och `LoggerButtons` | Porterade till `UdonChatLog.cs` med en enklare ringbuffert |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Borttagna eftersom direkta anrop ersätter händelsebussen |
| `InWorldKeyboardManager` och 12 tangentbordsskript | Utelämnade. Använd det inbyggda tangentbordet |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Utelämnade. De sköter tangentbordets specifika gränssnitt |

## Porteringsstrategi [#port-strategy]

### Direkta metodanrop i stället för strängbaserade anrop via EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp saknar generellt stöd för funktionspekare och delegater för anrop mellan skriptkomponenter. Därför väljer UdonChat metod utifrån metodnamn i strängar.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM räcker det med en referens för att anropa metoden.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Nätverk [#networking]

Utsändningen sker med ett uttryckligt anrop till `Networking.SendMessage` med `loopback: true`, så att även avsändaren tar emot sitt meddelande och visar det i loggen. Meddelandedata har formatet `[byte tag, string text]`. `BufferWriter.Write(string)` lägger till en nullflagga och ett längdprefix som sedan läses med `BufferReader.Read(out string)`. Avsändarens namn hämtas från argumentet `sender` i återanropet vid mottagning, så ingen kan skriva i en annan spelares namn genom att ange det i meddelandedata. Mottagarna begränsar även textens längd till `maxMessageLength`.

### Filter för blockerade ord [#bad-word-filter]

Ordfiltret finns kvar. Det normaliserar vanliga teckenbyten i leetspeak (`1→i`, `3→e` med flera), omvandlar texten till gemener och söker efter varje blockerat ord med `IndexOf(..., OrdinalIgnoreCase)`. Allt sker lokalt på avsändarens klient före utsändningen.

## Koppling mellan komponenter [#wiring]

1. Skapa en Canvas med ett `InputField` i världskoordinater för textinmatning, en `Text` för loggen och en `Button` för att skicka meddelanden.
2. Lägg till `ChatController` intill `InputField`. Koppla `input` till `InputField` och `receiver` till `ChatEventHandler` (se nedan) och ange blockerade ord i arrayen `badWords` i Inspector.
3. Koppla sändknappens OnClick till `ChatController.OnSendClicked`.
4. Placera `ChatEventHandler` på ett GameObject med samma förälder och koppla komponentens fält `logger` till en `UdonChatLog`.
5. Koppla fältet `output` på `UdonChatLog` till loggens `Text`.

## Testning [#test-it]

Chatten är ett världsskript. Ladda upp världen och anslut till den med två klienter. Skriv ett meddelande på den ena och tryck på sändknappen. Meddelandet visas i loggen på båda klienterna tillsammans med avsändarens användarnamn. Testa ett ord från `badWords` och kontrollera att meddelandet aldrig når den andra klienten.

## Källkod [#source]

Porteringen består av [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) och [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
