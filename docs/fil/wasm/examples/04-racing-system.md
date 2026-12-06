---
title: "04: Sistema ng karerang may mga lap"
description: "Sistema ng karera sa world na may takdang pagkakasunod-sunod ng mga checkpoint, bilang ng lap, tala ng pinakamabilis na lap, HUD at opsyon sa pag-reset."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Dalawang behaviour ang magkasamang nagpapatakbo sa karerang ito na may mga lap sa isang world. Nasa trigger volume ng bawat checkpoint ang isang `Checkpoint`, na gumagamit ng event sa laro na `OnPlayerTriggerEnter` para iulat sa iisang `RaceController` ang bawat pagdaan ng lokal na manlalaro. Sinusuri ng controller ang pagkakasunod-sunod ng mga dinaanang checkpoint, sinusubaybayan ang kasalukuyang lap at oras ng pinakamabilis na lap, at ina-update ang TMP HUD.

## Pag-set up ng scene para sa world [#scene-setup-world-context]

1. Buuin ang hierarchy ng track. Gumawa ng root na GameObject na `Race` sa world, lagyan ito ng `RaceController` at gumawa ng mga child na GameObject na `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` at iba pa, tig-isa para sa bawat checkpoint sa track. Sa bawat GameObject ng checkpoint, magdagdag ng `BoxCollider` o ibang primitive na collider na may `Is Trigger = true`. Itakda ang sukat para madaanan ito ng manlalaro, saka idagdag ang component na `Checkpoint`. I-assign ang root sa `Race Controller` at itakda ang `Index` sa `0` para sa start/finish line. Gamitin ang `1`, `2` at mga kasunod na bilang ayon sa pagkakasunod-sunod ng pagdaan sa bawat lap.

2. Idagdag ang HUD. Maglagay ng `Canvas` na nasa world space sa root ng track o sa billboard na malapit dito. Lagyan ito ng mga child na `TextMeshProUGUI` para sa lap, oras at pinakamabilis na lap, pati ng opsyonal na linya ng status. I-assign ang mga label sa `lapLabel`, `timeLabel`, `bestLabel` at `statusLabel` ng `RaceController`. Para punan ang `orderedCheckpoints`, i-drag ang mga component ng checkpoint ayon sa pagkakasunod-sunod sa karera, simula sa start/finish line. Itakda rin ang `totalLaps`, na may default na value na `3`.

3. Ilagay ang `CCKWasmProjectDescriptor` sa root ng world.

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

Sa isang WASM behaviour, hindi kailanman natatanggap ng `OnTriggerEnter(Collider)` ng Unity ang mga collider ng manlalaro. Kapag pumasok sa trigger ang collider na may tag na `LocalPlayer` o `NetworkPlayer`, nilalaktawan ng `WasmRuntimeBehaviour` ang event ng Unity at ipinapadala ang pagpasok bilang event sa laro na `OnPlayerTriggerEnter(Player)` sa mismong behaviour na nasa trigger. Nakalista ang signature sa [Mga Event](../events.md). Dahil sa behaviour ng checkpoint mismo dumarating ang event, sapat na ang `this.index` para matukoy ng `RaceController` kung aling checkpoint ang dinaanan. Binabalewala ng script ang pagdaan ng sinumang iba sa lokal na manlalaro.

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

Para mabawasan ang pagsusulat sa TMP text, ina-update lamang ng `Update` ang label ng oras kapag nagbago ang ipinapakitang oras, na may dalawang decimal na puwesto para sa segundo.

## State machine [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Pinagmulan | Trigger | Susunod na state | Pagbabago |
| --- | --- | --- | --- |
| Naghihintay (parehong false ang `raceActive` at `raceFinished`) | Dumaan ang manlalaro sa checkpoint 0 | Kasalukuyang karera | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Kasalukuyang karera | Dumaan ang manlalaro sa inaasahang checkpoint (1 hanggang N-1) | Kasalukuyang karera | Itinatakda ang `expectedIndex` para sa susunod na checkpoint |
| Kasalukuyang karera | Dumaan ang manlalaro sa checkpoint 0 habang 0 ang `expectedIndex` | Tapos na ang lap | Ina-update ang `bestLapTime` kung mas mabilis ang katatapos na lap |
| Tapos na ang lap | Mas maliit ang `currentLap` kaysa sa `totalLaps` | Kasalukuyang karera | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Tapos na ang lap | Pareho ang value ng `currentLap` at `totalLaps` | Tapos na ang karera | `raceFinished = true`, `raceActive = false` |

Kapag may checkpoint na nadaanan sa maling pagkakasunod-sunod, lalabas ang mensaheng `"Missed checkpoint N -- go back!"` sa linya ng status at magpapatuloy ang lap. Para sa mas mahigpit na tuntunin, baguhin ang `ReportCheckpoint` upang i-reset ang lap o huwag ibilang ang oras nito.

## Mga pahintulot [#permission-model]

Hindi nagsusuri ng access ang host kapag direkta nitong ipinapadala ang `OnPlayerTriggerEnter` sa behaviour na nasa trigger. Wala ring pagsusuri ng access sa `LocalPlayer.PlayerObject`. Para makapagsulat sa TMP text, kailangang nasa loob ng content ng script ang label (saklaw na `Self`). Natutugunan ito ng mga label sa world.

## Karera sa bawat client [#why-this-is-client-local]

Para lamang sa lokal na manlalaro tinatawag ang `ReportCheckpoint`, at may sariling timer ng karera ang bawat client. Walang data na sini-sync sa pagitan ng mga client. Sadyang sa sariling client ng manlalaro pinagpapasyahan kung nakadaan ito sa checkpoint, kaya walang kailangang ayusin sa pagkakasunod-sunod ng mga event o sa pagtukoy kung aling client ang may awtoridad.

Para sa leaderboard ng maraming manlalaro, magpadala sa huling lap ng `Reliable` na mensaheng nagsasabing tapos na ang karera gamit ang `WasmScripting.Networking.SendMessage`. Tipunin ang mga mensahe sa bawat client at ipakita ang mga ito sa isa pang label. Inilalarawan sa [Networking](../networking.md) kung paano magpadala at tumanggap ng mga mensahe.

## Mga opsyon sa pagpapalawak ng halimbawa [#extending-it]

| Dagdag na feature | Paraan |
| --- | --- |
| Ghost mode | Habang tumatakbo ang pinakamabilis na lap, i-record sa isang ring buffer ang `LocalPlayer.CharacterController.GetPosition()` sa bawat `FixedUpdate`. Sa susunod na pagsubok, i-play ang na-record na galaw gamit ang isang bahagyang transparent na ghost GameObject. |
| Countdown | Magdagdag ng phase na 3-2-1-GO bago maging true ang `raceActive` at gamitin ang diperensiya ng mga value ng `Time.time` para sukatin ang paglipas ng oras. Pinananatili ng `LocalPlayer.CharacterController.SetImmobilized(true)` ang manlalaro sa starting grid nang hindi makagalaw hanggang sa GO. |
| Oras sa bawat sector | Kunin ang `Time.time - lapStartTime` sa bawat checkpoint at ipakita ang `+/-` na diperensiya sa pinakamabilis na takbo. |
| Button sa pag-restart | Maglagay ng button sa UI na nasa world space at itakda ang `OnClick ()` nito na tumawag sa `RaceController.ResetRace()`. |

Para sa button sa pag-restart, ipinaliliwanag sa [pag-bind ng UnityEvent sa method ng script](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) kung paano pinoproseso ng build ang entry na `OnClick ()`.
