---
title: Port AAChair
description: Port AAChair autorstwa Kamishiro z VRChat Udon na CVR WASM, w którym stacje zastąpiono siedzeniami CCK, a położenie siedziska zależy od wzrostu avatara zamiast od pozycji kości.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair to krzesło z VRChat, które automatycznie dobiera wysokość siedziska do avatara na podstawie pozycji kości stóp, podudzi i ud. CVR WASM nie udostępnia API stacji ani dostępu do kości innych graczy. Port zastępuje więc stację akcją Sit At Position komponentu CVR Interactable, której zdarzenia związane z siedzeniem wywołują skrypt. Przesunięcie siedziska oblicza liniowo na podstawie wzrostu lokalnego gracza zwracanego przez `Player.GetCurrentHeight()`.

## Działanie oryginału [#what-the-original-does]

1. Gracz klika krzesło, a `Interact()` wywołuje `UseAttachedStation()`.
2. W `OnStationEntered` skrypt przejmuje własność, rozsyła polecenie "disable collider" i włącza parametr logiczny komponentu `Animator`.
3. Podczas siedzenia skrypt w każdym `LateUpdate` oblicza najmniejszą współrzędną `y` spośród czterech kości podudzi i najmniejszą współrzędną `z` spośród czterech kości stóp. Przelicza je na przesunięcie siedziska i ustawia punkt zajmowania miejsca w stacji.
4. `[UdonSynced]` przekazuje przesunięcie innym oglądającym, dzięki czemu widzą siedzisko w tym samym położeniu.

## Sposób działania portu [#port-strategy]

| Oryginał | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Akcja Sit At Position komponentu CVR Interactable, zdarzenia On Enter Seat / On Exit Seat wywołują odpowiednio `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (tylko pojedyncza wartość liczbowa) |
| Dopasowanie na podstawie pozycji kości | Liniowe przesunięcie według wzoru `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| Ponowna synchronizacja w `OnPlayerJoined` | Zdarzenie o tej samej nazwie w WASM (zwykła metoda) |

## Konfiguracja [#wiring]

1. Dodaj `AutoAdjustSeat` do obiektu głównego krzesła.
2. Dodaj do krzesła kolider i komponent `CVR Interactable`. Skonfiguruj wyzwalacz On Interact Down z akcją Sit At Position, ustaw w polu Sitting Location obiekt podrzędny `enterPoint` i przypisz zdarzeniu On Enter Seat metodę `AutoAdjustSeat.OnSitClicked`, a zdarzeniu On Exit Seat metodę `OnStandClicked`. Siedzenie podąża za obiektem wskazanym w Sitting Location, więc gdy skrypt przesuwa `enterPoint`, przesuwa się również siedzący gracz. Oba zdarzenia działają tylko na kliencie gracza, który siada lub wstaje, dlatego ten klient oblicza i rozsyła przesunięcie.
3. Przypisz komponent `Animator` i transformację `enterPoint` (obiektu podrzędnego wskazanego w polu Sitting Location).
4. Ustaw `referenceHeight` na wzrost avatara, dla którego wysokość siedziska ma być idealna. `verticalGain` określa, o ile siedzisko opada w przypadku niższych avatarów.

## Testowanie [#test-it]

Krzesło korzysta ze skryptu świata. Prześlij świat i dołącz do niego z dwóch klientów, ponieważ pozycja siedziska jest rozsyłana do wszystkich.

1. Usiądź na krześle z pierwszego klienta. Siedzisko unosi się lub opada zależnie od wzrostu avatara, a drugi klient widzi to samo położenie siedziska.
2. Wstań. Siedzisko wraca do położenia wyjściowego na obu klientach.
3. Dołącz z kolejnego klienta, gdy ktoś siedzi. Klient otrzymuje aktualną pozycję siedziska od gracza zarządzającego stanem.

## Kod źródłowy [#source]

Skrypt znajduje się w pliku [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Gracz zarządzający stanem ponownie rozsyła aktualny stan siedziska w `OnPlayerJoined`, aby u graczy dołączających później położenie było zgodne. W obecnym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza, dlatego każdy klient sam wybiera gracza zarządzającego stanem z `Player.GetAllPlayers()` na podstawie najniższego identyfikatora sieciowego. Wszyscy klienci wskazują tę samą osobę.
