---
title: "06: 네트워크 카운터"
description: 인스턴스 전체가 공유하는 카운터로, 네트워크 ID가 가장 작은 플레이어가 처리 권한을 맡아 Reliable로 변경된 값을 전송합니다. 전송할 값은 BufferWriter로 쓰고 BufferReader로 읽습니다.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

클릭 카운터를 확장해 인스턴스에 있는 모든 플레이어가 같은 값을 보도록 구성한 예제입니다. 처리 권한을 가진 플레이어 한 명이 `count`를 변경해 브로드캐스트하면, 나머지 클라이언트는 그 플레이어에게서 `Reliable`로 받은 값을 반영합니다. 메시지는 `Networking.SendMessage`와 `Networking.OnReceiveMessage`로 주고받으며, 전송할 데이터는 `BufferWriter`로 쓰고 `BufferReader`로 읽습니다. 처리 권한은 `OnPlayerLeft`에서 인계합니다.

## 씬 설정 (월드 컨텍스트) [#scene-setup-world-context]

[02: 클릭 카운터](02-click-counter.md)와 마찬가지로 Canvas, Button 한두 개, 값을 표시할 `TextMeshProUGUI`를 배치합니다. 버튼은 `OnClicked`와 `OnResetClicked`에 연결하고, 컴포넌트는 `NetworkedCounter`를 `ClickCounter` 대신 추가합니다.

## 코드 [#code]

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

위 코드는 `examples/06_NetworkedCounter.cs`에 있습니다.

## 처리 권한을 한 플레이어에게 맡기는 방식 [#the-authority-pattern]

네트워크 스크립트에서 특히 까다로운 문제는 여러 클라이언트가 같은 상태를 동시에 변경하거나 처리 권한이 없는 클라이언트의 메시지를 다른 클라이언트가 받아들이는 경우입니다. 상태를 동시에 변경하면 값이 충돌하거나 클라이언트마다 달라질 수 있으며, 경쟁이 일어나 마지막으로 쓴 값만 남기도 합니다.

두 문제를 막기 위해 상태를 변경할 수 있는 플레이어를 한 명으로 제한합니다. 인스턴스 소유자를 찾는 데는 `Networking.GetInstanceOwner()`가 적합해 보이지만, 현재 게임 빌드에서는 자리표시자여서 실제 플레이어를 반환하지 않으므로 어느 클라이언트에서든 반환값을 `LocalPlayer.PlayerObject`와 비교하면 결과가 거짓입니다. 따라서 각 클라이언트가 처리 권한을 맡을 플레이어를 직접 정합니다. `GetAuthority`는 `Player.GetAllPlayers()`가 반환하는 로컬 및 원격 플레이어 목록을 훑어 네트워크 ID가 가장 작은 플레이어를 반환합니다. 서버가 할당한 네트워크 ID는 모든 클라이언트에서 같으므로 메시지를 주고받지 않아도 같은 플레이어가 선택됩니다. 목록의 순서는 클라이언트마다 다를 수 있어 첫 번째 항목 대신 ID를 기준으로 삼습니다.

코드에서 이 판단 결과를 사용하는 곳은 네 군데입니다.

1. 로컬에서 값을 쓰기 전에 처리 권한을 확인합니다. `OnClicked`와 `OnResetClicked`는 `IsAuthority()`가 거짓이면 즉시 종료되므로, 처리 권한이 없는 클라이언트에서 버튼을 눌러도 아무 동작도 하지 않습니다.
2. 수신 메시지의 송신자를 확인합니다. `HandleMessage`는 `sender`가 `GetAuthority()`가 반환한 플레이어와 다르면 메시지를 폐기합니다.
3. 플레이어가 들어오면 현재 값을 전송합니다. `OnPlayerJoined`에서 처리 권한을 가진 플레이어가 카운터 값을 브로드캐스트하므로 나중에 들어온 플레이어도 같은 값을 받습니다.
4. 처리 권한을 인계할 때 값을 다시 동기화합니다. `OnPlayerLeft`가 실행되는 동안 퇴장하는 플레이어가 아직 목록에 남아 있을 수 있으므로 `IsAuthority(player)`를 호출할 때 그 플레이어를 `ignore` 인수로 넘깁니다. 처리 권한을 인계받은 클라이언트가 즉시 값을 다시 브로드캐스트하면 모든 클라이언트가 그 값으로 맞춰집니다.

## BufferWriter와 BufferReader를 이용한 직렬화 [#serialization-with-bufferwriter-and-bufferreader]

메시지는 아래 형식으로 전송합니다.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter`는 데이터를 담을 배열을 공유 배열 풀에서 빌리며, `using var`로 선언하므로 전송이 끝나면 배열을 풀에 돌려줍니다. `Networking.SendMessage(BufferWriter, ...)`는 배열 전체에서 실제로 기록한 바이트(`writer.Span`)만 보냅니다. 수신 측에서는 `BufferReader`가 `ref struct`이므로 호스트가 건넨 `Span<byte>`에서 데이터를 복사 없이 바로 읽습니다. 데이터의 전송 형식은 [BufferReader와 BufferWriter](../api/buffer-reader-writer.md)에 나와 있습니다.

핸들러는 인식하지 못하는 태그를 무시하므로, 태그 바이트에 `MSG_RESET = 2`, `MSG_SNAPSHOT = 3`처럼 새 메시지의 값을 정의하면 기존 파서를 유지하면서 프로토콜을 확장할 수 있습니다.

## SendType 선택 [#sendtype-choice]

버튼 클릭은 각각의 입력이 별도 이벤트이므로 모든 클라이언트가 모든 갱신을 순서대로 받도록 `SendType.Reliable`을 사용합니다. 매 프레임의 위치처럼 값이 계속 들어오는 경우에는 `SendType.Unreliable`이나 `SendType.UnreliableSequenced`를 사용합니다.

## 권한 모델 [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId`, `LocalPlayer.PlayerObject`는 월드와 프롭에 모두 바인딩되며 접근 검사를 거치지 않습니다. VM별 전송량 한도와 전송 유형, 수신 대상을 지정하는 방법은 [네트워킹](../networking.md)에 나와 있습니다.

## 기능 확장 [#extending-it]

플레이어별 카운터에는 별도의 처리 권한이 필요하지 않습니다. `Dictionary<short, int>`에 `Player.GetNetworkId()`를 키로 사용해 값을 저장하고, 각 플레이어가 자신의 카운터 값을 브로드캐스트하도록 구성합니다.

플레이어가 들어올 때마다 모두에게 브로드캐스트해도 전송하는 값이 정수 하나라면 부담이 작습니다. 상태 데이터가 크다면 처리 권한을 가진 플레이어가 `MSG_COUNT`를 `new short[] { player.GetNetworkId() }`에만 보내도록 `OnPlayerJoined(Player player)`를 수정합니다. 이벤트가 발생할 때 새로 들어온 플레이어의 클라이언트에서는 월드를 아직 로드하고 있을 수 있으므로, 값을 더 확실하게 받으려면 해당 클라이언트의 `Start`에서 값을 요청하도록 합니다.

버튼 입력이 빠르게 이어진다면 `Time.time`을 기준으로 디바운스를 적용해 연속 클릭을 묶고 메시지 수를 줄입니다. UI에 결과를 미리 반영하려면 다른 클라이언트에서 처리 권한을 가진 플레이어에게 클릭 요청을 보낼 수 있게 구성합니다. 요청을 받은 플레이어는 클릭을 반영한 뒤 결과를 브로드캐스트합니다.

[이벤트](../events.md)에는 `OnPlayerJoined`, `OnPlayerLeft`와 `Networking.OnReceiveMessage` 델리게이트가 정리되어 있으며, 처리 권한을 정하는 방식은 [네트워킹](../networking.md)에서 자세히 다룹니다.
