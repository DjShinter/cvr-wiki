---
title: "04: Løb med omgange"
description: "Et løbssystem til en verden med kontrolpunkter i fast rækkefølge, en omgangstæller, bedste omgangstid, et HUD og nulstilling."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Et løb med flere omgange i en verden bruger to scriptkomponenter, der arbejder sammen. Der sidder en `Checkpoint` på hvert kontrolpunkts triggerzone. Den bruger spilhændelsen `OnPlayerTriggerEnter` til at give en fælles `RaceController` besked, når den lokale spiller passerer. Controlleren tjekker rækkefølgen, holder styr på den aktuelle omgang og den bedste omgangstid og opdaterer et HUD med TMP-tekst.

## Opsætning af scenen (verdenskontekst)

1. Byg banens hierarki. Opret et GameObject med navnet `Race` som banens rodobjekt et sted i verdenen, og tilføj `RaceController`. Opret underobjekterne `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ..., ét pr. fysisk kontrolpunkt. Tilføj en `BoxCollider` eller en anden primitiv collider med `Is Trigger = true` på hvert kontrolpunkt. Gør den stor nok til, at spilleren passerer gennem den, og tilføj komponenten `Checkpoint`. Sæt `Race Controller` til banens rodobjekt, og sæt `Index` til `0` ved start- og målstregen og derefter til `1`, `2`, ... i den rækkefølge, spillerne passerer dem på en omgang.

2. Tilføj dit HUD. Placér et `Canvas` i World Space på banens rodobjekt eller på et skilt ved banen. Tilføj `TextMeshProUGUI`-underobjekter til omgang, tid og bedste omgangstid samt eventuelt en statuslinje. Tilknyt dem til `lapLabel`, `timeLabel`, `bestLabel` og `statusLabel` på `RaceController`. Udfyld `orderedCheckpoints` ved at trække kontrolpunkternes komponenter ind i løbsrækkefølge med start- og målstregen først. Indstil derefter `totalLaps` (standardværdien er `3`).

3. Tilføj en `CCKWasmProjectDescriptor` på verdens rodobjekt.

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

I en WASM-scriptkomponent når spillernes collidere aldrig frem til Unitys `OnTriggerEnter(Collider)`. Når en collider med tagget `LocalPlayer` eller `NetworkPlayer` går ind i triggerzonen, springer `WasmRuntimeBehaviour` Unity-hændelsen over og sender i stedet spilhændelsen `OnPlayerTriggerEnter(Player)` til den pågældende scriptkomponent (se signaturen under [Hændelser](../events.md)). Fordi hændelsen sendes til hver scriptkomponent for sig, er `this.index` nok til at fortælle `RaceController`, hvilket kontrolpunkt der blev passeret. Scriptet registrerer kun den lokale spillers passager.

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

`Update` ændrer kun tidsvisningen, når de viste hundrededele ændrer sig, så scriptet skriver sjældnere til TMP-teksten.

## Tilstandsmaskinen

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Fra | Betingelse | Til | Hvad ændrer sig |
| --- | --- | --- | --- |
| Venter (`raceActive` og `raceFinished` er falske) | Spilleren passerer kontrolpunkt 0 | Løbet er i gang | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Løbet er i gang | Spilleren passerer det forventede kontrolpunkt (1 til N-1) | Løbet er i gang | `expectedIndex` går videre til næste kontrolpunkt |
| Løbet er i gang | `expectedIndex` er 0, og spilleren passerer kontrolpunkt 0 | Omgangen er afsluttet | `bestLapTime` opdateres, hvis omgangen var hurtigere |
| Omgangen er afsluttet | `currentLap` er mindre end `totalLaps` | Løbet er i gang | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Omgangen er afsluttet | `currentLap` er lig med `totalLaps` | Løbet er afsluttet | `raceFinished = true`, `raceActive = false` |

Hvis spilleren passerer et kontrolpunkt i forkert rækkefølge, vises en statusbesked (`"Missed checkpoint N -- go back!"`). Omgangen fortsætter. Hvis du vil have strengere regler, kan du ændre `ReportCheckpoint`, så metoden nulstiller omgangen eller gør omgangstiden ugyldig.

## Tilladelsesmodel

Værten sender `OnPlayerTriggerEnter` direkte til scriptkomponenten på triggeren uden adgangskontrol. `LocalPlayer.PlayerObject` foretager heller ingen adgangskontrol. For at skrive til et TMP-tekstfelt skal det ligge i dit eget indhold (adgangsområdet `Self`), hvilket felterne i verdenen gør.

## Hvorfor løbet kører lokalt på klienten

`ReportCheckpoint` kaldes kun for den lokale spiller, og hver klient har sin egen tidtagning uden synkronisering. Spillerens egen klient afgør, om spilleren passerede kontrolpunktet. Det fjerner behovet for at afstemme rækkefølgen på tværs af klienter eller vælge en autoritativ klient.

Vil du have en rangliste for flere spillere, kan du sende en `Reliable`-besked om, at spilleren er i mål, med `WasmScripting.Networking.SendMessage` på sidste omgang. Saml beskederne på hver klient, og vis resultaterne i et separat tekstfelt. Se [Netværk](../networking.md) for, hvordan du sender og modtager beskeder.

## Udvidelser

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Spøgelsestilstand | Gem `LocalPlayer.CharacterController.GetPosition()` i en ringbuffer ved hvert `FixedUpdate` på den bedste omgang. Afspil derefter omgangen på næste forsøg med et gennemsigtigt spøgelsesobjekt. |
| Nedtælling | Tilføj en startnedtælling med 3, 2, 1, start, inden `raceActive` bliver sand. Beregn tiden ud fra forskelle i `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` holder spilleren på startpladsen, indtil løbet starter. |
| Sektortider | Gem `Time.time - lapStartTime` ved hvert kontrolpunkt, og vis forskellen med `+/-` i forhold til den bedste omgang. |
| Genstartsknap | En knap i brugerfladen i World Space, hvis `OnClick ()` kalder `RaceController.ResetRace()`. |

Afsnittet om at [knytte en UnityEvent til en scriptmetode](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) forklarer, hvad der sker med knappens `OnClick ()`-kald under build.
