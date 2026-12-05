---
title: "04: Racing System na may mga Lap"
description: "Racing system para sa world na may takdang ayos ng mga checkpoint, lap counter, tala ng pinakamabilis na lap, HUD at reset."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Karerang may mga lap ito para sa isang world, na binubuo ng dalawang behaviour na magkasamang gumagana. May `Checkpoint` sa trigger volume ng bawat checkpoint. Ginagamit nito ang event sa laro na `OnPlayerTriggerEnter` para ipaalam sa iisang `RaceController` kung kailan dumaan ang lokal na manlalaro. Tinitiyak ng controller na tama ang ayos ng pagdaan, sinusubaybayan ang kasalukuyang lap at ang oras ng pinakamabilis na lap, at ina-update ang TMP HUD.

## Pag-set up ng scene (context ng world)

1. Buuin ang hierarchy ng track. Gumawa ng root na GameObject na `Race` sa world at lagyan ito ng `RaceController`. Gumawa ng mga child na GameObject na `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, at iba pa, isa para sa bawat checkpoint sa track. Sa bawat GameObject ng checkpoint, magdagdag ng `BoxCollider` (o ibang primitive na collider) na may `Is Trigger = true`. Ayusin ang laki para dumaan dito ang manlalaro at idagdag ang component na `Checkpoint`. I-assign ang root sa `Race Controller` at itakda ang `Index` sa `0` para sa start/finish line. Gamitin ang `1`, `2`, at iba pa ayon sa pagkakasunod-sunod ng pagdaan sa bawat lap.

2. Idagdag ang HUD. Maglagay ng `Canvas` sa world space sa root ng track (o sa billboard malapit sa track). Lagyan ito ng mga child na `TextMeshProUGUI` para sa lap, oras at pinakamabilis na lap, pati opsiyonal na linya para sa status. I-assign ang mga ito sa `lapLabel`, `timeLabel`, `bestLabel` at `statusLabel` sa `RaceController`. Punan ang `orderedCheckpoints` sa pag-drag ng mga component ng checkpoint ayon sa pagkakasunod-sunod ng pagdaan, na una ang start/finish, at itakda ang `totalLaps` (default na `3`).

3. Maglagay ng `CCKWasmProjectDescriptor` sa root ng world.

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

Sa behaviour ng WASM, hindi dumarating sa `OnTriggerEnter(Collider)` ng Unity ang mga collider ng manlalaro. Kapag pumasok sa trigger ang collider na may tag na `LocalPlayer` o `NetworkPlayer`, nilalaktawan ng `WasmRuntimeBehaviour` ang event ng Unity at ipinapadala ito sa event sa laro na `OnPlayerTriggerEnter(Player)` ng mismong behaviour na iyon (nasa [Mga Event](../events.md) ang signature). Dahil sa mismong behaviour dumarating ang event, sapat na ang `this.index` para malaman ng `RaceController` kung aling checkpoint ang dinaanan. Mga pagdaan lang ng lokal na manlalaro ang pinoproseso ng script.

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

Sa `Update`, ina-update lang ang label ng oras kapag nagbago ang bilang ng mga ika-100 ng segundo. Mas kaunti ang pagsusulat sa TMP text sa ganitong paraan.

## State machine

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Mula sa | Trigger | Papunta sa | Ano ang nagbabago |
| --- | --- | --- | --- |
| Naghihintay (parehong false ang `raceActive` at `raceFinished`) | Dumaan ang manlalaro sa checkpoint 0 | Kumakarera | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Kumakarera | Dumaan ang manlalaro sa susunod na checkpoint sa tamang ayos (1 hanggang N-1) | Kumakarera | Umuusad ang `expectedIndex` |
| Kumakarera | 0 ang `expectedIndex` at dumaan ang manlalaro sa checkpoint 0 | Tapos ang lap | Naa-update ang `bestLapTime` kung mas mabilis ang lap na ito |
| Tapos ang lap | Mas mababa ang `currentLap` sa `totalLaps` | Kumakarera | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Tapos ang lap | Katumbas ng `currentLap` ang `totalLaps` | Tapos ang karera | `raceFinished = true`, `raceActive = false` |

Kapag mali ang pagkakasunod-sunod ng pagdaan, lalabas ang status na `"Missed checkpoint N -- go back!"` at magpapatuloy ang kasalukuyang lap. Kung gusto mo ng mas mahigpit na tuntunin, baguhin ang `ReportCheckpoint` para i-reset ang lap o huwag bilangin ang oras nito.

## Mga pahintulot

Direktang dini-dispatch ng host ang `OnPlayerTriggerEnter` sa behaviour na nasa trigger, nang walang pagsusuri ng access. Wala ring ganoong check ang `LocalPlayer.PlayerObject`. Para makapagsulat sa TMP text, dapat nasa loob ng sarili mong content ang label (saklaw na `Self`). Pasok dito ang mga label sa world.

## Bakit sa sariling client lang tumatakbo ang karera

Para lang sa lokal na manlalaro tumatakbo ang `ReportCheckpoint`. May sariling timer ang bawat client at walang sini-sync. Sinadya ito para sa sariling client manggaling ang pinal na sagot kung dumaan ang user sa checkpoint. Kaya wala kang kailangang ayusin sa pagkakasunod-sunod ng mga event sa network o sa pagpili ng client na may awtoridad.

Kung gusto mo ng leaderboard para sa maraming manlalaro, magpadala ng `Reliable` na mensaheng nagsasabing tapos na ang karera gamit ang `WasmScripting.Networking.SendMessage` sa huling lap. Tipunin ang mga mensahe sa bawat client at ipakita ang mga ito sa isa pang label. Nasa [Networking](../networking.md) kung paano magpadala at tumanggap ng mensahe.

## Mga puwedeng idagdag

| Dagdag | Paano |
| --- | --- |
| Ghost mode | I-record sa ring buffer ang `LocalPlayer.CharacterController.GetPosition()` sa bawat `FixedUpdate` habang ginagawa ang pinakamabilis na lap. Sa susunod na subok, ipa-play ang recording gamit ang ghost na GameObject na bahagyang transparent. |
| Countdown | Magdagdag ng 3-2-1-GO na phase bago maging true ang `raceActive`. Ibase ito sa mga diperensiya ng `Time.time`. Pinipigilan ng `LocalPlayer.CharacterController.SetImmobilized(true)` ang manlalaro na gumalaw sa starting grid hanggang GO. |
| Oras sa bawat sector | Kunin ang `Time.time - lapStartTime` sa bawat checkpoint at ipakita ang `+/-` kumpara sa pinakamabilis na takbo. |
| Restart button | Maglagay ng button sa UI sa world space na ang `OnClick ()` ay tumatawag sa `RaceController.ResetRace()`. |

Para sa restart button, tingnan ang [pag-bind ng UnityEvent sa method ng script](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) para malaman kung ano ang ginagawa ng build sa entry na `OnClick ()`.
