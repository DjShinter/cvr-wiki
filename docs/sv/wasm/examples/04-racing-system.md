---
title: "04: Tävlingssystem med varvräkning"
description: "Ett tävlingssystem för världar med kontrollpunkter i ordning, varvräknare, bästa varvtid, HUD och omstart."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Med två skriptkomponenter kan du bygga en tävlingsbana med flera varv i en värld. En `Checkpoint` sitter på varje kontrollpunkts utlösarvolym och använder spelhändelsen `OnPlayerTriggerEnter` för att meddela en gemensam `RaceController` när den lokala spelaren passerar. Den ser till att kontrollpunkterna passeras i rätt ordning, håller reda på aktuellt varv och bästa varvtid och uppdaterar en HUD med TextMeshPro.

## Förbered scenen (världskontext)

1. Bygg upp banans hierarki. Skapa ett GameObject med namnet `Race` som rotobjekt någonstans i världen och lägg till `RaceController`. Skapa sedan ett barnobjekt per fysisk kontrollpunkt med namnen `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` och så vidare. Lägg till en `BoxCollider` (eller en annan enkel colliderform) med `Is Trigger = true` på varje kontrollpunkts GameObject. Anpassa storleken så att spelaren passerar genom volymen och lägg till komponenten `Checkpoint`. Sätt `Race Controller` till rotobjektet. Ange `0` i `Index` för start- och mållinjen, sedan `1`, `2` och så vidare i den ordning spelarna passerar kontrollpunkterna under ett varv.

2. Lägg till en HUD. Lägg en `Canvas` i världskoordinater på banans rotobjekt eller på en skylt vid banan. Lägg till `TextMeshProUGUI` som barnobjekt för aktuellt varv, tid och bästa varvtid, och eventuellt en statusrad. Koppla dem till `lapLabel`, `timeLabel`, `bestLabel` och `statusLabel` på `RaceController`. Fyll `orderedCheckpoints` genom att dra in kontrollpunkternas komponenter i tävlingsordning, med start- och mållinjen först. Ställ in `totalLaps` (standardvärde `3`).

3. Lägg en `CCKWasmProjectDescriptor` på världens rotobjekt.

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

Spelarnas colliders når aldrig Unitys `OnTriggerEnter(Collider)` i en WASM-skriptkomponent. När en collider med taggen `LocalPlayer` eller `NetworkPlayer` kommer in i utlösarvolymen hoppar `WasmRuntimeBehaviour` över Unity-händelsen och skickar i stället spelhändelsen `OnPlayerTriggerEnter(Player)` till den berörda skriptkomponenten. Signaturen finns i [Händelser](../events.md). Eftersom varje berörd komponent får händelsen räcker `this.index` för att tala om för `RaceController` vilken kontrollpunkt spelaren passerade. Skriptet räknar bara den lokala spelarens passager.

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

`Update` skriver bara om tidsetiketten när det visade antalet hundradelar ändras. Det minskar antalet skrivningar till TextMeshPro.

## Tillståndsmaskinen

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
| Väntar (`raceActive` och `raceFinished` är falska) | Spelaren passerar kontrollpunkt 0 | Tävling pågår | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Tävling pågår | Spelaren passerar nästa kontrollpunkt i ordningen (1 till N-1) | Tävling pågår | `expectedIndex` flyttas fram |
| Tävling pågår | `expectedIndex` är 0 och spelaren passerar kontrollpunkt 0 | Varv klart | `bestLapTime` uppdateras om varvet gick fortare |
| Varv klart | `currentLap` är mindre än `totalLaps` | Tävling pågår | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Varv klart | `currentLap` är lika med `totalLaps` | Tävling klar | `raceFinished = true`, `raceActive = false` |

En passage i fel ordning ger ett statusmeddelande (`"Missed checkpoint N -- go back!"`). Varvet fortsätter. Om du vill ha strängare regler kan du ändra `ReportCheckpoint` så att den nollställer varvet eller ogiltigförklarar varvtiden.

## Behörighetsmodell

Värden skickar `OnPlayerTriggerEnter` direkt till skriptkomponenten på utlösaren utan åtkomstkontroll. Även `LocalPlayer.PlayerObject` saknar åtkomstkontroll. För att skriva TextMeshPro-text måste etiketten finnas i ditt eget innehåll (åtkomstomfång `Self`), vilket etiketterna i världen gör.

## Varför tävlingen körs lokalt på klienten

`ReportCheckpoint` anropas bara för den lokala spelaren. Varje klient tar tid på sitt eget lopp utan att synkronisera med andra. Spelarens egen klient avgör om spelaren har passerat en kontrollpunkt, så du slipper samordna händelseordningen eller utse en klient som bestämmer resultatet.

Om du vill ha en gemensam resultattavla kan du skicka ett `Reliable`-meddelande med `WasmScripting.Networking.SendMessage` när spelaren går i mål på sista varvet. Samla in meddelandena på varje klient och visa resultaten i en egen etikett. [Nätverk](../networking.md) beskriver hur du skickar och tar emot meddelanden.

## Bygg vidare

| Utökning | Gör så här |
| --- | --- |
| Spökläge | Spara `LocalPlayer.CharacterController.GetPosition()` i en ringbuffert vid varje `FixedUpdate` under ett rekordvarv. Spela upp rörelsen vid nästa försök med ett halvgenomskinligt GameObject som spöke. |
| Nedräkning | Lägg till en nedräkning enligt 3-2-1-GO innan `raceActive` blir sant. Beräkna hur lång tid som gått med `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` håller kvar spelaren på startplatsen tills starten går. |
| Sektortider | Spara `Time.time - lapStartTime` vid varje kontrollpunkt och visa `+/-` jämfört med bästa varvet. |
| Omstartsknapp | Lägg till en knapp i ett gränssnitt i världskoordinater. Låt knappens `OnClick ()` anropa `RaceController.ResetRace()`. |

I avsnittet om att [koppla ett UnityEvent till en skriptmetod](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) kan du läsa vad som händer med omstartsknappens `OnClick ()` vid bygget.
