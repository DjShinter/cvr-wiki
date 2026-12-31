---
title: "04: 랩 레이싱 시스템"
description: "순서가 정해진 체크포인트, 랩 카운터, 최고 랩 기록, HUD와 초기화 기능을 갖춘 월드 레이싱 시스템입니다."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

두 스크립트를 연동해 월드에 랩 레이스를 구현하는 예제입니다. 각 체크포인트의 트리거 영역에 배치한 `Checkpoint`는 로컬 플레이어가 통과하면 이를 알리고, 하나의 `RaceController`가 통과 순서와 랩 수, 랩 기록을 관리하며 TextMeshPro HUD를 갱신합니다. 트리거에 들어온 플레이어를 감지하고 스크립트 간에 메서드를 호출하는 방법을 익힐 수 있습니다.

## 씬 설정 [#scene-setup]

1. 월드에 `Race` 게임 오브젝트를 만들고 `RaceController`를 추가합니다.
2. 체크포인트마다 `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`와 같은 자식 게임 오브젝트를 만듭니다. 각 오브젝트에 `BoxCollider`(또는 다른 콜라이더)를 추가한 뒤 Is Trigger를 켜고 플레이어가 통과할 수 있도록 크기를 조절합니다. `Checkpoint` 컴포넌트도 추가합니다. 콜라이더와 `Checkpoint`는 같은 게임 오브젝트에 있어야 합니다.
3. 각 `Checkpoint`에서 `Race Controller`에 `Race` 오브젝트를 지정하고, `Index`는 출발선 겸 결승선을 `0`으로 시작해 플레이어가 통과하는 순서대로 `1`, `2` 등을 지정합니다.
4. 트랙 근처에 월드 좌표계 `Canvas`를 배치하고 랩, 시간, 최고 랩 기록을 표시할 `TextMeshProUGUI` 레이블을 만듭니다. 상태 메시지가 필요하면 레이블을 하나 더 추가합니다. 각 레이블을 `RaceController`의 `Lap Label`, `Time Label`, `Best Label`, `Status Label`에 끌어다 놓습니다.
5. 출발선 겸 결승선부터 레이스 진행 순서대로 체크포인트 컴포넌트를 `Ordered Checkpoints`에 끌어다 놓고 `Total Laps`를 설정합니다(기본값은 `3`).

## Checkpoint [#checkpoint]

월드용 스크립트입니다.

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

WASM 스크립트에서는 플레이어 콜라이더가 Unity의 `OnTriggerEnter(Collider)`에 전달되지 않습니다. 플레이어가 트리거에 들어오면 게임은 해당 게임 오브젝트의 스크립트에서 `OnPlayerTriggerEnter(Player)`를 호출해 진입한 플레이어를 전달하고, 나갈 때는 `OnPlayerTriggerExit`를 호출합니다(시그니처는 [이벤트](../events.md)에 나와 있습니다). 각 체크포인트의 스크립트에서 직접 이벤트를 받으므로 `this.index`만으로도 `RaceController`에 어느 체크포인트를 통과했는지 알릴 수 있습니다. 원격 플레이어가 통과할 때도 이벤트가 발생하므로 로컬 플레이어가 통과한 경우만 처리합니다.

`raceController.ReportCheckpoint(index)`는 일반적인 C# 메서드 호출입니다. 한 월드에 속한 모든 스크립트는 같은 모듈로 빌드되므로 필드에 서로의 참조를 저장하고 메서드를 직접 호출할 수 있습니다.

## RaceController [#racecontroller]

월드용 스크립트입니다.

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

두 스크립트는 [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs)와 [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs)에서도 다운로드할 수 있습니다.

`Update`는 표시되는 시간이 100분의 1초 단위에서 달라질 때만 시간 레이블에 새 값을 써서 텍스트 갱신 횟수를 줄입니다.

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
| 대기 (`raceActive`와 `raceFinished`가 모두 거짓) | 플레이어가 체크포인트 0을 통과 | 레이스 중 | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| 레이스 중 | 플레이어가 순서에 맞는 체크포인트(1부터 N-1까지)를 통과 | 레이스 중 | `expectedIndex`가 다음 체크포인트를 가리킵니다. |
| 레이스 중 | `expectedIndex`가 0일 때 플레이어가 체크포인트 0을 통과 | 랩 완료 | 이번 랩이 더 빠르면 `bestLapTime`을 갱신합니다. |
| 랩 완료 | `currentLap`이 `totalLaps` 미만 | 레이스 중 | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| 랩 완료 | `currentLap`과 `totalLaps`가 같음 | 완주 | `raceFinished = true`, `raceActive = false` |

정해진 순서와 다른 체크포인트를 지나면 상태 메시지(`"Missed checkpoint N -- go back!"`)가 표시되지만 랩은 초기화되지 않습니다. 통과 순서를 더 엄격하게 적용하려면 `ReportCheckpoint`를 수정해 현재 랩을 초기화하거나 랩 기록을 무효로 처리합니다.

## 클라이언트별 레이스 처리의 이유 [#why-this-is-client-local]

각 클라이언트는 두 스크립트를 따로 실행하며, 로컬 플레이어의 체크포인트 통과만 보고하고 레이스 시간을 독립적으로 측정합니다. 상태는 의도적으로 동기화하지 않습니다. 플레이어가 체크포인트를 통과한 시점을 확실히 알 수 있는 곳은 해당 플레이어의 클라이언트뿐이므로 처리 순서나 처리 권한을 조율할 필요도 없습니다.

모든 플레이어가 볼 수 있는 순위표를 만들려면 마지막 랩을 마칠 때 `Networking.SendMessage`와 `SendType.Reliable`을 사용해 완주했음을 알리는 메시지를 보냅니다. 각 클라이언트에서 받은 메시지를 모아 별도의 레이블에 표시합니다. 메시지 송수신 방법은 [네트워킹](../networking.md)에 나와 있으며, [06: 네트워크 카운터](06-networked-counter.md)에서 간단한 예제를 볼 수 있습니다.

## 동작 범위 [#where-it-works]

월드용 레이스입니다. 트리거 이벤트는 프롭에서도 동작하지만 HUD 레이블은 스크립트가 속한 콘텐츠 안에 있는 경우에만 값을 쓸 수 있습니다. 아래 카운트다운 예시와 같이 `LocalPlayer.CharacterController`를 변경하면 해당 클라이언트의 플레이어에게만 적용됩니다.

## 동작 테스트 [#test-it]

CCK 빌더에서 Build & Test를 실행합니다. 게임에서 출발선을 걸어서 통과하면 랩 레이블이 `Lap 1 / 3`으로 바뀌고 시간 측정이 시작됩니다. 체크포인트를 순서대로 통과하고 출발선을 다시 지나면 한 랩이 완료됩니다. 일부러 체크포인트를 건너뛰어 "Missed checkpoint" 메시지가 표시되는지 확인합니다. 아무 반응이 없으면 각 체크포인트의 콜라이더에서 Is Trigger가 켜져 있는지, 해당 `Checkpoint`와 같은 게임 오브젝트에 있는지 확인하고 게임 로그([게임 로그](/logs/))에 예외가 기록되었는지 살펴봅니다.

## 기능 확장 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 고스트 모드 | 최고 랩 기록을 세운 주행의 `LocalPlayer.CharacterController.GetPosition()` 반환값을 `FixedUpdate`마다 링 버퍼에 기록해 두고, 다음 시도에서 반투명한 고스트 게임 오브젝트의 움직임으로 재생합니다. |
| 카운트다운 | `raceActive`가 참이 되기 전에 `Time.time` 값의 차이로 시간을 계산해 3, 2, 1, GO의 카운트다운 단계를 추가합니다. `LocalPlayer.CharacterController.SetImmobilized(true)`로 GO까지 플레이어를 출발 위치에 고정합니다. |
| 구간 기록 | 각 체크포인트에서 `Time.time - lapStartTime`을 기록하고 최고 기록과의 차이를 `+/-`로 표시합니다. |
| 재시작 버튼 | 월드 좌표계 UI 버튼의 On Click ()에서 `RaceController.ResetRace()`를 호출하도록 연결합니다. |

재시작 버튼에 연결할 메서드의 조건은 [UnityEvent를 스크립트 메서드에 바인딩하는 방법](../events.md#calling-your-methods-from-unity-events)에 나와 있습니다.
