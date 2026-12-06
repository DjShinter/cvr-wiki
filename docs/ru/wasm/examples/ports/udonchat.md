---
title: Порт UdonChat
description: В порте основного контроллера и обработчика событий UdonChat на CVR WASM прямые вызовы методов и явная отправка сетевых сообщений заменяют диспетчеризацию по именам событий в EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Основная логика UdonChat переносится на CVR WASM напрямую. Скрипт по-прежнему считывает текст из `InputField`, рассылает сообщение чата и выводит его в журнал. Скрипты WASM могут вызывать методы друг друга напрямую, поэтому шину событий UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) в порте заменяет вызов метода по ссылке на компонент. Клавиатуру внутри мира не переносили, поскольку в CVR есть встроенный ввод текста и 13 скриптов для отслеживания нажатий здесь не нужны.

## Возможности порта [#what-ports-and-what-doesnt]

| Скрипт UdonChat | Что с ним сделали |
| --- | --- |
| `ChatController` | Перенесли (`ChatController.cs`) |
| `ChatEventHandler` | Перенесли (`ChatEventHandler.cs`), вызывается напрямую без шины событий |
| `UdonLogger` + `LoggerButtons` | Перенесли в `UdonChatLog.cs` с более простым кольцевым буфером |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Убрали. Вместо шины используются прямые вызовы |
| `InWorldKeyboardManager` + 12 скриптов клавиатуры | Не переносили. Используйте встроенную клавиатуру |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Не переносили. Эти скрипты обслуживают интерфейс клавиатуры |

## Устройство порта [#port-strategy]

### Переход с EventReceiver на прямые вызовы [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp не предоставляет универсального механизма указателей на функции или делегатов для вызовов между компонентами, поэтому UdonChat выбирает обработчик по имени, переданному строкой.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

В WASM метод можно вызвать напрямую по сохранённой ссылке на компонент.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Сетевой обмен [#networking]

Для рассылки скрипт явно вызывает `Networking.SendMessage` с параметром `loopback: true`, чтобы клиент отправителя тоже получил сообщение и вывел его в журнал. При записи сообщения `[byte tag, string text]` метод `BufferWriter.Write(string)` добавляет признак нулевой ссылки и префикс длины строки, а `BufferReader.Read(out string)` считывает их. Принимающий клиент берёт имя автора из аргумента `sender` обработчика приёма и тем самым исключает подмену имени через блок данных. При приёме сообщения длина текста также ограничивается значением `maxMessageLength`.

### Фильтр запрещённых слов [#bad-word-filter]

В порте сохранён фильтр запрещённых слов. Перед рассылкой он на клиенте отправителя восстанавливает буквы в распространённых подстановках (`1→i`, `3→e` и так далее), переводит текст в нижний регистр и ищет в нём каждое запрещённое слово с помощью `IndexOf(..., OrdinalIgnoreCase)`.

## Настройка [#wiring]

1. Создайте Canvas в мировых координатах с полем ввода `InputField`, текстовым компонентом `Text` для журнала и кнопкой отправки `Button`.
2. Добавьте `ChatController` рядом с `InputField` и назначьте в поле `input` компонент `InputField`, а в поле `receiver` компонент `ChatEventHandler` из шага 4. Заполните массив `badWords` в окне Inspector.
3. Настройте событие OnClick кнопки отправки на вызов `ChatController.OnSendClicked`.
4. Поместите `ChatEventHandler` на соседний игровой объект с тем же родителем и назначьте в поле `logger` компонент `UdonChatLog`.
5. Укажите у компонента `UdonChatLog` в поле `output` тот `Text`, в котором должен отображаться журнал.

## Исходный код [#source]

Код порта приведён в файлах [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) и [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
