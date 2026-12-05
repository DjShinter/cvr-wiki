---
title: "04: Racesysteem met rondes"
description: "Een racesysteem voor werelden met checkpoints in vaste volgorde, een rondeteller, een snelste rondetijd, een HUD en een reset."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Dit voorbeeld bouwt met twee samenwerkende behaviours een race met rondes in een wereld. Op het triggergebied van elk checkpoint zit een `Checkpoint`. Via de spelgebeurtenis `OnPlayerTriggerEnter` meldt die aan één `RaceController` wanneer de lokale speler passeert. De controller controleert de volgorde, houdt de huidige ronde en de snelste rondetijd bij en werkt een TMP-HUD bij.

## Scène instellen (wereldcontext)

1. Bouw de hiërarchie van het parcours. Maak ergens in de wereld een hoofdobject `Race` en voeg `RaceController` toe. Maak daaronder de GameObjects `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ... aan, één per checkpoint op het parcours. Voeg aan elk checkpoint een `BoxCollider` (of een andere primitieve collider) toe met `Is Trigger = true`. Maak hem groot genoeg om de speler erdoorheen te laten gaan en voeg de component `Checkpoint` toe. Stel `Race Controller` in op het hoofdobject en `Index` op `0` voor de start- en finishlijn. Geef de rest `1`, `2`, ... in de volgorde waarin spelers ze passeren.

2. Voeg de HUD toe. Zet een `Canvas` in de wereldruimte op het hoofdobject van het parcours (of op een bord naast de baan). Voeg daaronder `TextMeshProUGUI`-objecten toe voor het rondenummer, de tijd, de snelste ronde en eventueel een statusregel. Koppel ze aan `lapLabel`, `timeLabel`, `bestLabel` en `statusLabel` op de `RaceController`. Sleep de checkpointcomponenten in wedstrijdvolgorde naar `orderedCheckpoints`, met de start- en finishlijn vooraan, en stel `totalLaps` in (standaard `3`).

3. Zet een `CCKWasmProjectDescriptor` op het hoofdobject van de wereld.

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

In een WASM-behaviour bereiken spelercolliders Unity's `OnTriggerEnter(Collider)` nooit. Als een collider met de tag `LocalPlayer` of `NetworkPlayer` het triggergebied binnenkomt, slaat `WasmRuntimeBehaviour` de Unity-gebeurtenis over en stuurt die door als spelgebeurtenis `OnPlayerTriggerEnter(Player)` van die specifieke behaviour. De signatuur staat bij [Gebeurtenissen](../events.md). Omdat de gebeurtenis per behaviour binnenkomt, is `this.index` genoeg om `RaceController` te laten weten welk checkpoint de speler is gepasseerd. Het script verwerkt alleen passages van de lokale speler.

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

`Update` schrijft pas naar het tijdlabel als de weergegeven honderdsten veranderen. Zo hoeft het script minder vaak tekst naar TMP te schrijven.

## De toestandsmachine

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Van | Aanleiding | Naar | Wat er verandert |
| --- | --- | --- | --- |
| Wachten (`raceActive` en `raceFinished` zijn onwaar) | De speler passeert checkpoint 0 | Racen | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Racen | De speler passeert het verwachte checkpoint (1 tot en met N-1) | Racen | `expectedIndex` gaat door naar het volgende checkpoint |
| Racen | `expectedIndex` is 0 en de speler passeert checkpoint 0 | Ronde voltooid | `bestLapTime` wordt bijgewerkt als deze ronde sneller was |
| Ronde voltooid | `currentLap` is kleiner dan `totalLaps` | Racen | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Ronde voltooid | `currentLap` is gelijk aan `totalLaps` | Gefinisht | `raceFinished = true`, `raceActive = false` |

Passeer je een checkpoint in de verkeerde volgorde, dan verschijnt er een statusmelding (`"Missed checkpoint N -- go back!"`) en loopt de ronde door. Wil je strengere regels, pas dan `ReportCheckpoint` aan zodat die de ronde opnieuw start of de rondetijd ongeldig maakt.

## Rechtenmodel

De host stuurt `OnPlayerTriggerEnter` zonder toegangscontrole rechtstreeks naar de behaviour op de trigger. Ook `LocalPlayer.PlayerObject` voert geen toegangscontrole uit. Om TMP-tekst te schrijven, moet het label in je eigen content staan (scope `Self`). De labels in deze wereld voldoen daaraan.

## Waarom elke client de race lokaal bijhoudt

`ReportCheckpoint` wordt alleen aangeroepen voor de lokale speler. Elke client houdt zijn eigen racetijd bij, zonder netwerksynchronisatie. Dat is bewust zo opgezet. De client van de speler bepaalt zelf of die een checkpoint is gepasseerd. Daardoor hoef je tussen clients geen volgorde af te stemmen of te bepalen welke client beslist.

Voor een klassement met meerdere spelers stuur je bij het voltooien van de laatste ronde met `WasmScripting.Networking.SendMessage` een `Reliable`-bericht waarin je meldt dat je gefinisht bent. Verzamel die berichten op elke client en toon de uitslag in een ander label. [Netwerkcommunicatie](../networking.md) behandelt het versturen en ontvangen.

## Mogelijke uitbreidingen

| Uitbreiding | Aanpak |
| --- | --- |
| Ghostmodus | Sla tijdens een ronde bij elke `FixedUpdate` de uitkomst van `LocalPlayer.CharacterController.GetPosition()` op in een ringbuffer. Speel de snelste ronde bij de volgende poging af met een doorschijnend GameObject als ghost. |
| Aftellen | Voeg een fase met 3, 2, 1, START toe voordat `raceActive` op waar komt te staan. Gebruik daarvoor verschillen in `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` houdt de speler op zijn startplek tot het startsein. |
| Sectortijden | Leg bij elk checkpoint `Time.time - lapStartTime` vast en toon het verschil met de beste poging als `+/-`. |
| Herstartknop | Een UI-knop in de wereldruimte waarvan `OnClick ()` de methode `RaceController.ResetRace()` aanroept. |

Bij [Een UnityEvent aan een scriptmethode koppelen](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) lees je wat de build met die `OnClick ()`-koppeling van de herstartknop doet.
