---
title: Port UdonChat
description: Port głównego kontrolera i komponentu obsługi zdarzeń UdonChat do CVR WASM, w którym bezpośrednie wywołania metod i jawna komunikacja sieciowa zastępują mechanizm EventReceiver dobierający zdarzenia według nazw.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Podstawowa mechanika UdonChat, czyli odczyt tekstu z pola `InputField`, rozesłanie wiadomości na czacie i dopisanie jej do logu, działa tak samo w CVR WASM. Ponieważ skrypty WASM mogą wywoływać nawzajem swoje metody, w porcie wystarczą referencja do komponentu i bezpośrednie wywołanie metody, aby zastąpić magistralę zdarzeń UdonStringEvent (`EventReceiver.SendEvent(name, payload)`). CVR ma wbudowaną obsługę wprowadzania tekstu, więc port nie potrzebuje ani klawiatury osadzonej w świecie, ani jej 13 skryptów śledzących naciśnięcia klawiszy.

## Zakres portu [#what-ports-and-what-doesnt]

| Skrypt z UdonChat | Status przeniesienia |
| --- | --- |
| `ChatController` | Przeniesiony do pliku `ChatController.cs` |
| `ChatEventHandler` | Przeniesiony do pliku `ChatEventHandler.cs`. Port wywołuje go bezpośrednio, bez magistrali zdarzeń |
| `UdonLogger` i `LoggerButtons` | Zastąpione prostszym buforem cyklicznym w pliku `UdonChatLog.cs` |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Usunięte, ponieważ bezpośrednie wywołania zastępują magistralę zdarzeń |
| `InWorldKeyboardManager` i 12 skryptów klawiatury | Pominięte. Użyj wbudowanej klawiatury gry |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Pominięte, ponieważ służą wyłącznie do obsługi interfejsu tej klawiatury |

## Sposób działania portu [#port-strategy]

### Bezpośrednie wywołania metod zamiast wyboru zdarzeń według nazwy w EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp nie udostępnia uniwersalnego mechanizmu wywołań między komponentami skryptu za pomocą wskaźników na funkcje lub delegatów, więc UdonChat przekazuje zdarzenia na podstawie nazw zapisanych jako ciągi znaków.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

W WASM wystarczy przechować referencję do komponentu, aby wywołać metodę bezpośrednio.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Komunikacja sieciowa [#networking]

Skrypt rozsyła wiadomość przez jawne wywołanie `Networking.SendMessage` z `loopback: true`, dzięki czemu klient nadawcy również ją odbiera i dopisuje do logu. Wiadomość ma format `[byte tag, string text]`, a metoda `BufferWriter.Write(string)` dołącza flagę informującą o wartości null i prefiks z długością, które po stronie odbiorcy odczytuje `BufferReader.Read(out string)`. Nazwa autora pochodzi z argumentu `sender` funkcji obsługi zdarzenia, więc w danych wiadomości nie da się podać cudzej nazwy. Klienci odbiorców dodatkowo ograniczają długość tekstu do `maxMessageLength`.

### Filtr niedozwolonych słów [#bad-word-filter]

Port zachowuje filtr słów, który działa lokalnie na kliencie nadawcy, zanim wiadomość zostanie rozesłana. Filtr odwraca typowe zamiany liter na cyfry w leetspeaku (`1→i`, `3→e` itd.), zamienia tekst na małe litery i za pomocą `IndexOf(..., OrdinalIgnoreCase)` sprawdza, czy występuje w nim któreś z niedozwolonych słów.

## Konfiguracja sceny [#wiring]

1. Utwórz obszar interfejsu z komponentem Canvas i umieść w nim pole `InputField` do wpisywania wiadomości w układzie współrzędnych świata, komponent `Text` do wyświetlania logu oraz przycisk `Button` do wysyłania wiadomości.
2. Dodaj komponent `ChatController` obok pola `InputField`. W polu `input` przypisz `InputField`, w polu `receiver` przypisz `ChatEventHandler` z kroku 4, a tablicę `badWords` uzupełnij w panelu Inspector.
3. Ustaw zdarzenie OnClick przycisku wysyłania tak, aby wywoływało `ChatController.OnSendClicked`.
4. Umieść `ChatEventHandler` na obiekcie GameObject mającym tego samego rodzica, a w polu `logger` przypisz komponent `UdonChatLog`.
5. W komponencie `UdonChatLog` przypisz do pola `output` komponent `Text` wyświetlający log.

## Kod źródłowy [#source]

Kod portu znajduje się w plikach [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) i [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
