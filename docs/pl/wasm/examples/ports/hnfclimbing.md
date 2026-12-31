---
title: Port HnFClimbing
description: Port HnFClimbing autorstwa HeroesNFools z VRChat Udon na CVR WASM, w którym wspinanie się przy użyciu chwytu wykorzystuje osie chwytu CVRInput i punkt widoku na wysokości głowy.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing pozwala graczom w VR wspinać się po ścianach za pomocą chwytu. Skrypt wykrywa chwyt na kontrolerze i uzależnia ruch gracza od dłoni, którą rozpoczął chwytanie. CVR WASM udostępnia osie chwytu (`CVRInput.GripLeft`, `CVRInput.GripRight`), ale nie transformacje dłoni, więc port wykorzystuje punkt widoku na wysokości głowy (`Player.GetViewPoint()`) jako zastępczy punkt odniesienia i przesuwa gracza przez `LocalPlayer.CharacterController`. Pominięto możliwość chwytania innych graczy, ponieważ wymaga dostępu do ich kości.

## Zakres portu [#what-ports-and-what-doesnt]

| Funkcja | Obsługa w porcie |
| --- | --- |
| Wykrywanie chwytu | Tak, przez `CVRInput.GripLeft` / `GripRight` |
| Wykrywanie wejścia do strefy wyzwalacza przy ścianie i wyjścia z niej | Tak, przez `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Ruch gracza podczas chwytu | Częściowo. Punkt widoku na wysokości głowy zastępuje dłoń, a gracza przesuwa `LocalPlayer.CharacterController.SetPosition`. |
| Pasek wytrzymałości i jej odzyskiwanie | Tak, wymaga tylko obliczeń liczbowych. |
| HUD mocowany do dłoni | Częściowo. HUD podąża za głową, ponieważ transformacje dłoni są niedostępne. |
| Synchronizacja skali gracza | Częściowo. CVR nie udostępnia zdarzenia zmiany skali avatara. |
| Chwytanie innych graczy za kości | Nie, brak dostępu do kości innych graczy. |
| Regulacja wysokości skoku | Możliwa za pomocą `LocalPlayer.CharacterController.SetJumpImpulse`, lecz nieuwzględniona w porcie. |

## Sposób działania portu [#port-strategy]

Gdy dowolny gracz wchodzi do strefy wyzwalacza ściany, gra wywołuje `OnPlayerTriggerEnter(Player player)` w komponencie skryptu na ścianie. Skrypt bierze pod uwagę tylko lokalnego gracza (`LocalPlayer.PlayerObject`) i śledzi jego obecność w strefie za pomocą `insideTrigger`. W `Update`, gdy ustawiona jest flaga `insideTrigger`, a wartość osi chwytu przekracza próg, skrypt mierzy położenie punktu widoku względem pozycji z `LocalPlayer.CharacterController.GetPosition()`. Następnie przesuwa gracza w kierunku przeciwnym do zmiany tego przesunięcia. Pomiar względem gracza sprawia, że ruch nadany przez sam skrypt nie wpływa na obliczaną różnicę.

W każdej klatce podczas chwytu skrypt zeruje prędkość gracza, by grawitacja nie ściągała go w dół, po czym wywołuje `LocalPlayer.CharacterController.SetPosition(..., false)` i `SignalDiscontinuity()`. Wytrzymałość spada podczas chwytu, a poza nim się odnawia.

HUD (`HnFStaminaBar`) dopasowuje swoje położenie do głowy w każdym `LateUpdate` według wzoru `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Opcję `renderOnLeftHand` z oryginału pominięto, ponieważ nie ma dostępnej transformacji dłoni, do której można przymocować HUD.

## Konfiguracja [#wiring]

1. Dodaj do ściany przeznaczonej do wspinania kolider z ustawieniem `IsTrigger = true` oraz komponent `HnFClimbing`.
2. Utwórz osobny obiekt główny HUD-u z komponentem `HnFStaminaBar`. Przypisz komponenty `Text` działające w układzie współrzędnych świata do pól `currentStaminaOutput` i `maxStaminaOutput`, a jeśli jest dostępny komponent animujący grafikę paska, przypisz go do `staminaGraphicAnimator`. Następnie przeciągnij HUD do `HnFClimbing.staminaBar`.
3. Dobierz wartości `GripThreshold` (0,75 to dobry punkt wyjścia), `MaxStamina` (czas ciągłego chwytu w sekundach) i `StaminaRecoveryRate`.

## Testowanie [#test-it]

Skrypt wspinania jest przeznaczony do świata. Użyj Build & Test w narzędziu do budowania CCK i przeprowadź test w VR. Wejdź do strefy wyzwalacza ściany, utrzymaj chwyt powyżej progu i porusz głową w dół. Gracz przemieszcza się w górę ściany. Pasek wytrzymałości opróżnia się podczas chwytu i napełnia po jego zwolnieniu. Po wyczerpaniu wytrzymałości gracz spada.

## Kod źródłowy [#source]

Port składa się z plików [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) i [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
