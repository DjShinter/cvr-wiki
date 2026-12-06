---
title: Сетевая RPG
description: В этой многопользовательской RPG для миров группой управляет игрок с наименьшим сетевым идентификатором. Участники получают опыт, повышают уровень и видят характеристики друг друга по снимкам состояния, которые рассылает скрипт.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

В многопользовательской версии [одиночной RPG](rpg.md) в одном мире могут объединиться в группу до 64 игроков. Один игрок хранит актуальное состояние группы (`List<PartyMember>`) и обрабатывает все действия. Остальные отправляют ему запросы `MSG_ATTACK`, `MSG_REST` или `MSG_JOIN_REQUEST`, а он проверяет их, применяет изменения и рассылает полный снимок состояния. Группой управляет игрок с наименьшим сетевым идентификатором, которого каждый клиент самостоятельно определяет по списку из `Player.GetAllPlayers()`. Состояние хранится только в памяти, пока в экземпляре мира остаётся хотя бы один игрок с последним снимком. После выхода всех игроков данные теряются. Если их нужно хранить дольше, добавьте сохранение через `FileStorage`. Для доступа к игрокам и обмена сообщениями скрипт использует `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` и `Networking`.

## Настройка сцены [#scene-setup]

Подготовьте две надписи TMP, чтобы выводить характеристики всех участников в `partyLabel`, а результаты действий в `statusLabel`. Добавьте кнопки Attack и Rest и привяжите их соответственно к методам `OnAttackClicked` и `OnRestClicked`, помеченным атрибутом `[ExternallyVisible]`. Разместите компонент `NetworkedRpg` на корневом объекте мира.

## Выбор игрока для управления общим состоянием [#authority-model]

Владельца экземпляра мира логично было бы назначить управляющим игроком, однако `Networking.GetInstanceOwner()` в текущей сборке игры служит заглушкой и не возвращает реального игрока. Поэтому условие `GetInstanceOwner() == LocalPlayer.PlayerObject` не выполняется ни на одном клиенте. Скрипт выбирает управляющего игрока с помощью метода `GetAuthority()`, который ищет наименьший сетевой идентификатор среди игроков из `Player.GetAllPlayers()`. Поскольку идентификаторы назначает сервер и все клиенты видят одни и те же значения, результат выбора у них совпадает. При выборе не полагайтесь на порядок элементов в `GetAllPlayers()`, поскольку на разных клиентах он различается.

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
| 2 | `MSG_STATE` | управляющий игрок → все | число участников (`int`) + 18 байт на участника |
| 3 | `MSG_ATTACK` | любой игрок → управляющий игрок | (пусто) |
| 4 | `MSG_REST` | любой игрок → управляющий игрок | (пусто) |

На запись о каждом участнике отводится 18 байт.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Снимок состояния группы из четырёх игроков занимает 77 байт, из которых 1 отводится на тег, 4 на число участников и 4 × 18 на данные самих участников. Начальная ёмкость `BufferWriter` соответствует размеру снимка (`5 + party.Count * 18`), а при необходимости буфер расширяется.

## Особенности реализации [#design-notes]

Храните состояние участников в компактных структурах (`PartyMember`), включая в них только поля, которые синхронизируются по сети. Дескрипторы Unity, такие как `Player` и `Transform`, оставляйте на клиенте. Передавайте `netId`, по которому при необходимости можно найти игрока в локальном списке из `Player.GetAllPlayers()`. Для идентификации игрока в пределах сеанса используйте `GetNetworkId()`, а для постоянного идентификатора вызывайте `GetUserId()` с разрешением `AccessUserIdentity`. Метод `GetUsername()` для идентификации не подходит, поскольку имена пользователей могут меняться.

Смена управляющего игрока не сбрасывает состояние группы. При выходе игрока обработчик `OnPlayerLeft` вызывает `IsAuthority(player)`, чтобы исключить уходящего из проверки, поскольку во время обработки события тот ещё может присутствовать в списке. Если вышел управляющий игрок, проверку проходит игрок с наименьшим из оставшихся сетевых идентификаторов. У него уже есть последний полученный снимок, поэтому он добавляет себя в группу, если его в ней ещё нет, удаляет вышедшего участника и рассылает обновлённый снимок. Полученный снимок может заменить предыдущий. Если запрос `MSG_JOIN_REQUEST` от нового участника отправлен, пока сообщение `MSG_STATE` ещё в пути, этот участник получит два снимка с небольшим интервалом, и его клиент применит последний из них.

Принимайте `MSG_STATE` только от текущего управляющего игрока. Прежде чем менять состояние, убедитесь, что выполняется условие `sender == GetAuthority()`, а при чтении данных проверяйте границы массивов. Отправитель может подставить `count = 2147483647`, поэтому до выделения памяти проверяйте, что число участников не превышает разумного предела (в этом примере 64).

Рассылайте снимок только тогда, когда состояние действительно меняется, например при успешной атаке, входе или выходе игрока либо передаче управления. Рассылать снимок в каждом кадре не нужно. При таком числе участников полный снимок занимает мало места, а передавать его проще, чем отправлять изменения каждой характеристики по отдельности. Схема с передачей изменений начинает окупаться, когда в группе сотни участников или когда требуется синхронизировать подробные данные о положении объектов.

Добавляйте сохранение `party` через `FileStorage`, только если оно нужно по замыслу игры. Сначала продумайте, как сохранение данных будет сочетаться с передачей состояния после выхода управляющего игрока.

## Валидатор [#validator]

Для проверки вставьте `NetworkedRpg.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В скрипте определены обработчики игровых событий `OnPlayerJoined` и `OnPlayerLeft`.

Структура `PartyMember` содержит поля примитивных типов и помечена атрибутом `[Serializable]`, поэтому список типа `List<PartyMember>` можно пометить атрибутом `[WasmSerialized]`. Как и другие собственные сериализуемые типы, структура объявлена с модификатором `partial`, чтобы её определение мог дополнить генератор кода CCK.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Сохранение группы между сеансами | Управляющий игрок записывает `party` в `FileStorage` при каждой рассылке. При передаче управления следующий игрок загружает состояние через `Load()`. Решите, будет ли состояние привязано к миру или к конкретным пользователям. |
| Враждебные NPC | Обрабатывайте их поведение на клиенте управляющего игрока. Храните NPC в `party`, отмечая их битом знака в `netId`. Не разрешайте клиентам направлять на них действия. |
| Инвентарь и добыча | Храните предметы каждого участника в отдельном массиве. Поле массива в `PartyMember` лишило бы её возможности оставаться простой структурой. Когда выпадает добыча, передавайте только изменения. |
| Чат группы | Добавьте тег `MSG_CHAT`. Записывайте строку через `BufferWriter.Write(string)`. Управляющий игрок может отсеять спам перед рассылкой. |

## Полный исходный код [#full-source]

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

Тип SendType, адресация и MTU описаны в разделе о [сетевом обмене](../../networking.md), а в разделе [«Сетевые события»](../../events.md#networking-events) перечислены `OnPlayerJoined` и `OnPlayerLeft`, которые используются при передаче управления. Более простая машина состояний с одним управляющим игроком приведена в примере [«Пошаговая игра»](turn-based.md).
