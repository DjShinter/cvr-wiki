---
title: 네트워크 RPG
description: 네트워크 ID가 가장 낮은 플레이어가 파티를 운영하는 월드용 멀티플레이어 RPG입니다. 파티원은 경험치를 쌓아 레벨을 올리며, 동기화된 스냅샷으로 서로의 능력치를 확인할 수 있습니다.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

[RPG](rpg.md)를 멀티플레이어용으로 확장한 예제로, 한 월드에서 최대 64명이 같은 파티에 참여할 수 있습니다. 처리 권한을 맡은 플레이어 한 명이 동기화의 기준이 되는 파티 상태(`List<PartyMember>`)를 보관하고 모든 행동을 처리합니다. 다른 플레이어가 `MSG_ATTACK`, `MSG_REST`, `MSG_JOIN_REQUEST`로 요청을 보내면, 이 플레이어가 요청을 검증해 반영하고 전체 스냅샷을 브로드캐스트합니다. 처리 권한은 네트워크 ID가 가장 낮은 플레이어에게 있으며, 각 클라이언트는 `Player.GetAllPlayers()`의 결과를 바탕으로 이를 판단합니다. 파티 상태는 메모리에만 있으므로 마지막 스냅샷을 보관한 플레이어가 인스턴스에 남아 있는 동안 유지되며, 모두 나가면 사라집니다. 그 이후에도 상태를 보존하려면 `FileStorage`로 저장 기능을 추가합니다. 스크립트는 `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()`, `Networking`을 사용합니다.

## 씬 설정 [#scene-setup]

TMP 레이블 두 개를 추가해 `partyLabel`에는 파티원 전원의 능력치를, `statusLabel`에는 행동 결과를 표시하도록 구성합니다. Attack과 Rest 버튼을 추가하고 `[ExternallyVisible]`을 지정한 `OnAttackClicked`와 `OnRestClicked` 메서드에 각각 연결한 뒤, 월드 루트에 `NetworkedRpg` 컴포넌트를 배치합니다.

## 처리 권한 결정 [#authority-model]

인스턴스 소유자에게 처리 권한을 맡길 때는 `Networking.GetInstanceOwner()`를 쓰는 것이 자연스럽지만, 현재 게임 빌드에서는 실제 플레이어를 반환하지 않는 스텁이어서 `GetInstanceOwner() == LocalPlayer.PlayerObject`와 같은 조건은 어느 클라이언트에서도 성립하지 않습니다. 따라서 스크립트가 처리 권한을 맡을 플레이어를 직접 정합니다. `GetAuthority()`는 `Player.GetAllPlayers()`의 결과에서 네트워크 ID가 가장 낮은 플레이어를 반환합니다. 서버가 각 플레이어에게 할당한 ID는 모든 클라이언트에서 같으므로 어느 클라이언트에서든 같은 플레이어가 선택됩니다. `GetAllPlayers()`가 플레이어를 나열하는 순서는 클라이언트마다 다르므로 선택 기준으로 사용하지 않습니다.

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

| 태그 | 메시지 이름 | 송신자 → 수신자 | 페이로드 |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 임의의 플레이어 → 처리 권한을 가진 플레이어 | 없음 |
| 2 | `MSG_STATE` | 처리 권한을 가진 플레이어 → 모든 플레이어 | 파티원 수(`int`)와 파티원당 18바이트 |
| 3 | `MSG_ATTACK` | 임의의 플레이어 → 처리 권한을 가진 플레이어 | 없음 |
| 4 | `MSG_REST` | 임의의 플레이어 → 처리 권한을 가진 플레이어 | 없음 |

파티원 데이터는 한 명당 18바이트이며, 구성은 다음과 같습니다.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

파티원이 네 명이면 태그 1바이트와 인원수 4바이트에 파티원 데이터 4 × 18바이트를 더해 스냅샷이 총 77바이트가 됩니다. `BufferWriter`의 초기 용량은 스냅샷 크기(`5 + party.Count * 18`)에 정확히 맞추며, 필요하면 늘어납니다.

## 설계 고려 사항 [#design-notes]

파티 상태는 클라이언트 간에 실제로 복제하는 필드만 담은 작은 구조체(`PartyMember`)에 보관합니다. 복제할 데이터에서 `Player`나 `Transform` 같은 Unity 핸들을 제외하고 `netId`를 보내면, 해당 플레이어가 필요할 때 클라이언트에서 `Player.GetAllPlayers()`로 찾을 수 있습니다. 플레이어를 식별할 때는 세션 단위의 ID를 반환하는 `GetNetworkId()`나 세션이 바뀌어도 유지되는 ID를 반환하는 `GetUserId()`를 사용합니다. 사용자 ID를 읽으려면 `AccessUserIdentity` 권한이 필요합니다. 사용자 이름은 바뀔 수 있으므로 `GetUsername()`은 식별에 사용하지 않습니다.

처리 권한이 다른 플레이어에게 넘어가도 파티는 유지됩니다. 이벤트를 처리하는 동안에는 나가는 플레이어가 아직 목록에 남아 있을 수 있으므로, `OnPlayerLeft`는 그 플레이어를 `IsAuthority(player)`에 넘겨 검사에서 제외합니다. 처리 권한을 가진 플레이어가 나가면 그다음으로 네트워크 ID가 낮은 플레이어가 이 검사를 통과합니다. 새로 권한을 맡은 플레이어는 마지막으로 받은 스냅샷을 바탕으로, 파티에 자신이 빠져 있으면 추가하고 나간 파티원을 제거한 뒤 상태를 다시 브로드캐스트합니다. 나중에 들어온 플레이어의 `MSG_JOIN_REQUEST`가 전송 중인 `MSG_STATE`와 엇갈리면 그 플레이어는 스냅샷을 연달아 두 번 받습니다. 나중에 받은 스냅샷으로 이전 상태를 덮어쓸 수 있으므로 두 번째 상태가 적용됩니다.

`MSG_STATE`는 현재 처리 권한을 가진 플레이어가 보낸 것만 반영합니다. 상태를 변경하기 전에 `sender == GetAuthority()`가 성립하는지 확인하고, 메시지를 읽을 때 배열 범위도 검사합니다. 악의적인 송신자가 `count = 2147483647`과 같은 값을 보낼 수 있으므로, 메모리를 할당하기 전에 인원수에 적절한 상한을 둡니다. 이 예제의 상한은 64명입니다.

프레임마다 브로드캐스트하지 않고, 공격이 적중하거나 플레이어가 들어오거나 나갈 때, 또는 처리 권한을 인계하는 등 상태가 실제로 바뀔 때만 브로드캐스트합니다. 이 정도 규모에서는 전체 스냅샷을 보내도 데이터가 충분히 작고, 능력치별 변경분을 따로 보내는 것보다 구현도 간단합니다. 파티원이 수백 명에 이르거나 위치 데이터를 세밀하게 동기화할 때부터 변경분만 보내는 방식의 이점이 나타납니다.

`party`를 `FileStorage`에 저장하면 처리 권한을 가진 플레이어가 나갈 때 저장한 상태를 어떻게 인계할지도 함께 고려해야 합니다. 저장 기능이 게임 설계에 필요한지 먼저 판단하고, 필요한 경우에만 상태 인계 방식을 먼저 설계한 뒤 추가합니다.

## 검증기 [#validator]

`NetworkedRpg.cs`의 내용을 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. 스크립트에서 정의하는 게임 이벤트는 `OnPlayerJoined`와 `OnPlayerLeft`입니다.

`PartyMember`는 기본 타입만 담는 `[Serializable]` 구조체이므로 `List<PartyMember>`에 `[WasmSerialized]`를 지정할 수 있습니다. 직렬화를 지원하는 모든 사용자 정의 타입과 마찬가지로 CCK 소스 생성기가 만든 코드를 이 타입에 합칠 수 있도록 `partial`로 선언합니다.

## 더 해보기 [#extending-it]

| 추가 기능 | 구현 아이디어 |
| --- | --- |
| 세션 간 파티 유지 | 처리 권한을 가진 플레이어가 브로드캐스트할 때마다 `party`를 `FileStorage`에 기록하고, 다음 플레이어가 권한을 넘겨받으면 `Load()`로 불러오도록 합니다. 파티 상태를 월드에 귀속할지, 특정 사용자에게 귀속할지 정합니다. |
| 적 NPC | 처리 권한을 가진 플레이어의 클라이언트에서 NPC의 행동을 시뮬레이션합니다. NPC도 `party`에 포함하되 `netId`의 부호 비트를 써서 음수 ID로 구분하고, 클라이언트에서 요청하는 행동의 대상이 되지 않도록 합니다. |
| 인벤토리와 전리품 드롭 | `PartyMember`가 기본 타입만 담는 구조체로 유지되도록 아이템은 구조체의 필드에 넣지 않고 파티원별로 별도 배열에 보관합니다. 전리품이 나오면 변경분을 전송합니다. |
| 파티 채팅 | `MSG_CHAT` 태그를 추가해 `BufferWriter.Write(string)`으로 기록한 문자열을 보냅니다. 처리 권한을 가진 플레이어가 메시지를 중계하므로 브로드캐스트하기 전에 스팸을 걸러낼 수 있습니다. |

## 전체 소스 [#full-source]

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

[네트워킹](../../networking.md)에서는 SendType, 수신자 지정, MTU를 설명하며, [네트워킹 이벤트](../../events.md#networking-events)에는 처리 권한 인계에 쓰이는 `OnPlayerJoined`와 `OnPlayerLeft`가 나와 있습니다. [턴제 게임](turn-based.md)에서는 한 플레이어가 처리 권한을 맡는 더 간단한 상태 머신을 확인할 수 있습니다.
