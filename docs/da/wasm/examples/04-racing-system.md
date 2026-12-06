---
title: "04: Løb med omgange"
description: "Et løbssystem til verdener med fast rækkefølge for kontrolpunkterne, omgangstæller, registrering af bedste omgangstid, HUD og nulstilling."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

To scriptkomponenter arbejder sammen om at afvikle et løb med flere omgange i en verden. På hvert kontrolpunkts triggerzone sidder en `Checkpoint`, som bruger spilhændelsen `OnPlayerTriggerEnter` til at melde den lokale spillers passager til en fælles `RaceController`. Den kontrollerer passagernes rækkefølge, registrerer den aktuelle omgang og den bedste omgangstid og holder HUD'et med TMP-tekst opdateret.

## Sceneopsætning (verdenskontekst) [#scene-setup-world-context]

1. Byg banens hierarki ved at oprette et GameObject med navnet `Race` som rodobjekt et sted i verdenen. Tilføj `RaceController` til objektet, og opret underobjekterne `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` osv., ét for hvert fysisk kontrolpunkt. Tilføj en `BoxCollider` eller en anden primitiv collider med `Is Trigger = true` på hvert kontrolpunkt, og dimensionér den, så spilleren bevæger sig igennem den under løbet. Tilføj derefter komponenten `Checkpoint`, vælg banens rodobjekt i `Race Controller`, og sæt `Index` til `0` for start- og målstregen og derefter `1`, `2` osv. i den rækkefølge, spillerne passerer kontrolpunkterne på en omgang.

2. Tilføj et `Canvas` i World Space på banens rodobjekt eller på et skilt ved banen. Opret `TextMeshProUGUI`-underobjekter til den aktuelle omgang, tiden og den bedste omgangstid samt eventuelt en statuslinje, og tilknyt dem til henholdsvis `lapLabel`, `timeLabel`, `bestLabel` og `statusLabel` på `RaceController`. Træk kontrolpunkternes komponenter ind i `orderedCheckpoints` i den rækkefølge, spillerne passerer dem, med start- og målstregen først. Indstil til sidst `totalLaps`, som har standardværdien `3`.

3. Placér en `CCKWasmProjectDescriptor` på verdenens rodobjekt.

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

Unitys `OnTriggerEnter(Collider)` modtager aldrig spillernes collidere i en WASM-scriptkomponent. Når en collider med tagget `LocalPlayer` eller `NetworkPlayer` bevæger sig ind i triggerzonen, sender `WasmRuntimeBehaviour` i stedet spilhændelsen `OnPlayerTriggerEnter(Player)` direkte til scriptkomponenten på den pågældende trigger (se signaturen under [Hændelser](../events.md)). Fordi kaldet går direkte til den komponent, kan den nøjes med at sende `this.index` til `RaceController` for at angive, hvilket kontrolpunkt spilleren passerede. Scriptet ser bort fra alle andre spilleres passager.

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

For at begrænse antallet af skrivninger til TMP-tekstfeltet opdaterer `Update` kun feltet, når de viste hundrededele af et sekund ændrer sig.

## Løbets tilstandsmaskine [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Fra | Betingelse | Til | Ændring |
| --- | --- | --- | --- |
| Afventer start (`raceActive` og `raceFinished` er falske) | Spilleren passerer kontrolpunkt 0 | Løb i gang | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Løb i gang | Spilleren passerer næste kontrolpunkt i rækkefølgen (1 til N-1) | Løb i gang | `expectedIndex` får indekset for næste kontrolpunkt |
| Løb i gang | Spilleren passerer kontrolpunkt 0, mens `expectedIndex` er 0 | Afsluttet omgang | Scriptet opdaterer `bestLapTime`, hvis omgangen var hurtigere end den hidtil bedste |
| Afsluttet omgang | `currentLap` er endnu ikke nået op på `totalLaps` | Løb i gang | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Afsluttet omgang | `currentLap` har nået `totalLaps` | Afsluttet løb | `raceFinished = true`, `raceActive = false` |

Hvis spilleren passerer et kontrolpunkt uden for rækkefølgen, viser scriptet statusbeskeden `"Missed checkpoint N -- go back!"`, mens omgangen fortsætter. Hvis du vil håndhæve rækkefølgen strengere, kan du ændre `ReportCheckpoint`, så metoden nulstiller omgangen eller gør omgangstiden ugyldig.

## Tilladelsesmodel [#permission-model]

Værten sender `OnPlayerTriggerEnter` direkte til scriptkomponenten på triggeren uden adgangskontrol, og `LocalPlayer.PlayerObject` foretager heller ingen kontrol. Skriveadgang til et TMP-tekstfelt kræver, at feltet ligger i dit eget indhold (adgangsområdet `Self`), som her omfatter tekstfelterne i verdenen.

## Lokal registrering og tidtagning [#why-this-is-client-local]

Scriptet kalder kun `ReportCheckpoint` for den lokale spiller, og hver klient tager selv tid på løbet. Løbsdataene synkroniseres bevidst ikke, da spillerens egen klient afgør, om spilleren har passeret kontrolpunktet. Dermed skal klienterne hverken afstemme passagernes rækkefølge eller blive enige om, hvem der har styringen.

Hvis du vil vise en rangliste for flere spillere, så send en `Reliable`-besked med `WasmScripting.Networking.SendMessage`, når spilleren kommer i mål på sidste omgang. Lad hver klient samle beskederne og vise resultaterne i et separat tekstfelt. [Netværk](../networking.md) beskriver, hvordan klienterne sender og modtager beskederne.

## Udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Spøgelsestilstand | Gem resultatet af `LocalPlayer.CharacterController.GetPosition()` i en ringbuffer ved hvert `FixedUpdate` på den bedste omgang. Afspil den gemte bevægelse på næste forsøg med et halvgennemsigtigt GameObject som spøgelse. |
| Nedtælling | Tilføj en nedtælling med 3, 2, 1, start, inden `raceActive` bliver sand, og beregn intervallerne ud fra forskelle mellem værdier af `Time.time`. Hold spilleren på startpladsen med `LocalPlayer.CharacterController.SetImmobilized(true)`, indtil løbet starter. |
| Sektortider | Registrér `Time.time - lapStartTime` ved hvert kontrolpunkt, og vis afvigelsen fra den bedste omgang med `+/-`. |
| Genstartsknap | Tilføj en knap i brugerfladen i World Space, og lad dens `OnClick ()` kalde `RaceController.ResetRace()`. |

Afsnittet om [tilknytning af UnityEvent til en scriptmetode](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) beskriver, hvordan CCK behandler genstartsknappens `OnClick ()`-kald under build.
