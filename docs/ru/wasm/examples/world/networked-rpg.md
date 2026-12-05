---
title: Сетевая RPG
description: Многопользовательская RPG для мира. Группой управляет игрок с наименьшим сетевым идентификатором. Участники получают опыт и повышают уровень, а характеристики друг друга видят благодаря рассылке снимков состояния.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Это многопользовательская версия [одиночной RPG](rpg.md), в которой до 64 игроков в одном мире могут объединиться в группу. Один игрок хранит актуальное состояние группы (`List<PartyMember>`) и обрабатывает все действия. Остальные отправляют ему запросы `MSG_ATTACK`, `MSG_REST` или `MSG_JOIN_REQUEST`. Он проверяет запросы, применяет изменения и рассылает полный снимок состояния. Группой управляет игрок с наименьшим сетевым идентификатором. Каждый клиент определяет его самостоятельно по списку из `Player.GetAllPlayers()`. Состояние хранится в памяти, пока в экземпляре мира остаётся кто-то с последним снимком. Когда все выходят, данные теряются. Если данные нужно хранить дольше, добавьте сохранение через `FileStorage`. Скрипт использует `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` и `Networking`.

## Настройка сцены

Добавьте две надписи TMP (`partyLabel` для характеристик всех участников и `statusLabel` для результатов действий). Добавьте кнопки Attack и Rest и привяжите их к методам `OnAttackClicked` и `OnRestClicked` соответственно. Оба метода помечены атрибутом `[ExternallyVisible]`. Добавьте компонент `NetworkedRpg` на корневой объект мира.

## Кто управляет общим состоянием

По смыслу управление можно было бы поручить игроку, которого возвращает `Networking.GetInstanceOwner()`. В текущей сборке игры это заглушка, которая не возвращает реального игрока. Поэтому проверка вида `GetInstanceOwner() == LocalPlayer.PlayerObject` на любом клиенте всегда даёт ложный результат. Скрипт выбирает игрока самостоятельно. Метод `GetAuthority()` возвращает игрока с наименьшим сетевым идентификатором из `Player.GetAllPlayers()`. Идентификаторы назначает сервер, и на всех клиентах они совпадают, поэтому все выбирают одного игрока. Порядок элементов в `GetAllPlayers()` для выбора не годится, поскольку на каждом клиенте он может быть своим.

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

## Протокол сообщений

| Тег | Имя | Отправитель → получатель | Блок данных |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | любой игрок → управляющий игрок | (пусто) |
| 2 | `MSG_STATE` | управляющий игрок → все | число участников (`int`) + 18 байт на участника |
| 3 | `MSG_ATTACK` | любой игрок → управляющий игрок | (пусто) |
| 4 | `MSG_REST` | любой игрок → управляющий игрок | (пусто) |

Данные одного участника занимают 18 байт.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Снимок для четырёх игроков занимает 77 байт. Из них 1 байт занимает тег, 4 байта занимает число участников, ещё 4 × 18 байт занимают данные участников. Начальная ёмкость `BufferWriter` точно соответствует этому размеру (`5 + party.Count * 18`). При необходимости буфер растёт.

## Устройство примера

Храните состояние группы в компактной структуре (`PartyMember`) и включайте в неё только те поля, которые действительно передаёте по сети. Дескрипторы Unity вроде `Player` и `Transform` оставляйте на клиенте. Передавайте `netId`, а когда понадобится сам игрок, найдите его локально через `Player.GetAllPlayers()`. Для идентификации игрока используйте `GetNetworkId()` в пределах сеанса или `GetUserId()`, если нужен постоянный идентификатор (требуется `AccessUserIdentity`). Имена пользователей могут меняться, поэтому `GetUsername()` для этого не подходит.

При передаче управления группа сохраняется. Когда игрок выходит, обработчик `OnPlayerLeft` вызывает `IsAuthority(player)` и передаёт ему уходящего игрока. Проверка исключает этого игрока, поскольку во время обработки события он ещё может быть в списке. Если вышел тот, кто управлял состоянием, проверку проходит игрок с наименьшим из оставшихся сетевых идентификаторов. У него уже есть последний полученный снимок. Он добавляет себя в группу, если его там ещё нет, удаляет вышедшего участника и рассылает обновлённый снимок. Новый снимок может заменить предыдущий. Если запрос `MSG_JOIN_REQUEST` от только что вошедшего игрока придёт, пока сообщение `MSG_STATE` ещё в пути, игрок получит два снимка подряд. В силе останется второй.

Принимайте `MSG_STATE` только от игрока, который сейчас управляет состоянием. Перед любыми изменениями проверяйте `sender == GetAuthority()`, а при чтении данных проверяйте границы массивов. Отправитель может подставить `count = 2147483647`, поэтому проверяйте, что число участников укладывается в разумный предел (здесь 64), прежде чем выделять память.

Рассылайте снимок только при изменении состояния, например при попадании, входе или выходе игрока либо при передаче управления. Рассылка в каждом кадре здесь не нужна. При таком числе участников полный снимок достаточно мал и проще, чем передача изменений каждой характеристики по отдельности. Передача только изменений оправдана, когда участников уже сотни или нужно синхронизировать положение объектов с высокой детализацией.

Прежде чем сохранять `party` через `FileStorage`, продумайте, как загрузка сохранения будет сочетаться с передачей состояния после выхода управляющего игрока. Добавляйте сохранение только тогда, когда оно нужно по замыслу игры.

## Валидатор

Вставьте `NetworkedRpg.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Скрипт определяет игровые события `OnPlayerJoined` и `OnPlayerLeft`.

Структура `PartyMember` помечена атрибутом `[Serializable]` и содержит поля простых типов. Благодаря этому `List<PartyMember>` можно пометить атрибутом `[WasmSerialized]`. Как и любой собственный сериализуемый тип, структура объявлена с модификатором `partial`, чтобы генератор кода CCK мог дополнить её.

## Как расширить пример

| Что добавить | Как сделать |
| --- | --- |
| Сохранение группы между сеансами | Управляющий игрок записывает `party` в `FileStorage` при каждой рассылке. При передаче управления следующий игрок загружает состояние через `Load()`. Решите, будет ли состояние привязано к миру или к конкретным пользователям. |
| Враждебные NPC | Обрабатывайте их поведение на клиенте управляющего игрока. Храните NPC в `party`, отмечая их битом знака в `netId`. Не разрешайте клиентам направлять на них действия. |
| Инвентарь и добыча | Храните предметы каждого участника в отдельном массиве. Поле массива в `PartyMember` лишило бы её возможности оставаться простой структурой. Когда выпадает добыча, передавайте только изменения. |
| Чат группы | Добавьте тег `MSG_CHAT`. Записывайте строку через `BufferWriter.Write(string)`. Управляющий игрок может отсеять спам перед рассылкой. |

## Полный исходный код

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

## По теме

На странице [Сетевой обмен](../../networking.md) описаны SendType, адресация и MTU. В разделе [Сетевые события](../../events.md#networking-events) перечислены `OnPlayerJoined` и `OnPlayerLeft`, на которых держится передача управления. Более простая машина состояний с одним управляющим игроком показана в примере [Пошаговая игра](turn-based.md).
