---
title: Порт UdonChat
description: Порт основного контроллера и обработчика событий UdonChat на CVR WASM. Вместо диспетчера EventReceiver со строковыми именами он использует прямые вызовы методов и явную отправку сетевых сообщений.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Основная механика UdonChat переносится на CVR WASM напрямую. Скрипт считывает текст из `InputField`, рассылает сообщение чата и выводит его в журнале. Скрипты WASM могут напрямую вызывать методы друг друга, поэтому вместо шины событий UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) в порте достаточно ссылки и вызова метода. Для ввода используется встроенная клавиатура CVR, так что 13 скриптов, которые отслеживали нажатия клавиш в мире, переносить не пришлось.

## Что удалось перенести

| Скрипт UdonChat | Что с ним сделали |
| --- | --- |
| `ChatController` | Перенесли (`ChatController.cs`) |
| `ChatEventHandler` | Перенесли (`ChatEventHandler.cs`), вызывается напрямую без шины событий |
| `UdonLogger` + `LoggerButtons` | Перенесли в `UdonChatLog.cs` с более простым кольцевым буфером |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Убрали. Вместо шины используются прямые вызовы |
| `InWorldKeyboardManager` + 12 скриптов клавиатуры | Не переносили. Используйте встроенную клавиатуру |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Не переносили. Эти скрипты обслуживают интерфейс клавиатуры |

## Как устроен порт

### Прямые вызовы вместо строковых имён в EventReceiver

В UdonSharp нет общего механизма указателей на функции или делегатов для вызовов между компонентами, поэтому UdonChat выбирает обработчик по строковому имени.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

В WASM достаточно хранить ссылку на компонент и вызывать его метод.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Сетевой обмен

Скрипт явно рассылает сообщение вызовом `Networking.SendMessage` с параметром `loopback: true`. Так отправитель тоже получает своё сообщение и выводит его в журнале. Формат сообщения задан как `[byte tag, string text]`. Метод `BufferWriter.Write(string)` добавляет флаг нулевой ссылки и префикс длины, а `BufferReader.Read(out string)` считывает их. Имя автора берётся из аргумента `sender` обработчика приёма. Это не даёт отправить сообщение от чужого имени через блок данных. Получатели также обрезают текст до `maxMessageLength`.

### Фильтр запрещённых слов

Фильтр сохранили. Он заменяет цифры на буквы в распространённых подстановках (`1→i`, `3→e` и так далее), переводит текст в нижний регистр и ищет каждое запрещённое слово через `IndexOf(..., OrdinalIgnoreCase)`. Все проверки проходят на клиенте отправителя до рассылки.

## Настройка

1. Создайте Canvas в мировых координатах. Добавьте `InputField` для ввода, `Text` для журнала и `Button` для отправки.
2. Добавьте `ChatController` рядом с `InputField`. В поле `input` укажите `InputField`, а в поле `receiver` укажите `ChatEventHandler` (см. ниже). Заполните массив `badWords` в Inspector.
3. В событии OnClick кнопки отправки укажите `ChatController.OnSendClicked`.
4. Добавьте `ChatEventHandler` на соседний GameObject с тем же родителем и укажите в поле `logger` компонент `UdonChatLog`.
5. У компонента `UdonChatLog` в поле `output` укажите `Text`, который выводит журнал.

## Исходный код

Порт состоит из файлов [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) и [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
