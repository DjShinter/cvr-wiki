---
title: "04: Wyścig na okrążenia"
description: "Wyścig w świecie z punktami kontrolnymi pokonywanymi w ustalonej kolejności, licznikiem okrążeń, pomiarem najlepszego czasu, HUD-em i opcją restartu."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Ten wyścig w świecie opiera się na dwóch współpracujących komponentach skryptowych. Każdy punkt kontrolny ma w strefie wyzwalacza komponent `Checkpoint`, który przez zdarzenie gry `OnPlayerTriggerEnter` zgłasza przejazd lokalnego gracza do wspólnego `RaceController`. Kontroler sprawdza kolejność, liczy okrążenia, zapamiętuje najlepszy czas okrążenia i aktualizuje HUD z etykietami TMP.

## Konfiguracja sceny (kontekst świata)

1. Zbuduj hierarchię toru. Utwórz w świecie główny obiekt GameObject `Race` i dodaj do niego `RaceController`. Utwórz obiekty potomne GameObject `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` itd., po jednym na każdy punkt kontrolny na torze. Do każdego dodaj `BoxCollider` (lub kolider o innym prostym kształcie) z ustawieniem `Is Trigger = true` i dopasuj rozmiar tak, żeby gracz przejeżdżał przez jego obszar. Dodaj też komponent `Checkpoint`. W polu `Race Controller` wskaż główny obiekt toru. W polu `Index` ustaw `0` dla linii startu i mety, a potem `1`, `2` itd., w kolejności pokonywania punktów na okrążeniu.

2. Dodaj HUD. Na głównym obiekcie toru albo na tablicy obok toru umieść `Canvas` renderowany w układzie współrzędnych świata. Dodaj do niego potomne etykiety `TextMeshProUGUI` na numer okrążenia, bieżący i najlepszy czas oraz opcjonalnie wiersz stanu. Przypisz je do pól `lapLabel`, `timeLabel`, `bestLabel` i `statusLabel` w `RaceController`. Przeciągnij komponenty punktów kontrolnych na listę `orderedCheckpoints` w kolejności przejazdu, zaczynając od linii startu i mety. Ustaw `totalLaps` (domyślnie `3`).

3. Dodaj `CCKWasmProjectDescriptor` do głównego obiektu świata.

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

W komponencie skryptowym WASM kolidery graczy nie trafiają do zdarzenia Unity `OnTriggerEnter(Collider)`. Gdy kolider z tagiem `LocalPlayer` lub `NetworkPlayer` wejdzie w strefę wyzwalacza, `WasmRuntimeBehaviour` pomija zdarzenie Unity i przekazuje do tego komponentu zdarzenie gry `OnPlayerTriggerEnter(Player)`. Sygnaturę znajdziesz na stronie [Zdarzenia](../events.md). Zdarzenie trafia do konkretnego komponentu, więc `this.index` wystarcza, żeby `RaceController` wiedział, który punkt przekroczono. Skrypt uwzględnia tylko przejazdy lokalnego gracza.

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

`Update` zmienia tekst etykiety czasu tylko wtedy, gdy zmienia się wyświetlana wartość setnych sekundy. Dzięki temu rzadziej zapisuje tekst w TMP.

## Maszyna stanów

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Stan początkowy | Warunek przejścia | Stan końcowy | Co się zmienia |
| --- | --- | --- | --- |
| Oczekiwanie (`raceActive` i `raceFinished` mają wartość false) | Gracz przejeżdża przez punkt kontrolny 0 | Wyścig trwa | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Wyścig trwa | Gracz przejeżdża przez oczekiwany punkt kontrolny (od 1 do N-1) | Wyścig trwa | `expectedIndex` wskazuje następny punkt |
| Wyścig trwa | `expectedIndex` wynosi 0, a gracz przejeżdża przez punkt kontrolny 0 | Okrążenie ukończone | `bestLapTime` zmienia się, jeśli to okrążenie było szybsze |
| Okrążenie ukończone | `currentLap` jest mniejsze niż `totalLaps` | Wyścig trwa | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Okrążenie ukończone | `currentLap` jest równe `totalLaps` | Wyścig ukończony | `raceFinished = true`, `raceActive = false` |

Przejazd przez punkt kontrolny w złej kolejności wyświetla komunikat (`"Missed checkpoint N -- go back!"`). Okrążenie trwa dalej. Jeśli chcesz zaostrzyć zasady, zmień `ReportCheckpoint` tak, żeby zaczynał okrążenie od nowa albo unieważniał jego czas.

## Model uprawnień

Host przekazuje `OnPlayerTriggerEnter` bezpośrednio do komponentu skryptowego na triggerze, bez sprawdzania dostępu. `LocalPlayer.PlayerObject` również pomija to sprawdzenie. Żeby zapisać tekst w TMP, etykieta musi należeć do twojej zawartości (zakres `Self`). Etykiety w świecie spełniają ten warunek.

## Dlaczego wyścig działa lokalnie u klienta

`ReportCheckpoint` jest wywoływany tylko dla lokalnego gracza. Każdy klient mierzy czas wyścigu samodzielnie, bez synchronizacji. O tym, czy gracz przejechał przez punkt kontrolny, decyduje jego własny klient. Dzięki temu nie trzeba uzgadniać między klientami kolejności przejazdów ani tego, kto o nich rozstrzyga.

Jeśli chcesz dodać wspólną tablicę wyników, na ostatnim okrążeniu wyślij wiadomość typu `Reliable` informującą o ukończeniu wyścigu, korzystając z `WasmScripting.Networking.SendMessage`. Zbieraj te wiadomości na każdym kliencie i wyświetlaj wyniki w osobnej etykiecie. Wysyłanie i odbieranie opisuje strona [Komunikacja sieciowa](../networking.md).

## Jak rozbudować przykład

| Rozszerzenie | Jak je dodać |
| --- | --- |
| Jazda z duchem | Zapisuj `LocalPlayer.CharacterController.GetPosition()` w buforze cyklicznym przy każdym wywołaniu `FixedUpdate` podczas okrążenia. Zachowaj zapis najlepszego okrążenia i odtwórz go przy następnym podejściu za pomocą półprzezroczystego obiektu GameObject. |
| Odliczanie do startu | Dodaj odliczanie 3, 2, 1, START, zanim `raceActive` przyjmie wartość true. Odmierzaj czas na podstawie różnic wartości `Time.time`. Użyj `LocalPlayer.CharacterController.SetImmobilized(true)`, żeby gracz został na polu startowym do końca odliczania. |
| Czasy sektorów | Zapisz `Time.time - lapStartTime` na każdym punkcie kontrolnym i pokaż różnicę `+/-` względem najlepszego przejazdu. |
| Przycisk restartu | Dodaj przycisk interfejsu w układzie współrzędnych świata. Jego `OnClick ()` wywołuje `RaceController.ResetRace()`. |

Jeśli dodajesz przycisk ponownego startu, zobacz opis [powiązania UnityEvent z metodą skryptu](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings), żeby sprawdzić, co CCK robi z takim wpisem `OnClick ()` podczas kompilacji.
