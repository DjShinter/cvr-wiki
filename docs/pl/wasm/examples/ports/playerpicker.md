---
title: Port PlayerPicker
description: Port PickingAvatarsUp autorstwa Reimajo z VRChat Udon do CVR WASM. Podnoszony gracz podąża za chwytającym na podstawie wiadomości sieciowych.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Oryginalny skrypt podnosi innego gracza, sprawdzając odległość dłoni od jego kości i teleportując jego punkt odniesienia w każdej klatce. W CVR WASM klient może przesuwać tylko lokalnego gracza, więc port odwraca tę mechanikę. Klient chwytającego rozsyła wiadomość o chwycie, a skrypt na kliencie podnoszonego gracza przesuwa go w stronę chwytającego. Nadal wygląda to jak podnoszenie i mieści się w granicach uprawnień każdego klienta.

## Co udało się przenieść

| Funkcja | Czy działa w porcie? |
| --- | --- |
| Wyszukanie najbliższego gracza w określonym promieniu | Tak, `Player.GetRemotePlayers()` i `GetViewPoint().GetPointPosition()` |
| Przesuwanie podniesionego gracza | Tak, po odebraniu wiadomości gracz przesuwa się na własnym kliencie przez `LocalPlayer.CharacterController.SetPosition()` |
| Lista dozwolonych | Tak, lista identyfikatorów użytkowników oddzielonych przecinkami |
| Sprawdzanie odległości dłoni od kości | Nie, kości innych graczy są niedostępne. Port używa punktu widoku gracza jako przybliżenia |
| Obsługa sztucznego podłoża ze starszej wersji | Nie, w CVR jest zbędna |
| Logowanie i nadmiar zdarzeń | Nie, pominięto je w porcie |

## Jak działa port

Port korzysta z dwóch wiadomości sieciowych.

| Znacznik | Dane wiadomości | Kierunek | Co robi odbiorca |
| --- | --- | --- | --- |
| `MSG_HOLD` | identyfikator sieciowy podnoszonego gracza | od chwytającego do podnoszonego | ustawia `beingHeld = true` i zaczyna przesuwać swojego gracza |
| `MSG_RELEASE` | identyfikator sieciowy podnoszonego gracza | od chwytającego do podnoszonego | ustawia `beingHeld = false` i przestaje przesuwać swojego gracza |

Na kliencie podnoszonego gracza `LateUpdate` w każdej klatce przesuwa go zgodnie z transformacją chwytającego. Najpierw zeruje prędkość, a potem wywołuje `SetPosition` i `SignalDiscontinuity`. Wszystko odbywa się w granicach uprawnień tego klienta.

## Dlaczego podnoszony gracz przesuwa się sam

W oryginale to klient chwytającego przesuwa podnoszonego gracza. W CVR `LocalPlayer.CharacterController` przesuwa tylko gracza na kliencie, który wykonuje wywołanie. Gdy jeden gracz ma przesunąć drugiego, zastosuj ten sam mechanizm. Model wiadomości opisuje strona [Komunikacja sieciowa](../../networking.md).

## Konfiguracja

1. Dodaj `PlayerPicker` do strefy wyzwalacza chwytu lub do głównego obiektu rekwizytu trzymanego w dłoni.
2. Podepnij przycisk CCK lub strefę wyzwalacza do `OnGrabClicked()` i `OnReleaseClicked()`.
3. Skrypt świata działa na każdym kliencie, więc kopia `PlayerPicker` u podnoszonego gracza sama odbiera wiadomość i go przesuwa. Po stronie odbiorcy nie musisz nic więcej ustawiać.
4. Zostaw `whitelist` puste, aby dopuścić wszystkich, albo wpisz identyfikatory użytkowników oddzielone przecinkami. Przy sprawdzaniu listy skrypt wywołuje `GetUserId()`. Ta metoda zwraca GUID złożony z samych zer, jeśli użytkownik nie przyznał światu uprawnienia `AccessUserIdentity`. Poproś o nie raz przy starcie (zobacz [Uprawnienia świata](../../world-permissions.md)) albo zostaw listę pustą.

## Kod źródłowy

Pełny skrypt znajdziesz w pliku [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
