---
title: Port HnFClimbing
description: W porcie HnFClimbing autorstwa HeroesNFools z VRChat Udon na CVR WASM wspinanie się po ścianach opiera się na osiach chwytu z CVRInput i punkcie widoku na wysokości głowy gracza.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing pozwala graczom w VR wspinać się po ścianach. Skrypt wykrywa chwyt na kontrolerze i wyznacza ruch gracza względem dłoni, którą gracz chwycił ścianę. CVR WASM udostępnia osie chwytu (`CVRInput.GripLeft`, `CVRInput.GripRight`), ale nie udostępnia transformacji dłoni, dlatego port przyjmuje za punkt odniesienia punkt widoku na wysokości głowy (`Player.GetViewPoint()`) i przesuwa gracza za pomocą `LocalPlayer.CharacterController`. Port pomija chwytanie innych graczy, ponieważ mechanizm ten wymaga dostępu do pozycji ich kości.

## Zakres portu [#what-ports-and-what-doesnt]

| Funkcja | Obsługa w porcie |
| --- | --- |
| Wykrywanie chwytu | Dostępne przez `CVRInput.GripLeft` / `GripRight`. |
| Wejście do strefy wyzwalacza przy ścianie i wyjście z niej | Dostępne przez `OnPlayerTriggerEnter` / `OnPlayerTriggerExit`. |
| Ruch gracza podczas chwytu | Częściowo. Pozycję dłoni zastępuje punkt widoku, a gracza przesuwa metoda `LocalPlayer.CharacterController.SetPosition`. |
| Pasek wytrzymałości i odzyskiwanie wytrzymałości | Dostępne w całości, ponieważ wymagają tylko obliczeń. |
| HUD mocowany do dłoni | Częściowo. HUD podąża za głową, ponieważ transformacja dłoni jest niedostępna. |
| Synchronizacja skali gracza | Częściowo. CVR nie zgłasza zdarzenia przy zmianie skali avatara. |
| Chwytanie innych graczy za kości | Niedostępne, ponieważ skrypt nie ma dostępu do kości innych graczy. |
| Regulacja wysokości skoku | Możliwa za pomocą `LocalPlayer.CharacterController.SetJumpImpulse`, choć port jej nie uwzględnia. |

## Sposób działania portu [#port-strategy]

Gdy dowolny gracz wchodzi do strefy wyzwalacza przy ścianie, gra wywołuje `OnPlayerTriggerEnter(Player player)` w komponencie skryptu na ścianie. Skrypt uwzględnia wyłącznie lokalnego gracza (`LocalPlayer.PlayerObject`) i zapisuje w `insideTrigger`, czy gracz znajduje się w strefie. W `Update`, gdy flaga `insideTrigger` jest ustawiona, a wartość na osi chwytu przekracza próg, skrypt mierzy położenie punktu widoku względem pozycji zwróconej przez `LocalPlayer.CharacterController.GetPosition()`. Następnie przesuwa gracza o zmianę tej pozycji względnej między klatkami, lecz w przeciwnym kierunku. Pomiar względem gracza sprawia, że ruch nadany przez skrypt nie wpływa na tę różnicę.

W każdej klatce, w której gracz trzyma się ściany, skrypt zeruje jego prędkość, aby grawitacja nie ściągała go w dół, po czym wywołuje `LocalPlayer.CharacterController.SetPosition(..., false)` oraz `SignalDiscontinuity()`. Wytrzymałość maleje, gdy gracz utrzymuje chwyt, i odnawia się, gdy go zwalnia.

HUD (`HnFStaminaBar`) podąża za głową, aktualizując położenie przy każdym wywołaniu `LateUpdate` według wzoru `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. W porcie pominięto opcję `renderOnLeftHand`, ponieważ skrypt nie ma transformacji dłoni, do której mógłby przypisać HUD.

## Konfiguracja [#wiring]

1. Dodaj do ściany przeznaczonej do wspinania kolider z ustawieniem `IsTrigger = true` oraz komponent `HnFClimbing`.
2. Utwórz osobny obiekt główny dla HUD-u i dodaj do niego komponent `HnFStaminaBar`. Do pól `currentStaminaOutput` i `maxStaminaOutput` przypisz komponenty `Text` działające w układzie współrzędnych świata. Jeśli grafikę paska obsługuje komponent Animator, przypisz go do pola `staminaGraphicAnimator`. Na koniec przeciągnij obiekt HUD-u do pola `HnFClimbing.staminaBar`.
3. Dobierz próg chwytu `GripThreshold` (0,75 to dobry punkt wyjścia), maksymalny czas ciągłego chwytu w sekundach `MaxStamina` oraz tempo odzyskiwania wytrzymałości `StaminaRecoveryRate`.

## Kod źródłowy [#source]

Kod portu znajduje się w plikach [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) oraz [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
