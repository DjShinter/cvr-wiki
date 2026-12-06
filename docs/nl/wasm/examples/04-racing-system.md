---
title: "04: Racesysteem voor meerdere rondes"
description: "Een racesysteem voor werelden met een vaste checkpointvolgorde, een rondeteller, registratie van de snelste rondetijd, een HUD en een mogelijkheid om opnieuw te beginnen."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

In dit voorbeeld werken twee scripts samen om in een wereld een race over meerdere rondes te organiseren. Op het GameObject van elk triggergebied luistert een `Checkpoint` naar de spelgebeurtenis `OnPlayerTriggerEnter` en meldt aan de centrale `RaceController` wanneer de lokale speler passeert. De controller controleert of de speler de checkpoints in de juiste volgorde passeert, houdt de huidige ronde en de snelste rondetijd bij en werkt de TMP-HUD bij.

## Scèneconfiguratie (wereldcontext) [#scene-setup-world-context]

1. Richt de hiërarchie van het parcours in. Maak ergens in de wereld een hoofdobject `Race` met de component `RaceController` en voeg daaronder voor elk checkpoint op het parcours een GameObject toe (`Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, enzovoort). Geef elk checkpoint een `BoxCollider` (of een andere primitieve collider) met `Is Trigger = true` en kies de afmetingen zo dat de speler erdoorheen gaat. Voeg ook de component `Checkpoint` toe en laat `Race Controller` naar het hoofdobject verwijzen. Geef `Index` de waarde `0` bij de start- en finishlijn en nummer de overige checkpoints vanaf `1`, `2`, enzovoort, in de volgorde waarin spelers ze tijdens een ronde passeren.

2. Voeg voor de HUD een `Canvas` toe aan het hoofdobject van het parcours of plaats het op een bord naast de baan. Laat het Canvas in het wereldcoördinatenstelsel renderen en voeg onderliggende `TextMeshProUGUI`-objecten toe voor het rondenummer, de tijd, de snelste rondetijd en eventueel een statusregel. Koppel de labels aan `lapLabel`, `timeLabel`, `bestLabel` en `statusLabel` op de `RaceController`. Vul `orderedCheckpoints` door de checkpointcomponenten in de volgorde van de race naar de lijst te slepen, met de start- en finishlijn als eerste. Stel daarna `totalLaps` in (standaard `3`).

3. Voeg een `CCKWasmProjectDescriptor` toe aan het hoofdobject van de wereld.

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

Een WASM-scriptinstantie ontvangt voor colliders van spelers nooit de Unity-gebeurtenis `OnTriggerEnter(Collider)`. Zodra een collider met de tag `LocalPlayer` of `NetworkPlayer` het triggergebied binnenkomt, slaat `WasmRuntimeBehaviour` de Unity-gebeurtenis over en stuurt de spelgebeurtenis `OnPlayerTriggerEnter(Player)` naar de betreffende scriptinstantie. Zie [Gebeurtenissen](../events.md) voor de signatuur. Omdat elke scriptinstantie haar eigen gebeurtenissen ontvangt, volstaat `this.index` om `RaceController` te laten weten welk checkpoint de speler heeft gepasseerd. Het script verwerkt daarbij alleen passages van de lokale speler.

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

`Update` wijzigt het tijdlabel alleen als de weergegeven honderdsten van een seconde veranderen, zodat het script minder vaak tekst naar TMP hoeft te schrijven.

## Toestandsmachine van de race [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Begintoestand | Voorwaarde | Volgende toestand | Wijzigingen |
| --- | --- | --- | --- |
| In afwachting van de start (`raceActive` en `raceFinished` zijn beide onwaar) | De speler passeert checkpoint 0 | Race bezig | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Race bezig | De speler passeert het verwachte checkpoint (1 tot en met N-1) | Race bezig | `expectedIndex` wijst daarna naar het volgende checkpoint |
| Race bezig | De speler passeert checkpoint 0 terwijl `expectedIndex` op 0 staat | Ronde voltooid | Als de ronde sneller was, krijgt `bestLapTime` de nieuwe snelste rondetijd |
| Ronde voltooid | `currentLap` ligt onder `totalLaps` | Race bezig | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Ronde voltooid | `currentLap` heeft dezelfde waarde als `totalLaps` | Race voltooid | `raceFinished = true`, `raceActive = false` |

Als de speler een checkpoint in de verkeerde volgorde passeert, verschijnt de statusmelding `"Missed checkpoint N -- go back!"` en loopt de ronde door. Pas voor strengere regels `ReportCheckpoint` zo aan dat de methode de ronde opnieuw start of de rondetijd ongeldig maakt.

## Rechtenmodel [#permission-model]

De host stuurt `OnPlayerTriggerEnter` rechtstreeks naar de scriptinstantie op de trigger, zonder toegangscontrole. Ook `LocalPlayer.PlayerObject` voert geen toegangscontrole uit. Het script kan TMP-tekst wijzigen wanneer het label tot dezelfde content behoort als het script (scope `Self`), zoals bij de labels in deze wereld.

## Lokale verwerking van de race per client [#why-this-is-client-local]

`ReportCheckpoint` wordt alleen aangeroepen voor de lokale speler en elke client houdt de eigen racetijd bij zonder gegevens te synchroniseren. Dat is een bewuste keuze, omdat de client van de speler zelf vaststelt of de speler een checkpoint heeft gepasseerd. Daardoor hoeven clients onderling geen volgorde af te stemmen of een beslissende client aan te wijzen.

Verstuur voor een klassement met meerdere spelers na de laatste ronde via `WasmScripting.Networking.SendMessage` een `Reliable`-bericht dat meldt dat de speler is gefinisht. Verzamel de berichten op elke client en toon de uitslag in een apart label. [Netwerkcommunicatie](../networking.md) beschrijft het verzenden en ontvangen van die berichten.

## Mogelijke uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Ghostmodus | Vraag tijdens een snelste ronde bij elke `FixedUpdate` de positie op met `LocalPlayer.CharacterController.GetPosition()` en bewaar die in een ringbuffer. Speel die ronde bij de volgende poging af met een doorschijnend GameObject als ghost. |
| Aftelling | Laat het script 3, 2, 1, START aftellen voordat `raceActive` op waar komt te staan. Bereken de verstreken tijd aan de hand van `Time.time` en houd de speler met `LocalPlayer.CharacterController.SetImmobilized(true)` op de startpositie tot het startsein. |
| Sectortijden | Registreer bij elk checkpoint `Time.time - lapStartTime` en geef met `+/-` aan hoeveel sneller of langzamer de speler daar is dan bij de beste poging. |
| Herstartknop | Voeg een UI-knop toe in het wereldcoördinatenstelsel en laat `OnClick ()` de methode `RaceController.ResetRace()` aanroepen. |

De paragraaf over [UnityEvent-koppelingen met scriptmethoden](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) beschrijft hoe de CCK de `OnClick ()`-koppeling van de herstartknop tijdens de build omleidt.
