---
title: "04：计圈竞速系统"
description: 用于世界的竞速系统，支持按顺序通过检查点、记录圈数和最佳单圈用时，并提供 HUD 和重置功能。
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

这个世界竞速示例用两个脚本行为配合实现按圈计时。每个检查点的触发区域都挂有一个 `Checkpoint`，本地玩家经过时，它会通过 `OnPlayerTriggerEnter` 游戏事件将这一情况报告给同一个 `RaceController`。控制器核对检查点的通过顺序，记录当前圈数和最佳单圈用时，同时更新由 TMP 文本组成的 HUD。

## 场景配置（世界上下文） [#scene-setup-world-context]

1. 搭建赛道的对象层级。在世界中创建一个名为 `Race` 的根 GameObject，为它添加 `RaceController`，再为每个实际检查点创建一个子 GameObject，依次命名为 `Checkpoint_Start`、`Checkpoint_1`、`Checkpoint_2` 等。为每个检查点对象添加 `BoxCollider`（或其他基本形状的碰撞体），设为 `Is Trigger = true`，并调整碰撞体尺寸，使玩家经过检查点时能穿过触发区域。随后添加 `Checkpoint` 组件，将 `Race Controller` 指向赛道根对象。起终点的 `Index` 设为 `0`，其余检查点按单圈内的通过顺序设为 `1`、`2`，依此类推。

2. 添加 HUD。将世界空间的 `Canvas` 放到赛道根对象下，也可放在赛道旁的告示牌上。用 `TextMeshProUGUI` 子对象分别显示圈数、用时和最佳单圈用时，另可添加状态栏。将这些文本对象分别拖入 `lapLabel`、`timeLabel`、`bestLabel` 和 `statusLabel`，这些字段均位于 `RaceController` 组件上。再按比赛顺序将检查点组件拖入 `orderedCheckpoints`，把起终点放在第一项，最后设置 `totalLaps`（默认为 `3`）。

3. 为世界根对象添加 `CCKWasmProjectDescriptor`。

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

在 WASM 脚本行为中，玩家碰撞体不会触发 Unity 的 `OnTriggerEnter(Collider)`。带有 `LocalPlayer` 或 `NetworkPlayer` 标签的碰撞体进入触发器时，`WasmRuntimeBehaviour` 会跳过 Unity 事件，直接向该触发器上的脚本行为分发 `OnPlayerTriggerEnter(Player)` 游戏事件，签名见[事件](../events.md)。由于事件直接发给对应的脚本行为，仅凭 `this.index` 就能向 `RaceController` 指明玩家经过了哪个检查点。脚本只处理本地玩家的通过事件。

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

为了减少对 TMP 文本的写入，`Update` 只在计时标签显示的百分之一秒数值发生变化时才更新标签。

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
| 等待开始（`raceActive` 和 `raceFinished` 均为 false） | 玩家通过检查点 0 | 比赛中 | `raceActive = true`，`currentLap = 1`，`expectedIndex = 1`，`lapStartTime = now` |
| 比赛中 | 玩家按顺序通过应到的检查点（1 至 N−1） | 比赛中 | `expectedIndex` 递增 |
| 比赛中 | `expectedIndex` 为 0 时，玩家通过检查点 0 | 完成一圈 | 如果本圈用时更短，则更新 `bestLapTime` |
| 完成一圈 | `currentLap` 小于 `totalLaps` | 比赛中 | `currentLap++`，`lapStartTime = now`，`expectedIndex = 1` |
| 完成一圈 | `currentLap` 等于 `totalLaps` | 比赛结束 | `raceFinished = true`，`raceActive = false` |

如果玩家未按顺序通过检查点，脚本会在状态栏显示提示（`"Missed checkpoint N -- go back!"`），本圈仍会继续计时，不会重置。若需采用更严格的规则，可修改 `ReportCheckpoint`，在这种情况下重置本圈或将本圈成绩判为无效。

## 权限模型 [#permission-model]

宿主将 `OnPlayerTriggerEnter` 直接分发给触发器上的脚本行为，分发事件和读取 `LocalPlayer.PlayerObject` 都无需访问检查。写入 TMP 文本时，标签必须位于脚本所在的内容中（作用域为 `Self`），同一世界中的标签符合这一要求。

## 本地客户端的计时与判定 [#why-this-is-client-local]

只有本地玩家通过检查点时，脚本才会调用 `ReportCheckpoint`。各客户端独立计时，整个过程无需同步状态。是否通过检查点由该玩家自己的客户端判定，因此无需协调各客户端上的事件顺序，也无需另行选取权威端。

如需制作多人排行榜，可在最后一圈结束时发出一条表示本地玩家完赛的 `Reliable` 消息，发送时调用 `WasmScripting.Networking.SendMessage`。各客户端收到消息后分别汇总结果，再用另一个文本标签显示排行榜。消息收发方式见[网络通信](../networking.md)。

## 扩展示例 [#extending-it]

| 扩展功能 | 实现方法 |
| --- | --- |
| 幽灵模式 | 用 `LocalPlayer.CharacterController.GetPosition()` 读取玩家位置，每次执行 `FixedUpdate` 时将位置记入环形缓冲区，保留最佳单圈的轨迹。下次挑战时，用半透明的幽灵 GameObject 回放这条轨迹。 |
| 倒计时 | 在 `raceActive` 变为 true 前，根据 `Time.time` 的差值推进「3、2、1、出发」倒计时，并通过 `LocalPlayer.CharacterController.SetImmobilized(true)` 让玩家留在发车位，直到倒计时结束。 |
| 赛段用时 | 每通过一个检查点就记录 `Time.time - lapStartTime`，与最佳一圈在该检查点的用时比较，再用 `+/-` 显示领先或落后的时间。 |
| 重新开始按钮 | 添加一个世界空间的 UI 按钮，在其 `OnClick ()` 中调用 `RaceController.ResetRace()`。 |

配置重新开始按钮时，可参阅[将 UnityEvent 绑定到脚本方法](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)，其中说明了 CCK 在构建时如何处理这个 `OnClick ()` 条目。
