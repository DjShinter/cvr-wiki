---
title: Port UdonChat
description: Port głównego kontrolera UdonChat i obsługi zdarzeń do CVR WASM. Bezpośrednie wywołania metod i wiadomości sieciowe zastępują wybór zdarzeń po nazwie w EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Podstawowy mechanizm UdonChat działa tak samo w CVR WASM. Skrypt odczytuje tekst z `InputField`, rozsyła wiadomość czatu i wyświetla ją w logu. Skrypty WASM mogą bezpośrednio wywoływać metody innych skryptów, więc port zastępuje magistralę zdarzeń UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) referencją i wywołaniem metody. CVR ma własną obsługę wpisywania tekstu, więc port pomija klawiaturę osadzoną w świecie wraz z jej 13 skryptami śledzącymi klawisze.

## Co udało się przenieść

| Skrypt z UdonChat | Stan w porcie |
| --- | --- |
| `ChatController` | Przeniesiony jako `ChatController.cs` |
| `ChatEventHandler` | Przeniesiony jako `ChatEventHandler.cs`, wywoływany bezpośrednio z pominięciem magistrali zdarzeń |
| `UdonLogger` i `LoggerButtons` | Przeniesione jako `UdonChatLog.cs` z prostszym buforem cyklicznym |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Magistralę zastępują bezpośrednie wywołania |
| `InWorldKeyboardManager` i 12 skryptów klawiatury | Pominięte. Użyj klawiatury wbudowanej w grę |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Pominięte, obsługują interfejs klawiatury z oryginału |

## Jak działa port

### Bezpośrednie wywołania zamiast wyboru zdarzenia po nazwie w EventReceiver

UdonSharp nie udostępnia ogólnego mechanizmu wskaźników na funkcje ani delegatów do wywołań między komponentami skryptu. UdonChat wybiera więc zdarzenie na podstawie jego nazwy.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

W WASM wystarczy mieć referencję do komponentu i wywołać jego metodę.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Komunikacja sieciowa

Skrypt rozsyła wiadomość przez jawne wywołanie `Networking.SendMessage` z `loopback: true`. Dzięki temu nadawca też ją odbiera i wyświetla w logu. Wiadomość ma format `[byte tag, string text]`. `BufferWriter.Write(string)` dopisuje flagę wartości null i prefiks z długością, które `BufferReader.Read(out string)` odczytuje po drugiej stronie. Nazwa autora pochodzi z argumentu `sender` funkcji obsługującej odbiór. Ponieważ nie pochodzi z danych wiadomości, nadawca nie może podpisać jej cudzą nazwą. Odbiorcy dodatkowo skracają tekst do `maxMessageLength`.

### Filtr niedozwolonych słów

Filtr przywraca litery często zastępowane cyframi w leetspeaku (`1→i`, `3→e` itd.), sprowadza tekst do małych liter i szuka każdego niedozwolonego słowa przez `IndexOf(..., OrdinalIgnoreCase)`. Wszystko odbywa się lokalnie u nadawcy przed rozesłaniem wiadomości.

## Konfiguracja

1. Utwórz Canvas z polem `InputField` w układzie współrzędnych świata do wpisywania wiadomości, komponentem `Text` na log i przyciskiem `Button` do wysyłania.
2. Dodaj `ChatController` obok `InputField`. Podepnij `input` do `InputField`, `receiver` do `ChatEventHandler` (patrz niżej), a tablicę `badWords` uzupełnij w panelu Inspector.
3. Podepnij zdarzenie OnClick przycisku wysyłania do `ChatController.OnSendClicked`.
4. Dodaj `ChatEventHandler` do sąsiedniego obiektu GameObject pod tym samym obiektem nadrzędnym i podepnij jego pole `logger` do `UdonChatLog`.
5. W komponencie `UdonChatLog` podepnij pole `output` do komponentu `Text`, który wyświetla log.

## Kod źródłowy

Port składa się z plików [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) i [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
