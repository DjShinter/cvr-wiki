---
title: Port AAChair
description: W porcie AAChair autorstwa Kamishiro z VRChat Udon na CVR WASM siedzenie CCK zastępuje stację VRChat, a wysokość siedziska zależy od wzrostu avatara zamiast od pozycji jego kości.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair to krzesło z VRChat, które dobiera wysokość siedziska na podstawie pozycji kości stóp, podudzi i ud avatara. Ponieważ CVR WASM nie udostępnia API stacji ani pozycji kości innych graczy, port zastępuje stację komponentem CCK `CVRSeat` skonfigurowanym przez zdarzenia UnityEvent. Przesunięcie siedziska jest liniową funkcją wzrostu lokalnego gracza, który zwraca `Player.GetCurrentHeight()`.

## Działanie oryginału [#what-the-original-does]

1. Po kliknięciu krzesła przez gracza metoda `Interact()` wywołuje `UseAttachedStation()`.
2. W `OnStationEntered` skrypt przejmuje własność, rozsyła polecenie wyłączenia kolidera i ustawia parametr logiczny komponentu `Animator` na prawdę.
3. Gdy gracz siedzi, skrypt przy każdym wywołaniu `LateUpdate` wyznacza najmniejszą współrzędną `y` spośród czterech kości podudzi oraz najmniejszą współrzędną `z` spośród czterech kości stóp. Na tej podstawie oblicza przesunięcie siedziska i ustawia punkt, w którym gracz zajmuje miejsce w stacji.
4. Dzięki `[UdonSynced]` przesunięcie trafia do pozostałych klientów, więc wszyscy widzą siedzisko w tym samym położeniu.

## Sposób działania portu [#port-strategy]

| Oryginał | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Komponent CCK `CVRSeat` ze zdarzeniami `onEnterSeat` i `onExitSeat`, które wywołują odpowiednio `OnSitClicked()` i `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (pojedyncza wartość liczbowa) |
| Dopasowanie według położenia poszczególnych kości | Liniowe obliczanie przesunięcia według wzoru `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| Ponowna synchronizacja w `OnPlayerJoined` | Zdarzenie o tej samej nazwie obsługiwane w WASM zwykłą metodą |

## Konfiguracja [#wiring]

1. Dodaj komponent `AutoAdjustSeat` do obiektu głównego krzesła.
2. Dodaj do tego samego obiektu GameObject komponent CCK `CVRSeat`. Połącz jego zdarzenie UnityEvent **On Enter Seat** z metodą `AutoAdjustSeat.OnSitClicked`, a **On Exit Seat** z metodą `OnStandClicked`. Komponent `CVRSeat` wywołuje te zdarzenia wyłącznie na kliencie gracza, który siada lub wstaje, więc właśnie ten klient oblicza i rozsyła przesunięcie.
3. Przypisz komponent `Animator` oraz transformację `enterPoint` obiektu podrzędnego, który wyznacza punkt odniesienia siedzenia.
4. Ustaw `referenceHeight` na wzrost avatara, dla którego siedzisko ma zachować wysokość wyjściową. Parametr `verticalGain` określa, o ile siedzisko opadnie w przypadku niższego avatara.

## Kod źródłowy [#source]

Kod portu znajduje się w pliku [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Gdy dołącza nowy gracz, klient zarządzający stanem ponownie rozsyła w `OnPlayerJoined` bieżący stan siedzenia, aby nowy gracz widział je w tym samym położeniu. Ponieważ w obecnym buildzie gry `Networking.GetInstanceOwner()` nie zwraca żadnego gracza, każdy klient samodzielnie wybiera z `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym. W ten sposób wszyscy klienci wskazują tę samą osobę.
