---
title: "04: Rundeløp med tidtaking"
description: "Et løpssystem for verdener med kontrollpunkter i fast rekkefølge, rundeteller, registrering av beste rundetid, HUD og nullstilling."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Dette eksemplet viser et rundeløp i en verden, med to skript som samarbeider. En `Checkpoint` på hvert kontrollpunkts triggervolum melder fra når den lokale spilleren passerer, mens én felles `RaceController` kontrollerer rekkefølgen, teller runder, tar tiden og oppdaterer en HUD med TextMeshPro. Eksemplet viser hvordan skript kan registrere spillere i et triggervolum og kalle metoder i andre skript.

## Sceneoppsett [#scene-setup]

1. Opprett et GameObject med navnet `Race` i verdenen, og legg til `RaceController`.
2. Opprett ett underordnet GameObject per kontrollpunkt, for eksempel `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Legg til en `BoxCollider` (eller en annen collider) med Is Trigger avkrysset på hvert objekt, og tilpass størrelsen slik at spilleren passerer gjennom den. Legg også til komponenten `Checkpoint`. Collideren og `Checkpoint` må ligge på samme GameObject.
3. Angi `Checkpoint`-komponentens `Race Controller` til objektet `Race` på hvert kontrollpunkt. Sett `Index` til `0` for start- og målstreken, deretter `1`, `2` og så videre i den rekkefølgen spillerne passerer punktene.
4. Legg til et `Canvas` i verdenskoordinater nær banen, med `TextMeshProUGUI`-tekstfelt for rundenummer, tid og beste rundetid, samt en valgfri statuslinje. Dra dem inn i `Lap Label`, `Time Label`, `Best Label` og `Status Label` på `RaceController`.
5. Dra kontrollpunktkomponentene inn i `Ordered Checkpoints` i løpsrekkefølge, med start- og målstreken først, og angi `Total Laps` (standardverdien er `3`).

## Checkpoint [#checkpoint]

Skriptet er beregnet på verdener.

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

Spillernes collidere utløser aldri Unitys `OnTriggerEnter(Collider)` i et WASM-skript. Når en spiller kommer inn i et triggervolum, kaller spillet i stedet `OnPlayerTriggerEnter(Player)` på skriptene på det aktuelle GameObject-et med spilleren som argument. Når spilleren går ut, kaller spillet `OnPlayerTriggerExit` (se [hendelser](../events.md) for signaturene). Siden kontrollpunktets eget skript mottar hendelsen, er `this.index` nok til å fortelle `RaceController` hvilket kontrollpunkt som ble passert. Andre spilleres passeringer utløser også hendelsen, så skriptet ignorerer alle passeringer som ikke gjelder den lokale spilleren.

`raceController.ReportCheckpoint(index)` er et vanlig C#-kall. Alle skriptene i én verden kompileres til samme modul, så de kan ha referanser til hverandre i felt og kalle hverandres metoder direkte.

## RaceController [#racecontroller]

Skriptet er beregnet på verdener.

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

Du kan også laste ned begge skriptene fra [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) og [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` skriver bare til tidsfeltet når hundredelene som vises, endrer seg. Det begrenser antallet tekstoppdateringer.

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

| Fra | Utløser | Til | Endring |
| --- | --- | --- | --- |
| Venter (`raceActive` og `raceFinished` er usanne) | Spilleren passerer kontrollpunkt 0 | Løp pågår | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Løp pågår | Spilleren passerer det forventede kontrollpunktet (1 til N-1) | Løp pågår | `expectedIndex` går videre til neste indeks |
| Løp pågår | `expectedIndex` er 0, og spilleren passerer kontrollpunkt 0 | Runde fullført | `bestLapTime` oppdateres hvis runden var raskere |
| Runde fullført | `currentLap` er lavere enn `totalLaps` | Løp pågår | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Runde fullført | `currentLap` er lik `totalLaps` | Løp ferdig | `raceFinished = true`, `raceActive = false` |

Når spilleren passerer et kontrollpunkt i feil rekkefølge, viser skriptet statusmeldingen (`"Missed checkpoint N -- go back!"`), men runden fortsetter. Hvis du vil ha strengere regler, kan du endre `ReportCheckpoint` slik at metoden nullstiller runden eller forkaster rundetiden.

## Løpslogikk på den lokale klienten [#why-this-is-client-local]

Hver klient kjører sin egen kopi av begge skriptene, registrerer bare sin lokale spillers passeringer og fører sin egen løpsklokke. Ingenting synkroniseres. Dette er et bevisst valg, fordi bare spillerens egen klient vet sikkert når spilleren passerte et kontrollpunkt. Dermed slipper klientene å samordne rekkefølgen på passeringene eller fordele styringsretten.

Hvis du vil ha en felles resultatliste, kan du sende en melding om at spilleren er i mål med `Networking.SendMessage` og `SendType.Reliable` på siste runde. Samle meldingene på hver klient og vis resultatene i et eget tekstfelt. Siden om [nettverk](../networking.md) beskriver sending og mottak av meldinger, og [06: Nettverkssynkronisert teller](06-networked-counter.md) viser et lite eksempel.

## Støttede innholdstyper [#where-it-works]

Løpet er beregnet på verdener. Triggerhendelsene fungerer også i en prop, men skriptet kan bare skrive til HUD-tekstfelt i sitt eget innhold. Endringer via `LocalPlayer.CharacterController`, som i nedtellingseksemplet nedenfor, påvirker bare den lokale spilleren.

## Testing [#test-it]

Bruk Build & Test i byggeverktøyet til CCK. Gå gjennom startstreken i spillet. Rundetelleren viser `Lap 1 / 3`, og tidtakingen begynner. Passer kontrollpunktene i riktig rekkefølge og kryss startstreken igjen for å fullføre en runde. Hopp over et kontrollpunkt med vilje for å se meldingen "Missed checkpoint". Hvis ingenting skjer, sjekk at Is Trigger er avkrysset på hvert kontrollpunkts collider, og at collideren ligger på samme GameObject som `Checkpoint`. Se også etter unntak i [spilloggen](/logs/).

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Spøkelsesmodus | Registrer `LocalPlayer.CharacterController.GetPosition()` i en ringbuffer ved hvert `FixedUpdate` under den beste runden. Spill av bevegelsen ved neste forsøk med et halvgjennomsiktig GameObject som spøkelse. |
| Nedtelling | Legg inn en nedtelling (3-2-1-GO) før `raceActive` settes til sann, ved hjelp av tidsdifferanser fra `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` holder spilleren på startfeltet frem til GO. |
| Sektortider | Registrer `Time.time - lapStartTime` ved hvert kontrollpunkt og vis avviket fra den beste runden med `+/-`. |
| Knapp for omstart | En knapp i et brukergrensesnitt i verdenskoordinater, der On Click () kaller `RaceController.ResetRace()`. |

Avsnittet om [kobling av UnityEvent til en skriptmetode](../events.md#calling-your-methods-from-unity-events) beskriver hvilke krav metoden til omstartsknappen må oppfylle.
