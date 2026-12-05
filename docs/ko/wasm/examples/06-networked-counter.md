---
title: "06: 네트워크 카운터"
description: 인스턴스의 모든 플레이어가 공유하는 카운터입니다. 네트워크 ID가 가장 낮은 플레이어가 처리 권한을 갖고, BufferWriter와 BufferReader로 다루는 갱신 데이터를 Reliable로 전송합니다.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

이 예제는 클릭 카운터의 값을 인스턴스의 모든 플레이어와 공유합니다. 처리 권한을 가진 플레이어 한 명이 `count`를 바꿔 브로드캐스트하면, 다른 클라이언트는 그 플레이어가 `Reliable`로 보낸 갱신을 적용합니다. `Networking.SendMessage`와 `Networking.OnReceiveMessage`로 메시지를 주고받고, `BufferWriter`와 `BufferReader`로 데이터를 쓰고 읽으며, `OnPlayerLeft`에서 처리 권한을 넘깁니다.

## 씬 설정(월드 컨텍스트)

[02: 클릭 카운터](02-click-counter.md)와 같은 방식으로 씬을 구성하세요. Canvas에 Button을 하나 또는 두 개 배치하고, 값을 표시할 `TextMeshProUGUI`를 추가하세요. 버튼을 `OnClicked`와 `OnResetClicked`에 연결하세요. 이번에는 `NetworkedCounter` 컴포넌트를 `ClickCounter` 자리에 추가하세요.

## 코드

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

소스 파일은 `examples/06_NetworkedCounter.cs`입니다.

## 처리 권한을 한 플레이어에게 맡기기

네트워크 스크립트에서 특히 다루기 어려운 문제는 두 가지입니다. 여러 클라이언트가 동시에 상태를 바꾸면 값이 충돌하거나 서로 달라지고, 갱신 순서에 따라 마지막으로 쓴 값만 남을 수 있습니다. 또 처리 권한이 없는 클라이언트가 보낸 메시지를 다른 클라이언트가 받아들일 수도 있습니다.

이 스크립트에서는 한 플레이어에게만 상태를 변경할 권한을 줍니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 자리 표시자이며 실제 플레이어를 반환하지 않습니다. 어느 클라이언트에서든 이 결과를 `LocalPlayer.PlayerObject`와 비교하면 거짓이 나옵니다. 그래서 각 클라이언트가 직접 처리 권한을 가진 플레이어를 정합니다. `GetAuthority`는 자신과 원격 플레이어를 모두 포함하는 `Player.GetAllPlayers()`를 순회해 네트워크 ID가 가장 낮은 플레이어를 반환합니다. 네트워크 ID는 서버가 할당하고 모든 클라이언트에서 동일하므로, 메시지를 보내지 않아도 모두 같은 플레이어를 선택합니다. 목록의 순서는 클라이언트마다 다를 수 있으므로 첫 번째 항목을 고르는 대신 ID를 비교합니다.

코드에서는 네 곳에 이 방식을 적용합니다.

1. 로컬에서 값을 쓰기 전에 처리 권한을 확인합니다. `OnClicked`와 `OnResetClicked`는 `IsAuthority()`가 참일 때만 계속 실행되므로 다른 클라이언트에서 버튼을 눌러도 값이 바뀌지 않습니다.
2. 수신 메시지를 검증합니다. `HandleMessage`는 `sender`가 `GetAuthority()`의 반환값과 다르면 메시지를 버립니다.
3. 새로 들어온 플레이어에게 값을 보냅니다. `OnPlayerJoined`에서 처리 권한을 가진 플레이어가 현재 카운트 값을 브로드캐스트하면 새로 들어온 플레이어도 그 값을 받습니다.
4. 처리 권한을 넘길 때 다시 동기화합니다. `OnPlayerLeft`가 실행되는 동안 나가는 플레이어가 아직 목록에 남아 있을 수 있으므로 `IsAuthority(player)`를 호출해 그 플레이어를 `ignore` 인수로 넘깁니다. 처리 권한을 넘겨받은 클라이언트가 즉시 값을 다시 브로드캐스트하면 모두 그 값을 따릅니다.

## BufferWriter와 BufferReader로 직렬화하기

전송 형식은 다음과 같습니다.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter`는 공유 배열 풀에서 내부 배열을 빌리고, `using var`로 선언한 덕분에 메시지를 보낸 뒤 배열을 반환합니다. `Networking.SendMessage(BufferWriter, ...)`는 실제로 쓴 바이트(`writer.Span`)만 보냅니다. 수신 측의 `BufferReader`는 `ref struct`로, 호스트가 넘긴 `Span<byte>`을 복사 없이 바로 읽습니다. 데이터 형식은 [BufferReader와 BufferWriter](../api/buffer-reader-writer.md)에서 확인할 수 있습니다.

태그 바이트가 있으면 기존 파서를 그대로 두고 프로토콜을 확장할 수 있습니다. 새 메시지에 `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` 같은 태그를 정의하면 기존 핸들러는 모르는 태그를 무시합니다.

## SendType 선택

버튼 클릭은 하나씩 발생하는 이벤트입니다. 모든 클라이언트가 모든 갱신을 순서대로 받도록 `SendType.Reliable`을 사용합니다. 매 프레임의 위치처럼 연속해서 들어오는 값에는 `SendType.Unreliable`이나 `SendType.UnreliableSequenced`를 사용하세요.

## 권한 모델

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId`, `LocalPlayer.PlayerObject`는 접근 검사를 거치지 않으며 월드와 프롭 모두에 바인딩됩니다. 송신량은 VM별로 제한됩니다. 한도와 전송 유형, 수신 대상을 지정하는 방법은 [네트워킹](../networking.md)에서 확인하세요.

## 기능 확장하기

플레이어마다 카운터를 따로 두면 처리 권한을 한 명에게 맡길 필요가 없습니다. `Dictionary<short, int>`로 바꾸고 키로 `Player.GetNetworkId()`를 쓰세요. 각 플레이어가 자기 값을 브로드캐스트하게 하세요.

이 스크립트는 누군가 들어올 때 모두에게 값을 브로드캐스트합니다. 정수 하나를 보낼 때는 부담이 적습니다. 상태 데이터가 크다면 처리 권한을 가진 플레이어가 `MSG_COUNT`를 `new short[] { player.GetNetworkId() }`에만 보내도록 `OnPlayerJoined(Player player)`를 수정하세요. 이 시점에 새로 들어온 플레이어의 월드가 아직 로드 중일 수 있습니다. 더 확실하게 값을 받으려면 새로 들어온 플레이어가 자기 쪽 `Start`에서 값을 요청하게 하세요.

플레이어가 버튼을 빠르게 연달아 누른다면 `Time.time`으로 디바운스를 적용해 여러 클릭을 묶어 전송 횟수를 줄이세요. 결과를 미리 반영하는 UI를 만들려면 다른 클라이언트도 클릭을 처리 권한을 가진 플레이어에게 요청할 수 있게 하세요. 그 플레이어가 요청을 적용한 뒤 결과를 브로드캐스트합니다.

[이벤트](../events.md)에서 `OnPlayerJoined`와 `OnPlayerLeft`, `Networking.OnReceiveMessage` 델리게이트를 다룹니다. 처리 권한을 정하는 방식은 [네트워킹](../networking.md)에서 자세히 설명합니다.
