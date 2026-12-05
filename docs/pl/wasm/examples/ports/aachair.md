---
title: Port AAChair
description: Port AAChair autorstwa Kamishiro z VRChat Udon na CVR WASM. Używa siedzenia CCK i dopasowuje je do wzrostu awatara.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair to krzesło z VRChat, które dopasowuje wysokość siedziska do awatara na podstawie pozycji kości nóg (stóp, podudzi i ud). CVR WASM nie udostępnia API stacji ani pozycji kości innych graczy. Port używa więc komponentu CCK `CVRSeat` i jego zdarzeń UnityEvent, a przesunięcie siedziska oblicza liniowo na podstawie wzrostu lokalnego gracza zwracanego przez `Player.GetCurrentHeight()`.

## Jak działa oryginał

1. Gracz klika krzesło, a `Interact()` wywołuje `UseAttachedStation()`.
2. `OnStationEntered` przejmuje własność, rozsyła polecenie wyłączenia collidera i ustawia parametr logiczny komponentu `Animator` na prawdę.
3. Dopóki gracz siedzi, w każdym `LateUpdate` skrypt oblicza najmniejsze `y` spośród czterech kości podudzi i najmniejsze `z` spośród czterech kości stóp. Z tych wartości wylicza przesunięcie siedziska i ustawia punkt zajmowania miejsca w stacji.
4. `[UdonSynced]` przekazuje przesunięcie pozostałym graczom, dzięki czemu widzą siedzisko w tej samej pozycji.

## Jak działa port

| Oryginał | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Komponent CCK `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (jedna wartość liczbowa) |
| Dopasowanie na podstawie pozycji kości | Przesunięcie liniowe według wzoru `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → ponowna synchronizacja | Zdarzenie o tej samej nazwie w WASM (zwykła metoda) |

## Konfiguracja

1. Dodaj `AutoAdjustSeat` do głównego obiektu krzesła.
2. Dodaj do tego samego obiektu GameObject komponent CCK `CVRSeat`. Podepnij jego zdarzenie **On Enter Seat** do `AutoAdjustSeat.OnSitClicked`, a **On Exit Seat** do `OnStandClicked`. `CVRSeat` wywołuje te zdarzenia tylko na kliencie gracza, który siada lub wstaje. To ten klient oblicza i rozsyła przesunięcie.
3. Przypisz komponent `Animator` oraz transformację `enterPoint` obiektu potomnego, którego siedzenie używa jako punktu odniesienia.
4. Wpisz w `referenceHeight` wzrost awatara, dla którego siedzisko ma pozostać na wyjściowej wysokości. Parametr `verticalGain` określa, o ile siedzisko obniża się przy niższych awatarach.

## Kod źródłowy

Skrypt znajdziesz w pliku [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Gracz zarządzający stanem rozsyła aktualny stan siedzenia w `OnPlayerJoined`, żeby widzieli go także gracze dołączający później. W obecnej kompilacji gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza. Każdy klient sam wybiera więc z `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym. U wszystkich klientów jest to ta sama osoba.
