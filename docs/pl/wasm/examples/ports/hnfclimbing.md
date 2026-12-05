---
title: Port HnFClimbing
description: Port HnFClimbing autorstwa HeroesNFools z VRChat Udon na CVR WASM. Do wspinania używa osi chwytu z CVRInput i punktu widzenia gracza.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

W HnFClimbing możesz wspinać się po ścianach w VR. Skrypt wykrywa chwyt na kontrolerze i uzależnia ruch gracza od dłoni, którą złapał ścianę. CVR WASM udostępnia osie chwytu (`CVRInput.GripLeft`, `CVRInput.GripRight`), ale nie udostępnia transformacji dłoni. Port używa w ich miejsce punktu widoku gracza na wysokości głowy (`Player.GetViewPoint()`) i przesuwa gracza przez `LocalPlayer.CharacterController`. Chwytanie innych graczy pominięto, ponieważ wymaga dostępu do pozycji ich kości.

## Co udało się przenieść

| Funkcja | Czy działa w porcie? |
| --- | --- |
| Wykrywanie chwytu | Tak, przez `CVRInput.GripLeft` / `GripRight` |
| Wykrywanie wejścia w strefę wyzwalacza ściany i wyjścia z niej | Tak, przez `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Ruch gracza podczas chwytu | Częściowo. Punkt widzenia zastępuje pozycję dłoni, a gracza przesuwa `LocalPlayer.CharacterController.SetPosition`. |
| Pasek wytrzymałości i jej odzyskiwanie | Tak, wystarczą obliczenia na liczbach. |
| HUD przymocowany do dłoni | Częściowo. HUD jest przy głowie, bo skrypt nie ma dostępu do transformacji dłoni. |
| Synchronizacja skali gracza | Częściowo. CVR nie zgłasza zdarzenia przy zmianie skali awatara. |
| Chwytanie innych graczy za kości | Nie, skrypt nie ma dostępu do ich kości. |
| Zmiana wysokości skoku | Możliwa przez `LocalPlayer.CharacterController.SetJumpImpulse`, pominięta w porcie. |

## Jak działa port

`OnPlayerTriggerEnter(Player player)` wywołuje się w komponencie skryptu na ścianie, gdy dowolny gracz wejdzie w strefę jej wyzwalacza. Skrypt uwzględnia tylko lokalnego gracza (`LocalPlayer.PlayerObject`) i zapisuje, czy znajduje się on w strefie, w `insideTrigger`. Gdy w `Update` flaga `insideTrigger` jest ustawiona, a wartość na osi chwytu przekracza próg, skrypt mierzy przesunięcie punktu widoku względem `LocalPlayer.CharacterController.GetPosition()`. Następnie przesuwa gracza o tyle, o ile zmieniła się ta pozycja względna, tylko w przeciwnym kierunku. Dzięki pomiarowi względem pozycji gracza ruch wywołany przez sam skrypt nie wpływa na różnicę między klatkami.

W każdej klatce, w której gracz trzyma ścianę, skrypt zeruje jego prędkość, żeby grawitacja nie ściągała go w dół. Następnie wywołuje `LocalPlayer.CharacterController.SetPosition(..., false)` i `SignalDiscontinuity()`. Podczas chwytu wytrzymałość spada, a po puszczeniu się odnawia.

HUD (`HnFStaminaBar`) w każdym `LateUpdate` ustawia swoją pozycję względem głowy według wzoru `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Opcję `renderOnLeftHand` z oryginału pominięto, ponieważ skrypt nie ma dostępu do transformacji dłoni.

## Konfiguracja

1. Na ścianie do wspinania dodaj collider z ustawieniem `IsTrigger = true` oraz komponent `HnFClimbing`.
2. Utwórz osobny główny obiekt HUD z komponentem `HnFStaminaBar`. Uzupełnij pola `currentStaminaOutput` i `maxStaminaOutput` komponentami `Text` w układzie współrzędnych świata. Jeśli masz komponent Animator dla grafiki paska, przypisz go do `staminaGraphicAnimator`. Potem przeciągnij obiekt HUD do pola `HnFClimbing.staminaBar`.
3. Dobierz `GripThreshold` (zacznij od 0,75), `MaxStamina` (ile sekund możesz trzymać ścianę bez przerwy) i `StaminaRecoveryRate` (tempo odzyskiwania wytrzymałości).

## Kod źródłowy

Port składa się z plików [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) i [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
