---
title: Porty UdonSharp
description: Pięć pakietów UdonSharp społeczności VRChat przeniesionych na CVR WASM wraz z opisem funkcji zachowanych i zmian potrzebnych w każdym porcie.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Katalog obejmuje pięć pakietów UdonSharp społeczności VRChat przeniesionych na CVR WASM. Każdy port zawiera kod źródłowy oraz opis tego, co udało się zachować i co wymagało zmian. Przy przechodzeniu z UdonSharp zacznij od [porównania API UdonSharp i CVR WASM](/wasm/udonsharp-mapping/), a następnie przejrzyj opisy portów, aby zobaczyć, jak zastosować te odpowiedniki w praktyce.

## Fragmenty kodu [#snippets]

Strona [Fragmenty kodu UdonSharp i ich odpowiedniki w CVR WASM](/wasm/examples/ports/snippets/) zestawia obok siebie sześć krótkich przykładów z dokumentacji VRChat i ich wersje w CVR WASM. Przykłady pokazują, jak przenosić pojedyncze rozwiązania, między innymi obracanie sześcianu, teleportację, pobieranie listy graczy i komunikację między komponentami skryptu.

## Pakiety [#the-packages]

| Pakiet | Główna funkcja | Zakres portu |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Krzesło automatycznie dopasowujące się do avatara | Port częściowy. Usunięto stację, a wysokość siedziska zależy od wzrostu avatara zamiast od pozycji kości. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Lot na skrzydłach z wykrywaniem machnięć | Podstawowa logika lotu, ponieważ lot napędzany machnięciami wymaga śledzenia dłoni. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Wspinanie się po ścianach przy użyciu chwytu | Port częściowy. Punkt widoku gracza zastępuje transformację dłoni. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Podnoszenie i przemieszczanie innych graczy | Zmieniony mechanizm komunikacji, ponieważ w CVR skrypt musi jawnie wysyłać wiadomości. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Czat w świecie gry obsługiwany klawiaturą | Port obejmuje tylko kontroler czatu. Interfejs klawiatury pozostawiono do samodzielnego wykonania. |

## Ograniczenia wspólne dla wszystkich portów [#what-doesnt-translate-regardless-of-package]

Niektóre mechanizmy Udon nie mają bezpośrednich odpowiedników w CVR WASM, dlatego przeniesienie pakietu, który z nich korzysta, wymaga zmian w działaniu kodu.

| Mechanizm w Udon | Rozwiązanie w CVR WASM |
| --- | --- |
| Stacje VRChat | Ponieważ WASM nie udostępnia API stacji, użyj komponentu CCK `CVRSeat` i jego zdarzeń UnityEvent `onEnterSeat` / `onExitSeat`. |
| Transformacje dłoni i dane śledzenia | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` nie ma odpowiednika. Użyj punktu widoku na wysokości głowy zwracanego przez `Player.GetViewPoint()` albo wyznaczaj ruch na podstawie osi z `CVRInput`. |
| Pozycje kości | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` nie ma odpowiednika. Skorzystaj ze wzrostu zwracanego jako pojedyncza wartość przez `Player.GetCurrentHeight()` lub pomiń funkcję. |
| Pola `UdonSynced` | W WASM skrypt musi jawnie synchronizować wszystkie dane. Zastąp te pola wysyłaniem wiadomości przez `Networking.SendMessage` i odbieraniem ich przez `Networking.OnReceiveMessage`. Do zapisu i odczytu danych użyj `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Te mechanizmy nie mają odpowiedników. Po każdej zmianie ponownie rozsyłaj stan. |
| Narzędzia VRChat do pobierania danych | CVR udostępnia w uprawnieniach świata flagę HTTP (`HttpApiAllowed` z `HttpAllowedDomains`), którą musi zatwierdzić użytkownik. Gra nie udostępnia komponentu do pobierania tekstu ani obrazów. |

Pełne zestawienie zawiera strona porównania API.

## Uruchamianie portów [#running-the-ports]

Wszystkie pliki źródłowe portów są dostępne pod ścieżką `/assets/examples/ports/<package>/`. Skopiuj odpowiednie pliki `.cs` do folderu `Assets/` projektu Unity z CVR WASM i przypisz obiekty GameObject do pól opisanych na stronie danego pakietu.
