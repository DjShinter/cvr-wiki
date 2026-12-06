---
title: "06: Licznik sieciowy"
description: Gracz o najniższym identyfikatorze sieciowym zarządza licznikiem wspólnym dla całej instancji i rozsyła aktualizacje w trybie Reliable. Dane wiadomości zapisuje BufferWriter, a odczytuje BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

W tym przykładzie licznik kliknięć ma wspólną wartość dla wszystkich graczy w instancji. Stanem zarządza jeden gracz, który zmienia `count` i rozsyła jego wartość, a pozostali klienci aktualizują licznik zgodnie z wiadomościami otrzymanymi od niego w trybie `Reliable`. Skrypt wysyła i odbiera wiadomości za pomocą `Networking.SendMessage` i `Networking.OnReceiveMessage`, zapisuje i odczytuje ich dane przez `BufferWriter` i `BufferReader`, a gdy gracz zarządzający stanem opuści instancję, przekazuje tę rolę w `OnPlayerLeft`.

## Konfiguracja sceny w kontekście świata [#scene-setup-world-context]

Przygotuj scenę tak jak w przykładzie [02: Licznik kliknięć](02-click-counter.md), z komponentem Canvas, jednym lub dwoma komponentami Button oraz komponentem `TextMeshProUGUI` do wyświetlania wartości licznika. Przypisz przyciskom metody `OnClicked` i `OnResetClicked`, a komponent `NetworkedCounter` dodaj w miejsce `ClickCounter`.

## Kod [#code]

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

Kod przykładu znajduje się w pliku `examples/06_NetworkedCounter.cs`.

## Zarządzanie stanem licznika [#the-authority-pattern]

W skryptach sieciowych szczególnie trudno zapobiec dwóm rodzajom błędów. Jeśli wszyscy mogą zmieniać wspólny stan, zapisy mogą ze sobą kolidować, klienci mogą widzieć różne wartości, a przy wyścigu zapisów o wyniku może decydować ten, kto zapisze jako ostatni. Drugi problem pojawia się wtedy, gdy klienci, którzy nie zarządzają stanem, rozsyłają zbędne wiadomości, a pozostali je przyjmują.

Skrypt zapobiega obu błędom, przyznając prawo zapisu jednemu graczowi. Do ustalenia, kto ma zarządzać stanem, mogłaby posłużyć metoda `Networking.GetInstanceOwner()`, ale w obecnym buildzie gry ma ona pustą implementację i nie zwraca żadnego gracza, więc porównanie wyniku z `LocalPlayer.PlayerObject` na każdym kliencie daje fałsz. Każdy klient sam dokonuje wyboru. Metoda `GetAuthority` przegląda listę zwróconą przez `Player.GetAllPlayers()`, obejmującą lokalnego gracza i pozostałych, po czym zwraca gracza o najniższym identyfikatorze sieciowym. Ponieważ identyfikatory przydziela serwer i są one jednakowe na wszystkich klientach, każdy klient wybiera tę samą osobę bez wymiany wiadomości. Kolejność graczy na liście zależy od klienta, dlatego skrypt porównuje identyfikatory, zamiast wybierać pierwszą pozycję.

Wynik tego wyboru skrypt wykorzystuje w czterech miejscach.

1. Metody `OnClicked` i `OnResetClicked` kończą działanie od razu, gdy `IsAuthority()` zwróci fałsz, więc kliknięcia na klientach pozostałych graczy nie zmieniają licznika.
2. Metoda `HandleMessage` sprawdza każdą odebraną wiadomość i odrzuca ją, jeśli `sender` nie jest graczem zwróconym przez `GetAuthority()`.
3. Gdy dołącza nowy gracz, klient zarządzający stanem rozsyła w `OnPlayerJoined` bieżącą wartość licznika, dzięki czemu nowy gracz również ją otrzymuje.
4. Przy wyjściu gracza metoda `OnPlayerLeft` wywołuje `IsAuthority(player)`, przekazując wychodzącego gracza jako `ignore`, ponieważ podczas obsługi zdarzenia może on wciąż figurować na liście. Klient, który przejmuje zarządzanie stanem, natychmiast rozsyła własną wartość licznika, aby pozostali mogli się z nim ponownie zsynchronizować.

## Serializacja za pomocą BufferWriter i BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Wiadomość ma następujący format binarny.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` pobiera tablicę ze wspólnej puli, a dzięki deklaracji `using var` tablica wraca do puli po wysłaniu wiadomości. Metoda `Networking.SendMessage(BufferWriter, ...)` przesyła wyłącznie zapisane dotąd bajty (`writer.Span`). Po stronie odbiorcy `BufferReader` ma postać struktury `ref struct`, która odczytuje bajty bezpośrednio z przekazanego przez hosta `Span<byte>`, bez kopiowania. Format binarny opisuje strona [Odczyt i zapis buforów](../api/buffer-reader-writer.md).

Znacznik zajmuje jeden bajt i pozwala rozszerzać protokół bez zakłócania pracy istniejącego kodu odczytu. Nowym rodzajom wiadomości można przypisać kolejne znaczniki, takie jak `MSG_RESET = 2` i `MSG_SNAPSHOT = 3`, ponieważ funkcja obsługi pomija wartości, których nie rozpoznaje.

## Wybór trybu wysyłania SendType [#sendtype-choice]

Każde kliknięcie przycisku jest osobnym zdarzeniem, dlatego skrypt korzysta z `SendType.Reliable`, aby każda aktualizacja dotarła do wszystkich klientów we właściwej kolejności. Do przesyłania ciągłego strumienia danych, na przykład pozycji w każdej klatce, wybierz `SendType.Unreliable` lub `SendType.UnreliableSequenced`.

## Model uprawnień [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` i `LocalPlayer.PlayerObject` są dostępne w światach i propach bez sprawdzania dostępu. Limit ruchu wychodzącego obowiązuje osobno dla każdej maszyny wirtualnej. Zestawienie limitów, trybów wysyłania i sposobów wskazywania odbiorców zawiera strona [Komunikacja sieciowa](../networking.md).

## Rozbudowa przykładu [#extending-it]

Osobne liczniki dla poszczególnych graczy nie wymagają wyznaczania gracza zarządzającego stanem. Użyj `Dictionary<short, int>`, za klucze przyjmij wyniki `Player.GetNetworkId()` i skonfiguruj skrypt tak, aby każdy gracz rozsyłał wartość własnego licznika.

Gdy dołącza nowy gracz, skrypt rozsyła aktualizację do wszystkich, co przy jednej liczbie całkowitej kosztuje niewiele. Przy większej ilości danych ustaw wysyłanie tak, aby klient zarządzający stanem kierował `MSG_COUNT` tylko do `new short[] { player.GetNetworkId() }` w `OnPlayerJoined(Player player)`. Świat u nowego gracza może się wtedy jeszcze wczytywać, więc pewniejszy wariant polega na tym, że jego klient sam prosi o wartość z własnej metody `Start`.

Jeśli kliknięcia następują szybko po sobie, użyj `Time.time`, aby grupować je w krótkich odstępach i wysyłać mniej wiadomości. Interfejs może też od razu pokazywać przewidywany wynik. W tym wariancie pozostali klienci zgłaszają kliknięcia graczowi zarządzającemu stanem, który je uwzględnia i rozsyła wynik.

Strona [Zdarzenia](../events.md) omawia `OnPlayerJoined`, `OnPlayerLeft` oraz delegat `Networking.OnReceiveMessage`, a [Komunikacja sieciowa](../networking.md) szerzej opisuje sposób zarządzania wspólnym stanem.
