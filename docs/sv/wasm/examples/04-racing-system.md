---
title: "04: Tävlingssystem med varvräkning"
description: "Ett tävlingssystem för världar med kontrollpunkter som ska passeras i rätt ordning, varvräkning, bästa varvtid, HUD och omstart."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Exemplet bygger upp ett varvlopp i en värld med två samverkande skriptkomponenter. På varje kontrollpunkts utlösarvolym finns en `Checkpoint` som via spelhändelsen `OnPlayerTriggerEnter` meddelar en gemensam `RaceController` när den lokala spelaren passerar. Den senare kontrollerar ordningen, håller reda på aktuellt varv och bästa varvtid och uppdaterar en HUD med TextMeshPro.

## Scenkonfiguration (världskontext) [#scene-setup-world-context]

1. Bygg upp banans hierarki genom att skapa ett GameObject med namnet `Race` som banans rotobjekt någonstans i världen och lägga till komponenten `RaceController`. Skapa sedan ett barnobjekt för varje fysisk kontrollpunkt och döp dem till `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` och så vidare. Lägg till en collider av typen `BoxCollider` (eller en annan enkel colliderform) på varje kontrollpunkt med `Is Trigger = true` och anpassa storleken så att spelaren passerar genom volymen. Lägg även till komponenten `Checkpoint` på varje kontrollpunkt och ange banans rotobjekt i fältet `Race Controller`. Ge start- och mållinjen värdet `0` i fältet `Index` och tilldela sedan `1`, `2` och så vidare i den ordning spelarna passerar kontrollpunkterna under ett varv.

2. Lägg till en HUD genom att placera en `Canvas` som renderas i världskoordinater under banans rotobjekt eller på en skylt nära banan. Skapa barnobjekt med `TextMeshProUGUI` för aktuellt varv, tid och bästa varvtid, samt vid behov en statusrad. Koppla dem i samma ordning till `lapLabel`, `timeLabel`, `bestLabel` och `statusLabel` på komponenten `RaceController`. Fyll listan `orderedCheckpoints` genom att dra in kontrollpunkternas komponenter i den ordning de passeras, med start- och mållinjen först, och ställ sedan in `totalLaps` (standardvärde `3`).

3. Lägg till komponenten `CCKWasmProjectDescriptor` på världens rotobjekt.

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

Unitys `OnTriggerEnter(Collider)` tar aldrig emot spelarnas colliders i en WASM-skriptkomponent. När en collider märkt med `LocalPlayer` eller `NetworkPlayer` kommer in i utlösarvolymen skickar `WasmRuntimeBehaviour` i stället spelhändelsen `OnPlayerTriggerEnter(Player)` direkt till den berörda skriptkomponenten utan att utlösa Unity-händelsen. Signaturen finns i [Händelser](../events.md). Eftersom händelsen skickas till just den komponenten räcker `this.index` för att tala om för `RaceController` vilken kontrollpunkt som passerades. Skriptet bortser från alla passager utom den lokala spelarens.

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

För att begränsa antalet skrivningar till TextMeshPro uppdaterar `Update` tidsetiketten bara när hundradelarna i den visade tiden ändras.

## Tillståndsmaskinen [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Från | Villkor | Till | Ändring |
| --- | --- | --- | --- |
| Vänteläge (`raceActive` och `raceFinished` är falska) | Spelaren passerar kontrollpunkt 0 | Pågående lopp | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Pågående lopp | Spelaren passerar den förväntade kontrollpunkten (1 till N-1) | Pågående lopp | `expectedIndex` ökas till nästa index |
| Pågående lopp | `expectedIndex` är 0 och spelaren passerar kontrollpunkt 0 | Avslutat varv | `bestLapTime` uppdateras om det senaste varvet tog kortare tid |
| Avslutat varv | `currentLap` är mindre än `totalLaps` | Pågående lopp | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Avslutat varv | `currentLap` är lika med `totalLaps` | Avslutat lopp | `raceFinished = true`, `raceActive = false` |

När en kontrollpunkt passeras i fel ordning visas statusmeddelandet `"Missed checkpoint N -- go back!"`, men varvet nollställs inte. För strängare regler kan `ReportCheckpoint` ändras så att metoden nollställer varvet eller ogiltigförklarar varvtiden.

## Behörighetsmodell [#permission-model]

Värden skickar `OnPlayerTriggerEnter` direkt till skriptkomponenten på utlösaren utan åtkomstkontroll, och `LocalPlayer.PlayerObject` gör heller ingen sådan kontroll. För att skriva till en TextMeshPro-etikett måste den finnas i samma innehåll som skriptet (åtkomstomfång `Self`). Etiketterna i världen uppfyller det kravet.

## Lokal körning på varje klient [#why-this-is-client-local]

`ReportCheckpoint` anropas bara för den lokala spelaren, och varje klient tar tid på sitt eget lopp utan någon synkronisering. Det är avsiktligt, eftersom spelarens egen klient avgör om en kontrollpunkt har passerats. Därmed behöver klienterna varken samordna händelseordningen eller fördela skrivrätten.

För en gemensam resultattavla skickas ett `Reliable`-meddelande med `WasmScripting.Networking.SendMessage` när spelaren går i mål på sista varvet. Varje klient samlar in meddelandena och visar resultaten i en separat etikett. Sändning och mottagning beskrivs i [Nätverk](../networking.md).

## Utökningar av tävlingssystemet [#extending-it]

| Utökning | Genomförande |
| --- | --- |
| Spökläge | Registrera positionen från `LocalPlayer.CharacterController.GetPosition()` i en ringbuffert vid varje `FixedUpdate` under ett rekordvarv och spela sedan upp rörelsen med ett halvgenomskinligt GameObject vid nästa försök. |
| Nedräkning | Lägg in en nedräkning enligt 3-2-1-GO innan `raceActive` blir sant och beräkna den förflutna tiden med `Time.time`. Håll kvar spelaren på startplatsen med `LocalPlayer.CharacterController.SetImmobilized(true)` tills starten går. |
| Sektortider | Registrera `Time.time - lapStartTime` vid varje kontrollpunkt och visa tidsskillnaden mot det bästa varvet med `+/-`. |
| Omstartsknapp | Lägg till en knapp i ett gränssnitt som renderas i världskoordinater och låt knappens `OnClick ()` anropa `RaceController.ResetRace()`. |

Avsnittet om [koppling av UnityEvent till skriptmetoder](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) beskriver hur posten i omstartsknappens `OnClick ()` bearbetas vid bygget.
