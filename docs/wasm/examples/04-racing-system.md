---
title: "04: Racing System with Laps"
description: "A world racing system with ordered checkpoints, a lap counter, best-lap tracking, a HUD and a reset."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
---

This is a lap race for a world, built from two scripts that work together. A `Checkpoint` sits on each checkpoint's trigger volume and reports when the local player passes through it, and a single `RaceController` checks the order, counts laps, times them and updates a TextMeshPro HUD. It shows how to detect players in a trigger and how one script calls another.

## Scene setup

1. Create a `Race` GameObject in the world and add `RaceController` to it.
2. Give it one child GameObject per checkpoint, for example `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. On each, add a `BoxCollider` (or another collider) with Is Trigger ticked, sized so the player passes through it, and add the `Checkpoint` component. The collider and the `Checkpoint` must be on the same GameObject.
3. On each `Checkpoint`, set `Race Controller` to the `Race` object and `Index` to `0` for the start and finish line, then `1`, `2` and so on in the order players cross them.
4. Add a world-space `Canvas` near the track with `TextMeshProUGUI` labels for lap, time and best lap, plus an optional status line, and drag them into `Lap Label`, `Time Label`, `Best Label` and `Status Label` on the `RaceController`.
5. Fill `Ordered Checkpoints` by dragging the checkpoint components in race order, with the start and finish first, and set `Total Laps` (default `3`).

## Checkpoint

This script is for a world.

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

Player colliders never reach Unity's `OnTriggerEnter(Collider)` in a WASM script. When a player enters a trigger, the game calls `OnPlayerTriggerEnter(Player)` on the scripts of that GameObject instead, with the player who entered, and `OnPlayerTriggerExit` when they leave ([Events](../events.md) has the signatures). Because the event arrives on this checkpoint's own script, `this.index` is enough to tell `RaceController` which checkpoint was crossed. Remote players passing through also raise the event, so the script ignores every crossing that isn't the local player's.

`raceController.ReportCheckpoint(index)` is a plain C# call. All scripts in one world are built into the same module, so they can hold references to each other in fields and call each other's methods directly.

## RaceController

This script is for a world.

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

You can also download both scripts from [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) and [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` only rewrites the time label when the displayed hundredths change, which keeps text writes down.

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

An out-of-order crossing sets a status message (`"Missed checkpoint N -- go back!"`) but does not reset the lap. If you want stricter rules, change `ReportCheckpoint` to reset the lap or invalidate the lap time.

## Why this is client-local

Each client runs its own copy of both scripts, reports only its own player's crossings and keeps its own race clock, and nothing is synced. That is deliberate. The only client that knows for sure when you crossed a checkpoint is yours, so there are no ordering or authority problems to solve.

If you want a leaderboard for everyone, send an "I just finished" message with `Networking.SendMessage` and `SendType.Reliable` on the last lap, collect the messages on each client and render them into another label. [Networking](../networking.md) covers sending and receiving, and [06: Networked Counter](06-networked-counter.md) is a small example.

## Where it works

The race is meant for a world. The trigger events also work in a prop, but writing the HUD labels only works on labels inside your own content, and `LocalPlayer.CharacterController` changes such as the countdown idea below affect only the player at this client.

## Test it

Use Build & Test in the CCK's builder. In game, walk through the start line: the lap label switches to `Lap 1 / 3` and the time starts. Cross the checkpoints in order and the start line again to finish a lap. Skip a checkpoint on purpose to see the "Missed checkpoint" message. If nothing reacts, check that each checkpoint's collider has Is Trigger ticked and sits on the same GameObject as its `Checkpoint`, and look for exceptions in the game log ([Game Logs](/logs/)).

## Extending it

| Extension | How |
| --- | --- |
| Ghost mode | Record `LocalPlayer.CharacterController.GetPosition()` each `FixedUpdate` into a ring buffer during a best lap, and play it back on the next attempt with a translucent ghost GameObject. |
| Countdown | Add a 3-2-1-GO phase before `raceActive` flips to true, using `Time.time` deltas. `LocalPlayer.CharacterController.SetImmobilized(true)` holds the player on the grid until GO. |
| Sector times | Capture `Time.time - lapStartTime` at each checkpoint and show `+/-` against the best run. |
| Restart button | A world-space UI button whose On Click () calls `RaceController.ResetRace()`. |

For the restart button, [binding a UnityEvent to a script method](../events.md#calling-your-methods-from-unity-events) explains what the method needs.
