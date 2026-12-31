---
title: Porty UdonSharp
description: Pięć pakietów UdonSharp społeczności VRChat przeniesionych na CVR WASM wraz z opisem zachowanych funkcji i zmian wymaganych w poszczególnych portach.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Pięć pakietów UdonSharp społeczności VRChat przeniesiono na CVR WASM. Do każdego dołączono kod źródłowy i opis tego, co udało się zachować, a co wymagało zmiany. Przy przechodzeniu z UdonSharp najpierw zapoznaj się z [porównaniem API UdonSharp i CVR WASM](/wasm/udonsharp-mapping/), a następnie z opisami portów, które pokazują zastosowanie tych rozwiązań w praktyce.

## Fragmenty kodu [#snippets]

Do szybkiego przenoszenia pojedynczych rozwiązań służą [porty fragmentów kodu UdonSharp](/wasm/examples/ports/snippets/). Zestawiono tam sześć krótkich przykładów z dokumentacji VRChat (obracanie sześcianu, teleportacja, pobieranie graczy, komunikacja między komponentami skryptu i inne) z ich odpowiednikami w CVR WASM.

## Pakiety [#the-packages]

| Pakiet | Główna funkcja | Zakres portu |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Krzesło dopasowujące się do avatara | Częściowy. Usunięto stację, a obliczenia na podstawie pozycji kości zastąpiono obliczeniami na podstawie wzrostu. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Lot na skrzydłach z wykrywaniem machnięć | Tylko podstawowa logika. Lot napędzany machnięciami zależy od śledzenia dłoni. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Wspinanie się po ścianach za pomocą chwytu | Częściowy. Punkt widoku służy za przybliżenie transformacji dłoni. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Chwytanie i przemieszczanie innych graczy | Zmieniono sposób działania, ponieważ CVR wymaga jawnego przesyłania wiadomości. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Czat w świecie gry z klawiaturą | Tylko kontroler czatu. Interfejs klawiatury pozostawiono do samodzielnego wykonania. |

## Ograniczenia wspólne dla wszystkich portów [#what-doesnt-translate-regardless-of-package]

Niektóre mechanizmy Udon nie mają bezpośrednich odpowiedników w CVR WASM. Pakiety, które od nich zależą, wymagają zmian w działaniu kodu, wykraczających poza prostą zamianę nazw.

| Mechanizm Udon | Rozwiązanie w CVR WASM |
| --- | --- |
| Stacje VRChat | WASM nie ma API stacji. Dodaj CVR Interactable z akcją Sit At Position i przypisz jego zdarzeniom On Enter Seat i On Exit Seat metody skryptu oznaczone `[ExternallyVisible]`. |
| Transformacje dłoni i dane śledzenia | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` nie ma odpowiednika. Użyj punktu widoku na wysokości głowy z `Player.GetViewPoint()` lub steruj ruchem na podstawie osi `CVRInput`. |
| Pozycje kości | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` nie ma odpowiednika. Użyj pojedynczej wartości wzrostu z `Player.GetCurrentHeight()` lub pomiń funkcję. |
| Pola `UdonSynced` | W WASM każda synchronizacja wymaga jawnego przesłania danych. Zastąp te pola wywołaniami `Networking.SendMessage` i `Networking.OnReceiveMessage`, zapisując i odczytując dane za pomocą `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Brak odpowiednika. Rozsyłaj stan ponownie po każdej zmianie. |
| Narzędzia VRChat do pobierania danych | Brak mechanizmu pobierania ciągów znaków i obrazów. Uprawnienia świata obejmują HTTPS Requests (`HttpApiAllowed` z `HttpAllowedDomains`), ale obecny moduł CCK nie udostępnia skryptom API do wykonywania tych żądań. |

Pełne zestawienie znajduje się na stronie porównania API.

## Uruchamianie portów [#running-the-ports]

Wszystkie pliki źródłowe portów są dostępne pod ścieżką `/assets/examples/ports/<package>/`. Skopiuj skrypty pakietu do folderu `Assets/` projektu Unity i skonfiguruj pola zgodnie z opisem na stronie danego pakietu. Wszystkie pięć portów przeznaczono do światów.

Build & Test w narzędziu do budowania CCK wczytuje świat na lokalnym kliencie, co wystarcza do sprawdzenia OpenFlight i HnFClimbing. AAChair, PlayerPicker i UdonChat przesyłają wiadomości między graczami, więc prześlij świat i przetestuj je z drugim klientem w tej samej instancji (innym graczem lub drugim kontem). Każda strona opisuje, co należy sprawdzić.
