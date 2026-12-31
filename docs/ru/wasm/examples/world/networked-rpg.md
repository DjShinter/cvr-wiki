---
title: Сетевая RPG
description: Многопользовательская RPG для миров, в которой игрок с наименьшим сетевым идентификатором управляет группой, а участники получают опыт, повышают уровень и видят характеристики друг друга благодаря синхронизации снимка состояния.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "597ec4b47e64"
---

В этой многопользовательской версии [RPG](rpg.md) до 64 игроков в мире могут объединиться в общую группу. Один управляющий игрок хранит актуальное состояние (`List<PartyMember>`) и обрабатывает все действия. Остальные игроки отправляют запросы `MSG_ATTACK`, `MSG_REST` или `MSG_JOIN_REQUEST`, а управляющий игрок проверяет их, применяет изменения и рассылает полный снимок состояния. Управление получает игрок с наименьшим сетевым идентификатором, которого каждый клиент самостоятельно определяет по `Player.GetAllPlayers()`. Состояние находится только в памяти и сохраняется, пока в экземпляре мира есть хотя бы один участник с последним снимком. Когда выходят все игроки, состояние теряется. Для более длительного хранения данных добавьте сохранение через `FileStorage`. Скрипт использует `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` и `Networking` и рассчитан на работу в мире.

## Настройка сцены [#scene-setup]

Добавьте две надписи TMP: `partyLabel` со списком характеристик всех участников и `statusLabel` с результатами действий. Добавьте две кнопки Attack и Rest и привяжите к ним методы с атрибутом `[ExternallyVisible]`, `OnAttackClicked` и `OnRestClicked` соответственно. Поместите компонент `NetworkedRpg` на игровой объект в мире и перетащите обе надписи в его поля.

## Управление общим состоянием [#authority-model]

Естественным выбором управляющего игрока был бы владелец экземпляра мира. Однако в текущей сборке игры `Networking.GetInstanceOwner()` служит заглушкой и не возвращает реального игрока, поэтому условие `GetInstanceOwner() == LocalPlayer.PlayerObject` не выполняется ни на одном клиенте. Скрипт самостоятельно выбирает управляющего игрока. Метод `GetAuthority()` возвращает игрока с наименьшим сетевым идентификатором из `Player.GetAllPlayers()`. Идентификаторы назначает сервер, и все клиенты видят одни и те же значения, поэтому выбор у них совпадает. Не полагайтесь на порядок элементов в `GetAllPlayers()`, поскольку он различается на разных клиентах.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## Протокол сообщений [#message-protocol]

| Тег | Имя | Отправитель → получатель | Блок данных |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | любой игрок → управляющий игрок | (пусто) |
| 2 | `MSG_STATE` | управляющий игрок → все | число участников типа `int` + 18 байт на участника |
| 3 | `MSG_ATTACK` | любой игрок → управляющий игрок | (пусто) |
| 4 | `MSG_REST` | любой игрок → управляющий игрок | (пусто) |

На каждого участника приходится 18 байт.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Снимок состояния группы из четырёх игроков занимает 77 байт: 1 байт на тег, 4 на число участников и 4 × 18 на данные участников. Для `BufferWriter` задаётся ровно такая начальная ёмкость (`5 + party.Count * 18`), при необходимости буфер расширяется.

## Особенности реализации [#design-notes]

Храните состояние группы в компактных структурах (`PartyMember`), включив только те поля, которые нужно синхронизировать. Ссылки на объекты, например `Player` или `Transform`, имеют смысл лишь на клиенте, который их хранит, поэтому их не следует включать в синхронизируемое состояние. Передавайте `netId` и при необходимости находите игрока в локальном списке из `Player.GetAllPlayers()`. Для идентификации используйте `GetNetworkId()` (в пределах сеанса) или `GetUserId()` (постоянный идентификатор, требуется `AccessUserIdentity`). Метод `GetUsername()` для этой цели не подходит, поскольку имена пользователей меняются.

При смене управляющего игрока состояние группы сохраняется. Когда игрок выходит, обработчик `OnPlayerLeft` вызывает `IsAuthority(player)`, исключая уходящего игрока из проверки, поскольку во время обработки события тот ещё может оставаться в списке. Если ушёл управляющий игрок, условие теперь выполняется у игрока с наименьшим из оставшихся сетевых идентификаторов. У него уже есть последний полученный снимок. Он добавляет себя в группу, если его там ещё нет, удаляет вышедшего участника и снова рассылает состояние. Снимки могут заменять друг друга. Если запрос `MSG_JOIN_REQUEST` нового игрока отправлен, пока сообщение `MSG_STATE` ещё в пути, новый игрок получит два снимка почти подряд, и второй заменит первый.

Принимайте `MSG_STATE` только от текущего управляющего игрока. Проверяйте `sender == GetAuthority()` перед любыми изменениями состояния, а при получении данных проверяйте границы массивов. Злоумышленник может указать `count = 2147483647`, поэтому до выделения памяти ограничьте число участников разумным значением (в примере 64).

Рассылайте состояние исключительно при его изменении, например при успешной атаке, входе или выходе участника либо передаче управления. Рассылка в каждом кадре не нужна. При таком размере группы полный снимок достаточно мал и проще в реализации, чем передача отдельных изменений каждой характеристики. Передача только изменений начинает окупаться при сотнях участников или при синхронизации подробных данных о положении объектов.

Прежде чем сохранять `party` в `FileStorage`, продумайте, как хранение данных будет сочетаться с передачей состояния при выходе управляющего игрока. Добавляйте сохранение только в том случае, если оно требуется по замыслу игры, и учитывайте этот вопрос при проектировании.

## Проверка в игре [#test-it]

Загрузите мир и войдите в один экземпляр с двух или более клиентов (с другими игроками или дополнительными учётными записями). Build & Test загружает мир только на локальном клиенте.

1. Убедитесь, что в списке группы на каждом клиенте отображаются все участники по сетевым идентификаторам.
2. Нажмите Attack на клиенте игрока, который не управляет группой. После обработки атаки управляющим игроком опыт этого участника увеличится на всех клиентах.
3. Подключите нового игрока. Он появится в группе на первом уровне.
4. Выйдите из мира с клиента управляющего игрока. Игрок с наименьшим из оставшихся сетевых идентификаторов примет управление, сохранит группу и исключит ушедшего участника.

## Валидатор [#validator]

Вставьте `NetworkedRpg.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Скрипт определяет обработчики игровых событий `OnPlayerJoined` и `OnPlayerLeft`.

Структура `PartyMember` содержит поля примитивных типов и помечена атрибутом `[Serializable]`, поэтому список `List<PartyMember>` можно пометить атрибутом `[WasmSerialized]`. Как и любой собственный сериализуемый тип, структура объявлена с модификатором `partial`, чтобы CCK мог сгенерировать код для её сохранения.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Сохранение группы между сеансами | Управляющий игрок записывает `party` в `FileStorage` при каждой рассылке, а следующий управляющий игрок при передаче управления загружает её через `Load()`. Определите, будет ли состояние привязано к миру или к конкретным пользователям. |
| Враждебные NPC | Выполняйте их логику на клиенте управляющего игрока. Включите NPC в `party`, обозначив их битом знака в `netId`. Действия клиентов не должны быть направлены на NPC. |
| Инвентарь и добыча | Храните предметы каждого участника в отдельном массиве (наличие поля массива нарушило бы простую структуру `PartyMember`). Когда выпадает добыча, передавайте только изменения. |
| Чат группы | Добавьте тег `MSG_CHAT` со строкой, записанной через `BufferWriter.Write(string)`. Управляющий игрок пересылает сообщение остальным, что позволяет отсеивать спам. |

## Полный исходный код [#full-source]

Файл также можно скачать по ссылке [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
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

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## См. также [#related]

На странице [Сетевой обмен](../../networking.md) описаны SendType, адресация и ограничения размера сообщений, а в разделе [События игроков](../../events.md#player-events) перечислены `OnPlayerJoined` и `OnPlayerLeft`, которые используются при передаче управления. Более простая машина состояний с одним управляющим игроком приведена в примере [Пошаговая игра](turn-based.md).
