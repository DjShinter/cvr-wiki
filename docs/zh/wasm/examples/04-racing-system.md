---
title: "04：计圈竞速系统"
description: "在世界中设置必须按顺序通过的检查点，记录圈数和最佳单圈用时，提供 HUD 和重置功能。"
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

这个世界竞速示例由两个行为配合完成。把 `Checkpoint` 挂到各检查点的触发区域上，它通过 `OnPlayerTriggerEnter` 游戏事件，将本地玩家经过检查点的情况报告给同一个 `RaceController`。控制器检查通过顺序，记录当前圈数和最佳单圈用时，并更新用 TMP 制作的 HUD。

## 场景设置（世界上下文）

1. 搭建赛道的对象层级。在世界中创建一个名为 `Race` 的根 GameObject，添加 `RaceController`，再创建 `Checkpoint_Start`、`Checkpoint_1`、`Checkpoint_2` 等子 GameObject，让每个检查点各有一个对象。给每个检查点的 GameObject 添加 `BoxCollider`（或其他基本形状的碰撞体），设为 `Is Trigger = true`，调整大小，让玩家经过时能穿过碰撞体，并添加 `Checkpoint` 组件。把 `Race Controller` 设为赛道的根对象。起终点的 `Index` 设为 `0`，其他检查点按单圈通过顺序设为 `1`、`2`，以此类推。

2. 添加 HUD。在赛道根对象下或赛道旁的告示牌上放一个世界空间的 `Canvas`，添加 `TextMeshProUGUI` 子对象来显示圈数、用时和最佳单圈用时，还可以加一行状态信息。把这些文本对象分别接到 `lapLabel`、`timeLabel`、`bestLabel` 和 `statusLabel`，这些字段都在 `RaceController` 上。按比赛顺序把检查点组件拖进 `orderedCheckpoints`，起终点放在第一项，然后设置 `totalLaps`（默认为 `3`）。

3. 在世界根对象上添加 `CCKWasmProjectDescriptor`。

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

玩家碰撞体不会触发 WASM 行为中的 Unity `OnTriggerEnter(Collider)`。带有 `LocalPlayer` 或 `NetworkPlayer` 标签的碰撞体进入触发器时，`WasmRuntimeBehaviour` 会跳过 Unity 事件，改为向该行为分发 `OnPlayerTriggerEnter(Player)` 游戏事件。事件签名见[事件](../events.md)。事件是逐个行为分发的，因此只用 `this.index` 就能告诉 `RaceController` 玩家经过了哪个检查点。脚本只处理本地玩家经过检查点的情况。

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

`Update` 只在显示的百分之一秒数值变化时更新计时标签，以减少对 TMP 文本的写入。

## 状态机

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| 原状态 | 触发条件 | 新状态 | 变化 |
| --- | --- | --- | --- |
| 等待开始（`raceActive` 和 `raceFinished` 均为 false） | 玩家经过检查点 0 | 比赛中 | `raceActive = true`，`currentLap = 1`，`expectedIndex = 1`，`lapStartTime = now` |
| 比赛中 | 玩家经过下一个指定的检查点（1 至 N−1） | 比赛中 | `expectedIndex` 递增 |
| 比赛中 | `expectedIndex` 为 0，且玩家经过检查点 0 | 完成一圈 | 如果本圈更快，更新 `bestLapTime` |
| 完成一圈 | `currentLap` 小于 `totalLaps` | 比赛中 | `currentLap++`，`lapStartTime = now`，`expectedIndex = 1` |
| 完成一圈 | `currentLap` 等于 `totalLaps` | 比赛结束 | `raceFinished = true`，`raceActive = false` |

玩家没按顺序经过检查点时，脚本会显示状态消息（`"Missed checkpoint N -- go back!"`），本圈计时仍会继续。如果你想让规则更严格，可以修改 `ReportCheckpoint`，重置本圈或把本圈成绩标为无效。

## 权限模型

宿主会把 `OnPlayerTriggerEnter` 直接分发给触发器上的行为，无需访问检查。读取 `LocalPlayer.PlayerObject` 也无需检查。写入 TMP 文本时，标签必须在你自己的内容中（作用域为 `Self`）。世界里的标签符合这一条件。

## 为什么只在本地客户端运行

只有本地玩家经过检查点时才会调用 `ReportCheckpoint`。每个客户端独立计时，比赛状态完全在本地处理。是否经过检查点由玩家自己的客户端判定，因此无需协调不同客户端上的事件顺序或选定权威端。

如果你要做多人排行榜，可以在最后一圈结束时，用 `Reliable` 消息通过 `WasmScripting.Networking.SendMessage` 告知其他客户端你已完赛。让各客户端汇总收到的消息，再用另一个标签显示排行榜。收发方法见[网络通信](../networking.md)。

## 扩展示例

| 功能 | 实现方法 |
| --- | --- |
| 幽灵模式 | 用 `LocalPlayer.CharacterController.GetPosition()` 获取位置，在每次 `FixedUpdate` 时记入环形缓冲区，保留最佳单圈的轨迹。下次挑战时，用半透明的幽灵 GameObject 回放这条轨迹。 |
| 倒计时 | 在 `raceActive` 变为 true 前，用 `Time.time` 的时间差做一段「3、2、1、出发」倒计时。用 `LocalPlayer.CharacterController.SetImmobilized(true)` 把玩家锁定在发车位，等倒计时结束再放行。 |
| 赛段用时 | 在每个检查点记录 `Time.time - lapStartTime`，与最佳成绩比较，用 `+/-` 显示领先或落后的时间。 |
| 重新开始按钮 | 添加一个世界空间的 UI 按钮，让它的 `OnClick ()` 调用 `RaceController.ResetRace()`。 |

要配置重新开始按钮，参阅[将 UnityEvent 绑定到脚本方法](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)，了解构建时如何处理这个 `OnClick ()` 条目。
