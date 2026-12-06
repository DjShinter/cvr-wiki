---
title: "04: 랩과 기록을 관리하는 레이스 시스템"
description: "체크포인트 통과 순서를 확인하고, 랩 수와 최고 랩 기록을 HUD에 표시하며, 레이스를 초기화할 수 있는 월드 예제입니다."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

월드에서 여러 랩을 도는 레이스를 두 비헤이비어로 구현한 예제입니다. 체크포인트마다 트리거에 연결된 `Checkpoint`는 `OnPlayerTriggerEnter` 게임 이벤트로 로컬 플레이어가 통과했는지 확인해 공통 `RaceController`에 알립니다. 컨트롤러는 체크포인트를 순서대로 통과했는지 확인하면서 현재 랩과 최고 랩 기록을 관리하고 TMP HUD를 갱신합니다.

## 씬 설정 (월드 컨텍스트) [#scene-setup-world-context]

1. 월드에 트랙의 루트 게임 오브젝트 `Race`를 만들고 `RaceController`를 추가한 뒤, 트랙에 배치할 체크포인트마다 자식 게임 오브젝트를 하나씩 만들어 `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` 등의 이름을 지정합니다. 각 체크포인트에는 `BoxCollider` 또는 다른 기본 형태의 콜라이더를 추가하고 `Is Trigger = true`로 설정한 뒤, 플레이어가 안을 통과할 수 있도록 크기를 맞추고 `Checkpoint` 컴포넌트를 추가합니다. `Race Controller`에는 트랙 루트를 연결하고, `Index`는 출발선과 결승선을 겸하는 체크포인트에 `0`, 나머지에 한 랩의 통과 순서대로 `1`, `2` 등을 지정합니다.

2. 트랙 루트나 트랙 근처의 빌보드에 월드 좌표계로 렌더링되는 `Canvas`를 배치합니다. 그 아래에 현재 랩, 경과 시간, 최고 랩 기록을 표시할 `TextMeshProUGUI`를 각각 만들고, 상태 메시지도 표시하려면 하나를 더 추가합니다. 각 레이블을 `lapLabel`, `timeLabel`, `bestLabel`, `statusLabel`에 맞춰 `RaceController`에 연결합니다. 출발선 겸 결승선부터 통과 순서대로 체크포인트 컴포넌트를 `orderedCheckpoints`에 끌어다 놓고, `totalLaps`에 총 랩 수를 지정합니다. 기본값은 `3`입니다.

3. 월드 루트에 `CCKWasmProjectDescriptor`를 배치합니다.

## Checkpoint [#checkpoint]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

WASM 비헤이비어에서 플레이어 콜라이더는 Unity의 `OnTriggerEnter(Collider)`에 전달되지 않습니다. `LocalPlayer` 또는 `NetworkPlayer` 태그가 붙은 콜라이더가 트리거에 들어오면 `WasmRuntimeBehaviour`는 Unity 이벤트를 건너뛰고 해당 비헤이비어에 `OnPlayerTriggerEnter(Player)` 게임 이벤트를 전달합니다. 이 이벤트의 시그니처는 [이벤트](../events.md)에 나와 있습니다. 이벤트를 받는 비헤이비어가 체크포인트마다 따로 있으므로, `this.index`만 넘겨도 `RaceController`가 어느 체크포인트를 통과했는지 구분할 수 있습니다. 스크립트는 이 가운데 로컬 플레이어가 통과한 경우만 처리합니다.

## RaceController [#racecontroller]

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

`Update`는 표시되는 시간이 100분의 1초 단위에서 달라질 때만 시간 레이블에 새 값을 써서 TMP 텍스트 갱신 횟수를 줄입니다.

## 상태 머신 [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| 이전 상태 | 전환 조건 | 다음 상태 | 변경 사항 |
| --- | --- | --- | --- |
| 대기 (`raceActive`와 `raceFinished`가 모두 거짓) | 플레이어의 체크포인트 0 통과 | 레이스 중 | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| 레이스 중 | 플레이어가 순서에 맞는 체크포인트(1부터 N-1까지)를 통과 | 레이스 중 | `expectedIndex`가 다음에 통과할 체크포인트를 가리킵니다. |
| 레이스 중 | `expectedIndex`가 0일 때 플레이어가 체크포인트 0을 통과 | 랩 완료 | 이번 랩이 기존 최고 기록보다 빠르면 `bestLapTime`을 갱신합니다. |
| 랩 완료 | `currentLap`이 `totalLaps` 미만 | 레이스 중 | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| 랩 완료 | `currentLap`과 `totalLaps`가 같음 | 완주 | `raceFinished = true`, `raceActive = false` |

정해진 순서와 다른 체크포인트를 지나면 상태 메시지(`"Missed checkpoint N -- go back!"`)가 표시되지만 랩은 초기화되지 않습니다. 통과 순서를 더 엄격히 적용하려면 `ReportCheckpoint`를 수정해 이때 현재 랩을 초기화하거나 랩 기록을 무효로 처리합니다.

## 권한 모델 [#permission-model]

호스트는 접근 검사 없이 `OnPlayerTriggerEnter`를 트리거의 비헤이비어에 직접 전달하며, `LocalPlayer.PlayerObject`를 읽을 때도 접근 검사가 없습니다. TMP 텍스트를 바꾸려면 레이블이 스크립트와 같은 콘텐츠(범위 `Self`)에 속해야 하며, 이 예제에서는 둘이 같은 월드에 있으므로 해당 조건을 충족합니다.

## 클라이언트별 레이스 처리 [#why-this-is-client-local]

`ReportCheckpoint`는 로컬 플레이어가 통과했을 때만 호출되며, 각 클라이언트가 레이스 시간을 따로 재고 상태는 동기화하지 않도록 구성했습니다. 플레이어의 체크포인트 통과 여부는 해당 플레이어의 클라이언트에서 판정하므로 클라이언트 간에 처리 순서나 처리 권한을 조율할 필요가 없습니다.

멀티플레이어 순위표를 추가하려면 마지막 랩을 마칠 때 완주를 알리는 `Reliable` 메시지를 `WasmScripting.Networking.SendMessage`로 보내고, 각 클라이언트에서 받은 메시지를 모아 별도 레이블에 표시합니다. 메시지 송수신 방법은 [네트워킹](../networking.md)에 나와 있습니다.

## 기능 확장 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 고스트 모드 | 최고 랩 기록을 세운 주행의 `LocalPlayer.CharacterController.GetPosition()` 반환값을 `FixedUpdate`마다 링 버퍼에 기록해 두었다가, 다음 시도에서 반투명한 고스트 게임 오브젝트의 움직임으로 재생합니다. |
| 카운트다운 | `raceActive`가 참이 되기 전에 `Time.time` 값의 차이로 경과 시간을 계산해 3, 2, 1, GO를 표시하는 단계를 추가합니다. `LocalPlayer.CharacterController.SetImmobilized(true)`로 GO가 표시될 때까지 플레이어를 출발 위치에 고정할 수 있습니다. |
| 구간 기록 | 각 체크포인트를 통과할 때 `Time.time - lapStartTime`을 기록하고, 최고 기록과 비교해 빠르거나 늦은 정도를 `+/-`로 표시합니다. |
| 재시작 버튼 | 월드 좌표계에 표시되는 UI 버튼을 추가하고 `OnClick ()`에서 `RaceController.ResetRace()`를 호출하도록 연결합니다. |

재시작 버튼의 `OnClick ()` 항목을 빌드에서 처리하는 방식은 [UnityEvent UI 바인딩으로 호출할 수 있는 스크립트 이벤트](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)에 나와 있습니다.
