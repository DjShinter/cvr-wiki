---
title: "프롭: 주사위"
description: 프롭을 소환한 플레이어만 주사위를 굴릴 수 있으며, 같은 인스턴스에 있는 모든 플레이어에게 같은 눈이 표시됩니다.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

이 예제는 면의 개수를 설정할 수 있는 주사위 프롭으로, 모든 클라이언트에서 프롭의 상태를 동기화하는 방법을 보여 줍니다. 프롭을 소환한 플레이어만 주사위를 굴릴 수 있습니다. 결과는 `Reliable`로 전송하며, 받는 쪽에서는 소환한 플레이어가 보낸 메시지만 받아들입니다. 프롭을 뒤늦게 로드한 클라이언트는 소환한 플레이어에게 현재 주사위 눈을 요청합니다. 로컬 플레이어가 프롭을 소환했는지는 `WasmUtils.GetOwnerContext()`로 확인합니다.

## 프롭 루트의 씬 설정 [#scene-setup-prop-root]

프롭의 루트 게임 오브젝트에 `DiceRoller` 컴포넌트를 추가하고, 주사위 눈을 표시할 자식 오브젝트에 `TextMeshProUGUI`를 넣어 `faceLabel`에 연결합니다. 동작 상태도 표시하려면 TMP 텍스트를 하나 더 만들어 `statusLabel`에 연결합니다.

`Button`을 추가해 `OnClick ()`에서 `Roll()`을 호출하도록 연결하거나, `CVRInteractable`의 `MethodCall` 작업으로 같은 메서드를 호출하도록 설정합니다. UnityEvent에서 호출할 수 있도록 `Roll`을 `public`으로 선언하고 `[ExternallyVisible]`을 붙입니다. UnityEvent 호출 대상에 이 두 조건이 필요한 이유는 [Unity 이벤트 재연결](../../unity-events-rewiring.md)에서 설명합니다.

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

`UnityEngine.Random`은 네임스페이스까지 적어, `using System;`으로 같은 유효 범위에 들어오는 `System.Random`과 구분합니다.

## 메시지 프로토콜 [#message-protocol]

| 태그 | 이름 | 전송 경로 | 페이로드 |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | 프롭을 소환한 플레이어가 전체 또는 요청자 한 명에게 전송 | 주사위 눈(`int`) |
| 2 | `MSG_REQUEST` | 프롭을 보는 플레이어가 소환한 플레이어에게 전송 | 없음 |

## 프롭을 소환한 플레이어의 상태 변경 권한 [#why-spawner-authoritative]

프롭은 이를 보는 모든 플레이어의 씬에 있지만, 프롭을 소환한 플레이어만 상태를 바꿔야 합니다. 클라이언트마다 주사위를 따로 굴리면 서로 다른 눈이 나올 수 있으므로, 소환한 플레이어가 한 번 굴린 결과를 브로드캐스트해 모두에게 같은 눈을 보여 줍니다. 결과를 받을 때 송신자를 확인하면 다른 플레이어가 주사위 결과를 위조하는 것도 막을 수 있습니다.

## 늦게 입장한 플레이어의 재동기화 [#late-viewer-re-sync]

주사위를 굴린 뒤 인스턴스에 들어온 플레이어는 프롭을 늦게 로드하므로, 결과가 브로드캐스트될 때는 수신 측 VM이 아직 없습니다. 소환한 쪽에서 수신 준비 시점을 짐작할 필요 없이, 프롭을 늦게 로드한 쪽이 직접 결과를 요청합니다. 프롭을 소환하지 않은 플레이어의 클라이언트는 `Start`에서 소환한 플레이어의 네트워크 ID로 `MSG_REQUEST`를 보내고, 소환한 쪽은 요청을 보낸 플레이어에게만 `MSG_RESULT`로 응답합니다. 요청은 결과를 받을 쪽의 VM에서 보내므로, 그 VM이 응답을 받을 준비가 된 뒤에야 소환한 쪽에 도착합니다.

## 구현 요령과 흔한 실수 [#tips-and-common-mistakes]

`WasmUtils.GetOwnerContext()`로 로컬 플레이어가 프롭을 소환했는지 확인하고, `MSG_RESULT`를 받을 때마다 송신자가 `Prop.GetCurrentProp().GetSpawner()`가 반환한 플레이어와 일치하는지 검사합니다. 상태를 바꾸는 메시지 중 하나라도 송신자 검사를 건너뛰면 다른 플레이어가 프롭의 상태를 바꿀 수 있습니다. 페이로드에 담긴 값도 검사하며, 핸들러는 `1..sides` 범위를 벗어나는 눈을 무시합니다. 주사위 굴리기처럼 개별적으로 발생하는 이벤트에는 `Reliable` 전송이 적합하며, 플레이어가 직접 굴릴 때 발생하는 이벤트이므로 매 `Update`에서 보내지 않고 한 번 굴릴 때마다 한 번만 보냅니다. 요청에 응답할 때는 `new short[] { sender.GetNetworkId() }`로 수신자를 지정해 요청을 보낸 플레이어에게만 결과를 보냅니다.

`prop.Destroy()`는 소유자 컨텍스트가 `Self`인 경우에만 호출할 수 있으므로, 프롭을 소환한 플레이어의 VM에서는 동작하지만 다른 플레이어의 클라이언트에서는 예외가 발생합니다.

`Random.Range`의 정수 오버로드는 반환 범위에 `min`을 포함하지만 `max`는 포함하지 않습니다. 따라서 `Random.Range(1, 7)`은 1부터 6까지의 값 중 하나를 반환하며, 예제에서는 마지막 면의 눈까지 나오도록 상한에 `sides + 1`을 넘깁니다.

## 검증기 [#validator]

`DiceRoller.cs`를 [검증기](../../validator.mdx)에 붙여 넣은 뒤 **Prop** 컨텍스트를 선택합니다. 이 스크립트는 월드 전용 기능을 쓰지 않으므로 **World** 컨텍스트에서도 검증을 통과합니다.

## 기능 확장 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 주사위 굴리기 | 주사위 N개를 굴린 결과를 `byte[]`로 보냅니다. `BufferWriter.Write(byte[])`는 배열의 길이도 함께 기록합니다. |
| 물리 시뮬레이션 주사위 | 클릭으로 결과를 정하는 동작을 물리 시뮬레이션으로 주사위를 굴리는 동작으로 바꾸고, 주사위가 멈추면 윗면의 눈을 읽습니다. |
| 주사위 눈 전환 애니메이션 | 레이블에 표시되는 눈을 200 ms 동안 차례로 바꾼 뒤 최종 결과를 표시합니다. |
| 주사위 결과 기록 | 가장 최근에 나온 결과 10개를 링 버퍼에 보관하고 별도의 레이블에 표시합니다. |

## 전체 소스 [#full-source]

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

프롭에서 쓸 수 있는 기능은 [프롭 컨텍스트](/wasm/examples/prop/)에, 프롭 이벤트의 시그니처는 [이벤트](../../events.md#prop-events)에 정리되어 있습니다. `SendType`과 메시지의 수신자를 지정하는 방법은 [네트워킹](../../networking.md)에서 다룹니다.
