---
title: Porty UdonSharp
description: Pięć pakietów UdonSharp społeczności VRChat przeniesionych na CVR WASM. Przy każdym znajdziesz opis tego, co udało się zachować i co trzeba było zmienić.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Znajdziesz tu pięć pakietów UdonSharp społeczności VRChat przeniesionych na CVR WASM. Każdy ma kod źródłowy i opis zmian potrzebnych do przeniesienia. Jeśli znasz UdonSharp, zacznij od [porównania API UdonSharp i CVR WASM](/wasm/udonsharp-mapping/), a potem zobacz na tych stronach, jak użyć odpowiedników w praktyce.

## Fragmenty kodu

Jeśli potrzebujesz krótkich przykładów, zajrzyj do [portów fragmentów kodu UdonSharp](/wasm/examples/ports/snippets/). Zestawiono tam sześć przykładów z dokumentacji VRChat z ich wersjami w CVR WASM. Pokazują między innymi obracanie sześcianu, teleportację, pobieranie listy graczy i komunikację między komponentami skryptu.

## Pakiety

| Pakiet | Główna funkcja | Zakres portu |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Krzesło, które dopasowuje się do awatara | Częściowy. Siedzenie CCK zastępuje stację, a dopasowanie opiera się na wzroście awatara. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Lot na skrzydłach z wykrywaniem machnięć | Podstawowa logika lotu. Machanie skrzydłami wymaga śledzenia dłoni. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Wspinanie po ścianie z użyciem chwytu | Częściowy. Punkt widzenia gracza zastępuje transformację dłoni. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Podnoszenie i przesuwanie innych graczy | Zmieniona komunikacja. W CVR trzeba jawnie wysyłać wiadomości. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Czat w świecie z klawiaturą | Tylko kontroler czatu. Interfejs klawiatury możesz dodać samodzielnie. |

## Ograniczenia wspólne dla wszystkich portów

Część mechanizmów Udon nie ma bezpośrednich odpowiedników w CVR WASM. Jeśli pakiet z nich korzysta, sama podmiana nazw nie wystarczy.

| Mechanizm w Udon | Co zrobić w CVR WASM |
| --- | --- |
| Stacje VRChat | WASM nie ma API stacji. Użyj komponentu CCK `CVRSeat` i jego zdarzeń UnityEvent `onEnterSeat` / `onExitSeat`. |
| Transformacje dłoni i dane śledzenia | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` nie ma odpowiednika. Użyj punktu widzenia gracza z `Player.GetViewPoint()` albo steruj ruchem za pomocą osi `CVRInput`. |
| Pozycje kości | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` nie ma odpowiednika. Użyj wzrostu zwracanego przez `Player.GetCurrentHeight()` lub pomiń funkcję. |
| Pola `UdonSynced` | Synchronizację w WASM musisz obsłużyć jawnie. Zastąp te pola wywołaniem `Networking.SendMessage` i obsługą `Networking.OnReceiveMessage`. Zapisuj i odczytuj dane przez `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Brak odpowiednika. Rozsyłaj stan po każdej zmianie. |
| Narzędzia VRChat do pobierania danych | Uprawnienia świata w CVR obejmują flagę HTTP (`HttpApiAllowed` z `HttpAllowedDomains`), którą użytkownik musi zatwierdzić. Nie ma osobnego komponentu do pobierania tekstu ani obrazów. |

Pełne zestawienie znajdziesz na stronie porównania API.

## Jak uruchomić porty

Kod źródłowy portów jest dostępny pod `/assets/examples/ports/<package>/`. Skopiuj odpowiednie pliki `.cs` do folderu `Assets/` projektu CVR WASM w Unity i uzupełnij pola obiektów GameObject opisane na stronie wybranego pakietu.
