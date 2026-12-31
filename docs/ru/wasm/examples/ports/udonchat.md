---
title: Порт UdonChat
description: "Порт контроллера и обработчика событий UdonChat на ChilloutVR WASM с прямыми вызовами методов и явным сетевым обменом вместо диспетчеризации по строкам."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

Основная механика UdonChat переносится на CVR WASM без затруднений: скрипт читает текст из `InputField`, рассылает сообщение чата и выводит его в журнал. Поскольку скрипты WASM могут напрямую вызывать методы друг друга, шину событий UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) в порте заменяют ссылка на компонент и вызов метода. Клавиатуру внутри мира не переносили, поскольку в CVR уже есть встроенный ввод текста и 13 скриптов отслеживания клавиш здесь не нужны.

## Возможности порта [#what-ports-and-what-doesnt]

| Скрипт UdonChat | Состояние переноса |
| --- | --- |
| `ChatController` | Перенесён (`ChatController.cs`) |
| `ChatEventHandler` | Перенесён (`ChatEventHandler.cs`), вызывается напрямую без шины событий |
| `UdonLogger` + `LoggerButtons` | Перенесены в `UdonChatLog.cs` с более простым кольцевым буфером |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Удалены, шину заменяют прямые вызовы |
| `InWorldKeyboardManager` + 12 скриптов клавиатуры | Не перенесены, используйте встроенную клавиатуру |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Не перенесены, служат для работы интерфейса клавиатуры |

## Устройство порта [#port-strategy]

### Переход с EventReceiver на прямые вызовы [#from-eventreceiver-string-dispatch-to-direct-calls]

В UdonSharp нет универсального механизма указателей на функции или делегатов для вызовов между компонентами, поэтому UdonChat выбирает обработчик по имени, переданному в строке.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

В WASM достаточно сохранить ссылку на компонент и вызвать его метод.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Сетевой обмен [#networking]

Для рассылки скрипт явно вызывает `Networking.SendMessage` с параметром `loopback: true`, чтобы отправитель также получил своё сообщение и вывел его в журнал. Сообщение содержит `[byte tag, string text]`. Метод `BufferWriter.Write(string)` дописывает признак нулевой ссылки и префикс длины строки, а `BufferReader.Read(out string)` считывает их обратно. Имя автора берётся из аргумента `sender` обработчика приёма, поэтому подменить имя в блоке данных и написать от чужого имени нельзя. Принимающие клиенты также ограничивают длину текста значением `maxMessageLength`.

### Фильтр запрещённых слов [#bad-word-filter]

Фильтр сохранён. Он заменяет распространённые подстановки в стиле leet (`1→i`, `3→e` и т. д.) обычными буквами, приводит текст к нижнему регистру и проверяет каждое запрещённое слово с помощью `IndexOf(..., OrdinalIgnoreCase)`. Все операции выполняются локально на клиенте отправителя до рассылки.

## Настройка [#wiring]

1. Создайте Canvas в мировых координатах с `InputField` для ввода, `Text` для журнала и `Button` для отправки.
2. Добавьте `ChatController` рядом с `InputField`. Назначьте в `input` компонент `InputField`, а в `receiver` компонент `ChatEventHandler` (см. ниже). Задайте массив `badWords` в окне Inspector.
3. Назначьте в OnClick кнопки отправки вызов `ChatController.OnSendClicked`.
4. Добавьте `ChatEventHandler` на соседний игровой объект с тем же родителем и назначьте в поле `logger` компонент `UdonChatLog`.
5. У компонента `UdonChatLog` назначьте в поле `output` компонент журнала `Text`.

## Проверка [#test-it]

Чат представляет собой скрипт мира. Загрузите мир и войдите в него с двух клиентов. Введите сообщение на одном из них и нажмите кнопку отправки. Сообщение появится в журнале обоих клиентов с именем пользователя отправителя. Попробуйте отправить слово из `badWords` и убедитесь, что оно не попадёт на другой клиент.

## Исходный код [#source]

Файлы порта: [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) и [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
