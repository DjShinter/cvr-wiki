---
title: 네트워크 RPG
description: "최저 네트워크 ID의 플레이어가 파티를 관리하고 파티원이 경험치를 얻어 레벨 업하며 서로의 능력치를 보는 월드용 멀티플레이어 RPG입니다."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

[RPG](rpg.md)의 멀티플레이어 버전으로, 월드에서 최대 64명의 플레이어가 하나의 파티를 구성합니다. 처리 권한을 가진 플레이어 한 명이 기준이 되는 상태(`List<PartyMember>`)를 보관하고 모든 행동을 처리합니다. 다른 플레이어는 `MSG_ATTACK`, `MSG_REST`, `MSG_JOIN_REQUEST` 요청을 보내고, 처리 권한을 가진 플레이어는 요청을 검증하고 반영한 뒤 전체 스냅샷을 브로드캐스트합니다. 처리 권한은 네트워크 ID가 가장 낮은 플레이어에게 있으며 각 클라이언트가 `Player.GetAllPlayers()`에서 직접 찾습니다. 상태는 메모리에만 저장하므로 마지막 스냅샷을 가진 플레이어가 인스턴스에 남아 있는 동안 유지되며 모두 나가면 사라집니다. 더 오래 유지하려면 `FileStorage`를 이용해 데이터를 저장하는 기능을 추가합니다. 이 스크립트는 `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()`, `Networking`을 사용하며 월드용으로 작성되었습니다.

## 씬 설정 [#scene-setup]

모든 파티원의 능력치를 표시할 `partyLabel`과 행동 결과를 표시할 `statusLabel`, 두 개의 TMP 레이블을 추가합니다. Attack과 Rest 버튼을 추가해 `[ExternallyVisible]` 특성이 붙은 메서드 `OnAttackClicked`, `OnRestClicked`에 각각 연결합니다. 월드의 게임 오브젝트에 `NetworkedRpg` 컴포넌트를 추가하고 두 레이블을 끌어다 놓습니다.

## 처리 권한 모델 [#authority-model]

`Networking.GetInstanceOwner()`로 처리 권한을 가진 플레이어를 정하는 것이 자연스럽지만, 현재 게임 빌드에서는 실제 플레이어를 반환하지 않는 자리표시자이므로 `GetInstanceOwner() == LocalPlayer.PlayerObject`와 같은 조건은 어느 클라이언트에서도 참이 되지 않습니다. 따라서 스크립트에서 직접 처리 권한을 가진 플레이어를 정합니다. `GetAuthority()`는 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 반환합니다. 네트워크 ID는 서버가 할당하며 모든 클라이언트에서 같은 값으로 보이므로 모두 같은 플레이어를 선택합니다. `GetAllPlayers()`의 반환 순서는 클라이언트마다 다르므로 이 용도로 사용하지 않습니다.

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

## 메시지 프로토콜 [#message-protocol]

| 태그 | 이름 | 송신자 → 수신자 | 페이로드 |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 누구나 → 처리 권한을 가진 플레이어 | (없음) |
| 2 | `MSG_STATE` | 처리 권한을 가진 플레이어 → 모두 | `int` 파티원 수 + 파티원당 18바이트 |
| 3 | `MSG_ATTACK` | 누구나 → 처리 권한을 가진 플레이어 | (없음) |
| 4 | `MSG_REST` | 누구나 → 처리 권한을 가진 플레이어 | (없음) |

파티원 한 명당 18바이트를 사용합니다.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4인 파티의 스냅샷은 77바이트입니다. 태그 1바이트, 파티원 수 4바이트, 파티원 데이터 4 × 18바이트로 구성됩니다. `BufferWriter`는 정확히 이 용량(`5 + party.Count * 18`)으로 생성하며 필요한 경우 용량이 늘어납니다.

## 설계 시 주의 사항 [#design-notes]

실제로 동기화할 필드만 포함하는 작은 구조체(`PartyMember`)에 파티 상태를 저장합니다. `Player`나 `Transform` 같은 오브젝트 참조는 이를 보유한 클라이언트에서만 의미가 있으므로 동기화할 상태에 넣지 않습니다. `netId`를 전송하고 해당 플레이어가 필요할 때 로컬에서 `Player.GetAllPlayers()`를 통해 찾습니다. 플레이어를 식별할 때는 세션별로 부여되는 `GetNetworkId()` 또는 영구적인 `GetUserId()`(`AccessUserIdentity` 권한 필요)를 사용합니다. 사용자 이름은 바뀔 수 있으므로 `GetUsername()`은 식별에 사용하지 않습니다.

처리 권한이 인계되어도 파티는 유지됩니다. 플레이어가 나가면 이벤트가 실행되는 동안에도 목록에 남아 있을 수 있으므로 `OnPlayerLeft`에서 나간 플레이어를 제외하도록 `IsAuthority(player)`를 호출합니다. 처리 권한을 가진 플레이어가 나갔다면 이제 그다음으로 네트워크 ID가 낮은 플레이어가 검사 조건을 만족합니다. 이미 마지막으로 수신한 스냅샷을 보관하고 있으므로 자신이 파티에 없으면 추가하고 나간 파티원을 제거한 뒤 다시 브로드캐스트합니다. 스냅샷은 이전 상태를 덮어쓸 수 있습니다. 나중에 들어온 플레이어의 `MSG_JOIN_REQUEST`가 전송 중인 `MSG_STATE`와 엇갈리면 짧은 간격으로 상태를 두 번 수신하며 두 번째 상태가 적용됩니다.

`MSG_STATE`는 현재 처리 권한을 가진 플레이어가 보낸 것만 받아들입니다. 상태를 변경하기 전에 `sender == GetAuthority()`를 확인하고 수신 시 배열 범위도 검사합니다. 악의적인 송신자가 `count = 2147483647`이라는 값을 보낼 수 있으므로 메모리를 할당하기 전에 적절한 상한(이 예제에서는 64명)을 적용합니다.

공격이 적중하거나 플레이어가 들어오거나 나갈 때, 처리 권한이 인계될 때처럼 실제로 상태가 바뀌는 경우에만 브로드캐스트하며 매 프레임 전송하지 않습니다. 이 정도 규모에서는 전체 스냅샷을 보내도 데이터가 충분히 작고 능력치별 변경분을 따로 보내는 방식보다 구현이 단순합니다. 파티원이 수백 명에 이르거나 위치 상태를 세밀하게 동기화할 때부터 변경분을 보내는 프로토콜의 이점이 나타납니다.

`party`를 `FileStorage`에 저장하기 전에 저장 기능이 필요한지 검토합니다. 처리 권한을 가진 플레이어가 나갔을 때 상태를 어떻게 인계할지와도 관계가 있으므로 게임 설계상 필요한 경우에만 추가하고, 먼저 상태 인계 방식을 정합니다.

## 동작 테스트 [#test-it]

월드를 업로드하고 두 개 이상의 클라이언트(다른 플레이어 또는 두 번째 계정)에서 같은 인스턴스에 들어옵니다. Build & Test는 로컬 클라이언트에만 월드를 로드합니다.

1. 각 클라이언트의 파티 레이블에 모든 파티원이 네트워크 ID로 표시되는지 확인합니다.
2. 처리 권한이 없는 클라이언트에서 Attack을 누릅니다. 처리 권한을 가진 플레이어가 요청을 반영하면 모든 클라이언트에서 공격한 플레이어의 경험치가 늘어납니다.
3. 새 플레이어를 입장시킵니다. 파티에 레벨 1로 표시됩니다.
4. 처리 권한을 가진 플레이어를 나가게 합니다. 그다음으로 네트워크 ID가 낮은 플레이어가 처리 권한을 넘겨받아 파티를 유지하고 나간 플레이어를 제거합니다.

## 검증기 [#validator]

`NetworkedRpg.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. 스크립트에서 정의하는 게임 이벤트는 `OnPlayerJoined`와 `OnPlayerLeft`입니다.

`PartyMember`는 기본 타입으로 구성된 `[Serializable]` 구조체이므로 `List<PartyMember>`에 `[WasmSerialized]`를 지정할 수 있습니다. 직렬화할 수 있는 모든 사용자 정의 타입과 마찬가지로 CCK에서 저장에 필요한 코드를 생성할 수 있도록 `partial`로 선언합니다.

## 확장 방법 [#extending-it]

| 추가 기능 | 구현 아이디어 |
| --- | --- |
| 세션 간 파티 유지 | 처리 권한을 가진 플레이어가 브로드캐스트할 때마다 `party`를 `FileStorage`에 기록하고 다음 플레이어가 처리 권한을 넘겨받으면 `Load()`로 불러옵니다. 상태를 월드에 귀속할지 특정 사용자에게 귀속할지 결정합니다. |
| 적 NPC | 처리 권한을 가진 플레이어의 클라이언트에서 NPC의 행동을 시뮬레이션합니다. NPC도 `party`에 포함하되 `netId`의 부호 비트를 사용해 음수 ID로 구분하고 클라이언트에서 요청한 행동의 대상이 되지 않도록 합니다. |
| 인벤토리와 전리품 드롭 | 파티원마다 별도 배열에 아이템을 보관합니다(`PartyMember`에 배열 필드를 넣으면 단순 구조체로 유지할 수 없습니다). 전리품이 나오면 변경분을 전송합니다. |
| 파티 채팅 | `MSG_CHAT` 태그에 `BufferWriter.Write(string)`으로 기록한 문자열을 담습니다. 처리 권한을 가진 플레이어가 다시 브로드캐스트하므로 스팸을 걸러낼 수 있습니다. |

## 전체 소스 [#full-source]

[/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs)에서 다운로드할 수도 있습니다.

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

## 관련 문서 [#related]

[네트워킹](../../networking.md)에서는 SendType, 수신자 지정, 메시지 크기 제한을 다룹니다. [플레이어 이벤트](../../events.md#player-events)에는 처리 권한 인계에 쓰이는 `OnPlayerJoined`와 `OnPlayerLeft`가 나와 있습니다. 한 플레이어가 처리 권한을 맡는 더 단순한 상태 머신은 [턴제 게임](turn-based.md)에서 확인할 수 있습니다.
