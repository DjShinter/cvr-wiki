---
title: "06: Сетевой счётчик"
description: Общий счётчик для всех игроков в экземпляре мира. Игрок с наименьшим сетевым идентификатором управляет счётчиком и рассылает обновления типа Reliable, для упаковки и чтения которых используются BufferWriter и BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

В этом варианте счётчика нажатий все игроки в экземпляре мира видят одно и то же значение. Один игрок управляет счётчиком: меняет `count` и рассылает новое значение. Остальные клиенты применяют полученные от него обновления типа `Reliable`. В примере используются `Networking.SendMessage`, `Networking.OnReceiveMessage`, упаковка и чтение данных через `BufferWriter` / `BufferReader` и передача управления через `OnPlayerLeft`.

## Настройка сцены (контекст мира)

Настройте сцену как в примере [«02: Счётчик нажатий»](02-click-counter.md). Вам понадобятся Canvas, одна или две кнопки Button и `TextMeshProUGUI` для вывода значения. Привяжите кнопки к `OnClicked` и `OnResetClicked` и добавьте компонент `NetworkedCounter` вместо `ClickCounter`.

## Код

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

Исходный файл: `examples/06_NetworkedCounter.cs`.

## Как один игрок управляет общим состоянием

В сетевых скриптах особенно трудно отлаживать две ситуации. Если менять состояние могут все, изменения конфликтуют, клиенты видят разные значения или результат зависит от того, какая запись пришла последней. Если любой клиент может разослать обновление, остальные могут принять данные от игрока, который не управляет счётчиком.

Здесь общее состояние меняет только один игрок. На эту роль напрашивается `Networking.GetInstanceOwner()`, но в текущей сборке игры это заглушка, которая не возвращает реального игрока. Поэтому сравнение с `LocalPlayer.PlayerObject` даёт ложный результат на всех клиентах. Каждый клиент сам определяет, кто управляет счётчиком. Метод `GetAuthority` перебирает `Player.GetAllPlayers()` (вас и удалённых игроков) и возвращает игрока с наименьшим сетевым идентификатором. Идентификаторы назначает сервер, и они одинаковы у всех, поэтому клиенты выбирают одного и того же игрока без обмена сообщениями. Порядок списка на клиентах может различаться, поэтому скрипт сравнивает идентификаторы, а не берёт первый элемент.

Этот выбор используется в четырёх местах.

1. Запись разрешена только на одном клиенте. `OnClicked` и `OnResetClicked` завершаются сразу, если проверка `IsAuthority()` не проходит, поэтому нажатие на других клиентах ничего не меняет.
2. Входящие сообщения проверяются. `HandleMessage` отбрасывает сообщения, у которых `sender` не совпадает с результатом `GetAuthority()`.
3. Новые игроки получают текущее значение. В `OnPlayerJoined` управляющий клиент рассылает значение счётчика, чтобы его получил только что подключившийся игрок.
4. При передаче управления счётчик синхронизируется заново. В `OnPlayerLeft` скрипт вызывает `IsAuthority(player)` и передаёт ушедшего игрока как `ignore`, поскольку во время события тот ещё может быть в списке. Клиент, к которому перешло управление, сразу рассылает своё значение, и все клиенты применяют его.

## Сериализация с BufferWriter и BufferReader

Формат данных при передаче:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` берёт массив из общего пула массивов. Объявление `using var` обеспечивает возврат массива после отправки сообщения. `Networking.SendMessage(BufferWriter, ...)` отправляет только уже записанные байты (`writer.Span`). На принимающей стороне `BufferReader` представляет собой `ref struct` и читает данные напрямую из переданного хостом `Span<byte>`, без копирования. Формат упаковки описан на странице [«BufferReader и BufferWriter»](../api/buffer-reader-writer.md).

Байт тега позволяет расширять протокол без поломки существующих обработчиков. Позже можно добавить сообщения `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` и так далее. Неизвестные теги обработчик пропускает.

## Выбор SendType

Нажатия кнопок происходят отдельными событиями. Тип `SendType.Reliable` нужен, чтобы каждый клиент получил все обновления по порядку. Для непрерывного потока, например позиции на каждом кадре, используйте `SendType.Unreliable` или `SendType.UnreliableSequenced`.

## Модель разрешений

Вызовы `Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` и `LocalPlayer.PlayerObject` проходят без проверки доступа. Эти привязки доступны в мирах и предметах. Частота отправки ограничена для каждой виртуальной машины. Лимиты, типы отправки и способы указать получателей приведены на странице [«Сетевой обмен»](../networking.md).

## Как развить пример

Если каждому игроку нужен свой счётчик, храните значения в `Dictionary<short, int>` с ключом из `Player.GetNetworkId()`. Тогда каждый игрок сможет рассылать своё значение сам.

Когда кто-то подключается, скрипт рассылает значение всем. Для одного целого числа это почти ничего не стоит. Если данных больше, отправляйте `MSG_COUNT` только получателю из `new short[] { player.GetNetworkId() }` в `OnPlayerJoined(Player player)`. Мир у нового игрока в этот момент может ещё загружаться. Надёжнее запрашивать значение из `Start` на клиенте нового игрока.

Если кнопки нажимают часто, используйте `Time.time`, чтобы объединять быстрые нажатия в одно обновление и отправлять меньше сообщений. Чтобы интерфейс отзывался сразу, разрешите другим клиентам отправлять запрос «я нажал» игроку, который управляет счётчиком. Его клиент обработает нажатие и разошлёт результат.

События `OnPlayerJoined`, `OnPlayerLeft` и делегат `Networking.OnReceiveMessage` описаны на странице [«События»](../events.md). Подробнее о том, как поручить одному игроку управление состоянием, читайте на странице [«Сетевой обмен»](../networking.md).
