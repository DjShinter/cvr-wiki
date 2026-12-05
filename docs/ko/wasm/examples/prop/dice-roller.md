---
title: "프롭: 주사위 굴리기"
description: 소환한 플레이어가 주사위를 굴리면 인스턴스에 있는 모든 플레이어가 같은 결과를 보는 프롭입니다.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

면 수를 설정할 수 있는 주사위 프롭으로, 모든 클라이언트에서 프롭 상태를 같게 유지하는 방법을 보여 주는 짧은 예제입니다. 프롭을 소환한 플레이어만 주사위를 굴릴 수 있습니다. 결과는 `Reliable`로 보내고, 다른 클라이언트는 프롭을 소환한 플레이어의 메시지만 받아들입니다. 프롭을 나중에 로드한 클라이언트는 현재 나온 눈을 소환한 플레이어에게 요청합니다. 프롭을 소환한 플레이어인지는 `WasmUtils.GetOwnerContext()`로 확인합니다.

## 씬 설정(프롭 루트)

프롭의 루트 GameObject에 `DiceRoller` 컴포넌트를 추가하세요. 나온 눈을 표시할 자식 `TextMeshProUGUI`를 만들고 `faceLabel`에 연결하세요. 동작 상태를 표시하려면 TMP 텍스트를 하나 더 만들어 `statusLabel`에 연결하세요.

`Button`을 추가하고 `OnClick ()`에서 `Roll()`을 호출하도록 연결하세요. `CVRInteractable`을 추가하고 `MethodCall` 작업으로 같은 메서드를 호출해도 됩니다. UnityEvent에서 호출하는 `Roll`은 `public`으로 선언하고 `[ExternallyVisible]`을 붙여야 합니다. 그 이유는 [Unity 이벤트 재연결](../../unity-events-rewiring.md)에서 설명합니다.

## 코드에서 볼 부분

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

`UnityEngine.Random`은 이름을 줄이지 않고 그대로 씁니다. `using System;`으로 `System.Random`도 같은 유효 범위에 들어오기 때문입니다.

## 메시지 프로토콜

| 태그 | 이름 | 송신자와 수신자 | 페이로드 |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | 소환한 플레이어에서 모두에게 또는 요청자 한 명에게 | 나온 눈(`int`) |
| 2 | `MSG_REQUEST` | 프롭을 보는 플레이어에서 소환한 플레이어에게 | 없음 |

## 소환한 플레이어만 결과를 정하는 이유

프롭은 이를 로드한 모든 플레이어의 씬에 있지만, 상태는 프롭을 소환한 플레이어만 바꿔야 합니다. 클라이언트마다 따로 굴리면 플레이어마다 다른 눈이 나올 수 있습니다. 소환한 플레이어가 한 번 굴려 결과를 브로드캐스트하면 모두가 같은 눈을 봅니다. 수신할 때 송신자를 확인하면 다른 플레이어가 결과를 위조하는 것도 막을 수 있습니다.

## 나중에 들어온 플레이어의 재동기화

주사위를 굴린 뒤 인스턴스에 들어온 플레이어는 소환한 플레이어보다 늦게 프롭을 로드합니다. 결과를 브로드캐스트했을 때 수신 측 VM은 아직 만들어지지 않은 상태입니다. 그래서 나중에 로드한 쪽이 수신할 준비가 되면 결과를 요청합니다. 소환한 플레이어가 아닌 클라이언트는 `Start`에서 소환한 플레이어의 네트워크 ID로 `MSG_REQUEST`를 보냅니다. 소환한 플레이어는 요청한 상대에게만 `MSG_RESULT`로 응답합니다. 수신 측 VM에서 요청을 보내므로 응답을 받을 준비가 된 뒤에야 요청이 도착합니다.

## 팁과 자주 하는 실수

`WasmUtils.GetOwnerContext()`로 자신이 프롭을 소환한 플레이어인지 확인하세요. `MSG_RESULT`를 받을 때마다 송신자가 `Prop.GetCurrentProp().GetSpawner()`와 같은지도 확인하세요. 상태를 바꾸는 메시지에서 송신자를 확인하지 않으면 다른 플레이어가 상태를 바꿀 수 있습니다. 페이로드도 검사하세요. 핸들러는 `1..sides` 범위를 벗어난 눈을 무시합니다. 주사위 굴리기처럼 한 번씩 일어나는 이벤트에는 `Reliable`이 적합합니다. 사용자가 굴릴 때마다 한 번만 보내면 되므로 매 `Update`에서 보낼 필요는 없습니다. 요청에 응답할 때는 `new short[] { sender.GetNetworkId() }`로 수신자를 지정해 요청한 플레이어에게만 보내세요.

`prop.Destroy()`를 호출하려면 소유자 컨텍스트가 `Self`여야 합니다. 프롭을 소환한 플레이어의 VM에서만 호출할 수 있으며, 다른 클라이언트에서 호출하면 예외가 발생합니다.

`Random.Range`의 범위에 주의하세요. 정수 오버로드는 `min`을 포함하고 `max`를 제외합니다. 따라서 `Random.Range(1, 7)`은 1부터 6까지 반환하며, 예제에서는 상한에 `sides + 1`을 사용합니다.

## 검증기

`DiceRoller.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **Prop** 컨텍스트를 선택하세요. 월드 전용 기능을 사용하지 않으므로 **World**에서도 검증을 통과합니다.

## 더 해보기

| 추가 기능 | 구현 방법 |
| --- | --- |
| 주사위 여러 개 굴리기 | 주사위 N개를 굴리고 결과를 `byte[]`로 보내세요. `BufferWriter.Write(byte[])`가 배열 길이를 함께 씁니다. |
| 물리 주사위 | 클릭으로 눈을 정하는 대신 물리 효과로 주사위를 굴리고, 멈추면 위쪽 면의 눈을 읽으세요. |
| 숫자가 바뀌는 애니메이션 | 결과를 표시하기 전에 200 ms 동안 레이블의 눈을 차례로 바꿔 보세요. |
| 굴린 기록 | 최근 결과 10개를 링 버퍼에 담아 별도의 레이블에 표시하세요. |

## 전체 소스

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

## 관련 문서

프롭에서 사용할 수 있는 기능은 [프롭 컨텍스트](/wasm/examples/prop/)에서, 프롭 이벤트의 시그니처는 [이벤트](../../events.md#prop-events)에서 확인하세요. `SendType`과 수신자 지정 방법은 [네트워킹](../../networking.md)에서 설명합니다.
