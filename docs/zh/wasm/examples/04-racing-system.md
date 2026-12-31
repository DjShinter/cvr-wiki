---
title: "04：计圈竞速系统"
description: "用于世界的竞速系统，支持按顺序通过检查点、记录圈数和最佳单圈用时，并提供 HUD 和重置功能。"
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

这个世界竞速示例由两个相互配合的脚本实现。每个检查点的触发区域上都有一个 `Checkpoint`，本地玩家通过时由它报告。整个赛道共用一个 `RaceController`，负责核对检查点的通过顺序、记录圈数和单圈用时，并更新 TextMeshPro HUD。此示例演示如何检测进入触发区域的玩家，以及如何在一个脚本中调用另一个脚本。

## 场景配置 [#scene-setup]

1. 在世界中创建名为 `Race` 的 GameObject，并添加 `RaceController`。
2. 为每个检查点创建一个子 GameObject，例如 `Checkpoint_Start`、`Checkpoint_1`、`Checkpoint_2`。为每个对象添加 `BoxCollider`（或其他碰撞体），勾选 Is Trigger，调整尺寸，使玩家经过时能穿过触发区域，再添加 `Checkpoint` 组件。碰撞体和 `Checkpoint` 必须位于同一个 GameObject 上。
3. 将每个 `Checkpoint` 的 `Race Controller` 指向 `Race` 对象。将起终点的 `Index` 设为 `0`，其余检查点按玩家通过的顺序依次设为 `1`、`2`，以此类推。
4. 在赛道旁添加一个世界空间的 `Canvas`，用 `TextMeshProUGUI` 文本标签显示圈数、用时和最佳单圈用时，也可添加状态栏。将它们分别拖入 `RaceController` 上的 `Lap Label`、`Time Label`、`Best Label` 和 `Status Label`。
5. 按比赛顺序将检查点组件拖入 `Ordered Checkpoints`，将起终点放在第一项，再设置 `Total Laps`（默认为 `3`）。

## Checkpoint [#checkpoint]

此脚本用于世界。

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

在 WASM 脚本中，玩家碰撞体不会触发 Unity 的 `OnTriggerEnter(Collider)`。玩家进入触发区域时，游戏会改为调用该 GameObject 上各脚本的 `OnPlayerTriggerEnter(Player)`，并传入进入的玩家。玩家离开时则调用 `OnPlayerTriggerExit`（签名见[事件](../events.md)）。事件由该检查点自身的脚本接收，因此只需用 `this.index` 就能向 `RaceController` 指明经过的是哪个检查点。远端玩家通过时也会触发事件，所以脚本只处理本地玩家的通过事件。

`raceController.ReportCheckpoint(index)` 是普通的 C# 方法调用。同一世界中的所有脚本都构建到同一个模块中，因此可以在字段中保存对其他脚本的引用，并直接调用彼此的方法。

## RaceController [#racecontroller]

此脚本用于世界。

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

也可以直接下载两个脚本，分别为 [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) 和 [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs)。

`Update` 仅在显示的百分之一秒数值发生变化时才更新计时标签，以减少文本写入次数。

## 状态机 [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| 原状态 | 触发条件 | 新状态 | 状态更新 |
| --- | --- | --- | --- |
| 等待开始（`raceActive` 和 `raceFinished` 均为 false） | 玩家通过检查点 0 | 比赛中 | `raceActive = true`、`currentLap = 1`、`expectedIndex = 1`、`lapStartTime = now` |
| 比赛中 | 玩家通过应到的检查点（1 到 N-1） | 比赛中 | `expectedIndex` 递增 |
| 比赛中 | `expectedIndex` 为 0，且玩家通过检查点 0 | 完成一圈 | 如果本圈用时更短，则更新 `bestLapTime` |
| 完成一圈 | `currentLap` 小于 `totalLaps` | 比赛中 | `currentLap++`、`lapStartTime = now`、`expectedIndex = 1` |
| 完成一圈 | `currentLap` 等于 `totalLaps` | 比赛结束 | `raceFinished = true`、`raceActive = false` |

如果玩家未按顺序通过检查点，脚本会显示状态消息（`"Missed checkpoint N -- go back!"`），但不会重置本圈。若需采用更严格的规则，可以修改 `ReportCheckpoint`，在这种情况下重置本圈或将本圈成绩判为无效。

## 本地客户端的判定与计时 [#why-this-is-client-local]

各客户端独立运行两个脚本的副本，只报告本地玩家通过检查点的情况，各自计时，不同步任何状态。这是有意采用的设计。只有玩家所在的客户端才能准确判断该玩家何时通过检查点，因此无需处理各端的事件顺序或权威端问题。

如需制作所有玩家共用的排行榜，可以在最后一圈结束时通过 `Networking.SendMessage` 以 `SendType.Reliable` 发送表示本地玩家完赛的消息，在各客户端上汇总收到的消息，并用另一个文本标签显示结果。消息收发方式见[网络通信](../networking.md)，[06：联网计数器](06-networked-counter.md) 提供了一个简短的示例。

## 适用范围 [#where-it-works]

竞速系统面向世界设计。触发器事件在道具中也可用，但只能写入脚本所在内容中的 HUD 文本标签。通过 `LocalPlayer.CharacterController` 修改玩家状态（如下文的倒计时方案）也只会影响当前客户端的玩家。

## 测试 [#test-it]

在 CCK 的构建界面使用 Build & Test。进入游戏后穿过起点线，圈数标签会变为 `Lap 1 / 3`，计时随即开始。按顺序通过各检查点，再穿过起终点线，即可完成一圈。故意跳过一个检查点，可以看到「Missed checkpoint」消息。如果没有反应，检查每个检查点的碰撞体是否已勾选 Is Trigger，且与对应的 `Checkpoint` 位于同一个 GameObject 上，并查看游戏日志中是否有异常（见[游戏日志](/logs/)）。

## 扩展示例 [#extending-it]

| 扩展功能 | 实现方法 |
| --- | --- |
| 幽灵模式 | 在最佳单圈中，每次执行 `FixedUpdate` 时将 `LocalPlayer.CharacterController.GetPosition()` 返回的位置记录到环形缓冲区。下次挑战时，用半透明的幽灵 GameObject 回放轨迹。 |
| 倒计时 | 在 `raceActive` 变为 true 之前，根据 `Time.time` 的差值加入 3、2、1、出发的倒计时阶段。使用 `LocalPlayer.CharacterController.SetImmobilized(true)` 让玩家留在发车位，直到可以出发。 |
| 赛段用时 | 在每个检查点记录 `Time.time - lapStartTime`，用 `+/-` 显示相对于最佳成绩领先或落后的时间。 |
| 重新开始按钮 | 添加一个世界空间的 UI 按钮，在其 On Click () 中调用 `RaceController.ResetRace()`。 |

配置重新开始按钮时，参阅[将 UnityEvent 绑定到脚本方法](../events.md#calling-your-methods-from-unity-events)，了解该方法需满足的条件。
