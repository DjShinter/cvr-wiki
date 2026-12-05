---
title: 네트워크 RPG
description: 네트워크 ID가 가장 낮은 플레이어가 파티를 관리하는 월드용 멀티플레이어 RPG입니다. 파티원은 경험치를 얻어 레벨을 올리고, 동기화된 스냅샷으로 서로의 능력치를 확인합니다.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

[RPG](rpg.md)의 멀티플레이어 버전입니다. 한 월드에서 최대 64명이 같은 파티에 참여할 수 있습니다. 처리 권한을 가진 플레이어 한 명이 파티의 기준 상태(`List<PartyMember>`)를 보관하고 모든 행동을 처리합니다. 다른 플레이어가 `MSG_ATTACK`, `MSG_REST`, `MSG_JOIN_REQUEST` 중 하나로 요청을 보내면, 처리 권한을 가진 플레이어가 요청을 검증하고 반영한 뒤 전체 스냅샷을 브로드캐스트합니다. 각 클라이언트는 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 찾아 그 플레이어에게 처리 권한을 맡깁니다. 상태는 메모리에만 저장되므로 마지막 스냅샷을 가진 플레이어가 인스턴스에 남아 있는 동안 유지되며, 모두 나가면 사라집니다. 상태를 더 오래 보관하려면 `FileStorage`로 저장 기능을 추가하세요. 이 스크립트는 `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()`, `Networking`을 사용합니다.

## 씬 설정

모든 파티원의 능력치를 표시하는 `partyLabel`과 행동 결과를 표시하는 `statusLabel`을 TMP 레이블로 추가하세요. Attack과 Rest 버튼을 만들고 `[ExternallyVisible]`이 붙은 `OnAttackClicked`와 `OnRestClicked` 메서드에 각각 연결하세요. 월드 루트에는 `NetworkedRpg` 컴포넌트를 추가하세요.

## 처리 권한을 정하는 방식

인스턴스 소유자에게 처리 권한을 주려면 `Networking.GetInstanceOwner()`가 적합해 보이지만, 현재 게임 빌드에서 이 메서드는 실제 플레이어를 반환하지 않는 스텁입니다. 따라서 `GetInstanceOwner() == LocalPlayer.PlayerObject` 같은 조건은 어느 클라이언트에서도 참이 되지 않습니다. 이 예제에서는 스크립트가 직접 처리 권한을 정합니다. `GetAuthority()`는 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 반환합니다. 서버가 네트워크 ID를 할당하고 모든 클라이언트에서 같은 ID를 볼 수 있으므로, 각 클라이언트는 같은 플레이어를 선택합니다. `GetAllPlayers()`의 반환 순서는 클라이언트마다 다르므로 선택 기준으로 쓰지 마세요.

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

## 메시지 프로토콜

| 태그 | 이름 | 송신자 → 수신자 | 페이로드 |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 모든 플레이어 → 처리 권한을 가진 플레이어 | (없음) |
| 2 | `MSG_STATE` | 처리 권한을 가진 플레이어 → 모든 플레이어 | 파티원 수(`int`) + 파티원마다 18바이트 |
| 3 | `MSG_ATTACK` | 모든 플레이어 → 처리 권한을 가진 플레이어 | (없음) |
| 4 | `MSG_REST` | 모든 플레이어 → 처리 권한을 가진 플레이어 | (없음) |

파티원 한 명의 데이터는 다음과 같이 18바이트를 차지합니다.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4인 파티의 스냅샷은 태그 1바이트, 파티원 수 4바이트, 파티원 데이터 4 × 18바이트를 합쳐 77바이트입니다. `BufferWriter`는 이 크기(`5 + party.Count * 18`)에 맞춰 만들며 필요하면 용량이 늘어납니다.

## 설계 시 고려할 점

클라이언트 간에 복제할 필드만 담은 작은 구조체(`PartyMember`)에 파티 상태를 저장하세요. `Player`나 `Transform` 같은 Unity 핸들은 복제 대상에서 빼세요. `netId`를 보내고 해당 플레이어가 필요할 때 각 클라이언트에서 `Player.GetAllPlayers()`로 찾으세요. 플레이어를 식별할 때는 세션마다 부여되는 `GetNetworkId()`나 세션이 바뀌어도 유지되는 `GetUserId()`를 사용하세요. 후자에는 `AccessUserIdentity` 권한이 필요합니다. 사용자 이름은 바뀔 수 있으므로 `GetUsername()`은 식별에 쓰지 마세요.

처리 권한이 넘어가도 파티는 유지됩니다. 플레이어가 나가면 `OnPlayerLeft`는 그 플레이어를 제외하도록 `IsAuthority(player)`에 넘깁니다. 이벤트가 처리되는 동안에도 나가는 플레이어가 목록에 남아 있을 수 있기 때문입니다. 처리 권한을 가진 플레이어가 나갔다면 그다음으로 네트워크 ID가 낮은 플레이어가 이 검사를 통과합니다. 이 플레이어는 마지막으로 받은 스냅샷을 이미 가지고 있으므로, 파티에 자신이 없으면 추가하고 나간 파티원을 제거한 뒤 다시 브로드캐스트합니다. 새 스냅샷은 이전 스냅샷을 덮어쓸 수 있습니다. 나중에 들어온 플레이어의 `MSG_JOIN_REQUEST`가 전송 중인 `MSG_STATE`와 엇갈리면 그 플레이어는 상태를 연달아 두 번 받고, 나중에 받은 상태를 사용합니다.

`MSG_STATE`는 현재 처리 권한을 가진 플레이어에게서 온 것만 받아들이세요. 상태를 바꾸기 전에 `sender == GetAuthority()`를 확인하고, 수신 시 배열 범위도 검사하세요. 송신자가 악의적으로 `count = 2147483647`을 보낼 수 있으므로 메모리를 할당하기 전에 최대값을 제한하세요. 이 예제에서는 64명으로 제한합니다.

공격이 적중하거나 플레이어가 들어오거나 나갈 때, 또는 처리 권한 인계가 일어날 때처럼 실제로 상태가 바뀔 때만 브로드캐스트하세요. 매 프레임 보낼 필요는 없습니다. 이 정도 규모에서는 전체 스냅샷 하나가 능력치별 변경분을 따로 보내는 것보다 구현이 단순하고 크기도 충분히 작습니다. 파티원이 수백 명이거나 위치 상태를 세밀하게 동기화해야 할 때는 변경분만 보내는 방식이 효율적입니다.

`party`를 `FileStorage`에 저장하기 전에 처리 권한을 가진 플레이어가 나갈 때 상태를 어떻게 넘길지 고려하세요. 저장 기능이 게임에 필요한지 먼저 판단하고, 필요하다면 상태 인계까지 함께 설계하세요.

## 검증기

`NetworkedRpg.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트를 선택하세요. 스크립트는 `OnPlayerJoined`와 `OnPlayerLeft` 게임 이벤트를 정의합니다.

`PartyMember`는 기본 타입으로 구성된 `[Serializable]` 구조체이므로 `List<PartyMember>`에 `[WasmSerialized]`를 붙일 수 있습니다. 직렬화할 수 있는 다른 사용자 정의 타입과 마찬가지로 CCK 소스 생성기가 확장할 수 있도록 `partial`로 선언합니다.

## 더 해보기

| 추가 기능 | 구현 아이디어 |
| --- | --- |
| 세션이 바뀌어도 파티 유지 | 처리 권한을 가진 플레이어가 브로드캐스트할 때마다 `party`를 `FileStorage`에 쓰고, 이후 처리 권한을 넘겨받는 플레이어가 `Load()`로 불러옵니다. 상태가 월드에 속하는지, 특정 사용자에게 속하는지 정하세요. |
| 적 NPC | 처리 권한을 가진 플레이어가 NPC의 행동을 시뮬레이션합니다. NPC도 `party`에 넣되 `netId`의 부호 비트로 구분하고, 클라이언트에서 요청한 행동의 대상이 될 수 없게 합니다. |
| 인벤토리와 전리품 드롭 | 아이템은 파티원별로 별도의 배열에 보관하세요. 배열을 필드로 두면 `PartyMember`를 단순한 구조체로 유지할 수 없습니다. 전리품이 나오면 변경분을 보내세요. |
| 파티 채팅 | `MSG_CHAT` 태그를 추가하고 `BufferWriter.Write(string)`으로 문자열을 쓰세요. 처리 권한을 가진 플레이어가 메시지를 다시 브로드캐스트하므로 이때 스팸을 걸러낼 수 있습니다. |

## 전체 소스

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

## 관련 문서

SendType, 수신자 지정, MTU는 [네트워킹](../../networking.md)에서 설명합니다. 처리 권한 인계에 쓰는 `OnPlayerJoined`와 `OnPlayerLeft`는 [네트워킹 이벤트](../../events.md#networking-events)에서 확인하세요. 플레이어 한 명에게 처리 권한을 주는 더 간단한 상태 머신은 [턴제 게임](turn-based.md)을 참고하세요.
