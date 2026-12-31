---
title: Port UdonChat
description: Port głównego kontrolera UdonChat i obsługi zdarzeń do CVR WASM, z bezpośrednimi wywołaniami metod i jawną komunikacją sieciową w miejsce EventReceiver wybierającego zdarzenia według nazwy.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "55636cfb8507"
---

Podstawowa mechanika UdonChat, czyli odczyt pola `InputField`, rozsyłanie wiadomości na czacie i wyświetlanie ich w logu, działa bezpośrednio w CVR WASM. Skrypty WASM mogą wywoływać nawzajem swoje metody, więc port zastępuje magistralę UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) referencją i wywołaniem metody. Port pomija klawiaturę osadzoną w świecie, ponieważ CVR ma wbudowaną obsługę wprowadzania tekstu, a przeniesienie 13 skryptów śledzących naciśnięcia klawiszy niczego by nie wniosło.

## Zakres portu [#what-ports-and-what-doesnt]

| Skrypt z UdonChat | Status przeniesienia |
| --- | --- |
| `ChatController` | Przeniesiony (`ChatController.cs`) |
| `ChatEventHandler` | Przeniesiony (`ChatEventHandler.cs`), wywoływany bezpośrednio, bez magistrali zdarzeń |
| `UdonLogger` + `LoggerButtons` | Przeniesione jako `UdonChatLog.cs`, prostszy bufor cykliczny |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Usunięte, ponieważ wywołania bezpośrednie zastępują magistralę |
| `InWorldKeyboardManager` + 12 skryptów klawiatury | Pominięte. Użyj wbudowanej klawiatury |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Pominięte. Obsługują interfejs charakterystyczny dla tej klawiatury |

## Sposób działania portu [#port-strategy]

### Zastąpienie wyboru zdarzeń według nazwy w EventReceiver bezpośrednimi wywołaniami [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp nie udostępnia ogólnego mechanizmu wywołań między komponentami skryptu za pomocą wskaźników na funkcje ani delegatów, więc UdonChat wybiera zdarzenia na podstawie nazw zapisanych jako ciągi znaków.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

W WASM wystarczy przechować referencję i wywołać metodę.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Komunikacja sieciowa [#networking]

Skrypt rozsyła wiadomość przez jawne wywołanie `Networking.SendMessage` z opcją `loopback: true`, dzięki czemu nadawca również odbiera własną wiadomość i wyświetla ją w logu. Wiadomość ma format `[byte tag, string text]`. Metoda `BufferWriter.Write(string)` dołącza flagę wartości null oraz prefiks z długością, które odczytuje `BufferReader.Read(out string)`. Nazwę autora określa argument `sender` funkcji obsługi odebranej wiadomości, bez korzystania z danych wiadomości, dzięki czemu nikt nie może pisać pod cudzą nazwą. Odbiorcy dodatkowo skracają tekst do `maxMessageLength`.

### Filtr niedozwolonych słów [#bad-word-filter]

Port zachowuje filtr słów. Filtr odwraca typowe zamiany liter na cyfry w leetspeaku (`1→i`, `3→e` itd.), zamienia tekst na małe litery i sprawdza każde niedozwolone słowo za pomocą `IndexOf(..., OrdinalIgnoreCase)`. Wszystko odbywa się lokalnie u nadawcy przed rozesłaniem wiadomości.

## Konfiguracja sceny [#wiring]

1. Utwórz obszar interfejsu Canvas z polem `InputField` w układzie współrzędnych świata do wpisywania wiadomości, komponentem `Text` wyświetlającym log i przyciskiem wysyłania `Button`.
2. Dodaj komponent `ChatController` obok `InputField`. Przypisz do `input` komponent `InputField`, do `receiver` komponent `ChatEventHandler` (zobacz niżej), a `badWords` skonfiguruj jako tablicę w panelu Inspector.
3. Skieruj zdarzenie OnClick przycisku wysyłania na `ChatController.OnSendClicked`.
4. Umieść `ChatEventHandler` na obiekcie GameObject o tym samym rodzicu i przypisz do pola `logger` komponent `UdonChatLog`.
5. W komponencie `UdonChatLog` przypisz do pola `output` komponent `Text` wyświetlający log.

## Testowanie [#test-it]

Czat jest skryptem świata. Prześlij świat i dołącz do niego z dwóch klientów. Wpisz wiadomość na jednym z nich i naciśnij przycisk wysyłania. Wiadomość pojawi się w logu na obu klientach wraz z nazwą użytkownika nadawcy. Wpisz słowo z `badWords` i sprawdź, czy nie dociera do drugiego klienta.

## Kod źródłowy [#source]

Port znajduje się w plikach [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) i [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
