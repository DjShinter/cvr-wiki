---
title: "04: Sistema ng karerang may mga lap"
description: "Sistema ng karera sa world na may takdang pagkakasunod-sunod ng mga checkpoint, counter ng lap, tala ng pinakamabilis na lap, HUD at pag-reset."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Binubuo ng dalawang magkaugnay na script ang karerang ito sa world na may mga lap. May `Checkpoint` sa trigger volume ng bawat checkpoint na nag-uulat ng pagdaan ng lokal na manlalaro. Isang `RaceController` ang sumusuri sa pagkakasunod-sunod, nagbibilang ng mga lap, sumusukat sa tagal ng bawat lap at nag-a-update ng TextMeshPro HUD. Ipinapakita ng halimbawa ang pagtukoy sa mga manlalarong nasa trigger at ang pagtawag ng isang script sa isa pang script.

## Pag-set up ng scene [#scene-setup]

1. Gumawa ng GameObject na `Race` sa world at idagdag dito ang `RaceController`.
2. Gumawa ng tig-isang child na GameObject para sa bawat checkpoint, halimbawa `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Sa bawat isa, magdagdag ng `BoxCollider` (o ibang collider) na naka-check ang Is Trigger. Itakda ang sukat upang madaanan ito ng manlalaro, saka idagdag ang component na `Checkpoint`. Kailangang nasa iisang GameObject ang collider at ang `Checkpoint`.
3. Sa bawat `Checkpoint`, i-assign sa `Race Controller` ang object na `Race` at itakda ang `Index` sa `0` para sa start at finish line, pagkatapos ay `1`, `2` at iba pa ayon sa pagkakasunod-sunod ng pagdaan ng mga manlalaro.
4. Magdagdag malapit sa track ng `Canvas` na nasa world space na may mga label na `TextMeshProUGUI` para sa lap, oras at pinakamabilis na lap, pati ng opsyonal na linya ng status. I-drag ang mga ito sa `Lap Label`, `Time Label`, `Best Label` at `Status Label` ng `RaceController`.
5. Punan ang `Ordered Checkpoints` sa pamamagitan ng pag-drag sa mga component ng checkpoint ayon sa pagkakasunod-sunod sa karera, simula sa start at finish line, at itakda ang `Total Laps` (default na value na `3`).

## Checkpoint [#checkpoint]

Para sa world ang script na ito.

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

Sa WASM script, hindi kailanman natatanggap ng `OnTriggerEnter(Collider)` ng Unity ang mga collider ng manlalaro. Kapag pumasok ang isang manlalaro sa trigger, tinatawag ng laro ang `OnPlayerTriggerEnter(Player)` sa mga script ng GameObject na iyon at ipinapasa ang pumasok na manlalaro. Tinatawag naman ang `OnPlayerTriggerExit` sa paglabas ng manlalaro (nasa [Mga event](../events.md) ang mga signature). Dahil sa sariling script ng checkpoint natatanggap ang event, sapat na ang `this.index` para malaman ng `RaceController` kung aling checkpoint ang dinaanan. Nangyayari rin ang event kapag dumaan ang mga remote na manlalaro, kaya binabalewala ng script ang lahat ng pagdaan maliban sa lokal na manlalaro.

Ordinaryong tawag sa C# ang `raceController.ReportCheckpoint(index)`. Binubuo sa iisang module ang lahat ng script sa isang world, kaya puwedeng maglaman ang mga field ng reference sa ibang script at direktang tawagin ang mga method ng mga ito.

## RaceController [#racecontroller]

Para sa world ang script na ito.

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

Maaari ring i-download ang dalawang script mula sa [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) at [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

Isinusulat lamang muli ng `Update` ang label ng oras kapag nagbago ang ipinapakitang oras hanggang sa ikalawang decimal na puwesto, kaya nababawasan ang pagsusulat ng text.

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
| Kasalukuyang karera | Dumaan ang manlalaro sa inaasahang checkpoint (1 hanggang N-1) | Kasalukuyang karera | Umuusad ang `expectedIndex` |
| Kasalukuyang karera | 0 ang `expectedIndex` at dumaan ang manlalaro sa checkpoint 0 | Tapos na ang lap | Ina-update ang `bestLapTime` kung mas mabilis ang lap na ito |
| Tapos na ang lap | Mas mababa ang `currentLap` kaysa sa `totalLaps` | Kasalukuyang karera | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Tapos na ang lap | Katumbas ng `totalLaps` ang `currentLap` | Tapos na ang karera | `raceFinished = true`, `raceActive = false` |

Kapag mali ang pagkakasunod-sunod ng pagdaan, may lalabas na mensahe sa status (`"Missed checkpoint N -- go back!"`) pero hindi mare-reset ang lap. Para sa mas mahigpit na mga patakaran, baguhin ang `ReportCheckpoint` upang i-reset ang lap o ituring na hindi valid ang oras nito.

## Dahilan ng lokal na karera sa bawat client [#why-this-is-client-local]

Nagpapatakbo ang bawat client ng sariling kopya ng dalawang script, nag-uulat lamang ng pagdaan ng sariling manlalaro at gumagamit ng sariling timer ng karera. Sadyang walang sini-sync na data. Ang sariling client lamang ng manlalaro ang tiyak na nakakaalam kung kailan ito dumaan sa checkpoint, kaya walang kailangang lutasin na problema sa pagkakasunod-sunod o awtoridad.

Para sa leaderboard na makikita ng lahat, magpadala ng mensaheng nagsasabing katatapos lang ng karera gamit ang `Networking.SendMessage` at `SendType.Reliable` sa huling lap. Tipunin ang mga mensahe sa bawat client at ipakita ang mga ito sa isa pang label. Tinatalakay sa [Networking](../networking.md) ang pagpapadala at pagtanggap ng mensahe at may maikling halimbawa sa [06: Counter na naka-sync sa network](06-networked-counter.md).

## Mga sinusuportahang uri ng content [#where-it-works]

Para sa world ang karerang ito. Gumagana rin ang mga trigger event sa prop, pero sa loob lamang ng sariling content puwedeng magsulat sa mga label ng HUD. Sa manlalaro lamang ng lokal na client may epekto ang mga pagbabago gamit ang `LocalPlayer.CharacterController`, gaya ng countdown na nasa ibaba.

## Pagsubok sa script [#test-it]

Gamitin ang Build & Test sa builder ng CCK. Sa laro, dumaan sa start line. Magiging `Lap 1 / 3` ang label ng lap at magsisimula ang timer. Dumaan sa mga checkpoint sa tamang pagkakasunod-sunod at bumalik sa start line upang makumpleto ang isang lap. Sadyang laktawan ang isang checkpoint upang makita ang mensaheng "Missed checkpoint". Kung walang nangyayari, suriin kung naka-check ang Is Trigger ng collider ng bawat checkpoint at kung nasa iisang GameObject ito at ang `Checkpoint` nito. Suriin din kung may mga exception sa log ng laro ([Mga log ng laro](/logs/)).

## Mga opsyon sa pagpapalawak ng halimbawa [#extending-it]

| Dagdag na feature | Paraan |
| --- | --- |
| Ghost mode | I-record ang `LocalPlayer.CharacterController.GetPosition()` sa isang ring buffer sa bawat `FixedUpdate` habang tumatakbo ang pinakamabilis na lap, at i-play ang naitalang galaw sa susunod na pagsubok gamit ang bahagyang transparent na ghost GameObject. |
| Countdown | Magdagdag ng phase na 3-2-1-GO bago maging true ang `raceActive`, gamit ang diperensiya ng mga value ng `Time.time`. Pinananatili ng `LocalPlayer.CharacterController.SetImmobilized(true)` ang manlalaro sa starting grid hanggang sa GO. |
| Oras sa bawat sector | Kunin ang `Time.time - lapStartTime` sa bawat checkpoint at ipakita ang `+/-` na diperensiya sa pinakamabilis na takbo. |
| Button sa pag-restart | Button ng UI na nasa world space na tumatawag sa `RaceController.ResetRace()` sa On Click (). |

Para sa button sa pag-restart, ipinaliliwanag sa [pag-bind ng UnityEvent sa method ng script](../events.md#calling-your-methods-from-unity-events) ang mga kinakailangan ng method.
