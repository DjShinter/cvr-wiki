---
title: Port OpenFlight
description: Port OpenFlight autorstwa Mattshark89 z VRChat Udon na CVR WASM zachowuje logikę trybów lotu i pomija model machnięć oparty na prędkości dłoni.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

W OpenFlight siła nośna wynika ze zmian położenia dłoni. Skrypt wykrywa machnięcie i nadaje impuls w górę proporcjonalny do prędkości dłoni. CVR WASM nie udostępnia skryptom transformacji dłoni, więc tego modelu machnięć nie da się odtworzyć. Port zachowuje logikę określającą, kto i kiedy może latać (maszynę stanów `FlightMode`, sprawdzanie listy dozwolonych avatarów i punkty wywołania `CanFly` / `CannotFly`), a także dodaje zastępczy skrypt `SimpleHoverFlight` sterowany osiami `CVRInput`.

## Zakres portu [#what-ports-and-what-doesnt]

| Element | Obsługa w porcie | Uwagi |
| --- | --- | --- |
| Typ wyliczeniowy `FlightMode` i maszyna stanów | Tak | Identyczne działanie |
| Lista dozwolonych avatarów w `AvatarDetection` | Tak | Zamiast identyfikatora avatara VRChat używa `Player.GetWornAvatar().GetContentId()` |
| Przełączanie aktywności obiektu podrzędnego GameObject przez `SwitchFlight(bool)` | Tak | Ten sam sposób użycia `SetActive(bool)` |
| Siła nośna z machnięć w `WingFlightPlusGlide` | Nie | Wymaga prędkości dłoni, której skrypt nie może odczytać |
| Lot tylko w VR | Częściowo | Brak bezpośredniego odpowiednika `IsUserInVR()`, ale `LocalPlayer.GetPlaySpaceOffset()` w trybie desktopowym zawsze zwraca `Vector3.zero` (w VR zwraca niezerowe przesunięcie obszaru gry). Wynik można wykorzystać do przybliżonego rozpoznawania trybu. Wyjątkiem jest gracz VR w dokładnym środku obszaru śledzenia, dla którego odczyt również wynosi zero, dopóki się nie poruszy. |
| Lista dozwolonych avatarów w formacie JSON pobierana podczas gry | Nie | Uprawnienia świata obejmują HTTPS Requests, ale obecny moduł CCK nie udostępnia skryptom API do wykonywania tych żądań |

## Sposób działania portu [#port-strategy]

Oryginał zawiera trzy potrzebne podczas gry skrypty (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) oraz szereg skryptów pomocniczych do obsługi interfejsu, integracji i zapisu do logu. Port również zawiera trzy skrypty. `OpenFlight` odpowiada za maszynę stanów i połączenia z innymi komponentami, zachowując dotychczasową strukturę. `AvatarDetection` zachowuje publiczną metodę `ReevaluateFlight()`, a lista dozwolonych avatarów ma postać statycznej tablicy `string[]` w panelu Inspector. `SimpleHoverFlight` zastępuje `WingFlightPlusGlide`. Odczytuje `CVRInput.Movement` oraz przyciski `Jump` / `Sprint`, po czym ustawia prędkość przez `LocalPlayer.CharacterController.SetVelocity()`, obracając wektor według `LocalPlayer.CharacterController.GetRotation()`.

Pominięto pozostałe elementy (`PoolController`, `PlayerInfoStore`, warstwę interfejsu, integrację z `CyanPlayerObjectPool`). Skrypty te służą synchronizacji pul graczy VRChat i nie mają bezpośrednich odpowiedników w CVR.

## Konfiguracja [#wiring]

1. Dodaj `OpenFlight` do pustego obiektu głównego (skala w układzie współrzędnych świata musi wynosić 1).
2. Dodaj `SimpleHoverFlight` do podrzędnego obiektu GameObject i przypisz ten obiekt do `OpenFlight.wingedFlight`.
3. Dodaj `AvatarDetection` do innego obiektu GameObject, przypisz go do `OpenFlight.avatarDetection`, uzupełnij `flightWhitelist` identyfikatorami zawartości avatarów i przeciągnij obiekt `OpenFlight` do pola Open Flight w komponencie `AvatarDetection`, ponieważ `ReevaluateFlight` nic nie robi, gdy pole jest puste.
4. Wywołaj `avatarDetection.ReevaluateFlight()` przy zmianie avatara gracza. Skrypty nie otrzymują zdarzenia zmiany avatara, więc wywołuj metodę z przycisku, timera lub w `OnPlayerRespawned`.

## Testowanie [#test-it]

OpenFlight jest skryptem świata i pozwala latać tylko w VR. Po uruchomieniu rozpoznaje zerowe przesunięcie obszaru gry jako tryb desktopowy i przełącza się na Off. Od tego momentu `ReevaluateFlight` nic nie zmienia. Aby wykonać Build & Test w trybie desktopowym, najpierw zaznacz Ignore VR Check w `OpenFlight`. Następnie załóż avatar, którego identyfikator zawartości jest w `flightWhitelist`, i wywołaj `ReevaluateFlight` (na przykład z przycisku). Lot zostaje włączony. Przyciski skoku i sprintu pozwalają wznosić się i opadać, a klawisze ruchu sterują kierunkiem. Zmień avatar na taki, którego nie ma na liście, i ponownie wywołaj `ReevaluateFlight`. Lot zostaje wyłączony.

## Kod źródłowy [#source]

Skrypty portu to [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) i [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
