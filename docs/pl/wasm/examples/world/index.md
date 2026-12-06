---
title: Przykłady skryptów w światach
description: "Możliwości skryptów WASM w światach w porównaniu z propami, ich ograniczenia i pełny zestaw przykładów gier."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Skrypty świata mają pełny zestaw powiązań. Oprócz powiązań dostępnych w propach obejmuje on `FileStorage` (za zgodą gracza), `WorldPermissions`, `WorldSettings`, `World` oraz typy Unity dostępne wyłącznie w światach. Sprawdzanie zakresu dostępu zezwala na zapis do obiektu sceny, jeśli należy on do wczytanej sceny świata. Świat jest odpowiednim miejscem dla większości gier, ponieważ wymagają one trwałego zapisu danych i wspólnego stanu, którym zarządza jeden gracz.

## Możliwości skryptów w światach [#what-world-scripts-can-do]

Skrypt świata może wykonać wszystkie operacje dostępne skryptom propów, a ponadto przesuwać lokalnego gracza i dostosowywać parametry jego ruchu za pomocą `LocalPlayer.CharacterController`. Służą do tego między innymi metody `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` i `IgnoreCollision`. Skrypt może również odrodzić gracza przez wywołanie `LocalPlayer.Respawn()`.

Do zapisywania danych przypisanych do świata służy `FileStorage`, które wymaga uprawnienia `FileStorageApiAllowed`, a w obecnym buildzie gry do tworzenia plików także `FileStorageReadRawFiles`. Za pomocą `WorldPermissions.Request(...)` skrypt może poprosić gracza o dostęp do danych identyfikacyjnych, dostęp przez HTTP lub miejsce na pliki. Działają metody `WorldSettings.SetPropVisibility` i `WorldSettings.SetPlayerVisibility`. Pozostałe metody `WorldSettings` zadeklarowane w CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) nie mają jeszcze powiązań z hostem, więc niczego nie zmieniają. Skrypt świata może też odczytać nazwę i identyfikator świata przez `World.GetCurrentWorld().Name` i `ContentId`.

Skrypt może odczytywać i zmieniać transformacje obiektów należących do sceny świata (zakres `Self`), zmieniać położenie i obrót portali metodami `Portal.SetPosition` oraz `SetRotation`, a także korzystać z typów `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` i `RenderParams`.

Skrypt może ustawiać sygnały sterowania za pomocą `CVRInput.Set*` w metodzie `OnInputReady()`. Maszyny wirtualne świata przekazują te wartości grze tuż po obsłużeniu zdarzenia. Jeśli skrypt nie ma tej metody, żadna wartość nie trafia do gry.

## Ograniczenia skryptów w światach [#what-world-scripts-still-cannot-do]

Sprawdzanie zakresu dostępu blokuje zmiany hierarchii avatara innego gracza, ponieważ avatar należy do zawartości zewnętrznej. Każdy klient może też przesuwać tylko lokalnego gracza, więc aby przesunąć innego gracza, wyślij wiadomość do jego klienta i wykonaj ruch po stronie odbiorcy.

Skrypt świata nie może tworzyć portali ani przywoływać propów. Nie ma też bezpośredniego dostępu do systemu plików ani sieci poza `FileStorage`, `Networking` i dostępem przyznanym przez uprawnienie HTTP. Atrybut `[DefaultExecutionOrder]` ustala kolejność wykonania wyłącznie między komponentami skryptu w tej samej maszynie wirtualnej, więc nie pozwala zmienić kolejności względem systemów Unity ani CVR.

## Sprawdzone rozwiązania [#patterns-that-work]

Poproś o uprawnienia tylko raz, w `Start`, a w `OnWorldPermissionsChanged` sprawdź je ponownie.

Powierz jednemu graczowi zarządzanie wspólnym stanem, na przykład wynikiem, bieżącą turą lub fazą gry. W obecnym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza, dlatego na każdym kliencie wybierz z listy `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym. Na każdym kliencie wybór padnie wtedy na tę samą osobę. Gotową funkcję zawiera strona [Komunikacja sieciowa](/wasm/networking#authority-patterns). Przy odbiorze każdej wiadomości sprawdź, czy wysłał ją gracz, któremu powierzono stan, niezależnie od tego, czy wybrano go w ten sposób, czy wskazano go z góry. Zapisuj wiadomości za pomocą `BufferWriter` i odczytuj je za pomocą `BufferReader`. Jednobajtowy znacznik i kilka wartości typów prostych zajmują mniej miejsca niż JSON i zapewniają jednoznaczną reprezentację danych.

Ponieważ `FileStorage.WriteFile` przepisuje cały plik, zapisuj dane przy istotnych zdarzeniach lub po upływie ustalonego czasu od ostatniej zmiany, bez zapisu w każdej klatce. Podobnie aktualizuj tekst TMP w HUD tylko wtedy, gdy zmieni się stan. Po zakończeniu rozgrywki cofnij zmiany wprowadzone przez skrypt u gracza za pomocą `LocalPlayer.CharacterController.Reset()` lub `ResetOverrideGravity()`.

## Typowe błędy [#common-mistakes]

Unikaj wykonywania w każdej klatce operacji o nieograniczonym koszcie, takich jak przeszukiwanie list graczy czy tworzenie obiektów tymczasowych. Każde wywołanie z hosta do modułu WASM ma budżet czasu wyznaczony przez epokę, który w obecnym buildzie gry wynosi 50 ms dla maszyn wirtualnych świata. Po jego wyczerpaniu maszyna wirtualna zgłasza pułapkę WASM. Sposoby ograniczenia kosztu wywołań opisuje strona [Wydajność](/wasm/performance/).

Gra nigdy nie przekazuje do skryptu zdarzenia `OnApplicationQuit` ani innych niedozwolonych zdarzeń. Kod oznaczony atrybutem Unity `[RuntimeInitializeOnLoadMethod]` również się nie uruchomi. Do inicjalizacji użyj `Start` lub atrybutu CCK `[WasmRuntimeInitializeOnLoadMethod]`.

Ponieważ `Time.time` zeruje się przy wczytaniu sceny, nie nadaje się do pomiaru rzeczywistego czasu. Do pomiaru czasu między sesjami użyj `DateTimeOffset.UtcNow`.

## Przykłady w dokumentacji [#included-in-this-book]

| Przykład | Mechanika |
|---------|---------------|
| [Gra typu clicker](/wasm/examples/world/clicker/) | Gra przyrostowa z jednym przyciskiem i progami odblokowania obiektów. |
| [Gra typu idle](/wasm/examples/world/idle/) | Przyrost zasobów z upływem czasu, także podczas nieobecności gracza. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Rozgałęzione drzewo dialogowe ze stopniowym odsłanianiem tekstu. |
| [Gra turowa](/wasm/examples/world/turn-based/) | Rozgrywka na siatce dla dwóch graczy, z których jeden weryfikuje każdy ruch. |
| [Gra RPG dla jednego gracza](/wasm/examples/world/rpg/) | Statystyki i awans postaci na kolejne poziomy oraz zapis i wczytywanie stanu. |
| [Sieciowe RPG](/wasm/examples/world/networked-rpg/) | Wersja dla wielu graczy, w której jeden gracz zarządza stanem drużyny. |

## Powiązane tematy [#related]

Model dostępu opisuje strona [Uprawnienia i kontrola dostępu](/wasm/permissions/), a operacje wymagające zgody gracza przedstawia strona [Uprawnienia świata](/wasm/world-permissions/). Zapis danych omawia [Przechowywanie plików](/wasm/file-storage/), a wymianę wiadomości między klientami opisuje [Komunikacja sieciowa](/wasm/networking/).
