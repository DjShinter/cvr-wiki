---
title: "06: Сетевой счётчик"
description: "Общий счётчик в экземпляре мира: игрок с наименьшим сетевым идентификатором управляет им и отправляет обновления Reliable, упакованные через BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

В этом варианте счётчика нажатий значение общее для всех игроков в экземпляре мира. Один игрок управляет счётчиком: изменяет `count` и отправляет его всем остальным, а каждый другой клиент применяет полученные от этого игрока обновления. Пример показывает работу с `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` и `BufferReader`, а также передачу управления при выходе управляющего игрока. Скрипт предназначен для мира.

## Настройка сцены [#scene-setup]

Настройте сцену по примеру [«02: Счётчик нажатий»](02-click-counter.md) с Canvas в мировых координатах, одним или двумя компонентами Button и `TextMeshProUGUI` для отображения значения, но добавьте компонент `NetworkedCounter` вместо `ClickCounter`. Перетащите надпись в поле `Display` и подключите кнопки к `OnClicked` и `OnResetClicked`.

## Код [#code]

Скрипт предназначен для мира. Он также работает в предмете.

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

Скрипт также можно скачать по ссылке [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Управление общим состоянием [#the-authority-pattern]

В сетевых скриптах часто встречаются две ошибки. Если состояние изменяют все игроки, возникают конфликты и значения на клиентах расходятся. Кроме того, клиенты могут принимать обновления от игроков, у которых нет права менять состояние.

Скрипт избегает обеих ошибок, разрешая изменять состояние только одному игроку. Для выбора управляющего игрока можно было бы использовать `Networking.GetInstanceOwner()`, но в текущей сборке игры этот метод не возвращает реального игрока, поэтому сравнение с `LocalPlayer.PlayerObject` никогда не даёт совпадения ни на одном клиенте. Каждый клиент самостоятельно определяет, кто управляет состоянием. Метод `GetAuthority` перебирает список из `Player.GetAllPlayers()` (удалённые игроки и локальный игрок) и возвращает игрока с наименьшим сетевым идентификатором. Идентификаторы назначает сервер, и они совпадают на всех клиентах, поэтому каждый клиент выбирает одного и того же игрока без обмена сообщениями. Порядок элементов списка у клиентов различается, поэтому скрипт сравнивает идентификаторы, а не берёт первый элемент.

От этого выбора зависят четыре части скрипта.

1. Ограничение локальной записи. Обработчики `OnClicked` и `OnResetClicked` сразу завершаются, если не проходит проверка `IsAuthority()`, поэтому нажатия на остальных клиентах ничего не меняют.
2. Проверка входящих сообщений. `HandleMessage` отбрасывает сообщения, если `sender` не совпадает с результатом `GetAuthority()`. Игра сама заполняет `sender`, поэтому клиент не может выдать себя за другого игрока.
3. Передача значения новым игрокам. `OnPlayerJoined` вызывается на каждом клиенте при входе игрока (в том числе на клиенте самого вошедшего игрока). Клиент управляющего игрока отправляет текущее значение счётчика, чтобы его получил новый участник.
4. Синхронизация при передаче управления. `OnPlayerLeft` вызывает `IsAuthority(player)` с уходящим игроком в параметре `ignore`, поскольку во время обработки события игрок ещё может присутствовать в списке. Клиент, к которому переходит управление, сразу отправляет своё значение, чтобы значения счётчика на всех клиентах совпали.

## Упаковка сообщения [#packing-the-message]

Сообщение состоит из байта тега и значения счётчика:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` записывает значения примитивных типов в буфер байтов, взятый из общего пула. Объявление `using var` возвращает буфер в пул после отправки сообщения. Вызов `Networking.SendMessage(BufferWriter, ...)` отправляет только уже записанные байты. На принимающей стороне `BufferReader` считывает значения в том же порядке из `Span<byte>`, который получил обработчик. При попытке чтения за концом буфера возникает `IndexOutOfRangeException`. Формат описан на странице [«BufferReader и BufferWriter»](../api/buffer-reader-writer.md).

Байт тега позволяет расширять протокол без нарушения работы старого кода. Для новых сообщений можно использовать `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` и другие теги. Обработчик игнорирует неизвестные теги.

## Выбор типа отправки [#choosing-a-send-type]

Нажатия кнопок представляют собой отдельные события, поэтому скрипт передаёт `SendType.Reliable`, чтобы каждый клиент получил все обновления в порядке отправки. Если аргумент опущен, `SendMessage` использует `SendType.Unreliable`. Для непрерывных потоков данных, например передачи позиции на каждом кадре, подходят `Unreliable` или `UnreliableSequenced`.

## Ограничения [#limits]

Все скрипты в мире или в одном экземпляре размещённого предмета используют общий лимит исходящего трафика около 8 КБ в секунду с допустимыми всплесками до 32 КБ. Сообщение размером более 8113 байт отбрасывается без ошибки. Отправитель получает собственное сообщение только при передаче `loopback: true`. Лимиты и правила адресации описаны на странице [«Сетевой обмен»](../networking.md).

## Область применения [#where-it-works]

`Networking` можно использовать в мирах и предметах. В случае предмета каждая копия одного и того же размещённого предмета обменивается сообщениями с остальными копиями. В текущей сборке игры сообщения скрипта аватара от игрока, использующего этот аватар, никогда не доходят до других игроков (см. [«Примеры для аватаров»](avatar/index.md)).

## Проверка [#test-it]

Build & Test загружает мир только на локальном клиенте, поэтому загрузите мир на сервер и войдите в один экземпляр мира с двух клиентов (с другим игроком или второй учётной записью).

1. Нажмите кнопку на обоих клиентах. Число изменяется только на одном из них, который управляет счётчиком, а обе надписи показывают одинаковое значение.
2. Подключите третьего игрока или повторно войдите со второго клиента. Надпись нового участника сразу покажет текущее значение счётчика.
3. Выйдите из мира на клиенте управляющего игрока. Оставшийся клиент получит управление, сохранит значение счётчика, и нажатия на нём начнут работать.

Если надписи показывают разные значения, проверьте журнал игры каждого клиента ([«Журналы игры»](/logs/)) на наличие исключений в `HandleMessage`.

## Варианты доработки [#extending-it]

Для отдельных счётчиков игроков управление общим состоянием не требуется. Используйте `Dictionary<short, int>` с ключами из `Player.GetNetworkId()` и отправляйте от каждого игрока его собственное значение.

При подключении нового игрока скрипт рассылает значение всем. Для одного целого числа затраты невелики. Если состояние занимает больше места, отправляйте от управляющего игрока `MSG_COUNT` только получателю `new short[] { player.GetNetworkId() }` в `OnPlayerJoined(Player player)`. Мир нового участника в этот момент может ещё загружаться, поэтому надёжнее запрашивать значение из `Start` на его клиенте.

При частых нажатиях добавьте проверку интервала через `Time.time`, чтобы на серию быстрых нажатий приходилось меньше сообщений. Чтобы кнопками могли пользоваться все игроки, предусмотрите отправку остальными клиентами запроса о нажатии управляющему игроку, который применит изменение и разошлёт результат.

На странице [«События»](../events.md) описаны `OnPlayerJoined`, `OnPlayerLeft` и делегат `Networking.OnReceiveMessage`, а на странице [«Сетевой обмен»](../networking.md) подробнее разобрано управление общим состоянием.
