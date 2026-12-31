---
title: "04: Racesysteem voor meerdere rondes"
description: "Een racesysteem voor werelden met een vaste checkpointvolgorde, een rondeteller, registratie van de snelste rondetijd, een HUD en een resetfunctie."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

In dit voorbeeld vormen twee scripts samen een race over meerdere rondes in een wereld. Op elk triggergebied meldt een `Checkpoint` wanneer de lokale speler het checkpoint passeert. Een centrale `RaceController` controleert de volgorde, telt de rondes, meet de rondetijden en werkt de TextMeshPro-HUD bij. Het voorbeeld laat zien hoe een script spelers in een trigger detecteert en een ander script aanroept.

## Scèneconfiguratie [#scene-setup]

1. Maak in de wereld een GameObject met de naam `Race` en voeg `RaceController` toe.
2. Voeg per checkpoint een onderliggend GameObject toe, bijvoorbeeld `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Voeg aan elk object een `BoxCollider` (of een andere collider) toe, vink Is Trigger aan en kies de afmetingen zo dat de speler erdoorheen gaat. Voeg ook de component `Checkpoint` toe. De collider en de `Checkpoint` moeten op hetzelfde GameObject staan.
3. Stel op elke `Checkpoint` het veld `Race Controller` in op het object `Race` en geef `Index` de waarde `0` bij de start- en finishlijn. Geef de overige checkpoints vanaf `1`, `2` enzovoort een index in de volgorde waarin spelers ze passeren.
4. Voeg bij het parcours een `Canvas` in het wereldcoördinatenstelsel toe met `TextMeshProUGUI`-labels voor de ronde, de tijd en de snelste rondetijd, plus eventueel een statusregel. Sleep de labels naar `Lap Label`, `Time Label`, `Best Label` en `Status Label` op de `RaceController`.
5. Vul `Ordered Checkpoints` door de checkpointcomponenten in de volgorde van de race naar de lijst te slepen, met de start- en finishlijn als eerste. Stel `Total Laps` in (standaard `3`).

## Checkpoint [#checkpoint]

Dit script is bedoeld voor een wereld.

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

Colliders van spelers bereiken Unity's `OnTriggerEnter(Collider)` nooit in een WASM-script. Zodra een speler een trigger betreedt, roept het spel `OnPlayerTriggerEnter(Player)` aan op de scripts van dat GameObject, met de speler die het gebied betreedt. Bij het verlaten roept het spel `OnPlayerTriggerExit` aan (zie [Gebeurtenissen](../events.md) voor de signaturen). Omdat de gebeurtenis bij het script van het betreffende checkpoint aankomt, volstaat `this.index` om aan `RaceController` door te geven welk checkpoint is gepasseerd. Ook andere spelers activeren de gebeurtenis als ze een checkpoint passeren. Het script verwerkt alleen passages van de lokale speler.

`raceController.ReportCheckpoint(index)` is een gewone C#-aanroep. De CCK bouwt alle scripts in één wereld samen in dezelfde module, zodat ze in velden naar elkaar kunnen verwijzen en elkaars methoden rechtstreeks kunnen aanroepen.

## RaceController [#racecontroller]

Dit script is bedoeld voor een wereld.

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

Beide scripts zijn ook te downloaden via [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) en [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` wijzigt het tijdlabel alleen als de weergegeven honderdsten van een seconde veranderen, zodat het script minder vaak tekst hoeft te schrijven.

## Toestandsmachine [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Begintoestand | Trigger | Volgende toestand | Wijzigingen |
| --- | --- | --- | --- |
| In afwachting van de start (`raceActive` en `raceFinished` zijn beide onwaar) | De speler passeert checkpoint 0 | Race bezig | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Race bezig | De speler passeert het verwachte checkpoint (1 tot en met N-1) | Race bezig | `expectedIndex` wijst daarna naar het volgende checkpoint |
| Race bezig | `expectedIndex` is 0 en de speler passeert checkpoint 0 | Ronde voltooid | Als de ronde sneller was, krijgt `bestLapTime` de nieuwe snelste rondetijd |
| Ronde voltooid | `currentLap` ligt onder `totalLaps` | Race bezig | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Ronde voltooid | `currentLap` is gelijk aan `totalLaps` | Race voltooid | `raceFinished = true`, `raceActive = false` |

Als de speler een checkpoint in de verkeerde volgorde passeert, verschijnt de statusmelding (`"Missed checkpoint N -- go back!"`) en loopt de ronde door. Pas voor strengere regels `ReportCheckpoint` zo aan dat de methode de ronde opnieuw start of de rondetijd ongeldig maakt.

## Lokale verwerking per client [#why-this-is-client-local]

Elke client voert een eigen kopie van beide scripts uit, meldt alleen passages van de eigen speler en houdt een eigen racetijd bij. Er wordt bewust niets gesynchroniseerd. Alleen de client van de speler kan met zekerheid vaststellen wanneer die een checkpoint passeerde, zodat clients onderling geen volgorde hoeven af te stemmen of een beslissende client hoeven aan te wijzen.

Verstuur voor een gezamenlijk klassement na de laatste ronde met `Networking.SendMessage` en `SendType.Reliable` een bericht dat de speler zojuist is gefinisht. Verzamel die berichten op elke client en toon ze in een apart label. [Netwerkcommunicatie](../networking.md) beschrijft het verzenden en ontvangen van berichten. [06: Gesynchroniseerde teller](06-networked-counter.md) is een klein voorbeeld.

## Ondersteunde contenttypen [#where-it-works]

De race is bedoeld voor een wereld. De triggergebeurtenissen werken ook in een prop, maar de HUD-labels zijn alleen te wijzigen als ze tot de eigen content behoren. Wijzigingen via `LocalPlayer.CharacterController`, zoals bij de aftelling hieronder, hebben alleen invloed op de speler op de betreffende client.

## Testprocedure [#test-it]

Gebruik Build & Test in de builder van de CCK. Loop in het spel over de startlijn. Het rondelabel verandert in `Lap 1 / 3` en de tijd begint te lopen. Passeer de checkpoints in de juiste volgorde en ga opnieuw over de startlijn om een ronde af te ronden. Sla opzettelijk een checkpoint over om de melding "Missed checkpoint" te zien. Als er niets gebeurt, controleer dan of bij de collider van elk checkpoint Is Trigger is aangevinkt en of de collider op hetzelfde GameObject staat als de bijbehorende `Checkpoint`. Controleer ook het logbestand van het spel op uitzonderingen ([Logbestanden van het spel](/logs/)).

## Mogelijke uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Ghostmodus | Vraag tijdens een snelste ronde bij elke `FixedUpdate` de positie op met `LocalPlayer.CharacterController.GetPosition()` en bewaar die in een ringbuffer. Speel die ronde bij de volgende poging af met een doorschijnend GameObject als ghost. |
| Aftelling | Voeg een aftelfase van 3, 2, 1, START toe voordat `raceActive` op waar komt te staan. Bereken de verstreken tijd uit de verschillen in `Time.time`. Met `LocalPlayer.CharacterController.SetImmobilized(true)` blijft de speler op de startpositie tot het startsein. |
| Sectortijden | Registreer bij elk checkpoint `Time.time - lapStartTime` en geef met `+/-` aan hoeveel sneller of langzamer de speler daar is dan bij de beste poging. |
| Herstartknop | Een UI-knop in het wereldcoördinatenstelsel waarvan On Click () de methode `RaceController.ResetRace()` aanroept. |

Voor de herstartknop staat in [UnityEvent koppelen aan een scriptmethode](../events.md#calling-your-methods-from-unity-events) aan welke eisen de methode moet voldoen.
