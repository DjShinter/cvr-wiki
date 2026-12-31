---
title: "06: 네트워크 카운터"
description: "인스턴스 공유 카운터입니다. 최저 네트워크 ID의 플레이어가 처리 권한을 갖고 BufferWriter로 묶은 값을 Reliable로 전송합니다."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

클릭 카운터를 확장해 인스턴스에 있는 모든 플레이어가 값을 공유하도록 만든 예제입니다. 처리 권한을 가진 플레이어 한 명이 `count`를 변경해 모두에게 전송하면 나머지 클라이언트는 그 플레이어에게서 받은 갱신 정보를 반영합니다. `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter`, `BufferReader`를 사용하며, 처리 권한을 가진 플레이어가 나갈 때 권한을 인계하는 방법도 다룹니다. 월드용 예제입니다.

## 씬 설정 [#scene-setup]

[02: 클릭 카운터](02-click-counter.md)와 마찬가지로 월드 좌표계 Canvas, Button 한두 개, 값을 표시할 `TextMeshProUGUI`를 배치합니다. 이번에는 `NetworkedCounter` 컴포넌트를 `ClickCounter` 대신 추가합니다. 레이블을 `Display`에 끌어다 놓고 버튼을 `OnClicked`와 `OnResetClicked`에 연결합니다.

## 코드 [#code]

월드용 스크립트입니다. 프롭에서도 동작합니다.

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

[/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs)에서도 다운로드할 수 있습니다.

## 처리 권한을 정하는 방식 [#the-authority-pattern]

네트워크 스크립트에서 흔히 발생하는 두 가지 문제는 모두가 상태를 변경해 값이 충돌하고 클라이언트마다 달라지는 경우와, 처리 권한이 없는 클라이언트가 보낸 갱신 정보를 다른 클라이언트가 받아들이는 경우입니다.

이 스크립트는 상태를 변경할 수 있는 플레이어를 한 명으로 제한해 두 문제를 방지합니다. `Networking.GetInstanceOwner()`를 사용하면 될 것 같지만 현재 게임 빌드에서는 실제 플레이어를 반환하지 않으므로 어느 클라이언트에서든 `LocalPlayer.PlayerObject`와 비교한 결과가 참이 되지 않습니다. 따라서 각 클라이언트에서 처리 권한을 맡을 플레이어를 직접 정합니다. `GetAuthority`는 `Player.GetAllPlayers()`가 반환하는 원격 플레이어와 로컬 플레이어 목록을 순회해 네트워크 ID가 가장 작은 플레이어를 반환합니다. 서버가 할당한 네트워크 ID는 모든 클라이언트에서 같으므로 메시지를 보내지 않아도 같은 플레이어를 선택하게 됩니다. 목록의 순서는 클라이언트마다 다르므로 첫 번째 항목을 가져오는 대신 ID를 비교합니다.

코드에서 이 판단 결과를 사용하는 곳은 네 군데입니다.

1. 로컬에서 값을 쓸 수 있는 플레이어를 제한합니다. `OnClicked`와 `OnResetClicked`는 `IsAuthority()`가 거짓이면 즉시 종료되므로 다른 클라이언트에서 버튼을 눌러도 아무 동작도 하지 않습니다.
2. 수신 메시지를 검사합니다. `HandleMessage`는 `sender`가 `GetAuthority()`의 반환값과 다른 메시지를 폐기합니다. 게임이 직접 `sender`를 설정하므로 클라이언트가 다른 플레이어인 것처럼 속일 수 없습니다.
3. 새로 들어온 플레이어에게 값을 전달합니다. 플레이어가 들어오면 모든 클라이언트에서 `OnPlayerJoined`가 실행됩니다(새로 들어온 플레이어의 클라이언트에서도 실행됩니다). 처리 권한을 가진 플레이어가 현재 카운터 값을 전송하므로 새로 들어온 플레이어도 그 값을 받습니다.
4. 처리 권한을 인계할 때 다시 동기화합니다. 이벤트가 실행되는 동안 나가는 플레이어가 목록에 남아 있을 수 있으므로 `OnPlayerLeft`는 그 플레이어를 `ignore` 인수로 넘겨 `IsAuthority(player)`를 호출합니다. 새로 처리 권한을 받은 클라이언트가 카운터 값을 즉시 전송하면 모든 클라이언트가 그 값으로 맞춰집니다.

## 메시지 직렬화 [#packing-the-message]

메시지는 태그 바이트에 이어 카운터 값을 담습니다.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter`는 공유 풀에서 빌린 바이트 버퍼에 기본 타입 값을 쓰고, `using var` 선언을 통해 메시지 전송이 끝나면 버퍼를 반환합니다. `Networking.SendMessage(BufferWriter, ...)`는 실제로 기록한 바이트만 전송합니다. 수신 측에서는 `BufferReader`가 핸들러에 전달된 `Span<byte>`에서 같은 순서로 값을 읽습니다. 끝을 넘어 읽으면 `IndexOutOfRangeException` 예외가 발생합니다. 전송 형식은 [BufferReader와 BufferWriter](../api/buffer-reader-writer.md)에 나와 있습니다.

태그 바이트를 사용하면 기존 코드를 유지하면서 프로토콜을 확장할 수 있습니다. 나중에 추가할 메시지에는 `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` 등의 값을 사용하고, 핸들러는 인식하지 못하는 태그를 무시합니다.

## 전송 유형 선택 [#choosing-a-send-type]

버튼 클릭은 개별 이벤트이므로 모든 클라이언트가 모든 갱신 정보를 순서대로 받도록 `SendType.Reliable`을 전달합니다. 이 인수를 생략하면 `SendMessage`는 `SendType.Unreliable`을 사용합니다. 매 프레임의 위치처럼 계속 전송되는 데이터에는 `Unreliable` 또는 `UnreliableSequenced`가 적합합니다.

## 제한 [#limits]

월드 전체 또는 소환된 프롭 하나에 속한 모든 스크립트는 초당 약 8 KB의 전송 한도와 최대 32 KB의 순간 전송 한도를 공유합니다. 8113바이트를 초과하는 메시지는 오류 없이 폐기됩니다. `loopback: true`를 전달하지 않으면 송신자는 자신이 보낸 메시지를 받지 않습니다. 전송 한도와 수신 대상 지정 규칙은 [네트워킹](../networking.md)에 나와 있습니다.

## 동작 범위 [#where-it-works]

월드와 프롭 모두 `Networking`을 사용할 수 있습니다. 프롭에서는 동일한 소환 프롭의 각 클라이언트 측 복사본끼리 메시지를 주고받습니다. 현재 게임 빌드에서 아바타 착용자가 보낸 메시지는 다른 플레이어에게 전달되지 않습니다([아바타 컨텍스트 예제](avatar/index.md) 참고).

## 동작 테스트 [#test-it]

Build & Test는 로컬 클라이언트에서만 월드를 로드하므로 월드를 업로드하고 두 클라이언트(다른 플레이어 또는 두 번째 계정)에서 같은 인스턴스에 들어갑니다.

1. 두 클라이언트에서 버튼을 누릅니다. 처리 권한을 가진 한 클라이언트에서만 숫자가 변경되고 두 레이블에는 같은 값이 표시됩니다.
2. 세 번째 플레이어가 들어오게 하거나 두 번째 클라이언트에서 다시 들어갑니다. 새로 들어온 플레이어의 레이블에 현재 카운터 값이 바로 표시됩니다.
3. 처리 권한을 가진 플레이어가 나갑니다. 남은 클라이언트가 처리 권한을 인계받아 카운터 값을 유지하며, 이제 그 클라이언트에서도 버튼으로 값을 변경할 수 있습니다.

레이블의 값이 서로 다르면 각 클라이언트의 게임 로그([게임 로그](/logs/))에서 `HandleMessage`의 예외를 확인합니다.

## 기능 확장 [#extending-it]

플레이어별 카운터에는 별도의 처리 권한이 필요하지 않습니다. `Dictionary<short, int>`로 바꾸고 `Player.GetNetworkId()`를 키로 사용해 각 플레이어가 자신의 카운터 값을 보내도록 구성합니다.

플레이어가 들어올 때마다 모두에게 값을 전송해도 정수 하나라면 부담이 작습니다. 상태 데이터가 크다면 `OnPlayerJoined(Player player)`에서 처리 권한을 가진 플레이어가 `MSG_COUNT`를 `new short[] { player.GetNetworkId() }`에만 보내도록 합니다. 이때 새로 들어온 플레이어는 아직 월드를 로드 중일 수 있으므로 값을 더 확실하게 받으려면 해당 클라이언트의 `Start`에서 값을 요청하도록 구성합니다.

플레이어가 빠르게 연속으로 클릭한다면 `Time.time`을 기준으로 디바운스를 적용해 메시지 수를 줄입니다. 모든 플레이어가 클릭할 수 있도록 하려면 다른 클라이언트에서 처리 권한을 가진 플레이어에게 클릭 요청을 보내고, 요청을 받은 플레이어가 클릭을 반영한 뒤 결과를 전송하도록 합니다.

[이벤트](../events.md)에는 `OnPlayerJoined`, `OnPlayerLeft`와 `Networking.OnReceiveMessage` 델리게이트가 정리되어 있으며, 처리 권한을 정하는 방식은 [네트워킹](../networking.md)에서 자세히 다룹니다.
