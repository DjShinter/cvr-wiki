---
title: "06: Сетевой счётчик"
description: Счётчик нажатий для всех игроков в экземпляре мира. Игрок с наименьшим сетевым идентификатором меняет значение и рассылает обновления типа Reliable. Данные упаковывает BufferWriter, а читает BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Этот вариант счётчика нажатий синхронизирует значение для всех игроков в экземпляре мира. Только один игрок может менять `count`, и его клиент рассылает обновления типа `Reliable`, которые применяют остальные клиенты. Пример показывает, как отправлять и принимать сообщения через `Networking.SendMessage` и `Networking.OnReceiveMessage`, упаковывать и читать данные через `BufferWriter` / `BufferReader` и передавать управление при событии `OnPlayerLeft`.

## Настройка сцены мира [#scene-setup-world-context]

Настройте сцену по примеру [«02: Счётчик нажатий»](02-click-counter.md) с Canvas, одной или двумя кнопками Button и компонентом `TextMeshProUGUI` для отображения значения. Подключите кнопки к обработчикам `OnClicked` и `OnResetClicked`, затем добавьте компонент `NetworkedCounter` вместо `ClickCounter`.

## Код [#code]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

Код приведён в файле `examples/06_NetworkedCounter.cs`.

## Управление общим состоянием [#the-authority-pattern]

Две особенно сложные ошибки в сетевых скриптах связаны с правом менять общее состояние. Когда запись доступна всем, изменения могут конфликтовать, состояние на клиентах расходится, а при одновременной записи итог может зависеть от того, чьё обновление пришло последним. Кроме того, клиенты могут принять посторонние сообщения от игрока, у которого нет права менять состояние.

Чтобы избежать обеих ошибок, скрипт разрешает менять общее состояние только одному игроку. Для этой роли подошёл бы владелец экземпляра мира, но в текущей сборке `Networking.GetInstanceOwner()` служит заглушкой и не возвращает реального игрока, поэтому сравнение с `LocalPlayer.PlayerObject` не даёт совпадения ни на одном клиенте. Каждый клиент определяет управляющего игрока самостоятельно. Метод `GetAuthority` перебирает список из `Player.GetAllPlayers()`, в который входят локальный и удалённые игроки, и возвращает игрока с наименьшим сетевым идентификатором. Идентификаторы назначает сервер, и на всех клиентах они совпадают, поэтому клиенты выбирают одного и того же игрока без обмена сообщениями. Порядок элементов в списке может различаться, поэтому скрипт ищет наименьший идентификатор во всём списке.

Скрипт использует этот выбор в четырёх случаях.

1. Обработчики `OnClicked` и `OnResetClicked` сразу завершаются, если не проходит проверка `IsAuthority()`, поэтому нажатия на остальных клиентах не меняют счётчик.
2. При получении сообщения `HandleMessage` сверяет `sender` с результатом `GetAuthority()` и отбрасывает сообщение, если отправитель не управляет счётчиком.
3. Когда в экземпляр мира входит новый игрок, клиент, который управляет счётчиком, рассылает из `OnPlayerJoined` текущее значение, чтобы его получил и новый клиент.
4. При выходе игрока скрипт в `OnPlayerLeft` вызывает `IsAuthority(player)` с уходящим игроком в параметре `ignore`, поскольку к моменту обработки события тот ещё может оставаться в списке. Клиент, к которому переходит управление, сразу рассылает своё значение, чтобы счётчик снова совпадал у всех.

## Сериализация с BufferWriter и BufferReader [#serialization-with-bufferwriter-and-bufferreader]

При отправке сообщение имеет следующий формат.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` берёт буфер из общего пула массивов, а объявление `using var` позволяет вернуть массив в пул после отправки сообщения. Вызов `Networking.SendMessage(BufferWriter, ...)` отправляет только записанную часть буфера (`writer.Span`). На принимающей стороне `BufferReader` объявлен как `ref struct` и читает данные без копирования прямо из переданного хостом `Span<byte>`. Формат упаковки данных описан на странице [«BufferReader и BufferWriter»](../api/buffer-reader-writer.md).

Один байт отведён под тег, по которому обработчик определяет вид сообщения. Протокол можно расширять, добавляя теги `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` и другие. Существующий обработчик продолжит работать, поскольку пропускает сообщения с неизвестными тегами.

## Тип отправки SendType [#sendtype-choice]

Каждое нажатие кнопки представляет собой отдельное событие, поэтому здесь выбран тип `SendType.Reliable`, с которым все клиенты получают каждое обновление в порядке отправки. Для непрерывного потока данных, например координат, отправляемых на каждом кадре, используйте `SendType.Unreliable` или `SendType.UnreliableSequenced`.

## Модель разрешений [#permission-model]

Скрипты миров и предметов могут пользоваться привязками `Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` и `LocalPlayer.PlayerObject` без проверки доступа. Ограничение частоты отправки применяется к каждой виртуальной машине отдельно. Лимиты, типы отправки и способы адресации описаны на странице [«Сетевой обмен»](../networking.md).

## Варианты развития примера [#extending-it]

Для отдельных счётчиков управление общим состоянием не нужно. Храните значения в `Dictionary<short, int>`, используя результат `Player.GetNetworkId()` как ключ, и рассылайте с каждого клиента только значение счётчика его игрока.

При подключении нового игрока скрипт рассылает значение всем клиентам. Для одного целого числа затраты на такую рассылку невелики. Если состояние занимает больше места, укажите для `MSG_COUNT` список получателей `new short[] { player.GetNetworkId() }` в обработчике `OnPlayerJoined(Player player)`, чтобы сообщение получил только новый игрок. Поскольку к этому моменту мир у него может ещё загружаться, надёжнее запрашивать значение из `Start` на его клиенте.

Если игроки часто нажимают кнопки, добавьте проверку интервала через `Time.time`, чтобы объединять близкие по времени нажатия и реже отправлять сообщения. Чтобы интерфейс мог сразу отреагировать на нажатие, предусмотрите запрос от остальных клиентов. Клиент, который управляет счётчиком, применит запрошенное изменение и разошлёт результат.

Справочник [«События»](../events.md) описывает `OnPlayerJoined`, `OnPlayerLeft` и делегат `Networking.OnReceiveMessage`. Схема, в которой общим состоянием управляет один игрок, подробнее разобрана на странице [«Сетевой обмен»](../networking.md).
