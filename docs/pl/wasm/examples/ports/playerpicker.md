---
title: Port PlayerPicker
description: Port skryptu PickingAvatarsUp autorstwa Reimajo z VRChat Udon do CVR WASM, w którym podnoszony gracz sam podąża za chwytającym po odebraniu wiadomości sieciowej.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Oryginalny skrypt podnosi innego gracza, mierząc odległość dłoni od jego kości i teleportując jego punkt odniesienia w każdej klatce. Ponieważ w CVR WASM klient może przesuwać wyłącznie lokalnego gracza, port odwraca kierunek sterowania ruchem. Klient chwytającego rozsyła wiadomość o chwycie, a skrypt na kliencie podnoszonego gracza przesuwa go w stronę chwytającego. Dla graczy efekt nadal wygląda jak podnoszenie, a cała operacja mieści się w granicach uprawnień klientów.

## Zakres portu [#what-ports-and-what-doesnt]

| Funkcja | Obsługa w porcie |
| --- | --- |
| Wyszukiwanie najbliższego gracza w zadanym promieniu | Tak, za pomocą `Player.GetRemotePlayers()` i `GetViewPoint().GetPointPosition()` |
| Przesuwanie podnoszonego gracza | Tak, po odebraniu wiadomości klient przesuwa lokalnego gracza za pomocą `LocalPlayer.CharacterController.SetPosition()` |
| Lista dozwolonych użytkowników | Tak, w postaci identyfikatorów użytkowników oddzielonych przecinkami |
| Pomiar odległości dłoni od kości | Kości innych graczy są niedostępne, więc port przy pomiarze używa punktu widoku gracza jako przybliżenia |
| Obsługa zastępczego podłoża ze starszej wersji | Pominięta, ponieważ CVR jej nie potrzebuje |
| Logowanie i masowe generowanie zdarzeń | Pominięte w porcie |

## Sposób działania portu [#port-strategy]

Chwyt i zwolnienie chwytu mają osobne wiadomości sieciowe.

| Znacznik | Dane wiadomości | Kierunek | Działanie odbiorcy |
| --- | --- | --- | --- |
| `MSG_HOLD` | identyfikator sieciowy podnoszonego gracza | od chwytającego do podnoszonego | ustawia `beingHeld = true` i zaczyna przesuwać lokalnego gracza |
| `MSG_RELEASE` | identyfikator sieciowy podnoszonego gracza | od chwytającego do podnoszonego | ustawia `beingHeld = false` i przestaje przesuwać lokalnego gracza |

W każdej klatce `LateUpdate` na kliencie podnoszonego gracza zeruje jego prędkość, po czym wywołuje `SetPosition` i `SignalDiscontinuity`, aby przenieść go w pozycję określoną przez transformację chwytającego. Ruch wykonuje wyłącznie klient podnoszonego gracza, więc sterowanie nie wymaga uprawnień na cudzym kliencie.

## Sterowanie ruchem po stronie odbiorcy [#why-the-inversion-matters]

W oryginale ruchem podnoszonego gracza steruje klient chwytającego, ale w CVR `LocalPlayer.CharacterController` może przesunąć tylko lokalnego gracza na kliencie wykonującym wywołanie. Dlatego każda mechanika, w której jeden gracz ma przesunąć drugiego, wymaga takiego samego odwrócenia ról. Model wymiany wiadomości szczegółowo opisuje strona [Komunikacja sieciowa](../../networking.md).

## Konfiguracja sceny [#wiring]

1. Dodaj `PlayerPicker` do obiektu strefy wyzwalacza chwytu albo do głównego obiektu propa trzymanego w dłoni.
2. Skonfiguruj przycisk CCK lub strefę wyzwalacza tak, aby wywoływały `OnGrabClicked()` i `OnReleaseClicked()`.
3. Pomiń dodatkową konfigurację po stronie odbiorcy. Skrypt świata działa na każdym kliencie, więc kopia `PlayerPicker` na kliencie podnoszonego gracza odbierze wiadomość i przesunie lokalnego gracza.
4. Pozostaw pole `whitelist` puste, aby dopuścić wszystkich, albo wpisz identyfikatory użytkowników oddzielone przecinkami. Przy sprawdzaniu listy skrypt wywołuje `GetUserId()`, które zwraca zerowy GUID, jeśli użytkownik nie przyznał światu uprawnienia `AccessUserIdentity`. Poproś o to uprawnienie raz przy uruchomieniu (zobacz [Uprawnienia świata](../../world-permissions.md)) albo pozostaw listę pustą.

## Kod źródłowy [#source]

Pełny skrypt znajduje się w pliku [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
