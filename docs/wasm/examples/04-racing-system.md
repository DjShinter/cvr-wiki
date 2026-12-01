---
title: "04: Racing System with Laps"
description: "A complete racing system: checkpoints in order, lap counter, best-lap tracking, HUD, reset."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
---

TL;DR: Two co-operating behaviours in a world. `Checkpoint` sits on each checkpoint's trigger volume and reports local-player crossings through the `OnPlayerTriggerEnter` game event to a single `RaceController`, which validates the order, tracks the current lap and the best lap time, and updates a TMP HUD.

## Scene setup (World context)

1. **Track hierarchy.** Create a `Race` root GameObject somewhere in the world and add `RaceController` to it. Give it child GameObjects `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ..., one per physical checkpoint. On each checkpoint GameObject, add a `BoxCollider` (or other primitive) with `Is Trigger = true`, sized so the player passes through it. Add the `Checkpoint` component to each. Set `Race Controller` to the root and `Index` to `0` for the start/finish line, then `1`, `2`, ... in the order players cross them on a lap.

2. **HUD.** Add a world-space `Canvas` in the track root (or on a billboard near the track). Add `TextMeshProUGUI` children for lap, time and best lap, plus an optional status line. On the `RaceController`, wire them into `lapLabel`, `timeLabel`, `bestLabel` and `statusLabel`. Fill `orderedCheckpoints` by dragging the checkpoint components in race order. The first entry is the start/finish. Set `totalLaps` (default `3`).

3. **Project setup.** Put a `CCKWasmProjectDescriptor` on the world root.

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

Player colliders never reach Unity's `OnTriggerEnter(Collider)` in a WASM behaviour. When a collider tagged `LocalPlayer` or `NetworkPlayer` enters the trigger, `WasmRuntimeBehaviour` routes it to the `OnPlayerTriggerEnter(Player)` game event of that specific behaviour instead, and skips the Unity event. Because the event is delivered per behaviour, `this.index` tells `RaceController` which checkpoint was crossed. The script then drops every crossing that isn't the local player's.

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

`Update` only rewrites the time label when the displayed hundredths change, which keeps TMP text writes down.

## The state machine

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| From | Trigger | To | What changes |
| --- | --- | --- | --- |
| Idle (`raceActive` and `raceFinished` false) | The player crosses checkpoint 0 | Racing | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Racing | The player crosses the expected checkpoint (1 to N-1) | Racing | `expectedIndex` advances |
| Racing | `expectedIndex` is 0 and the player crosses checkpoint 0 | Lap complete | `bestLapTime` updates if this lap was faster |
| Lap complete | `currentLap` is below `totalLaps` | Racing | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Lap complete | `currentLap` equals `totalLaps` | Finished | `raceFinished = true`, `raceActive = false` |

Out-of-order crossings set a status message (`"Missed checkpoint N -- go back!"`) but do not reset the lap. Change `ReportCheckpoint` to reset the lap or invalidate the lap time if you want stricter rules.

## Permission model

`OnPlayerTriggerEnter` is dispatched by the host to the behaviour on the trigger. No access check is involved, and `LocalPlayer.PlayerObject` runs no access check either. TMP text writes need the label inside your own content (scope `Self`), which world labels satisfy.

## Why this is client-local

`ReportCheckpoint` only fires for the local player. Each client runs its own race clock and nothing is synced. That is intentional: the authoritative answer for "did this user hit the checkpoint" lives on their own client, and there are no ordering or authority concerns.

For a multi-player leaderboard, send an "I just finished" `Reliable` message with `WasmScripting.Networking.SendMessage` on the last lap, collect the messages on each client, and render them into another label. See [Networking](../networking.md).

## Extensions to try

| Extension | How |
| --- | --- |
| Ghost mode | Record `LocalPlayer.CharacterController.GetPosition()` each `FixedUpdate` into a ring buffer during a best lap, and play it back on the next attempt with a translucent ghost GameObject. |
| Countdown | Add a 3-2-1-GO phase before `raceActive` flips to true, using `Time.time` deltas. `LocalPlayer.CharacterController.SetImmobilized(true)` holds the player on the grid until GO. |
| Sector times | Capture `Time.time - lapStartTime` at each checkpoint and show `+/-` against the best run. |
| Restart button | A world-space UI button whose `OnClick ()` calls `RaceController.ResetRace()`. |

## Related

See [Events](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) for binding a restart button, [Events](../events.md) for the `OnPlayerTriggerEnter` signature, and [Networking](../networking.md) for adding cross-client leaderboards.
