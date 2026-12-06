---
title: "04: Wyścig na okrążenia"
description: "Wyścig w świecie z licznikiem okrążeń, punktami kontrolnymi w ustalonej kolejności, najlepszym czasem okrążenia, HUD-em i możliwością ponownego startu."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Wyścig na okrążenia w świecie obsługują dwa rodzaje komponentów skryptu. W każdym punkcie kontrolnym komponent `Checkpoint` odbiera na obiekcie ze strefą wyzwalacza zdarzenie gry `OnPlayerTriggerEnter` i przekazuje informację o przejeździe lokalnego gracza wspólnemu komponentowi `RaceController`. Kontroler sprawdza kolejność pokonywania punktów, śledzi numer bieżącego okrążenia, zapamiętuje najlepszy czas okrążenia i aktualizuje etykiety TMP w HUD-zie.

## Konfiguracja sceny (kontekst świata) [#scene-setup-world-context]

1. Zbuduj hierarchię toru, zaczynając od głównego obiektu GameObject `Race` z komponentem `RaceController`. Pod nim utwórz obiekty GameObject `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` itd., po jednym na każdy punkt kontrolny na torze. Na każdym umieść komponent `BoxCollider` (lub inny kolider o prostym kształcie) z ustawieniem `Is Trigger = true` i dopasuj jego rozmiar tak, aby gracz przejeżdżał przez strefę. Dodaj komponent `Checkpoint` i w jego polu `Race Controller` wskaż główny obiekt toru. W polu `Index` przypisz linii startu i mety wartość `0`, a kolejnym punktom wartości `1`, `2` itd., zgodnie z kolejnością przejazdu na okrążeniu.

2. Dodaj HUD na głównym obiekcie toru albo na tablicy obok toru. Umieść tam `Canvas` renderowany w układzie współrzędnych świata i dodaj pod nim etykiety `TextMeshProUGUI` na numer okrążenia, bieżący czas i najlepszy czas okrążenia oraz opcjonalny wiersz stanu. Przypisz je odpowiednio do pól `lapLabel`, `timeLabel`, `bestLabel` i `statusLabel` w komponencie `RaceController`. Na listę `orderedCheckpoints` przeciągnij komponenty punktów kontrolnych w kolejności przejazdu, z linią startu i mety na pierwszej pozycji, a w polu `totalLaps` ustaw liczbę okrążeń (domyślnie `3`).

3. Umieść komponent `CCKWasmProjectDescriptor` na głównym obiekcie świata.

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

Kolidery graczy nigdy nie wywołują zdarzenia Unity `OnTriggerEnter(Collider)` w komponencie skryptu WASM. Gdy kolider z tagiem `LocalPlayer` lub `NetworkPlayer` wchodzi w strefę wyzwalacza, `WasmRuntimeBehaviour` pomija zdarzenie Unity i przekazuje do konkretnego komponentu zdarzenie gry `OnPlayerTriggerEnter(Player)` (sygnaturę podaje strona [Zdarzenia](../events.md)). Dzięki temu `this.index` wystarcza, aby przekazać do `RaceController` informację o tym, który punkt pokonał gracz, a skrypt odrzuca wszystkie przejazdy poza przejazdami lokalnego gracza.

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

Aby ograniczyć liczbę zapisów tekstu w TMP, `Update` odświeża etykietę czasu tylko wtedy, gdy zmienia się wartość wyświetlana z dokładnością do setnej sekundy.

## Maszyna stanów [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Stan początkowy | Warunek przejścia | Stan końcowy | Zmiany |
| --- | --- | --- | --- |
| Oczekiwanie na start (`raceActive` i `raceFinished` mają wartość false) | Przejazd przez punkt kontrolny 0 | Wyścig w toku | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Wyścig w toku | Przejazd przez kolejny wymagany punkt kontrolny (od 1 do N-1) | Wyścig w toku | `expectedIndex` przyjmuje numer następnego punktu |
| Wyścig w toku | Przejazd przez punkt kontrolny 0 przy `expectedIndex` równym 0 | Ukończone okrążenie | `bestLapTime` przyjmuje nową wartość, jeśli gracz przejechał okrążenie szybciej |
| Ukończone okrążenie | `currentLap` poniżej `totalLaps` | Wyścig w toku | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Ukończone okrążenie | `currentLap` równe `totalLaps` | Ukończony wyścig | `raceFinished = true`, `raceActive = false` |

Gdy gracz przejedzie przez punkt kontrolny poza ustaloną kolejnością, skrypt pokaże komunikat (`"Missed checkpoint N -- go back!"`), ale nie rozpocznie okrążenia od nowa. Aby zaostrzyć zasady, zmień `ReportCheckpoint` tak, aby w tej sytuacji skrypt rozpoczynał okrążenie od nowa albo unieważniał jego czas.

## Model uprawnień [#permission-model]

Host przekazuje `OnPlayerTriggerEnter` bezpośrednio do komponentu skryptu na obiekcie ze strefą wyzwalacza i nie sprawdza przy tym dostępu. Odczyt `LocalPlayer.PlayerObject` również nie wymaga tego sprawdzenia. Zapis tekstu w TMP wymaga zakresu `Self`, więc etykieta musi należeć do tej samej zawartości co skrypt. Etykiety umieszczone w świecie spełniają ten warunek.

## Pomiar wyścigu po stronie klienta [#why-this-is-client-local]

Skrypt wywołuje `ReportCheckpoint` wyłącznie dla lokalnego gracza, a każdy klient mierzy czas wyścigu osobno, bez synchronizacji danych. To celowe rozwiązanie. O zaliczeniu punktu kontrolnego decyduje klient gracza, więc klienci nie muszą uzgadniać kolejności zdarzeń ani ustalać, który z nich zarządza stanem wyścigu.

Aby dodać wspólną tablicę wyników, na ostatnim okrążeniu wyślij wiadomość o ukończeniu wyścigu w trybie `Reliable` za pomocą `WasmScripting.Networking.SendMessage`. Po stronie każdego klienta zbieraj te wiadomości i wyświetlaj wyniki na osobnej etykiecie. Zasady wysyłania i odbierania wiadomości opisuje strona [Komunikacja sieciowa](../networking.md).

## Rozszerzenia przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Jazda z duchem | Zapisuj w buforze cyklicznym pozycję zwróconą przez `LocalPlayer.CharacterController.GetPosition()` przy każdym wywołaniu `FixedUpdate` podczas okrążenia. Zachowaj zapis najlepszego okrążenia i przy kolejnym podejściu odtwórz przejazd za pomocą półprzezroczystego obiektu GameObject. |
| Odliczanie do startu | Przed ustawieniem `raceActive` na true dodaj odliczanie 3, 2, 1, START, odmierzając czas na podstawie różnic wartości `Time.time`. Za pomocą `LocalPlayer.CharacterController.SetImmobilized(true)` unieruchom gracza na polu startowym do końca odliczania. |
| Czasy sektorów | Przy każdym punkcie kontrolnym zapisz `Time.time - lapStartTime` i pokaż różnicę `+/-` względem czasu z najlepszego przejazdu w tym samym punkcie. |
| Przycisk ponownego startu | Dodaj przycisk w interfejsie renderowanym w układzie współrzędnych świata i przypisz wywołanie `OnClick ()` do metody `RaceController.ResetRace()`. |

Sekcja o [powiązaniu UnityEvent z metodą skryptu](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) wyjaśnia, jak CCK przetwarza wpis `OnClick ()` przycisku ponownego startu podczas budowania.
