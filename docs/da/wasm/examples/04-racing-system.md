---
title: "04: Løb med omgange"
description: "Et løbssystem til verdener med fast rækkefølge for kontrolpunkterne, omgangstæller, registrering af bedste omgangstid, HUD og nulstilling."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

To scripts arbejder sammen om at afvikle et løb med flere omgange i en verden. På hvert kontrolpunkts triggerzone sidder en `Checkpoint`, som melder, når den lokale spiller passerer. En fælles `RaceController` kontrollerer rækkefølgen, tæller omgange, tager tid og opdaterer et HUD med TextMeshPro. Eksemplet viser, hvordan et script registrerer spillere i en trigger og kalder et andet script.

## Sceneopsætning [#scene-setup]

1. Opret et GameObject med navnet `Race` i verdenen, og tilføj `RaceController`.
2. Opret et underordnet GameObject for hvert kontrolpunkt, f.eks. `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Tilføj på hvert objekt en `BoxCollider` (eller en anden collider), markér Is Trigger, og dimensionér collideren, så spilleren passerer gennem den. Tilføj komponenten `Checkpoint`. Collideren og `Checkpoint` skal sidde på samme GameObject.
3. Indstil på hver `Checkpoint` feltet `Race Controller` til objektet `Race`, og sæt `Index` til `0` for start- og målstregen og derefter til `1`, `2` osv. i den rækkefølge, spillerne passerer kontrolpunkterne.
4. Tilføj et `Canvas` i World Space ved banen med tekstfelter af typen `TextMeshProUGUI` til omgang, tid og bedste omgangstid samt eventuelt en statuslinje. Træk dem ind i felterne `Lap Label`, `Time Label`, `Best Label` og `Status Label` på `RaceController`.
5. Udfyld `Ordered Checkpoints` ved at trække kontrolpunkternes komponenter ind i løbets rækkefølge med start- og målstregen først, og indstil `Total Laps` (standardværdi `3`).

## Checkpoint [#checkpoint]

Dette script er til verdener.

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

Spillernes collidere når aldrig frem til Unitys `OnTriggerEnter(Collider)` i et WASM-script. Når en spiller bevæger sig ind i en trigger, kalder spillet i stedet `OnPlayerTriggerEnter(Player)` på de scripts, der sidder på det pågældende GameObject, med spilleren som argument. Når spilleren forlader triggeren, kalder spillet `OnPlayerTriggerExit` (se signaturerne under [Hændelser](../events.md)). Da hændelsen når frem til kontrolpunktets eget script, er `this.index` nok til at fortælle `RaceController`, hvilket kontrolpunkt spilleren passerede. Andre spilleres passager udløser også hændelsen, så scriptet ser bort fra alle passager undtagen den lokale spillers.

`raceController.ReportCheckpoint(index)` er et almindeligt C#-kald. Alle scripts i en verden bygges ind i samme modul, så de kan gemme referencer til hinanden i felter og kalde hinandens metoder direkte.

## RaceController [#racecontroller]

Dette script er til verdener.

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

Begge scripts kan også hentes fra [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) og [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` skriver kun til tekstfeltet for tid, når de viste hundrededele af et sekund ændrer sig. Det begrænser antallet af skrivninger til feltet.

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
| Løb i gang | Spilleren passerer det forventede kontrolpunkt (1 til N-1) | Løb i gang | `expectedIndex` skifter til næste indeks |
| Løb i gang | `expectedIndex` er 0, og spilleren passerer kontrolpunkt 0 | Afsluttet omgang | `bestLapTime` opdateres, hvis omgangen var hurtigere |
| Afsluttet omgang | `currentLap` er mindre end `totalLaps` | Løb i gang | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Afsluttet omgang | `currentLap` er lig med `totalLaps` | Afsluttet løb | `raceFinished = true`, `raceActive = false` |

Hvis spilleren passerer et kontrolpunkt uden for rækkefølgen, viser scriptet en statusbesked (`"Missed checkpoint N -- go back!"`), men nulstiller ikke omgangen. Hvis du vil håndhæve rækkefølgen strengere, kan du ændre `ReportCheckpoint`, så metoden nulstiller omgangen eller gør omgangstiden ugyldig.

## Lokal registrering og tidtagning [#why-this-is-client-local]

Hver klient kører sin egen kopi af begge scripts, registrerer kun sin egen spillers passager og tager selv tid på løbet. Ingen af dataene synkroniseres. Det er bevidst, da kun din egen klient med sikkerhed ved, hvornår du passerede et kontrolpunkt. Dermed skal klienterne hverken afstemme rækkefølgen eller blive enige om, hvem der har styringen.

Hvis du vil vise en fælles rangliste, så send en besked om, at spilleren er kommet i mål, med `Networking.SendMessage` og `SendType.Reliable` på sidste omgang. Saml beskederne på hver klient, og vis resultaterne i et andet tekstfelt. [Netværk](../networking.md) gennemgår afsendelse og modtagelse, og [06: Netværkssynkroniseret tæller](06-networked-counter.md) viser et lille eksempel.

## Anvendelsesområder [#where-it-works]

Løbet er beregnet til en verden. Triggerhændelserne fungerer også i en prop, men scriptet kan kun skrive til HUD'ets tekstfelter, hvis de ligger i dit eget indhold. Ændringer via `LocalPlayer.CharacterController`, som i forslaget til en nedtælling nedenfor, påvirker kun spilleren på den pågældende klient.

## Afprøvning [#test-it]

Brug Build & Test i CCK's buildpanel. Gå gennem startstregen i spillet. Omgangsfeltet skifter til `Lap 1 / 3`, og tidtagningen starter. Passér kontrolpunkterne i rækkefølge og derefter startstregen igen for at afslutte en omgang. Spring med vilje et kontrolpunkt over for at se beskeden "Missed checkpoint". Hvis intet reagerer, så kontrollér, at Is Trigger er markeret på hvert kontrolpunkts collider, og at den sidder på samme GameObject som dets `Checkpoint`. Se også efter undtagelser i spillets log ([Spillets log](/logs/)).

## Udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Spøgelsestilstand | Gem resultatet af `LocalPlayer.CharacterController.GetPosition()` i en ringbuffer ved hvert `FixedUpdate` på den bedste omgang. Afspil bevægelsen på næste forsøg med et halvgennemsigtigt GameObject som spøgelse. |
| Nedtælling | Tilføj en nedtælling med 3, 2, 1, start, inden `raceActive` bliver sand, og beregn intervallerne ud fra forskelle i `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` holder spilleren på startpladsen, indtil løbet starter. |
| Sektortider | Registrér `Time.time - lapStartTime` ved hvert kontrolpunkt, og vis afvigelsen fra det bedste løb med `+/-`. |
| Genstartsknap | En knap i brugerfladen i World Space, hvis On Click () kalder `RaceController.ResetRace()`. |

Afsnittet om [tilknytning af UnityEvent til en scriptmetode](../events.md#calling-your-methods-from-unity-events) forklarer, hvilke krav genstartsknappens metode skal opfylde.
