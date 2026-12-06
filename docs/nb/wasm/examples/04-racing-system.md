---
title: "04: Rundeløp med tidtaking"
description: "Et løpssystem for verdener med kontrollpunkter i fast rekkefølge, rundeteller, registrering av beste rundetid, HUD og nullstilling."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Rundeløpet i dette eksemplet bruker to skriptkomponenter som samarbeider. Når den lokale spilleren passerer et kontrollpunkt, bruker `Checkpoint`-komponenten på triggervolumet spillhendelsen `OnPlayerTriggerEnter` til å melde fra til én felles `RaceController`. Løpskontrolleren sjekker at spilleren passerer punktene i riktig rekkefølge, holder oversikt over gjeldende runde og beste rundetid og oppdaterer en HUD med TMP.

## Sceneoppsett (verdenskontekst) [#scene-setup-world-context]

1. Bygg opp banehierarkiet. Opprett et GameObject med navnet `Race` et sted i verdenen, og legg `RaceController` på det. Bruk dette GameObject-et som rotobjekt for banen, med de underordnede objektene `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ..., ett for hvert fysiske kontrollpunkt. Legg til en `BoxCollider` (eller en annen primitiv collider) med `Is Trigger = true` på hvert kontrollpunkt. Tilpass størrelsen slik at spilleren passerer gjennom collideren, og legg til komponenten `Checkpoint`. Sett feltet `Race Controller` til banens rotobjekt. Gi start- og målstreken `Index` `0`, og gi de øvrige kontrollpunktene indeksene `1`, `2`, ... i den rekkefølgen spillerne passerer dem på en runde.

2. Legg til HUD-en. Plasser et `Canvas` i verdenskoordinater på banens rotobjekt eller på en tavle ved banen, med et eget `TextMeshProUGUI`-underobjekt for rundenummer, tid og beste rundetid. Legg eventuelt til et underobjekt for statuslinjen. Koble tekstfeltene til henholdsvis `lapLabel`, `timeLabel`, `bestLabel` og `statusLabel` på `RaceController`. Dra kontrollpunktkomponentene inn i `orderedCheckpoints` i løpsrekkefølge, med start- og målstreken som første oppføring, og angi antall runder i `totalLaps` (standardverdien er `3`).

3. Legg til en `CCKWasmProjectDescriptor` på verdenens rotobjekt.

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

Spillernes collidere utløser aldri Unitys `OnTriggerEnter(Collider)` i en WASM-skriptkomponent. Når en collider med taggen `LocalPlayer` eller `NetworkPlayer` kommer inn i triggervolumet, hopper `WasmRuntimeBehaviour` over Unity-hendelsen og sender i stedet spillhendelsen `OnPlayerTriggerEnter(Player)` til den aktuelle skriptkomponenten. Du finner signaturen på siden om [hendelser](../events.md). Siden hver skriptkomponent mottar hendelsen for sitt eget triggervolum, er `this.index` nok til å fortelle `RaceController` hvilket kontrollpunkt spilleren passerte. Skriptet teller bare passeringene til den lokale spilleren.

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

`Update` skriver bare til tidsfeltet når hundredelene som vises, endrer seg, slik at skriptet slipper unødige oppdateringer av TMP-tekstfeltet.

## Løpets tilstandsmaskin [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Fra | Vilkår for overgang | Til | Endring |
| --- | --- | --- | --- |
| Venter (både `raceActive` og `raceFinished` er usanne) | Spilleren passerer kontrollpunkt 0 | Løp pågår | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Løp pågår | Spilleren passerer det forventede kontrollpunktet (1 til N-1) | Løp pågår | `expectedIndex` settes til indeksen for neste kontrollpunkt |
| Løp pågår | `expectedIndex` er 0, og spilleren passerer kontrollpunkt 0 | Runde fullført | `bestLapTime` får ny verdi hvis runden var raskere |
| Runde fullført | `currentLap` er lavere enn `totalLaps` | Løp pågår | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Runde fullført | `currentLap` har samme verdi som `totalLaps` | Løp ferdig | `raceFinished = true`, `raceActive = false` |

Når spilleren passerer et kontrollpunkt utenom den fastsatte rekkefølgen, fortsetter runden med statusmeldingen `"Missed checkpoint N -- go back!"`. Vil du håndheve rekkefølgen strengere, kan du endre `ReportCheckpoint` slik at metoden nullstiller runden eller forkaster rundetiden.

## Tillatelsesmodell [#permission-model]

Verten sender `OnPlayerTriggerEnter` direkte til skriptkomponenten på objektet med triggervolumet uten å kontrollere tilgangen. Tilgang til `LocalPlayer.PlayerObject` utløser heller ingen slik kontroll. Skriving til et TMP-tekstfelt krever at feltet ligger i samme innhold som skriptet (tilgangsområdet `Self`), slik tekstfeltene i verdenen gjør.

## Løpslogikk på den lokale klienten [#why-this-is-client-local]

Skriptet kaller `ReportCheckpoint` bare for den lokale spilleren, og hver klient fører sin egen løpsklokke uten synkronisering. Oppsettet lar med vilje spillerens egen klient avgjøre om kontrollpunktet er passert, slik at klientene slipper å samordne passeringene eller avgjøre hvem som har styringsretten.

Hvis du vil ha en felles resultatliste, kan du på siste runde sende en `Reliable`-melding om at spilleren er i mål ved hjelp av `WasmScripting.Networking.SendMessage`. Samle meldingene på hver klient og vis resultatlisten i et eget tekstfelt. Siden om [nettverk](../networking.md) forklarer hvordan skript sender og mottar meldinger.

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Spøkelsesmodus | Registrer `LocalPlayer.CharacterController.GetPosition()` ved hvert `FixedUpdate` og lagre posisjonene i en ringbuffer for den beste runden. Spill av bevegelsen ved neste forsøk med et halvgjennomsiktig GameObject som spøkelse. |
| Nedtelling | Bruk differanser mellom verdier fra `Time.time` til å telle ned 3-2-1-GO før `raceActive` settes til sann. Hold spilleren på startfeltet frem til GO med `LocalPlayer.CharacterController.SetImmobilized(true)`. |
| Sektortider | Registrer `Time.time - lapStartTime` ved hvert kontrollpunkt og vis avviket fra den beste runden med `+/-`. |
| Knapp for omstart | Legg til en knapp i et brukergrensesnitt som gjengis i verdenskoordinater, og la `OnClick ()` kalle `RaceController.ResetRace()`. |

Avsnittet om [kobling av UnityEvent til en skriptmetode](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) forklarer hvordan CCK behandler oppføringen `OnClick ()` for omstartsknappen under bygging.
