---
title: "04: System wyścigów z okrążeniami"
description: "System wyścigów w świecie z ustaloną kolejnością punktów kontrolnych, licznikiem okrążeń, pomiarem najlepszego czasu okrążenia, HUD-em i resetem."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Ten przykład wyścigu na okrążenia w świecie składa się z dwóch współpracujących skryptów. Komponent `Checkpoint` umieszczony przy strefie wyzwalacza każdego punktu kontrolnego zgłasza przejazd lokalnego gracza, a jeden komponent `RaceController` sprawdza kolejność punktów, zlicza okrążenia, mierzy ich czas i aktualizuje HUD z etykietami TextMeshPro. Przykład pokazuje wykrywanie graczy w strefie wyzwalacza i wywoływanie metod jednego skryptu z drugiego.

## Konfiguracja sceny [#scene-setup]

1. Utwórz w świecie obiekt GameObject o nazwie `Race` i dodaj do niego `RaceController`.
2. Utwórz po jednym podrzędnym obiekcie GameObject na każdy punkt kontrolny, na przykład `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Do każdego dodaj `BoxCollider` (lub inny kolider) z zaznaczonym polem Is Trigger i dostosuj rozmiar kolidera tak, aby gracz przez niego przejeżdżał. Dodaj również komponent `Checkpoint`. Kolider i `Checkpoint` muszą znajdować się na tym samym obiekcie GameObject.
3. W każdym komponencie `Checkpoint` przypisz do pola `Race Controller` obiekt `Race`. W polu `Index` ustaw `0` dla linii startu i mety, a następnie `1`, `2` itd. dla kolejnych punktów w kolejności przejazdu.
4. Dodaj w pobliżu toru `Canvas` renderowany w układzie współrzędnych świata z etykietami `TextMeshProUGUI` na numer okrążenia, bieżący i najlepszy czas okrążenia oraz opcjonalny wiersz stanu. Przeciągnij etykiety do odpowiednich pól `Lap Label`, `Time Label`, `Best Label` i `Status Label` w komponencie `RaceController`.
5. Przeciągnij komponenty punktów kontrolnych na listę `Ordered Checkpoints` w kolejności przejazdu, zaczynając od linii startu i mety. Ustaw liczbę okrążeń w polu `Total Laps` (domyślnie `3`).

## Checkpoint [#checkpoint]

Skrypt jest przeznaczony do użycia w świecie.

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

Kolidery graczy nigdy nie wywołują zdarzenia Unity `OnTriggerEnter(Collider)` w skrypcie WASM. Gdy gracz wchodzi do strefy wyzwalacza, gra wywołuje w skryptach danego obiektu GameObject metodę `OnPlayerTriggerEnter(Player)`, przekazując gracza, który wszedł do strefy. Gdy gracz ją opuszcza, wywołuje `OnPlayerTriggerExit` (sygnatury podano na stronie [Zdarzenia](../events.md)). Zdarzenie trafia do skryptu danego punktu kontrolnego, więc `this.index` wystarcza, aby przekazać do `RaceController` informację o tym, który punkt został pokonany. Przejazdy innych graczy również wywołują to zdarzenie, dlatego skrypt uwzględnia tylko przejazdy lokalnego gracza.

`raceController.ReportCheckpoint(index)` to zwykłe wywołanie w C#. Wszystkie skrypty danego świata są kompilowane do jednego modułu, mogą więc przechowywać odwołania do siebie nawzajem w polach i bezpośrednio wywoływać swoje metody.

## RaceController [#racecontroller]

Skrypt jest przeznaczony do użycia w świecie.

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

Oba skrypty można również pobrać z [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) i [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

Metoda `Update` odświeża etykietę czasu tylko wtedy, gdy zmienia się wartość wyświetlana z dokładnością do setnej sekundy, co ogranicza liczbę zapisów tekstu.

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
| Wyścig w toku | `expectedIndex` ma wartość 0 i gracz przejeżdża przez punkt kontrolny 0 | Ukończone okrążenie | `bestLapTime` przyjmuje nową wartość, jeśli okrążenie było szybsze |
| Ukończone okrążenie | `currentLap` jest mniejsze od `totalLaps` | Wyścig w toku | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Ukończone okrążenie | `currentLap` jest równe `totalLaps` | Ukończony wyścig | `raceFinished = true`, `raceActive = false` |

Gdy gracz przejedzie przez punkt kontrolny poza ustaloną kolejnością, skrypt wyświetla komunikat (`"Missed checkpoint N -- go back!"`), ale nie rozpoczyna okrążenia od nowa. Aby zaostrzyć zasady, zmień `ReportCheckpoint` tak, aby skrypt rozpoczynał okrążenie od nowa lub unieważniał jego czas.

## Pomiar wyścigu po stronie klienta [#why-this-is-client-local]

Każdy klient uruchamia własną kopię obu skryptów, zgłasza tylko przejazdy lokalnego gracza i mierzy czas niezależnie. Żadne dane nie są synchronizowane. To celowe rozwiązanie, ponieważ tylko klient danego gracza wie dokładnie, kiedy gracz pokonał punkt kontrolny. Nie trzeba więc uzgadniać kolejności zdarzeń ani ustalać, który klient zarządza stanem wyścigu.

Aby dodać wspólną tablicę wyników, po ostatnim okrążeniu wyślij wiadomość o ukończeniu wyścigu za pomocą `Networking.SendMessage` i `SendType.Reliable`. Zbieraj wiadomości na każdym kliencie i wyświetlaj wyniki na osobnej etykiecie. Zasady wysyłania i odbierania wiadomości opisuje strona [Komunikacja sieciowa](../networking.md), a prosty przykład przedstawia [06: Licznik sieciowy](06-networked-counter.md).

## Obsługiwane typy zawartości [#where-it-works]

Wyścig jest przeznaczony do użycia w świecie. Zdarzenia wyzwalaczy działają również w propach, ale zapis do etykiet HUD-u działa tylko wtedy, gdy etykiety należą do tej samej zawartości co skrypt. Zmiany za pomocą `LocalPlayer.CharacterController`, jak w opisanym niżej pomyśle na odliczanie, dotyczą wyłącznie lokalnego gracza.

## Testowanie [#test-it]

Użyj funkcji Build & Test w narzędziu budowania CCK. W grze przejdź przez linię startu. Etykieta okrążenia zmieni się na `Lap 1 / 3` i rozpocznie się pomiar czasu. Pokonaj punkty kontrolne we właściwej kolejności i ponownie przekrocz linię startu, aby ukończyć okrążenie. Celowo pomiń jeden z punktów, aby sprawdzić komunikat „Missed checkpoint”. Jeśli nic nie reaguje, sprawdź, czy w każdym koliderze punktu kontrolnego zaznaczono Is Trigger i czy kolider znajduje się na tym samym obiekcie GameObject co jego `Checkpoint`. Sprawdź także, czy w logu gry wystąpiły wyjątki ([Logi gry](/logs/)).

## Rozszerzenia przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Jazda z duchem | Zapisuj w buforze cyklicznym pozycję zwróconą przez `LocalPlayer.CharacterController.GetPosition()` przy każdym wywołaniu `FixedUpdate` podczas najlepszego okrążenia. Przy kolejnym podejściu odtwórz ten przejazd za pomocą półprzezroczystego obiektu GameObject. |
| Odliczanie do startu | Przed ustawieniem `raceActive` na true dodaj fazę odliczania 3, 2, 1, START, odmierzając czas na podstawie różnic wartości `Time.time`. Metoda `LocalPlayer.CharacterController.SetImmobilized(true)` unieruchamia gracza na polu startowym do końca odliczania. |
| Czasy sektorów | Przy każdym punkcie kontrolnym zapisz `Time.time - lapStartTime` i pokaż różnicę `+/-` względem najlepszego przejazdu. |
| Przycisk ponownego startu | Przycisk interfejsu w układzie współrzędnych świata, którego zdarzenie On Click () wywołuje `RaceController.ResetRace()`. |

Wymagania dotyczące metody wywoływanej przez przycisk ponownego startu opisuje sekcja o [powiązaniu UnityEvent z metodą skryptu](../events.md#calling-your-methods-from-unity-events).
