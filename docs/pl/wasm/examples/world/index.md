---
title: Przykłady dla kontekstu świata
description: "Dodatkowe możliwości skryptów WASM w świecie, ich ograniczenia i zestaw przykładów gier."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Skrypty świata mają pełny zestaw powiązań. Oprócz wszystkiego, co mają rekwizyty, obejmuje on `FileStorage` (za zgodą gracza), `WorldPermissions`, `WorldSettings`, `World` i typy Unity dostępne tylko w światach. Sprawdzenie zakresu zezwala na zapis, gdy obiekt docelowy należy do wczytanej sceny świata. Większość gier warto umieścić w świecie, bo potrzebują trwałego zapisu i wspólnego stanu, którym zarządza jeden gracz.

## Co mogą robić skrypty świata

Skrypt świata potrafi to samo co skrypt rekwizytu. Może też przesuwać lokalnego gracza i dostosowywać parametry jego ruchu przez `LocalPlayer.CharacterController`. Służą do tego między innymi `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` i `IgnoreCollision`. Wywołanie `LocalPlayer.Respawn()` odradza gracza.

Do zapisu danych przypisanych do świata służy `FileStorage`. Wymaga `FileStorageApiAllowed`, a w obecnej kompilacji gry do tworzenia plików również `FileStorageReadRawFiles`. Przez `WorldPermissions.Request(...)` możesz poprosić gracza o dostęp do danych identyfikacyjnych, HTTP lub miejsca na pliki. Działają `WorldSettings.SetPropVisibility` i `WorldSettings.SetPlayerVisibility`. Pozostałe metody `WorldSettings` z pustymi implementacjami w CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) czekają na powiązania hosta, więc na razie nic nie robią. Skrypt świata może też odczytać `World.GetCurrentWorld().Name` i `ContentId`.

Skrypt może odczytywać i zmieniać transformacje w scenie świata (zakres `Self`), przestawiać portale przez `Portal.SetPosition` i `SetRotation` oraz używać typów `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` i `RenderParams`.

Ustawiaj sygnały sterowania przez `CVRInput.Set*` w metodzie `OnInputReady()`. Maszyna wirtualna świata przekazuje te wartości z powrotem do gry tuż po tym zdarzeniu. Bez tej metody wartości nie trafią do gry.

## Czego skrypty świata nadal nie mogą robić

Skrypt świata nie może zmieniać hierarchii awatarów innych graczy. To zawartość zewnętrzna, więc sprawdzenie zakresu odrzuca taką zmianę. Każdy klient może poruszać tylko lokalnym graczem. Jeśli chcesz przesunąć innego gracza, wyślij wiadomość, aby jego klient sam go przesunął.

Skrypt nie może tworzyć portali ani przywoływać rekwizytów. Dostęp do plików i sieci ma tylko przez `FileStorage`, `Networking` oraz uprawnienie HTTP. Nie może też zmienić kolejności wykonania względem systemów Unity lub CVR, bo `[DefaultExecutionOrder]` ustala kolejność tylko między komponentami skryptu w tej samej maszynie wirtualnej.

## Sprawdzone rozwiązania

Poproś o uprawnienia raz w `Start` i sprawdzaj je ponownie w `OnWorldPermissionsChanged`.

Wyznacz jednego gracza do zarządzania wspólnym stanem, takim jak wynik, tura lub faza gry. W obecnej kompilacji gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza. Niech każdy klient wybierze z `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym. Wszyscy wybiorą tę samą osobę (gotową funkcję znajdziesz na stronie [Komunikacja sieciowa](/wasm/networking#authority-patterns)). Przy każdej odebranej wiadomości sprawdzaj, czy pochodzi od oczekiwanego gracza zarządzającego stanem. Pakuj wiadomości przez `BufferWriter` i odczytuj je przez `BufferReader`. Jednobajtowy znacznik i kilka wartości typów prostych zajmują mniej miejsca niż JSON i dają przewidywalny format.

`FileStorage.WriteFile` przepisuje cały plik, więc zapisuj dane przy istotnych zdarzeniach lub po krótkiej przerwie od ostatniej zmiany. Tekst TMP na HUD aktualizuj tylko wtedy, gdy zmienia się stan. Po zakończeniu rozgrywki przywróć ustawienia gracza zmienione przez skrypt za pomocą `LocalPlayer.CharacterController.Reset()` lub `ResetOverrideGravity()`.

## Częste błędy

Unikaj pracy bez ustalonego limitu w każdej klatce, na przykład przeszukiwania listy graczy lub tworzenia obiektów tymczasowych. Każde wywołanie z hosta do modułu ma limit czasu wyznaczany przez epokę (50 ms dla maszyn wirtualnych świata w obecnej kompilacji gry). Po jego wyczerpaniu maszyna wirtualna zgłasza pułapkę WASM. Strona [Wydajność](/wasm/performance/) opisuje, jak zmieścić się w limicie.

`OnApplicationQuit` i inne niedozwolone zdarzenia nie są przekazywane do skryptu. Atrybut Unity `[RuntimeInitializeOnLoadMethod]` również nie uruchomi twojego kodu. Użyj `Start` albo atrybutu CCK `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` zeruje się po zmianie sceny. Do pomiaru czasu między sesjami użyj `DateTimeOffset.UtcNow`.

## Przykłady w tym poradniku

| Przykład | Co pokazuje |
|---------|---------------|
| [Gra typu clicker](/wasm/examples/world/clicker/) | Jeden przycisk zwiększa licznik i odblokowuje obiekty po osiągnięciu kolejnych progów. |
| [Gra typu idle](/wasm/examples/world/idle/) | Zasoby przyrastają z upływem czasu, także offline. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Rozgałęziony dialog z tekstem odsłanianym znak po znaku. |
| [Gra turowa](/wasm/examples/world/turn-based/) | Gra na siatce dla dwóch osób, w której jeden gracz sprawdza każdy ruch. |
| [Gra RPG dla jednego gracza](/wasm/examples/world/rpg/) | Statystyki postaci, awans na kolejne poziomy oraz zapis i wczytywanie stanu. |
| [Sieciowe RPG](/wasm/examples/world/networked-rpg/) | Wersja wieloosobowa, w której jeden gracz zarządza stanem drużyny. |

## Zobacz też

[Uprawnienia](/wasm/permissions/) opisują zasady dostępu, a [Uprawnienia świata](/wasm/world-permissions/) wyjaśniają, na jakie operacje gracz może wyrazić zgodę. Zapis danych omawia [Przechowywanie plików](/wasm/file-storage/), a wysyłanie wiadomości między klientami opisuje [Komunikacja sieciowa](/wasm/networking/).
