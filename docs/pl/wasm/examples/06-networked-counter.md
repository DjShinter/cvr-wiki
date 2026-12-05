---
title: "06: Licznik sieciowy"
description: Wspólny licznik dla wszystkich w instancji. Stanem zarządza gracz z najniższym identyfikatorem sieciowym, a aktualizacje są przesyłane w trybie Reliable. BufferWriter zapisuje dane, a BufferReader je odczytuje.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Ten przykład rozbudowuje licznik kliknięć tak, by wszyscy w instancji widzieli tę samą wartość. Jeden gracz zarządza stanem: zmienia `count` i rozsyła jego wartość. Pozostali klienci stosują otrzymane od niego aktualizacje w trybie `Reliable`. Skrypt używa `Networking.SendMessage` i `Networking.OnReceiveMessage`, pakuje i odczytuje dane za pomocą `BufferWriter` i `BufferReader`, a po wyjściu gracza pozwala innemu graczowi przejąć tę rolę w `OnPlayerLeft`.

## Konfiguracja sceny (kontekst świata)

Przygotuj scenę tak jak w przykładzie [02: Licznik kliknięć](02-click-counter.md). Dodaj Canvas, jeden lub dwa komponenty Button i `TextMeshProUGUI` do wyświetlania wyniku. Podepnij przyciski do `OnClicked` i `OnResetClicked`, a następnie dodaj komponent `NetworkedCounter` w miejsce `ClickCounter`.

## Kod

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

Plik źródłowy to `examples/06_NetworkedCounter.cs`.

## Kto zarządza stanem

W skryptach sieciowych najtrudniej uporać się z dwoma rodzajami błędów. Gdy wszyscy zmieniają stan, zapisy mogą ze sobą kolidować, klienci mogą widzieć różne wartości, a wynik może zależeć od tego, kto zapisze jako ostatni. Drugi problem pojawia się, gdy pozostali klienci akceptują aktualizacje od tych, którzy nie zarządzają stanem.

Skrypt zapobiega obu problemom, powierzając zapis stanu jednemu graczowi. Naturalnym wyborem wydaje się `Networking.GetInstanceOwner()`, ale w obecnej kompilacji gry ta metoda ma pustą implementację i nie zwraca rzeczywistego gracza. Dlatego porównanie jej wyniku z `LocalPlayer.PlayerObject` u każdego klienta daje fałsz. Każdy klient sam ustala, kto zarządza stanem. `GetAuthority` przegląda listę z `Player.GetAllPlayers()` (są na niej inni gracze i ty) i zwraca gracza z najniższym identyfikatorem sieciowym. Identyfikatory przydziela serwer i wszyscy klienci widzą te same wartości, więc wybierają tego samego gracza bez wysyłania wiadomości. Kolejność graczy na liście może się różnić między klientami, dlatego skrypt porównuje identyfikatory.

Od tego wyboru zależą cztery części skryptu.

1. Tylko gracz zarządzający stanem może zmienić wartość. `OnClicked` i `OnResetClicked` od razu kończą działanie, jeśli `IsAuthority()` zwróci fałsz. Dzięki temu kliknięcia u pozostałych graczy niczego nie zmieniają.
2. Skrypt sprawdza nadawcę każdej odebranej wiadomości. `HandleMessage` odrzuca wiadomość, jeśli `sender` to ktoś inny niż gracz zwrócony przez `GetAuthority()`.
3. Nowi gracze dostają bieżącą wartość. W `OnPlayerJoined` gracz zarządzający stanem rozsyła aktualną wartość licznika, dzięki czemu otrzymuje ją też osoba, która właśnie dołączyła.
4. Po przekazaniu roli stan jest ponownie synchronizowany. `OnPlayerLeft` wywołuje `IsAuthority(player)` i przekazuje wychodzącego gracza jako `ignore`, bo podczas obsługi zdarzenia może on nadal być na liście. Klient, który przejmuje zarządzanie stanem, od razu rozsyła swoją wartość, żeby wszyscy widzieli ten sam wynik.

## Serializacja za pomocą BufferWriter i BufferReader

Poniżej znajdziesz format binarny wiadomości.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` pobiera tablicę ze wspólnej puli, a deklaracja `using var` sprawia, że tablica wraca do puli po wysłaniu wiadomości. `Networking.SendMessage(BufferWriter, ...)` przesyła tylko zapisane bajty (`writer.Span`). Po stronie odbiorcy `BufferReader` jest strukturą typu `ref struct`, która czyta bezpośrednio z przekazanego przez hosta `Span<byte>`, bez kopiowania. Format zapisu opisuje strona [Odczyt i zapis buforów](../api/buffer-reader-writer.md).

Bajt znacznika pozwala rozszerzać protokół bez zmian w istniejącym kodzie odczytu. Kolejne wiadomości mogą mieć znaczniki `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` i tak dalej. Funkcja obsługi pomija nieznane znaczniki.

## Wybór SendType

Kliknięcia przycisków to osobne zdarzenia, więc skrypt używa `SendType.Reliable`, żeby każdy klient odebrał wszystkie aktualizacje we właściwej kolejności. Do ciągłego przesyłania danych, na przykład pozycji w każdej klatce, użyj `SendType.Unreliable` lub `SendType.UnreliableSequenced`.

## Model uprawnień

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` i `LocalPlayer.PlayerObject` nie sprawdzają dostępu i są dostępne w światach oraz rekwizytach. Każda maszyna wirtualna ma limit wysyłania. Limity, tryby wysyłania i sposoby wskazywania odbiorców opisuje strona [Komunikacja sieciowa](../networking.md).

## Jak rozbudować przykład

Jeśli każdy gracz ma własny licznik, nie trzeba wybierać jednej osoby do zarządzania stanem. Użyj `Dictionary<short, int>` z kluczami z `Player.GetNetworkId()` i pozwól każdemu graczowi rozsyłać własną wartość.

Gdy ktoś dołącza, skrypt rozsyła wartość do wszystkich. Przy jednej liczbie całkowitej koszt jest niewielki. Jeśli synchronizujesz więcej danych, niech gracz zarządzający stanem wysyła `MSG_COUNT` tylko do `new short[] { player.GetNetworkId() }` w `OnPlayerJoined(Player player)`. U nowego gracza świat może się wtedy jeszcze wczytywać. Pewniej jest wysłać prośbę o wartość z jego własnego `Start`.

Jeśli gracze szybko klikają, użyj `Time.time`, by zebrać serię kliknięć i wysłać mniej wiadomości. Możesz też od razu pokazać przewidywany wynik w interfejsie. Pozostali klienci zgłaszają wtedy kliknięcie graczowi zarządzającemu stanem, a on uwzględnia je i rozsyła wynik.

Strona [Zdarzenia](../events.md) opisuje `OnPlayerJoined`, `OnPlayerLeft` i delegat `Networking.OnReceiveMessage`. Więcej o zarządzaniu stanem znajdziesz na stronie [Komunikacja sieciowa](../networking.md).
