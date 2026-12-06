---
title: "Kostka do gry jako prop"
description: Przykład propa, w którym kostką rzuca gracz, który ją przywołał, a wszyscy w instancji widzą ten sam wynik.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Prop w postaci kostki o konfigurowalnej liczbie ścianek pokazuje na prostym przykładzie, jak utrzymać ten sam stan u wszystkich graczy. Kostką może rzucać tylko gracz, który ją przywołał. Jego klient rozsyła wynik w trybie `Reliable`, a pozostali przyjmują wiadomości wyłącznie od niego. Jeśli u któregoś z graczy kostka wczyta się później, jego klient prosi gracza, który ją przywołał, o aktualny wynik. Do ustalenia, kto przywołał kostkę, skrypt używa `WasmUtils.GetOwnerContext()`.

## Konfiguracja sceny (główny obiekt propa) [#scene-setup-prop-root]

Dodaj komponent `DiceRoller` do głównego obiektu GameObject propa, a w obiekcie podrzędnym umieść komponent `TextMeshProUGUI` i przypisz go w polu `faceLabel`, aby wyświetlał wynik rzutu. Opcjonalnie przypisz w polu `statusLabel` etykietę TMP z komunikatami.

Dodaj komponent `Button` i ustaw zdarzenie `OnClick ()` tak, aby wywoływało `Roll()`, albo uzyskaj ten sam efekt za pomocą komponentu `CVRInteractable` z operacją `MethodCall`. Aby UnityEvent mogło wywołać metodę `Roll`, musi ona być `public` i mieć atrybut `[ExternallyVisible]`. Wymagania te opisuje strona [Przepinanie zdarzeń Unity](../../unity-events-rewiring.md).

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
| 1 | `MSG_RESULT` | od gracza, który przywołał kostkę, do wszystkich lub tylko do nadawcy zapytania | wynik rzutu typu `int` |
| 2 | `MSG_REQUEST` | od innego gracza do gracza, który przywołał kostkę | brak |

## Dlaczego rzuca tylko gracz, który przywołał kost ma kopię propa we własnej scenie, ale jego stan powinien zmieniać tylko gracz, który go przywołał. Gdyby klienci losowali wyniki niezależnie, gracze widzieliby różne liczby. Dlatego rzut wykonuje klient gracza, który przywołał kostkę, i rozsyła jeden wynik do wszystkich. Klienci sprawdzają nadawcę wiadomości, aby nikt inny nie mógł podrobić wyniku rzutu. [#why-spawner-authoritative]

## Synchronizacja po późniejszym wczytaniu kostki [#late-viewer-re-sync]

Gdy gracz dołączy do instancji po rzucie, jego klient wczyta kostkę później niż klient gracza, który ją przywołał. W chwili rozesłania wyniku maszyna wirtualna dołączającego gracza jeszcze nie działała, dlatego sama pyta o aktualny wynik. W `Start` wysyła `MSG_REQUEST` na identyfikator sieciowy gracza, który przywołał kostkę, a ten odsyła `MSG_RESULT` wyłącznie do nadawcy zapytania. Skoro zapytanie wysyła maszyna wirtualna dołączającego gracza, odpowiedź może dotrzeć dopiero wtedy, gdy ta maszyna jest już gotowa ją odebrać.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

Za pomocą `WasmUtils.GetOwnerContext()` sprawdź, czy kostkę przywołał lokalny gracz, a przy odbiorze każdego `MSG_RESULT` porównaj nadawcę z wynikiem `Prop.GetCurrentProp().GetSpawner()`. Pominięcie tej kontroli choćby przy jednej wiadomości zmieniającej stan pozwala innym graczom wpłynąć na stan kostki. Sprawdzaj także dane wiadomości tak jak funkcja obsługi, która odrzuca wyniki spoza zakresu `1..sides`. Do pojedynczych zdarzeń, takich jak rzut kostką, użyj trybu `Reliable`. Ponieważ rzut inicjuje gracz, wyślij wiadomość raz na rzut, bez ponawiania wysyłki w każdym `Update`. Odpowiedź na zapytanie skieruj tylko do nadawcy, używając `new short[] { sender.GetNetworkId() }`.

Wywołanie `prop.Destroy()` wymaga kontekstu właściciela `Self`, więc może je wykonać jedynie maszyna wirtualna gracza, który przywołał propa. Na klientach pozostałych graczy metoda zgłasza wyjątek.

Przy wywołaniu `Random.Range` uwzględnij, że przeciążenie dla liczb całkowitych obejmuje `min` i wyklucza `max`. Wywołanie `Random.Range(1, 7)` może więc zwrócić liczbę od 1 do 6, dlatego za górną granicę w przykładzie służy `sides + 1`.

## Walidator [#validator]

Wklej `DiceRoller.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **Prop**. Skrypt przechodzi też walidację w kontekście **World**, ponieważ nie korzysta z funkcji dostępnych wyłącznie w światach.

## Rozbudowa przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Rzut kilkoma kostkami | Wykonaj rzut N kostkami i wyślij wyniki jako `byte[]`. Metoda `BufferWriter.Write(byte[])` sama dopisze długość tablicy. |
| Kostka z symulacją fizyki | Zastąp losowanie po kliknięciu rzutem z symulacją fizyki i odczytaj wynik z górnej ścianki, gdy kostka się zatrzyma. |
| Animacja rzutu | Przez 200 ms wyświetlaj na etykiecie zmieniające się wartości ścianek, po czym pokaż wynik. |
| Historia rzutów | Przechowuj 10 ostatnich wyników w buforze cyklicznym i wyświetlaj je na drugiej etykiecie. |

## Pełny kod źródłowy [#full-source]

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

Strona [Przykłady skryptów w propach](/wasm/examples/prop/) przedstawia możliwości tego kontekstu. Sygnatury zdarzeń propa podaje strona [Zdarzenia](../../events.md#prop-events), a [Komunikacja sieciowa](../../networking.md) omawia użycie `SendType` i adresowanie wiadomości.
