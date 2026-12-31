---
title: Port PlayerPicker
description: Port skryptu PickingAvatarsUp autorstwa Reimajo z VRChat Udon do CVR WASM, w którym podnoszony gracz podąża za chwytającym na podstawie wiadomości sieciowych, bez bezpośredniego przesuwania go przez chwytającego.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "ab777a346efd"
---

Oryginał podnosi innego gracza na podstawie odległości dłoni od jego kości i w każdej klatce teleportuje jego punkt odniesienia. W CVR WASM każdy klient może przesuwać jedynie lokalnego gracza, więc w porcie mechanika działa w odwrotnym kierunku. Chwytający rozsyła wiadomość informującą o podniesieniu, a skrypt na kliencie podnoszonego gracza przesuwa go w stronę chwytającego. Efekt nadal wygląda jak podnoszenie i mieści się w granicach uprawnień klientów.

## Zakres portu [#what-ports-and-what-doesnt]

| Funkcja | Obsługa w porcie |
| --- | --- |
| Wyszukiwanie najbliższego gracza w zadanym promieniu | Tak, za pomocą `Player.GetRemotePlayers()` i `GetViewPoint().GetPointPosition()` |
| Przesuwanie podnoszonego gracza | Tak, za pomocą wiadomości. Klient odbiorcy przesuwa lokalnego gracza przez `LocalPlayer.CharacterController.SetPosition()` |
| Lista dozwolonych użytkowników | Tak, lista identyfikatorów użytkowników oddzielonych przecinkami |
| Sprawdzanie odległości dłoni od kości | Nie, skrypt nie ma dostępu do kości innych graczy. Przybliża odległość na podstawie punktu widoku |
| Obsługa zastępczego podłoża ze starszej wersji | Nie, w CVR jest zbędna |
| Logowanie i nadmierne generowanie zdarzeń | Nie, pominięto w porcie |

## Sposób działania portu [#port-strategy]

Port korzysta z dwóch wiadomości sieciowych.

| Znacznik | Dane wiadomości | Kierunek | Działanie odbiorcy |
| --- | --- | --- | --- |
| `MSG_HOLD` | identyfikator sieciowy podnoszonego gracza | od chwytającego do podnoszonego | ustawia `beingHeld = true` i zaczyna przesuwać lokalnego gracza |
| `MSG_RELEASE` | identyfikator sieciowy podnoszonego gracza | od chwytającego do podnoszonego | ustawia `beingHeld = false` i przestaje przesuwać lokalnego gracza |

Na kliencie podnoszonego gracza metoda `LateUpdate` w każdej klatce przesuwa lokalnego gracza na pozycję obiektu `PlayerPicker` (zeruje prędkość, po czym wywołuje `SetPosition` i `SignalDiscontinuity`). Operację wykonuje tylko ten klient, więc żaden klient nie musi zarządzać ruchem gracza na innym kliencie.

## Znaczenie sterowania ruchem po stronie odbiorcy [#why-the-inversion-matters]

W oryginale za przesuwanie podnoszonego gracza odpowiada klient chwytającego, lecz w CVR `LocalPlayer.CharacterController` przesuwa tylko lokalnego gracza na kliencie wykonującym wywołanie. Każda mechanika polegająca na przesuwaniu innego gracza wymaga podobnego odwrócenia ról. Model wymiany wiadomości szczegółowo opisuje strona [Komunikacja sieciowa](../../networking.md).

## Konfiguracja sceny [#wiring]

1. Dodaj `PlayerPicker` do obiektu w świecie, który nosi chwytający, na przykład do `CVR Pickup Object` z komponentem `CVR Object Sync`. Podnoszony gracz jest w każdej klatce przesuwany na pozycję tego obiektu na własnym kliencie, więc obiekt musi zmieniać pozycję na wszystkich klientach. Zapewnia to Object Sync, gdy ktoś trzyma obiekt.
2. Dodaj `CVR Interactable` do tego samego obiektu (lub użyj przycisku interfejsu `Button`) i skonfiguruj Method Call jednej akcji tak, aby wywoływało `PlayerPicker.OnGrabClicked`, a drugiej `OnReleaseClicked`, na przykład dla wyzwalaczy On Pickup Use Down i On Pickup Use Up. Pozostaw Broadcast Type ustawione na Local Not Networked, aby akcje wykonywały się tylko na kliencie chwytającego.
3. Pomiń dodatkową konfigurację po stronie odbiorcy. Skrypt świata działa na każdym kliencie, więc kopia `PlayerPicker` na kliencie podnoszonego gracza odbiera wiadomość i przesuwa lokalnego gracza.
4. Pozostaw `whitelist` puste, aby dopuścić wszystkich, albo wpisz identyfikatory użytkowników oddzielone przecinkami. Przy sprawdzaniu listy skrypt wywołuje `GetUserId()`, które zwraca GUID złożony z samych zer, jeśli użytkownik nie przyznał światu uprawnienia `AccessUserIdentity`. Poproś o nie raz przy uruchomieniu (zobacz [Uprawnienia świata](../../world-permissions.md)) albo pozostaw listę pustą.

## Testowanie [#test-it]

PlayerPicker jest skryptem świata i wymaga dwóch graczy. Prześlij świat i dołącz do niego z dwóch klientów. Przytrzymaj obiekt `PlayerPicker` w odległości od głowy drugiego gracza nieprzekraczającej `Grab Radius` (domyślnie 1 m) i naciśnij przycisk chwytu. Odległość jest mierzona od położenia obiektu, a nie od chwytającego. Na drugim kliencie gracz jest w każdej klatce przesuwany na pozycję obiektu, więc podąża za nim podczas przenoszenia. Naciśnij przycisk zwolnienia chwytu, aby gracz przestał podążać za obiektem. Jeśli pole `whitelist` jest uzupełnione, sprawdź, czy gracz spoza listy nie może nikogo podnieść.

## Kod źródłowy [#source]

Pełny skrypt znajduje się w pliku [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
