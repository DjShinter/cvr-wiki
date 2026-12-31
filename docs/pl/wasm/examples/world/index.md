---
title: Przykłady skryptów w światach
description: "Dodatkowe możliwości skryptów WASM w światach względem propów, pozostałe ograniczenia i pełny zestaw przykładów gier."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Skrypty w światach mają najwięcej możliwości. Oprócz funkcji dostępnych w propach mogą korzystać z `FileStorage` (za zgodą gracza), `WorldPermissions`, `WorldSettings` i typów Unity dostępnych tylko w światach, tworzyć obiekty w trakcie działania gry oraz zmieniać dowolny obiekt należący do sceny świata. Większość gier najlepiej tworzyć w świecie, ponieważ wymagają zapisu postępu i stanu wspólnego dla wszystkich graczy.

## Możliwości skryptów w światach [#what-world-scripts-can-do]

Skrypt świata może wykonywać wszystkie operacje dostępne w propach, w tym poruszać lokalnym graczem i dostosowywać parametry jego ruchu przez `LocalPlayer.CharacterController` (między innymi za pomocą `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` i `IgnoreCollision`), odradzać go przez `LocalPlayer.Respawn()` oraz przesuwać i obracać portale za pomocą `Portal.SetPosition` i `SetRotation`. Kolejne możliwości są dostępne tylko w światach.

Do przechowywania danych przypisanych do gracza i świata służy `FileStorage`. Gracz musi przyznać uprawnienie `FileStorageApiAllowed`, a w obecnym buildzie gry do utworzenia nowego pliku potrzebne jest również `FileStorageReadRawFiles`. Za pomocą `WorldPermissions.Request(...)` skrypt prosi gracza o dostęp do danych identyfikacyjnych, miejsce na pliki lub dostęp przez HTTPS, a zdarzenie `OnWorldPermissionsChanged` informuje o dokonanym wyborze. Metody `WorldSettings.SetPropVisibility` i `WorldSettings.SetPlayerVisibility` działają. W dostarczanej z CCK wersji `WorldSettings` metody `SetPropUsability`, `SetPenVisibility` i `SetPenUsability` znajdują się wyłącznie w komentarzu, więc są niedostępne zarówno w Unity, jak i w module skryptu. Skrypt, który je wywołuje, nie skompiluje się. Metoda `World.GetCurrentWorld()` istnieje, ale w obecnym buildzie gry zgłasza wyjątek (w logu gry pojawia się `NotImplementedException`). To samo dotyczy właściwości `Name` i `ContentId`.

Skrypt świata może odczytywać i zmieniać dowolny obiekt ze sceny świata, tworzyć obiekty za pomocą `Instantiate`, `AddComponent`, `new GameObject()` i `new Material(...)` oraz korzystać z `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` i `RenderParams`.

Skrypt świata może też zmieniać sygnały sterowania gracza. W metodzie o nazwie `OnInputReady()` wartości ustawione za pomocą `CVRInput.Set*` zastępują sygnały sterowania gracza w danej klatce. Poza metodą `OnInputReady`, a także w propach i avatarach, zapis tych wartości nie przynosi efektu.

## Ograniczenia skryptów w światach [#what-world-scripts-still-cannot-do]

Skrypt świata nie może zmieniać propów ani avatarów nawet wtedy, gdy znajdują się w świecie, ponieważ należą do zawartości innych osób. Próba zapisu zgłasza wyjątek z informacją, że obiekt docelowy nie należy do zawartości skryptu. Wyjątkiem jest usuwanie propów. Wywołanie `prop.Destroy()` usuwa prop przywołany przez lokalnego gracza, a prop innej osoby ukrywa tylko na danym kliencie, tak jak polecenie Hide w menu. Skrypt świata działa na każdym kliencie, więc wywołanie tej metody na wszystkich klientach usuwa prop u wszystkich graczy ([API CVR](/wasm/api/cvr-bindings/#prop)). Skrypt nie może też poruszać innym graczem. Każdy klient może poruszać tylko swoim lokalnym graczem, więc wyślij wiadomość, aby ruch wykonał klient tego gracza.

Skrypt nie może tworzyć portali ani przywoływać propów. Nie ma też dostępu do systemu plików ani sieci poza `FileStorage` i `Networking`. Wśród uprawnień świata znajduje się HTTPS Requests, ale w obecnym module CCK brakuje API, które pozwalałoby skryptom wysyłać te żądania. Atrybut `[DefaultExecutionOrder]` przechodzi kompilację, ale w obecnym CCK nie ma żadnego wpływu na kolejność wykonywania skryptów ani innych operacji. Gdy kolejność ma znaczenie, wywołaj jeden skrypt z drugiego.

## Sprawdzone rozwiązania [#patterns-that-work]

Poproś o uprawnienia raz, w `Start`, a na decyzje gracza reaguj w `OnWorldPermissionsChanged`. Zdarzenie to jest wywoływane z zapisanymi wyborami w momencie wczytania świata, a potem przy każdym zatwierdzeniu przez gracza nowych ustawień.

W przypadku wspólnego stanu, takiego jak wynik, aktualna tura lub faza gry, powierz zarządzanie nim jednemu graczowi. W obecnym buildzie gry nie można w tym celu użyć `Networking.GetInstanceOwner()`, ponieważ metoda nie zwraca rzeczywistego gracza. Każdy klient wybiera więc z listy `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym, dzięki czemu wszędzie wybór pada na tę samą osobę (funkcję pomocniczą zawiera strona [Komunikacja sieciowa](/wasm/networking#authority-patterns)). Przy każdej odbieranej wiadomości sprawdź, czy nadawcą jest wybrany gracz zarządzający stanem. Przygotowuj wiadomości za pomocą `BufferWriter`, a odczytuj je za pomocą `BufferReader`. Jednobajtowy znacznik i kilka wartości zajmują mniej miejsca niż JSON i mają bardziej przewidywalny format.

Metoda `FileStorage.WriteFile` przepisuje cały plik, więc zapisuj dane przy istotnych zdarzeniach lub w ustalonych odstępach czasu, pomijając zapis w każdej klatce. Podobnie w przypadku HUD aktualizuj tekst tylko po zmianie stanu. Po zakończeniu rozgrywki cofnij zmiany wprowadzone u gracza za pomocą `LocalPlayer.CharacterController.Reset()` lub `ResetOverrideGravity()`.

## Typowe błędy [#common-mistakes]

Unikaj operacji o nieograniczonym koszcie w pojedynczym zdarzeniu, na przykład przeszukiwania długich list graczy lub tworzenia dużych obiektów tymczasowych w każdej klatce. Każde wywołanie skryptu ma budżet czasu, który w świecie wynosi od 10 do 200 ms. Po przekroczeniu limitu gra przerywa wywołanie i zapisuje błąd w logu. Wartości podaje strona [Limity skryptów WASM](/wasm/limits/), a sposoby przestrzegania limitów opisuje strona [Wydajność](/wasm/performance/).

Gra nigdy nie wywołuje `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` ani `OnGUI`. Atrybut Unity `[RuntimeInitializeOnLoadMethod]` oraz atrybut CCK `[WasmRuntimeInitializeOnLoadMethod]` są niedostępne dla skryptów i powodują błąd kompilacji. Kod inicjalizacji umieść więc w `Awake` lub `Start`.

Zegar `Time.time` odlicza sekundy od uruchomienia gry, więc nie nadaje się do pomiaru czasu między sesjami ani do porównywania czasu u różnych klientów. Użyj `DateTimeOffset.UtcNow`, które udostępnia skryptom rzeczywisty czas UTC.

## Testowanie skryptów w światach [#testing-world-scripts]

Funkcja Build & Test w narzędziu do budowania CCK wczytuje świat na lokalnym kliencie. W ten sposób można sprawdzić logikę dla jednego gracza, zapisy i prośbę o uprawnienia. Aby sprawdzić funkcje sieciowe, prześlij świat i dołącz do tej samej instancji z drugiego klienta (inny gracz lub drugie konto). Aby wyzerować zapisane pliki i decyzje dotyczące uprawnień świata, usuń jego folder w `%LOCALAPPDATA%\ChilloutVR\WorldData\` zgodnie z opisem na stronie [05: Notatnik z zapisem do pliku](../05-file-storage-notepad.md). Funkcja Build & Test korzysta z własnego identyfikatora świata, więc jej folder jest inny niż folder przesłanego świata.

## Przykłady w tej sekcji [#examples-in-this-section]

| Przykład | Mechanika |
|---------|---------------|
| [Gra typu clicker](/wasm/examples/world/clicker/) | Gra przyrostowa z jednym przyciskiem i progami odblokowania. |
| [Gra typu idle](/wasm/examples/world/idle/) | Przyrost zasobów z upływem czasu z uwzględnieniem postępu offline. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Rozgałęzione drzewo dialogowe ze stopniowym odsłanianiem tekstu. |
| [Gra turowa](/wasm/examples/world/turn-based/) | Rozgrywka na siatce dla dwóch graczy, w której jeden z nich weryfikuje każdy ruch. |
| [RPG](/wasm/examples/world/rpg/) | Statystyki i awans na kolejne poziomy oraz zapis i wczytywanie stanu w grze jednoosobowej. |
| [Sieciowe RPG](/wasm/examples/world/networked-rpg/) | Wersja wieloosobowa, w której jeden gracz zarządza drużyną. |

## Powiązane tematy [#related]

Model dostępu opisuje strona [Uprawnienia i kontrola dostępu](/wasm/permissions/), a wybory gracza przedstawia strona [Uprawnienia świata](/wasm/world-permissions/). Dane zapisu omawia strona [Przechowywanie plików](/wasm/file-storage/), a wymianę wiadomości między klientami opisuje [Komunikacja sieciowa](/wasm/networking/).
