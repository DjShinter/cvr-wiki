---
title: "Rekwizyt: kostka do gry"
description: Kostką może rzucać tylko gracz, który ją przywołał. Wszyscy w instancji widzą ten sam wynik.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Ta kostka ma konfigurowalną liczbę ścianek i pokazuje, jak utrzymać taki sam stan rekwizytu u wszystkich graczy. Rzucać może tylko gracz, który przywołał kostkę. Skrypt wysyła wynik w trybie `Reliable`, a pozostali gracze przyjmują wiadomości wyłącznie od tego gracza. Jeśli u kogoś kostka wczyta się później, jego klient prosi gracza, który ją przywołał, o aktualny wynik. Skrypt rozpoznaje tego gracza przez `WasmUtils.GetOwnerContext()`.

## Konfiguracja sceny (główny obiekt rekwizytu)

Dodaj komponent `DiceRoller` do głównego obiektu GameObject rekwizytu. W obiekcie potomnym umieść `TextMeshProUGUI` i przypisz go do pola `faceLabel`, żeby wyświetlić wynik rzutu. Opcjonalnie dodaj etykietę TMP `statusLabel` na komunikaty.

Dodaj `Button`, którego zdarzenie `OnClick ()` wywołuje `Roll()`, albo dodaj `CVRInteractable` i wybierz w nim operację `MethodCall`, która wywoła tę samą metodę. Metoda `Roll` jest `public` i ma atrybut `[ExternallyVisible]`, czego wymaga UnityEvent (powód opisuje strona [Przepinanie zdarzeń Unity](../../unity-events-rewiring.md)).

## Najważniejszy fragment kodu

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

Podaj pełną nazwę `UnityEngine.Random`, ponieważ `using System;` wprowadza do zakresu również `System.Random`.

## Protokół wiadomości

| Znacznik | Nazwa | Nadawca i odbiorca | Dane wiadomości |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | od gracza, który przywołał kostkę, do wszystkich lub do gracza, który zapytał | wynik rzutu jako `int` |
| 2 | `MSG_REQUEST` | od gracza oglądającego kostkę do gracza, który ją przywołał | brak |

## Dlaczego rzuca tylko gracz, który przywołał kostkę

Każdy gracz widzi rekwizyt w swojej scenie, ale jego stan zmienia tylko gracz, który go przywołał. Gdyby każdy klient losował wynik samodzielnie, gracze widzieliby różne liczby. Jeden klient wykonuje rzut i rozsyła wynik, dzięki czemu wszyscy widzą tę samą liczbę. Sprawdzenie nadawcy przy odbiorze uniemożliwia innym graczom podrobienie wyniku.

## Synchronizacja po późniejszym wczytaniu kostki

Gdy gracz dołączy do instancji już po rzucie, wczyta kostkę dopiero po rozesłaniu wyniku, więc jego maszyna wirtualna przegapi wiadomość. W `Start` klient tego gracza wysyła `MSG_REQUEST` na identyfikator sieciowy gracza, który przywołał kostkę. Tamten gracz odsyła `MSG_RESULT` tylko do nadawcy zapytania. Prośbę wysyła maszyna wirtualna dołączającego gracza, więc w chwili wysłania jest już gotowa odebrać odpowiedź.

## Wskazówki i częste błędy

Sprawdź przez `WasmUtils.GetOwnerContext()`, czy lokalny gracz przywołał kostkę. Przy każdym odebranym `MSG_RESULT` porównaj nadawcę z wynikiem `Prop.GetCurrentProp().GetSpawner()`. Jeśli pominiesz tę kontrolę choćby dla jednej wiadomości zmieniającej stan, inni gracze będą mogli go zmienić. Sprawdzaj też dane wiadomości. Funkcja obsługi odrzuca wyniki spoza zakresu `1..sides`. Dla pojedynczych zdarzeń takich jak rzut użyj trybu `Reliable`. Gracz inicjuje każdy rzut, więc wysyłaj jedną wiadomość na rzut, bez wysyłania w każdym `Update`. W odpowiedzi na zapytanie użyj `new short[] { sender.GetNetworkId() }`, aby wysłać wynik tylko do nadawcy.

`prop.Destroy()` wymaga kontekstu właściciela `Self`. U pozostałych graczy wywołanie zgłasza wyjątek. Może je wykonać tylko maszyna wirtualna gracza, który przywołał rekwizyt.

Zwróć uwagę na granice `Random.Range`. Przeciążenie dla liczb całkowitych uwzględnia `min` i wyklucza `max`. Dlatego `Random.Range(1, 7)` zwraca liczby od 1 do 6, a przykład używa `sides + 1`.

## Walidator

Wklej `DiceRoller.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **Prop**. Skrypt korzysta z funkcji wspólnych dla obu kontekstów, więc przechodzi też sprawdzanie w kontekście **World**.

## Jak rozbudować przykład

| Rozszerzenie | Jak je dodać |
| --- | --- |
| Rzut kilkoma kostkami | Rzuć N kostkami i wyślij wyniki jako `byte[]`. `BufferWriter.Write(byte[])` dopisze długość tablicy. |
| Kostka z symulacją fizyki | Zastąp rzut po kliknięciu fizycznym rzutem kostką. Odczytaj wynik z górnej ścianki, gdy kostka się zatrzyma. |
| Animacja rzutu | Zmieniaj liczbę na etykiecie przez 200 ms, a potem pokaż wynik. |
| Historia rzutów | Trzymaj 10 ostatnich wyników w buforze cyklicznym i wyświetl je na drugiej etykiecie. |

## Pełny kod źródłowy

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

## Zobacz też

Na stronie [Kontekst rekwizytu](/wasm/examples/prop/) znajdziesz przegląd możliwości skryptu. [Zdarzenia](../../events.md#prop-events) opisują sygnatury zdarzeń rekwizytu, a [Komunikacja sieciowa](../../networking.md) omawia `SendType` i adresowanie wiadomości.
