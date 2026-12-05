---
title: Port OpenFlight
description: Port OpenFlight autorstwa Mattshark89 z VRChat Udon na CVR WASM. Zachowuje logikę trybów lotu i zastępuje lot napędzany machaniem rękami.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

W OpenFlight siła nośna zależy od zmian pozycji dłoni. Gdy skrypt wykryje machnięcie, dodaje impuls w górę proporcjonalny do prędkości dłoni. CVR WASM nie udostępnia skryptom transformacji dłoni, więc tego modelu lotu nie da się odtworzyć. Port zachowuje logikę określającą, kto i kiedy może latać (maszynę stanów `FlightMode`, sprawdzanie listy dozwolonych awatarów i punkty wywołania `CanFly` / `CannotFly`). Sam lot obsługuje zastępczy skrypt `SimpleHoverFlight`, który odczytuje osie z `CVRInput`.

## Co udało się przenieść

| Element | Czy działa w porcie? | Uwagi |
| --- | --- | --- |
| Typ wyliczeniowy `FlightMode` i maszyna stanów | Tak | Działają tak samo. |
| Lista dozwolonych awatarów w `AvatarDetection` | Tak | Zamiast identyfikatora awatara VRChat używa `Player.GetWornAvatar().GetContentId()`. |
| Włączanie i wyłączanie obiektu potomnego GameObject przez `SwitchFlight(bool)` | Tak | Nadal używa `SetActive(bool)`. |
| Siła nośna od machnięć w `WingFlightPlusGlide` | Nie | Wymaga prędkości dłoni, której skrypt nie może odczytać. |
| Lot tylko w VR | Częściowo | Brakuje odpowiednika `IsUserInVR()`. Możesz orientacyjnie rozpoznać tryb po wyniku `LocalPlayer.GetPlaySpaceOffset()`. W trybie desktopowym metoda zawsze zwraca `Vector3.zero`, a w VR zwykle zwraca niezerowe przesunięcie obszaru gry. Gracz VR stojący dokładnie w środku obszaru śledzenia również da wynik zero, dopóki się nie ruszy. |
| Pobieranie listy dozwolonych awatarów w formacie JSON podczas działania | Nie | Uprawnienia świata obejmują flagę HTTP (`HttpApiAllowed`). Pobieranie listy możesz dodać samodzielnie. |

## Jak działa port

Oryginał zawiera trzy potrzebne skrypty wykonywane w grze (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) oraz dodatkowe skrypty do interfejsu, integracji i logowania. Port też składa się z trzech skryptów. `OpenFlight` zachowuje strukturę maszyny stanów i powiązania z pozostałymi komponentami. `AvatarDetection` nadal udostępnia metodę publiczną `ReevaluateFlight()`, a listę dozwolonych awatarów ustawiasz w panelu Inspector jako ustaloną z góry tablicę `string[]`. `SimpleHoverFlight` zastępuje `WingFlightPlusGlide`. Odczytuje `CVRInput.Movement` oraz stan przycisków `Jump` / `Sprint`, ustawia prędkość przez `LocalPlayer.CharacterController.SetVelocity()`. Przekazany wektor uwzględnia obrót zwracany przez `LocalPlayer.CharacterController.GetRotation()`.

Pozostałe elementy (`PoolController`, `PlayerInfoStore`, warstwa interfejsu i integracja z `CyanPlayerObjectPool`) pominięto. Służą do synchronizacji pul graczy w VRChat i nie mają bezpośredniego odpowiednika w CVR.

## Konfiguracja

1. Dodaj `OpenFlight` do pustego głównego obiektu. Jego skala w układzie współrzędnych świata musi wynosić 1.
2. Dodaj `SimpleHoverFlight` do potomnego obiektu GameObject i przypisz ten obiekt do `OpenFlight.wingedFlight`.
3. Dodaj `AvatarDetection` do innego obiektu GameObject, przypisz komponent do `OpenFlight.avatarDetection` i wpisz do `flightWhitelist` identyfikatory zasobów awatarów.
4. Wywołaj `avatarDetection.ReevaluateFlight()`, gdy gracz zmieni awatar. Skrypty nie otrzymują zdarzenia zmiany awatara, więc wywołuj tę metodę przyciskiem, okresowo lub w `OnPlayerRespawned`.

## Kod źródłowy

Port składa się z plików [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) i [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
