---
title: "Kostka do gry jako prop"
description: Prop w postaci kostki do gry, którą rzuca gracz, który ją przywołał, a wszyscy w instancji widzą ten sam wynik.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Kostka o konfigurowalnej liczbie ścianek jest prostym przykładem propa, którego stan pozostaje taki sam u wszystkich graczy. Rzucać może wyłącznie gracz, który przywołał kostkę. Wynik jest rozsyłany w wiadomości typu `Reliable`. Każda kopia przyjmuje wyniki tylko od gracza, który przywołał propa, a klient oglądającego, u którego prop wczyta się później, pyta tego gracza o aktualny wynik.

## Konfiguracja sceny [#scene-setup]

1. Utwórz główny obiekt propa z komponentem `CVR Spawnable` i dodaj do niego komponent `DiceRoller`.
2. Pod obiektem głównym dodaj `Canvas` w układzie współrzędnych świata z komponentem `TextMeshProUGUI` wyświetlającym wynik rzutu. Przeciągnij go do pola `Face Label`. Opcjonalnie dodaj drugą etykietę do pola `Status Label`.
3. Ustaw `Sides` (domyślnie `6`).
4. Zapewnij graczowi możliwość rzutu. Dodaj na obszarze interfejsu przycisk `Button`, którego zdarzenie On Click () wywołuje `Roll()`, albo komponent `CVR Interactable` na koliderze z akcją, której operacja Method Call wywołuje `DiceRoller.Roll`. Metoda `Roll` musi być `public` i mieć atrybut `[ExternallyVisible]` (powód opisuje strona [Przepinanie zdarzeń Unity](../../unity-events-rewiring.md)).

## Najważniejszy fragment kodu [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Skrypt używa pełnej nazwy `UnityEngine.Random`, ponieważ dyrektywa `using System;` udostępnia w tym samym zakresie również `System.Random`.

## Protokół wiadomości [#message-protocol]

| Znacznik | Nazwa | Nadawca i odbiorca | Dane wiadomości |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | od gracza, który przywołał kostkę, do wszystkich lub jednego nadawcy zapytania | wynik rzutu typu `int` |
| 2 | `MSG_REQUEST` | od oglądającego do gracza, który przywołał kostkę | brak |

## Zarządzanie stanem przez gracza, który przywołał propa [#why-the-spawner-decides]

Każdy oglądający ma propa na własnej scenie, ale tylko gracz, który go przywołał, powinien zmieniać jego stan. Gdyby każdy klient losował wynik samodzielnie, gracze widzieliby różne liczby. Jeśli rzuca tylko gracz, który przywołał kostkę, i rozsyła wynik, wszyscy widzą tę samą liczbę. Weryfikacja nadawcy przy odbiorze chroni przed fałszowaniem rzutów przez innych graczy. Można ufać informacji o nadawcy wiadomości, ponieważ wypełnia ją gra niezależnie od danych wiadomości.

## Synchronizacja po późniejszym wczytaniu propa [#late-viewers]

Gdy gracz dołącza do instancji po rzucie, jego klient wczytuje propa później niż klient gracza, który go przywołał. Wynik wysłano więc, zanim powstała ta kopia propa. Zamiast zgadywać, kiedy klient oglądającego jest gotowy, jego kopia sama wysyła zapytanie. W `Start` kopia propa na kliencie oglądającego wysyła wiadomość `MSG_REQUEST` na identyfikator sieciowy gracza, który przywołał propa, a ten odpowiada wiadomością `MSG_RESULT` skierowaną wyłącznie do nadawcy zapytania. Ponieważ zapytanie wychodzi z kopii propa u oglądającego, może dotrzeć dopiero wtedy, gdy ta kopia już działa.

## Dostępność w poszczególnych kontekstach [#where-it-works]

Skrypt jest przeznaczony do propa. Nie korzysta z funkcji dostępnych wyłącznie w światach, więc można go zbudować i uruchomić również w świecie. Tam jednak `WasmUtils.GetOwnerContext()` zwraca `Any`, a `IsSpawner()` zwraca fałsz na każdym kliencie. Nikt nie może rzucać, dopóki sprawdzenie gracza, który przywołał propa, nie zostanie zastąpione własną metodą wyboru gracza zarządzającego stanem, jak w przykładzie [06: Licznik sieciowy](../06-networked-counter.md). Na avatarze skrypt nie działa w obecnym buildzie gry ([Przykłady skryptów w avatarach](../avatar/index.md)). W propie skrypt działa tylko u oglądających, których filtr zawartości Scripts pozwala na uruchamianie skryptów propa. Domyślnie jest to gracz, który przywołał propa, i jego znajomi. Pozostali widzą kostkę bez skryptu i nie zobaczą żadnego rzutu.

## Testowanie [#test-it]

Build & Test nie przywołuje propów w obecnym buildzie gry (ChilloutVR pokazuje „Loading local test prop” i nic się nie pojawia), więc prześlij propa. Do sprawdzenia samego rzutu wystarczy przywołać kostkę na własnym kliencie. Aby sprawdzić synchronizację, dołącz do tej samej instancji z drugiego klienta, na koncie znajomego lub z filtrem Scripts dla propów ustawionym na Show. W przeciwnym razie na drugim kliencie nie będzie kopii skryptu.

1. Przywołaj kostkę na pierwszym kliencie i rzuć nią. Na obu klientach widać ten sam wynik.
2. Spróbuj rzucić z drugiego klienta. Wiersz stanu pokazuje „only the spawner can roll”, a wynik się nie zmienia.
3. Dołącz ponownie do instancji z drugiego klienta. Jego kopia kostki pokazuje ostatni wynik zaraz po wczytaniu.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

Za pomocą `WasmUtils.GetOwnerContext()` sprawdź, czy lokalny gracz przywołał propa, a przy odbiorze każdej wiadomości `MSG_RESULT` porównaj nadawcę z wynikiem `Prop.GetCurrentProp().GetSpawner()`. Pominięcie tej kontroli przy dowolnej wiadomości zmieniającej stan pozwala innym graczom zmieniać ten stan. Sprawdzaj również dane wiadomości. Funkcja obsługi odrzuca wyniki spoza zakresu `1..sides`. Tryb `Reliable` sprawdza się w przypadku pojedynczych zdarzeń, takich jak rzut kostką. Rzut inicjuje gracz, więc wyślij wiadomość raz na rzut, bez ponawiania w każdym `Update`. Odpowiedź na zapytanie zaadresuj za pomocą `new short[] { sender.GetNetworkId() }`, aby trafiła tylko do nadawcy zapytania.

`Prop.Destroy()` działa tylko na kliencie gracza, który przywołał propa. Na kliencie oglądającego zgłasza wyjątek.

Zwróć uwagę na granice zakresu `Random.Range`. Przeciążenie dla liczb całkowitych obejmuje `min` i wyklucza `max`, więc `Random.Range(1, 7)` zwraca liczby od 1 do 6. Stąd w przykładzie wartość `sides + 1`.

## Walidator [#validator]

Wklej skrypt do [walidatora](../../validator.mdx) i wybierz kontekst Prop. Skrypt nie korzysta z funkcji dostępnych wyłącznie w światach, więc przechodzi również walidację w kontekście World.

## Rozbudowa przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Rzut kilkoma kostkami | Rzuć N kostkami i wyślij wyniki jako `byte[]`. Metoda `BufferWriter.Write(byte[])` automatycznie dopisuje długość tablicy. |
| Kostka z symulacją fizyki | Zastąp losowanie po kliknięciu rzutem fizyczną kostką i odczytaj górną ściankę, gdy kostka się zatrzyma. |
| Animacja rzutu | Przez 200 ms wyświetlaj kolejno wartości ścianek na etykiecie, po czym pokaż wynik. |
| Historia rzutów | Przechowuj 10 ostatnich wyników w buforze cyklicznym i wyświetlaj je na drugiej etykiecie. |

## Pełny kod źródłowy [#full-source]

Skrypt jest przeznaczony do propa. Można go również pobrać jako plik [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Powiązane tematy [#related]

Strona [Przykłady skryptów w propach](/wasm/examples/prop/) przedstawia możliwości tego kontekstu. Sygnatury zdarzeń propa podaje strona [Zdarzenia](../../events.md#prop-events), a [Komunikacja sieciowa](../../networking.md) omawia szczegóły użycia `SendType` i adresowania wiadomości.
