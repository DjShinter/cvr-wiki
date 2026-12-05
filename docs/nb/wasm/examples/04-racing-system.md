---
title: "04: Rundeløp med tidtaking"
description: "Et rundeløp for verdener med kontrollpunkter i fast rekkefølge, rundeteller, beste rundetid, HUD og nullstilling."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Dette rundeløpet for verdener bruker to skriptkomponenter som jobber sammen. En `Checkpoint` sitter på hvert kontrollpunkts triggervolum og bruker spillhendelsen `OnPlayerTriggerEnter` til å melde fra til én felles `RaceController` når den lokale spilleren passerer. Løpskontrolleren sjekker rekkefølgen, holder styr på gjeldende runde og beste rundetid og oppdaterer en HUD laget med TMP.

## Sceneoppsett (verdenskontekst)

1. Bygg banehierarkiet. Opprett et GameObject med navnet `Race` et sted i verdenen som rot for banen, og legg `RaceController` på det. Opprett så underobjektene `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ..., ett for hvert fysiske kontrollpunkt. På hvert kontrollpunkt legger du til en `BoxCollider` (eller en annen primitiv kolliderer) med `Is Trigger = true`. Tilpass størrelsen slik at spilleren passerer gjennom den, og legg til komponenten `Checkpoint`. Sett `Race Controller` til baneobjektet og `Index` til `0` for start- og målstreken, deretter `1`, `2`, ... i den rekkefølgen spillerne passerer punktene på en runde.

2. Legg til HUD-en. Plasser et `Canvas` i verdenskoordinater på banens rotobjekt eller på en tavle ved banen. Legg til `TextMeshProUGUI`-underobjekter for rundenummer, tid og beste rundetid, og eventuelt en statuslinje. Koble dem til `lapLabel`, `timeLabel`, `bestLabel` og `statusLabel` på `RaceController`. Fyll ut `orderedCheckpoints` ved å dra inn kontrollpunktkomponentene i løpsrekkefølge, med start- og målstreken først. Sett så `totalLaps` (standardverdien er `3`).

3. Legg en `CCKWasmProjectDescriptor` på verdensroten.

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

I en WASM-skriptkomponent når spillerens kolliderer aldri Unitys `OnTriggerEnter(Collider)`. Når en kolliderer med taggen `LocalPlayer` eller `NetworkPlayer` kommer inn i triggervolumet, hopper `WasmRuntimeBehaviour` over Unity-hendelsen og sender i stedet spillhendelsen `OnPlayerTriggerEnter(Player)` til den aktuelle skriptkomponenten (se signaturen under [Hendelser](../events.md)). Siden hver komponent mottar sin egen hendelse, holder det å sende `this.index` for å fortelle `RaceController` hvilket kontrollpunkt som ble passert. Skriptet ser bort fra passeringer fra andre spillere.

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

`Update` skriver bare til tidsfeltet når de viste hundredelene endrer seg. Dermed slipper TMP å oppdatere teksten unødvendig.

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

| Fra | Utløser | Til | Hva endres |
| --- | --- | --- | --- |
| Venter (`raceActive` og `raceFinished` er usanne) | Spilleren passerer kontrollpunkt 0 | Løp pågår | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Løp pågår | Spilleren passerer neste kontrollpunkt i rekken (1 til N-1) | Løp pågår | `expectedIndex` går videre til neste punkt |
| Løp pågår | `expectedIndex` er 0 og spilleren passerer kontrollpunkt 0 | Runde fullført | `bestLapTime` oppdateres hvis denne runden var raskere |
| Runde fullført | `currentLap` er mindre enn `totalLaps` | Løp pågår | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Runde fullført | `currentLap` er lik `totalLaps` | Løp ferdig | `raceFinished = true`, `raceActive = false` |

Hvis du passerer et kontrollpunkt i feil rekkefølge, vises en statusmelding (`"Missed checkpoint N -- go back!"`), og runden fortsetter. Hvis du vil ha strengere regler, kan du endre `ReportCheckpoint` slik at den nullstiller runden eller gjør rundetiden ugyldig.

## Tillatelsesmodell

Verten sender `OnPlayerTriggerEnter` direkte til skriptkomponenten på triggerobjektet uten tilgangskontroll. `LocalPlayer.PlayerObject` gjør heller ingen slik kontroll. For å skrive TMP-tekst må tekstfeltet ligge i ditt eget innhold (tilgangsområdet `Self`). Tekstfeltene i verdenen oppfyller kravet.

## Hvorfor løpet kjøres lokalt på klienten

`ReportCheckpoint` kalles bare for den lokale spilleren, og hver klient har sin egen løpsklokke uten synkronisering. Det er med vilje. Spillerens egen klient avgjør om kontrollpunktet er passert, så klientene trenger ikke bli enige om rekkefølgen på passeringene eller hvem som har det siste ordet.

Hvis du vil ha en resultatliste for flere spillere, kan du sende en `Reliable`-melding om at spilleren er i mål med `WasmScripting.Networking.SendMessage` på siste runde. Samle inn meldingene på hver klient og vis resultatene i et eget tekstfelt. [Nettverk](../networking.md) beskriver hvordan du sender og mottar meldinger.

## Bygg videre på eksemplet

| Utvidelse | Framgangsmåte |
| --- | --- |
| Spøkelsesmodus | Lagre `LocalPlayer.CharacterController.GetPosition()` i en ringbuffer ved hvert `FixedUpdate` på den beste runden. Spill av posisjonene ved neste forsøk med et halvgjennomsiktig GameObject som spøkelse. |
| Nedtelling | Legg til en nedtelling med 3-2-1-GO før `raceActive` blir sann. Bruk differansen i `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` holder spilleren på plass fram til GO. |
| Sektortider | Les `Time.time - lapStartTime` ved hvert kontrollpunkt og vis differansen (`+/-`) fra beste runde. |
| Omstartsknapp | Bruk en knapp i verdenskoordinater der `OnClick ()` kaller `RaceController.ResetRace()`. |

Se [kobling av UnityEvent til en skriptmetode](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) for å se hvordan CCK behandler omstartsknappens `OnClick ()`-oppføring under byggingen.
