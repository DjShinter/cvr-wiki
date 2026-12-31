---
title: "프롭: 주사위 굴리기"
description: 프롭을 소환한 플레이어가 주사위를 굴리면 인스턴스의 모든 플레이어에게 같은 결과가 표시됩니다.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

면의 개수를 설정할 수 있는 주사위 프롭으로, 모든 플레이어에게 프롭의 상태를 동일하게 유지하는 간단한 예제입니다. 소환한 플레이어만 주사위를 굴릴 수 있습니다. 결과는 `Reliable` 메시지로 전송하며, 각 클라이언트는 프롭을 소환한 플레이어의 결과만 받아들입니다. 프롭이 늦게 로드된 클라이언트에서는 소환한 플레이어에게 현재 주사위 눈을 요청합니다.

## 씬 설정 [#scene-setup]

1. `CVR Spawnable` 컴포넌트가 있는 프롭 루트를 만들고 `DiceRoller` 컴포넌트를 추가합니다.
2. 루트 아래에 월드 좌표계의 `Canvas`와 주사위 눈을 표시할 `TextMeshProUGUI`를 추가하고 `Face Label`에 드래그해 연결합니다. 필요하면 `Status Label`에 연결할 레이블도 추가합니다.
3. `Sides`(기본값 `6`)를 설정합니다.
4. 플레이어가 주사위를 굴릴 수 있도록 Canvas에 `Button`을 추가하고 On Click ()에서 `Roll()`을 호출하거나, 콜라이더에 `CVR Interactable`을 추가하고 액션의 Method Call 작업에서 `DiceRoller.Roll`을 호출하도록 합니다. 두 방식 모두 `Roll`을 `public`으로 선언하고 `[ExternallyVisible]`을 붙여야 합니다(이유는 [Unity 이벤트 재연결](../../unity-events-rewiring.md)에 나와 있습니다).

## 핵심 코드 [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

`UnityEngine.Random`은 네임스페이스까지 명시합니다. `using System;`을 쓰면 `System.Random`도 유효 범위에 들어오기 때문입니다.

## 메시지 프로토콜 [#message-protocol]

| 태그 | 이름 | 전송 경로 | 페이로드 |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | 소환한 플레이어가 모두에게 또는 요청자 한 명에게 전송 | 주사위 눈(`int`) |
| 2 | `MSG_REQUEST` | 프롭을 보는 플레이어가 소환한 플레이어에게 전송 | 없음 |

## 소환한 플레이어에게 상태 변경 권한을 두는 이유 [#why-the-spawner-decides]

프롭은 이를 보는 모든 플레이어의 씬에 존재하지만, 상태는 프롭을 소환한 플레이어만 변경해야 합니다. 각 클라이언트에서 따로 주사위를 굴리면 서로 다른 눈이 표시됩니다. 소환한 플레이어만 주사위를 굴리고 결과를 전송하면 모두에게 같은 눈이 표시되며, 수신할 때 송신자를 확인하면 다른 플레이어가 결과를 위조하는 것을 막을 수 있습니다. 메시지의 송신자는 게임이 지정하며 메시지 자체에 의해 결정되지 않으므로 신뢰할 수 있습니다.

## 나중에 프롭을 로드한 플레이어 [#late-viewers]

주사위를 굴린 뒤 인스턴스에 입장한 플레이어는 소환한 플레이어보다 프롭을 늦게 로드합니다. 따라서 해당 클라이언트에 프롭이 생기기 전에 결과가 전송된 상태입니다. 수신 준비 시점을 추측할 필요 없이 늦게 로드한 쪽에서 결과를 요청합니다. `Start`에서 프롭을 소환하지 않은 플레이어의 클라이언트는 소환한 플레이어의 네트워크 ID로 `MSG_REQUEST`를 보내고 소환한 쪽은 요청을 보낸 플레이어에게만 `MSG_RESULT`로 응답합니다. 수신 측 프롭 자체에서 요청을 보내므로 해당 프롭의 스크립트가 실행되기 시작한 뒤에만 요청이 도착할 수 있습니다.

## 동작 범위 [#where-it-works]

프롭용 스크립트입니다. 월드 전용 기능이 없어 월드에서도 빌드하고 실행할 수 있지만, 월드에서는 `WasmUtils.GetOwnerContext()`가 `Any`를 반환하고 모든 클라이언트에서 `IsSpawner()`가 false가 됩니다. [06: 네트워크 카운터](../06-networked-counter.md)처럼 자체적으로 처리 권한을 정하는 검사로 소환한 플레이어 검사를 대체하기 전까지는 아무도 주사위를 굴릴 수 없습니다. 현재 게임 빌드에서는 아바타에서 실행할 수 없습니다([아바타 컨텍스트 예제](../avatar/index.md)). 프롭의 Scripts 콘텐츠 필터에서 실행을 허용한 플레이어의 클라이언트에서만 스크립트가 실행됩니다. 기본적으로 소환한 플레이어와 그 친구들에게 허용되며, 나머지 플레이어에게는 스크립트 없이 주사위만 표시되고 굴린 결과는 보이지 않습니다.

## 동작 테스트 [#test-it]

현재 게임 빌드에서는 Build & Test로 프롭을 소환할 수 없습니다(ChilloutVR에 "Loading local test prop"이 표시되지만 아무것도 나타나지 않습니다). 프롭을 업로드한 뒤 로컬 클라이언트에서 소환하면 주사위 굴리기 동작을 확인할 수 있습니다. 동기화를 확인하려면 친구인 플레이어의 클라이언트나 프롭의 Scripts 필터가 Show로 설정된 두 번째 클라이언트에서 같은 인스턴스에 입장합니다. 이 조건을 충족하지 않으면 두 번째 클라이언트에 스크립트가 로드되지 않습니다.

1. 첫 번째 클라이언트에서 주사위를 소환하고 굴립니다. 양쪽 클라이언트에 같은 눈이 표시됩니다.
2. 두 번째 클라이언트에서 주사위를 굴립니다. 상태 표시줄에 "only the spawner can roll"이 표시되고 결과는 바뀌지 않습니다.
3. 두 번째 클라이언트에서 다시 입장합니다. 프롭이 로드되자마자 마지막 주사위 눈이 표시됩니다.

## 구현 시 주의 사항 [#tips-and-common-mistakes]

`WasmUtils.GetOwnerContext()`로 프롭을 소환한 플레이어인지 확인하고, `MSG_RESULT`를 받을 때마다 송신자가 `Prop.GetCurrentProp().GetSpawner()`로 반환되는 플레이어인지 검사합니다. 상태를 바꾸는 메시지 중 하나라도 송신자 검사를 생략하면 다른 플레이어가 상태를 바꿀 수 있습니다. 페이로드도 검사합니다. 핸들러는 `1..sides` 범위 밖의 눈을 무시합니다. 주사위 굴리기처럼 개별적으로 발생하는 이벤트에는 `Reliable` 전송 유형이 적합합니다. 플레이어가 직접 굴릴 때 발생하는 이벤트이므로 매 `Update`마다 전송할 필요 없이 한 번 굴릴 때 한 번만 보냅니다. 요청에 응답할 때는 `new short[] { sender.GetNetworkId() }`로 수신자를 지정해 전체가 아닌 요청자에게만 응답합니다.

`Prop.Destroy()`는 프롭을 소환한 플레이어의 클라이언트에서만 동작하며, 다른 플레이어의 클라이언트에서는 예외가 발생합니다.

`Random.Range`의 범위에 주의합니다. 정수 오버로드는 `min`을 포함하고 `max`는 제외합니다. 따라서 `Random.Range(1, 7)`은 1부터 6까지의 값을 반환하며, 예제에서는 이 때문에 `sides + 1`을 사용합니다.

## 검증기 [#validator]

스크립트를 [검증기](../../validator.mdx)에 붙여 넣고 Prop 컨텍스트를 선택합니다. 월드 전용 기능을 사용하지 않으므로 World에서도 검증을 통과합니다.

## 기능 확장 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 주사위 굴리기 | 주사위 N개를 굴려 결과를 `byte[]`로 전송합니다. `BufferWriter.Write(byte[])`는 길이도 함께 기록합니다. |
| 물리 시뮬레이션 주사위 | 클릭으로 결과를 정하는 방식 대신 물리 시뮬레이션으로 주사위를 굴리고 멈췄을 때 윗면의 눈을 읽습니다. |
| 눈 전환 애니메이션 | 결과를 표시하기 전에 눈의 레이블을 200 ms 동안 차례로 바꿉니다. |
| 주사위 결과 기록 | 최근 결과 10개를 링 버퍼에 보관하고 두 번째 레이블에 표시합니다. |

## 전체 소스 [#full-source]

프롭용 스크립트입니다. [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs)에서 다운로드할 수도 있습니다.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## 관련 문서 [#related]

프롭에서 사용할 수 있는 기능은 [프롭 컨텍스트](/wasm/examples/prop/), 프롭 이벤트의 시그니처는 [이벤트](../../events.md#prop-events), `SendType`과 수신자 지정 방법은 [네트워킹](../../networking.md)에 나와 있습니다.
