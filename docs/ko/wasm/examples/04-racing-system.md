---
title: "04: 랩 기록을 재는 레이스 시스템"
description: "정해진 순서의 체크포인트, 랩 카운터, 최고 랩 기록, HUD, 초기화 기능을 갖춘 월드 레이스 시스템입니다."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

이 예제에서는 비헤이비어 두 개를 연결해 월드에서 여러 랩을 도는 레이스를 만듭니다. 각 체크포인트의 트리거 영역에 있는 `Checkpoint`는 `OnPlayerTriggerEnter` 게임 이벤트로 로컬 플레이어의 통과를 감지하고, 하나의 `RaceController`에 알려 줍니다. 컨트롤러는 통과 순서를 확인하고 현재 랩과 최고 랩 기록을 관리하며 TMP HUD를 갱신합니다.

## 씬 설정(월드 컨텍스트)

1. 트랙의 오브젝트 계층을 만드세요. 월드에 루트 GameObject `Race`를 만들고 `RaceController`를 붙인 뒤, 트랙의 각 체크포인트에 대응하는 자식 GameObject `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ...를 만드세요. 각 체크포인트 GameObject에 `BoxCollider`나 다른 기본 형태의 콜라이더를 추가하세요. `Is Trigger = true`로 설정하고 플레이어가 그 안을 지나가도록 크기를 조정한 뒤 `Checkpoint` 컴포넌트를 추가하세요. `Race Controller`에는 트랙 루트를 지정하세요. `Index`는 출발선 겸 결승선에 `0`을 지정하고, 한 랩에서 통과하는 순서대로 나머지 체크포인트에 `1`, `2`, ...를 지정하세요.

2. HUD를 추가하세요. 트랙 루트나 트랙 근처의 빌보드에 월드 좌표계로 렌더링하는 `Canvas`를 배치하세요. 그 아래에 현재 랩, 시간, 최고 랩 기록을 표시할 `TextMeshProUGUI`를 추가하세요. 상태 메시지도 표시하려면 텍스트 컴포넌트를 하나 더 만드세요. 각 컴포넌트를 `lapLabel`, `timeLabel`, `bestLabel`, `statusLabel` 순서에 맞게 `RaceController`에 연결하세요. 출발선 겸 결승선을 첫 항목에 넣고, 통과하는 순서대로 체크포인트 컴포넌트를 `orderedCheckpoints`에 끌어다 놓으세요. 총 랩 수인 `totalLaps`도 설정하세요. 기본값은 `3`입니다.

3. 월드 루트에 `CCKWasmProjectDescriptor`를 추가하세요.

## Checkpoint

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

WASM 비헤이비어에서는 플레이어 콜라이더가 Unity의 `OnTriggerEnter(Collider)`로 전달되지 않습니다. `LocalPlayer`나 `NetworkPlayer` 태그가 붙은 콜라이더가 트리거에 들어가면 `WasmRuntimeBehaviour`는 Unity 이벤트를 건너뛰고 해당 비헤이비어의 `OnPlayerTriggerEnter(Player)` 게임 이벤트로 전달합니다. 시그니처는 [이벤트](../events.md)에서 확인할 수 있습니다. 이벤트가 비헤이비어별로 전달되므로 `this.index`만 넘겨도 `RaceController`가 어느 체크포인트를 통과했는지 알 수 있습니다. 스크립트는 로컬 플레이어의 통과만 처리합니다.

## RaceController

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

`Update`는 화면에 표시할 100분의 1초 단위의 값이 바뀔 때만 시간 레이블을 갱신해 TMP 텍스트 쓰기 횟수를 줄입니다.

## 상태 머신

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| 이전 상태 | 조건 | 다음 상태 | 변경 사항 |
| --- | --- | --- | --- |
| 대기(`raceActive`와 `raceFinished`가 모두 거짓) | 플레이어가 체크포인트 0을 통과합니다. | 레이스 중 | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| 레이스 중 | 플레이어가 다음 체크포인트(1부터 N-1까지)를 통과합니다. | 레이스 중 | `expectedIndex`가 다음 체크포인트로 넘어갑니다. |
| 레이스 중 | `expectedIndex`가 0인 상태에서 플레이어가 체크포인트 0을 통과합니다. | 랩 완료 | 이번 랩이 더 빨랐다면 `bestLapTime`을 갱신합니다. |
| 랩 완료 | `currentLap`이 `totalLaps`보다 작습니다. | 레이스 중 | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| 랩 완료 | `currentLap`이 `totalLaps`와 같습니다. | 완주 | `raceFinished = true`, `raceActive = false` |

순서에 맞지 않는 체크포인트를 통과하면 상태 메시지(`"Missed checkpoint N -- go back!"`)가 표시되며 현재 랩은 계속 진행됩니다. 규칙을 더 엄격하게 적용하려면 `ReportCheckpoint`를 수정해 랩을 초기화하거나 해당 랩의 기록을 무효로 처리하세요.

## 권한 모델

호스트는 접근 검사 없이 `OnPlayerTriggerEnter`를 트리거에 붙은 비헤이비어에 바로 전달합니다. `LocalPlayer.PlayerObject`도 접근 검사를 하지 않습니다. TMP 텍스트에 쓰려면 레이블이 스크립트와 같은 콘텐츠(범위 `Self`) 안에 있어야 합니다. 이 예제의 레이블은 같은 월드 안에 있으므로 쓸 수 있습니다.

## 클라이언트별로 레이스를 처리하는 이유

`ReportCheckpoint`는 로컬 플레이어의 통과에만 반응합니다. 각 클라이언트가 자체 타이머로 레이스 시간을 재며 상태 동기화는 하지 않습니다. 플레이어가 체크포인트를 통과했는지는 그 플레이어의 클라이언트에서 확정하므로, 클라이언트 사이에서 처리 순서나 판정 권한을 조율할 필요가 없습니다.

멀티플레이어 순위표를 만들려면 마지막 랩을 마칠 때 완주를 알리는 `Reliable` 메시지를 `WasmScripting.Networking.SendMessage`로 보내세요. 각 클라이언트에서 메시지를 모아 별도의 레이블에 표시하세요. 송수신 방법은 [네트워킹](../networking.md)에서 확인할 수 있습니다.

## 기능 확장하기

| 추가 기능 | 구현 방법 |
| --- | --- |
| 고스트 모드 | 최고 기록을 세운 랩의 `LocalPlayer.CharacterController.GetPosition()` 반환값을 `FixedUpdate`마다 링 버퍼에 기록하세요. 다음 시도에서 반투명한 고스트 GameObject로 해당 움직임을 재생하세요. |
| 카운트다운 | `raceActive`를 참으로 바꾸기 전에 `Time.time`의 차이로 3, 2, 1, GO를 표시하는 단계를 추가하세요. `LocalPlayer.CharacterController.SetImmobilized(true)`를 호출하면 GO까지 플레이어를 출발 위치에 고정할 수 있습니다. |
| 구간 기록 | 각 체크포인트에서 `Time.time - lapStartTime`을 기록하고 최고 기록과의 차이를 `+/-`로 표시하세요. |
| 재시작 버튼 | 월드 좌표계의 UI 버튼을 만들고 `OnClick ()`에 `RaceController.ResetRace()`를 연결하세요. |

재시작 버튼을 추가할 때 빌드에서 `OnClick ()` 항목을 어떻게 처리하는지는 [UnityEvent를 스크립트 메서드에 연결하기](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)에서 확인할 수 있습니다.
