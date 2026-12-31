---
title: "04: Tävlingssystem med varvräkning"
description: "Ett tävlingssystem för världar med kontrollpunkter i bestämd ordning, varvräkning, bästa varvtid, HUD och återställning."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Exemplet visar ett varvlopp i en värld med två samverkande skript. En `Checkpoint` på varje kontrollpunkts utlösarvolym rapporterar när den lokala spelaren passerar genom den. En gemensam `RaceController` kontrollerar ordningen, räknar och tar tid på varven samt uppdaterar en HUD med TextMeshPro. Exemplet visar hur skript kan upptäcka spelare i en utlösarvolym och anropa varandra.

## Scenkonfiguration [#scene-setup]

1. Skapa ett GameObject med namnet `Race` i världen och lägg till `RaceController`.
2. Skapa ett GameObject som barnobjekt för varje kontrollpunkt, till exempel `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Lägg till en `BoxCollider` (eller en annan collider) på varje objekt, markera Is Trigger och anpassa storleken så att spelaren passerar genom volymen. Lägg till komponenten `Checkpoint`. Collidern och `Checkpoint` måste finnas på samma GameObject.
3. Ange för varje `Checkpoint` fältet `Race Controller` till objektet `Race` och `Index` till `0` för start- och mållinjen, sedan `1`, `2` och så vidare i den ordning spelarna passerar kontrollpunkterna.
4. Lägg till en `Canvas` i världskoordinater nära banan med textkomponenter av typen `TextMeshProUGUI` för varv, tid och bästa varvtid samt en valfri statusrad. Dra dem till fälten `Lap Label`, `Time Label`, `Best Label` och `Status Label` på `RaceController`.
5. Fyll listan `Ordered Checkpoints` genom att dra dit kontrollpunkternas komponenter i tävlingsordning, med start- och mållinjen först. Ange `Total Laps` (standardvärde `3`).

## Checkpoint [#checkpoint]

Det här skriptet är avsett för världar.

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

I ett WASM-skript utlöser spelarens colliders aldrig Unity-händelsen `OnTriggerEnter(Collider)`. När en spelare går in i en utlösarvolym anropar spelet i stället `OnPlayerTriggerEnter(Player)` på skripten som finns på det aktuella objektet och skickar med spelaren som gick in. När spelaren lämnar volymen anropas `OnPlayerTriggerExit` (signaturerna finns i [Händelser](../events.md)). Eftersom kontrollpunktens eget skript tar emot händelsen räcker `this.index` för att tala om för `RaceController` vilken kontrollpunkt som passerades. Även andra spelares passager utlöser händelsen, så skriptet ignorerar alla passager utom den lokala spelarens.

Anropet `raceController.ReportCheckpoint(index)` är ett vanligt C#-anrop. Alla skript i en värld byggs in i samma modul, så skripten kan ha referenser till varandra i sina fält och anropa varandras metoder direkt.

## RaceController [#racecontroller]

Det här skriptet är avsett för världar.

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

Båda skripten finns även att ladda ned från [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) och [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` skriver bara om tidstexten när de visade hundradelarna ändras, vilket minskar antalet skrivningar till textfältet.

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

| Från | Händelse | Till | Ändring |
| --- | --- | --- | --- |
| Vänteläge (`raceActive` och `raceFinished` är falska) | Spelaren passerar kontrollpunkt 0 | Pågående lopp | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Pågående lopp | Spelaren passerar nästa kontrollpunkt i ordningen (1 till N-1) | Pågående lopp | `expectedIndex` ökas |
| Pågående lopp | `expectedIndex` är 0 och spelaren passerar kontrollpunkt 0 | Avslutat varv | `bestLapTime` uppdateras om varvet gick snabbare |
| Avslutat varv | `currentLap` är mindre än `totalLaps` | Pågående lopp | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Avslutat varv | `currentLap` är lika med `totalLaps` | Avslutat lopp | `raceFinished = true`, `raceActive = false` |

En passage i fel ordning ger ett statusmeddelande (`"Missed checkpoint N -- go back!"`), men återställer inte varvet. För strängare regler kan `ReportCheckpoint` ändras så att varvet återställs eller varvtiden ogiltigförklaras.

## Lokal körning på klienten [#why-this-is-client-local]

Varje klient kör en egen kopia av båda skripten, rapporterar bara den egna spelarens passager och håller reda på den egna tidtagningen. Ingenting synkroniseras. Det är avsiktligt, eftersom spelarens egen klient är den enda som med säkerhet vet när spelaren passerade en kontrollpunkt. Därmed uppstår inga problem med ordningsföljd eller skrivrätt.

För en gemensam topplista kan ett meddelande om avslutat lopp skickas med `Networking.SendMessage` och `SendType.Reliable` på sista varvet. Samla in meddelandena på varje klient och visa dem i ett separat textfält. [Nätverk](../networking.md) beskriver sändning och mottagning, och [06: Nätverkssynkroniserad räknare](06-networked-counter.md) visar ett litet exempel.

## Innehållstyper [#where-it-works]

Loppet är avsett för en värld. Händelser från utlösarvolymer fungerar även på props, men texten i HUD kan bara ändras om textkomponenterna ingår i skriptets eget innehåll. Ändringar via `LocalPlayer.CharacterController`, som nedräkningen nedan, påverkar bara den lokala spelaren.

## Testning [#test-it]

Använd Build & Test i CCK:s byggverktyg. Gå genom startlinjen i spelet. Varvtexten ändras till `Lap 1 / 3` och tidtagningen börjar. Passera kontrollpunkterna i ordning och sedan startlinjen igen för att slutföra ett varv. Hoppa avsiktligt över en kontrollpunkt för att se meddelandet "Missed checkpoint". Om inget reagerar, kontrollera att Is Trigger är markerat på varje kontrollpunkts collider och att collidern finns på samma GameObject som dess `Checkpoint`. Leta även efter undantag i spelloggen ([Spelloggar](/logs/)).

## Utökningar [#extending-it]

| Utökning | Genomförande |
| --- | --- |
| Spökläge | Spara `LocalPlayer.CharacterController.GetPosition()` vid varje `FixedUpdate` i en ringbuffert under ett varv med bästa tid och spela upp rörelsen vid nästa försök med ett halvgenomskinligt GameObject som spöke. |
| Nedräkning | Lägg in en nedräkning 3-2-1-GO innan `raceActive` blir sant, med tidsskillnader från `Time.time`. Anropet `LocalPlayer.CharacterController.SetImmobilized(true)` håller spelaren på startplatsen fram till GO. |
| Sektortider | Registrera `Time.time - lapStartTime` vid varje kontrollpunkt och visa `+/-` i förhållande till bästa loppet. |
| Omstartsknapp | En gränssnittsknapp i världskoordinater vars On Click () anropar `RaceController.ResetRace()`. |

För omstartsknappen beskriver [koppling av en UnityEvent till en skriptmetod](../events.md#calling-your-methods-from-unity-events) vilka krav som ställs på metoden.
