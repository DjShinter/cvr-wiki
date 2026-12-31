---
title: "06: Licznik sieciowy"
description: "Wspólny licznik instancji: gracz o najniższym identyfikatorze sieciowym zarządza stanem i rozsyła aktualizacje Reliable zapisane przez BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Ten przykład rozwija licznik kliknięć, udostępniając jego wartość wszystkim graczom w instancji. Stanem zarządza jeden gracz, który zmienia `count` i rozsyła jego wartość, a pozostali klienci stosują otrzymane od niego aktualizacje. Skrypt korzysta z `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` i `BufferReader` oraz przekazuje zarządzanie stanem, gdy gracz pełniący tę rolę opuszcza instancję. Przykład jest przeznaczony do użycia w świecie.

## Konfiguracja sceny [#scene-setup]

Przygotuj scenę tak jak w przykładzie [02: Licznik kliknięć](02-click-counter.md), z komponentem Canvas renderowanym w układzie współrzędnych świata, jednym lub dwoma komponentami Button oraz komponentem `TextMeshProUGUI` do wyświetlania wartości licznika. Dodaj jednak `NetworkedCounter` zamiast `ClickCounter`. Przeciągnij etykietę do pola `Display` i przypisz przyciskom metody `OnClicked` i `OnResetClicked`.

## Kod [#code]

Skrypt jest przeznaczony do użycia w świecie. Działa również w propie.

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

Skrypt można również pobrać jako [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Zarządzanie stanem licznika [#the-authority-pattern]

Dwa częste błędy w skryptach sieciowych to dopuszczanie wszystkich klientów do zmiany stanu, co prowadzi do konfliktów i rozbieżności między klientami, oraz przyjmowanie aktualizacji od klientów, którzy nie zarządzają stanem.

Skrypt zapobiega obu błędom, przyznając prawo do zmiany stanu jednemu graczowi. Naturalnym wyborem wydaje się metoda `Networking.GetInstanceOwner()`, ale w obecnym buildzie gry nie zwraca rzeczywistego gracza, więc porównanie jej wyniku z `LocalPlayer.PlayerObject` na każdym kliencie daje fałsz. Każdy klient sam ustala, kto ma zarządzać stanem. Metoda `GetAuthority` przegląda listę zwróconą przez `Player.GetAllPlayers()` (innych graczy wraz z lokalnym graczem) i zwraca gracza o najniższym identyfikatorze sieciowym. Identyfikatory przydziela serwer i są one jednakowe na wszystkich klientach, więc każdy klient wybiera tę samą osobę bez wysyłania wiadomości. Kolejność graczy na liście zależy od klienta, dlatego skrypt porównuje identyfikatory, zamiast wybierać pierwszą pozycję.

Wynik tego wyboru decyduje o działaniu czterech części kodu.

1. Skrypt ogranicza możliwość lokalnego zapisu. Metody `OnClicked` i `OnResetClicked` kończą działanie od razu, jeśli `IsAuthority()` zwraca fałsz, więc kliknięcia na pozostałych klientach nie powodują żadnych zmian.
2. Skrypt sprawdza przychodzące wiadomości. Metoda `HandleMessage` odrzuca każdą wiadomość, której `sender` nie jest graczem zwróconym przez `GetAuthority()`. Gra sama uzupełnia `sender`, więc klient nie może podszywać się pod innego gracza.
3. Gracze, którzy dołączają później, otrzymują wartość. Metoda `OnPlayerJoined` jest wywoływana na każdym kliencie, gdy ktoś dołącza do instancji (również na kliencie dołączającego gracza), a klient zarządzający stanem wysyła bieżącą wartość licznika, aby dotarła również do nowego gracza.
4. Po przekazaniu zarządzania stanem klienci ponownie się synchronizują. Metoda `OnPlayerLeft` wywołuje `IsAuthority(player)`, przekazując wychodzącego gracza jako `ignore`, ponieważ podczas obsługi zdarzenia gracz może nadal figurować na liście. Klient, który przejmuje zarządzanie stanem, natychmiast wysyła swoją wartość licznika, dzięki czemu wszyscy klienci przyjmują tę samą wartość.

## Format binarny wiadomości [#packing-the-message]

Wiadomość zaczyna się od jednobajtowego znacznika, po którym następuje wartość licznika:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` zapisuje wartości typów prostych w buforze bajtów wypożyczonym ze wspólnej puli. Dzięki deklaracji `using var` bufor wraca do puli po wysłaniu wiadomości. `Networking.SendMessage(BufferWriter, ...)` wysyła wyłącznie zapisane dotąd bajty. Po stronie odbiorcy `BufferReader` odczytuje wartości w tej samej kolejności z `Span<byte>` przekazanego do funkcji obsługi wiadomości. Próba odczytu poza końcem bufora zgłasza `IndexOutOfRangeException`. Format binarny opisano na stronie [Odczyt i zapis buforów](../api/buffer-reader-writer.md).

Jednobajtowy znacznik pozwala rozszerzać protokół bez zakłócania działania starszego kodu. Kolejne rodzaje wiadomości mogą używać znaczników `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` itd., ponieważ funkcja obsługi pomija nieznane znaczniki.

## Wybór trybu wysyłania [#choosing-a-send-type]

Kliknięcia przycisku są odrębnymi zdarzeniami, więc skrypt przekazuje `SendType.Reliable`, aby każdy klient otrzymał wszystkie aktualizacje we właściwej kolejności. Gdy argument jest pominięty, `SendMessage` używa `SendType.Unreliable`. Do ciągłych strumieni danych, takich jak pozycja w każdej klatce, nadaje się `Unreliable` lub `UnreliableSequenced`.

## Limity [#limits]

Wszystkie skrypty w danym świecie lub jednej przywołanej kopii propa mają wspólny limit ruchu wychodzącego wynoszący około 8 KB na sekundę, z chwilowym limitem wysyłania do 32 KB. Wiadomość większa niż 8113 bajtów jest odrzucana bez zgłaszania błędu. Nadawca otrzymuje własną wiadomość tylko wtedy, gdy przekazano `loopback: true`. Limity i zasady wskazywania odbiorców podaje strona [Komunikacja sieciowa](../networking.md).

## Obsługiwane typy zawartości [#where-it-works]

Z `Networking` mogą korzystać zarówno światy, jak i propy. W propie każda kopia tego samego przywołanego propa komunikuje się z pozostałymi kopiami. W obecnym buildzie gry wiadomości wysyłane przez gracza korzystającego z avatara nigdy nie docierają do innych graczy ([Przykłady skryptów w kontekście avatara](avatar/index.md)).

## Testowanie [#test-it]

Funkcja Build & Test wczytuje świat tylko na lokalnym kliencie. Prześlij więc świat i dołącz do tej samej instancji z dwóch klientów (z udziałem innego gracza lub drugiego konta).

1. Kliknij przycisk na obu klientach. Tylko jeden z nich, zarządzający stanem, zmienia liczbę, a obie etykiety pokazują tę samą wartość.
2. Poproś trzeciego gracza o dołączenie lub dołącz ponownie z drugiego klienta. Etykieta u dołączającego gracza od razu pokazuje bieżącą wartość licznika.
3. Opuść instancję z klienta zarządzającego stanem. Pozostały klient przejmuje tę rolę, zachowuje wartość licznika i od tego momentu reaguje na kliknięcia.

Jeśli etykiety pokazują różne wartości, sprawdź w logu gry każdego klienta ([Logi gry](/logs/)), czy wystąpiły wyjątki w `HandleMessage`.

## Rozszerzenia przykładu [#extending-it]

Osobne liczniki dla poszczególnych graczy nie wymagają wyznaczania gracza zarządzającego stanem. Użyj `Dictionary<short, int>`, za klucze przyjmij wyniki `Player.GetNetworkId()` i skonfiguruj skrypt tak, aby każdy gracz rozsyłał własną wartość.

Gdy ktoś dołącza, skrypt wysyła aktualizację do wszystkich, co w przypadku jednej liczby całkowitej kosztuje niewiele. Przy większej ilości danych skonfiguruj klienta zarządzającego stanem tak, aby kierował `MSG_COUNT` tylko do `new short[] { player.GetNetworkId() }` w `OnPlayerJoined(Player player)`. Świat u dołączającego gracza może się wtedy jeszcze wczytywać, więc pewniejszy wariant polega na tym, że jego klient sam prosi o wartość z własnej metody `Start`.

Gdy gracze szybko klikają, użyj `Time.time`, aby ograniczyć częstotliwość wysyłania i zamienić wiele szybkich kliknięć w mniej wiadomości. Aby każdy gracz mógł klikać, skonfiguruj skrypt tak, aby pozostali klienci wysyłali do gracza zarządzającego stanem zgłoszenia kliknięcia. Jego klient uwzględnia zgłoszenia i rozsyła wynik.

Strona [Zdarzenia](../events.md) opisuje `OnPlayerJoined`, `OnPlayerLeft` oraz delegat `Networking.OnReceiveMessage`, a [Komunikacja sieciowa](../networking.md) szerzej omawia sposób zarządzania wspólnym stanem.
