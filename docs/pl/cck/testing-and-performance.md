---
title: "Narzędzia do testowania i pomiaru wydajności"
description: "Narzędzia gry do testowania i optymalizacji zawartości: Shader Performance Viewer, ostrzeżenia o braku SPI, MockHMD, gizma, lokalne testy, propy offline i opcje uruchamiania."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR udostępnia narzędzia do sprawdzania zawartości bezpośrednio w grze, niezależnie od testów w edytorze Unity. Warto ich użyć do oceny renderowania i interakcji oraz sprawdzenia, co podczas testu widzą inni gracze.

Większość narzędzi renderowania znajduje się w Quick Menu, na karcie Toolbox, w kategorii Developer Tools. Są tam Toggle MockHMD, Force Multi-Pass i strona Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer nakłada na widok mapę cieplną obciążenia shaderów, zarówno w trybie Desktop, jak i w VR. Otwórz Quick Menu, przejdź do Toolbox, wybierz Developer Tools i otwórz stronę Shader Performance Viewer. Narzędzie włącza i wyłącza duży przełącznik u góry.

Włączenie lub wyłączenie narzędzia przeładowuje bieżący świat, a po każdym użyciu przełącznik pozostaje zablokowany przez 5 sekund. Przy pierwszym włączeniu w sesji gra przygotowuje wszystkie shadery przed wczytaniem świata, więc pierwsze przeładowanie może potrwać wyraźnie dłużej. Czas przygotowania podaje wiersz w dzienniku zaczynający się od `Shader warmup completed in`.

Narzędzie ma cztery widoki, z których tylko jeden jest aktywny w danym momencie. Przycisk aktywnego widoku jest wyszarzony. Domyślnie działa Instructions.

| Widok | Wartość pokazywana w każdym pikselu | Domyślny zakres mapy cieplnej |
| --- | --- | --- |
| Instruction Visualizer | Łączna liczba instrukcji shaderów wykonanych dla piksela, zsumowana ze wszystkich operacji rysowania obejmujących ten piksel. | 8192 |
| Texture Fetch Visualizer | Liczba próbek tekstur pobranych przez shadery dla piksela. | 256 |
| Overdraw Visualizer | Liczba zapisów do piksela. | 128 |
| Surface Instruction Visualizer | Liczba instrukcji ostatniej operacji zapisującej piksel. Pokazuje koszt shadera widocznej powierzchni bez sumowania kosztu tego, co znajduje się za nią. | 2048 |

Suwak Heatmap Range ustala wartość odpowiadającą górnej granicy mapy cieplnej. Zakres zmienia się wykładniczo według `2^(16 × slider)`, od 16 przy najniższym ustawieniu do 65536 przy najwyższym. Bieżącą wartość pokazuje tekst nad suwakiem. Wartości powyżej zakresu mają kolor cyjanowy. Wybór widoku przywraca domyślne ustawienie suwaka podane w tabeli.

Do oceny kosztu renderowania użyj widoków w następującej kolejności.

1. Wczytaj avatar lub świat i ustaw się w miejscu, z którego zwykle ogląda się badaną zawartość.
2. Włącz narzędzie i poczekaj na ponowne wczytanie świata.
3. Zacznij od widoku Surface Instruction, aby znaleźć najkosztowniejszy materiał, a następnie przełącz na Instructions, aby sprawdzić łączny koszt nakładających się efektów przezroczystych.
4. Sprawdź widok Overdraw dla cząsteczek, płaszczyzn włosów, warstw futra i nałożonych płaszczyzn przezroczystych. To częste przyczyny wielokrotnego zapisu pikseli.
5. Wyłącz narzędzie po zakończeniu pomiarów. Gra ponownie wczyta świat.

## Zawartość bez obsługi Single Pass Instanced [#content-without-single-pass-instanced-support]

Gra renderuje VR w trybie stereo Single Pass Instanced (SPI). Starsza zawartość zbudowana przed przejściem na ten tryb może wyświetlać się w VR nieprawidłowo, na przykład tylko w jednym oku. API zapisuje wersję zgodności dla każdej publikacji (`NotSpi`, `ShouldBeSpi` lub `Unity2022` w `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Gra ostrzega o zawartości z flagą `NotSpi` i stosuje odpowiednie obejście. Ostrzeżenie wynika z metadanych publikacji, bez sprawdzania poszczególnych shaderów.

| Miejsce | Działanie |
| --- | --- |
| Strony szczegółów avatara i propa | Strona otrzymuje flagę `NotSpi`, więc menu może ostrzec gracza przed zmianą avatara lub przywołaniem propa. |
| Szczegóły świata | Dane świata zawierają tę samą flagę. |
| Przejście do VR w świecie `NotSpi` | Okno „NonSpi World Detected” ostrzega, że gra użyje wolniejszego renderowania wieloprzebiegowego i nie podmieni shaderów avatarów i propów w tym świecie. |
| Świat `NotSpi` w VR | Gra korzysta z awaryjnego trybu ręcznego renderowania wieloprzebiegowego. |
| Avatary i propy `NotSpi` w świecie SPI w VR | Gra podmienia ich shadery na możliwie zbliżone odpowiedniki. Dziennik oznacza to wpisem filtra zasobów `AF0010`, opisanym na stronie [Dzienniki gry](/logs/). |
| Desktop | Gra nie stosuje poprawek zgodności. |

Materiały podmieniane w animacji przechodzą przez ten sam filtr shaderów co materiały przypisane obiektowi na początku, więc gra podmienia także ich shadery.

Force Multi-Pass w Developer Tools wymusza ręczne renderowanie wieloprzebiegowe w każdym świecie, tak jak w świecie `NotSpi`. Działa tylko w VR, podwaja pracę renderowania i wymaga potwierdzenia przy pierwszym włączeniu. Użyj tej opcji, aby porównać wygląd zawartości z trybem awaryjnym i bez niego.

## MockHMD [#mockhmd]

MockHMD symuluje renderowanie stereo VR w trybie Desktop, osobno dla lewego i prawego oka. Pozwala sprawdzić zgodność shaderów ze stereo bez zakładania gogli. Kliknij Toggle MockHMD w Developer Tools. Gra poprosi o potwierdzenie, a w VR poprosi ponownie, ponieważ zmiana kończy sesję VR. Kliknij ten sam przełącznik jeszcze raz, aby wrócić do zwykłego trybu Desktop.

Przy aktywnym MockHMD gra nadal stosuje sterowanie i menu z trybu Desktop. Poprawki zgodności stereo z poprzedniej sekcji nie działają, dzięki czemu narzędzie pokazuje rzeczywisty wygląd shaderów w stereo. Z tego samego powodu starsza zawartość innych twórców może wyświetlać się nieprawidłowo.

Gra może uruchomić się bezpośrednio w trybie MockHMD za pomocą opcji `--xrloader=mockhmd`. Skrypty WASM rozpoznają takie renderowanie kamery przez `CVRCameraRenderingMode.MockHMD`. Szczegóły opisuje strona [CVR Camera](/wasm/api/cvr-camera).

## Gizma w grze [#runtime-gizmos]

Gizma rysują w uruchomionej grze kształt i stan wybranych komponentów CCK, w tym stref wyzwalaczy, wskaźników, obszarów chwytania, zasięgów obiektów interaktywnych, obiektów nadrzędnych ruchu, oddziaływań fizycznych i promieni obrażeń. Domyślnie są wyłączone. Włącz je w ustawieniach Experimental, gdzie każdy typ ma także osobny przełącznik.

| Ustawienie | Wartość domyślna | Działanie |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | wyłączone | Główny przełącznik. Po wyłączeniu gra nie rysuje żadnych gizm. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | wyłączone | Gra rysuje gizma nad geometrią, która w przeciwnym razie by je zasłaniała. |
| Show text (`ExperimentalGizmosShowText`) | włączone | Gra pokazuje etykiety tekstowe dodawane przez niektóre gizma. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | włączone | Gra rysuje gizma obiektów lokalnego avatara. Wyłącz tę opcję, jeśli jego wyzwalacze i wskaźniki utrudniają obserwację innych elementów. |

Wszystkie przełączniki poszczególnych typów są domyślnie włączone.

| Ustawienie typu gizma | Zakres |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Wskaźniki (wszystkie nadajniki kontaktu, zobacz [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Wyzwalacze avatara ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Wyzwalacze propa ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) i wartości obrażeń na [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) i [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Skrypty Lua rysujące własne gizma. Zobacz [DebugAPI](/lua/api/debug-api). |

System kontaktów rysuje gizma wskaźników i wyzwalaczy tylko dla kontaktów do 15 metrów od kamery lokalnego gracza. Gizma wyzwalaczy są widoczne na avatarach i propach.

Show Own Gizmos działa według warstwy. Po wyłączeniu gra pomija gizma na warstwie 8, na której znajduje się lokalny avatar.

### Ukrywanie gizma jednego obiektu [#hiding-one-objects-gizmo]

Umieść `[NoGizmo]` w dowolnym miejscu nazwy obiektu GameObject, aby ukryć w grze gizma jego komponentów. Gra sprawdza nazwę raz przy pierwszym włączeniu komponentu i uwzględnia wielkość liter, więc późniejsza zmiana nazwy w grze nie wpływa na wynik. Reguła dotyczy komponentów samodzielnie rejestrujących gizma, takich jak obiekty interaktywne, obiekty do chwytania, obiekty nadrzędne ruchu, komponenty oddziaływania fizycznego, aplikatory siły, promienie obrażeń, nogi, koła i zachowania Lua. Gizma wskaźników i wyzwalaczy rysuje system kontaktów, który nie sprawdza nazwy obiektu.

## Testowanie lokalnych buildów [#testing-local-builds]

Przycisk Build & Test w CCK buduje zawartość i przekazuje pakiet uruchomionej grze przez odnośnik `chilloutvr://test/...`. Pozwala testować avatary, światy i propy bez publikacji. HUD pokazuje odpowiednio „Loading local test avatar”, „Loading local test prop” lub „Loading local test world”.

Przed wczytaniem lokalnego świata testowego gra rozłącza gracza z bieżącą instancją. W lokalnej instancji testowej nie ma innych graczy, a strona szczegółów wyświetla jedynie informację o braku danych.

### Lokalne avatary testowe u innych graczy [#local-test-avatars-and-other-players]

Gdy gracz wczyta lokalny avatar testowy w instancji online, gra zgłasza serwerowi zmianę w trybie lokalnego testu i nie wysyła pakietu. Inni gracze nie pobierają buildu testowego. Ich klienci pokazują avatar zastępczy używany dla zawartości, której gra nie może wczytać, z napisem „Content Incompatible”.

Gdy gracz korzysta z lokalnego avatara testowego, gra nie wysyła jego Advanced Avatar Settings, więc pozostali gracze nie otrzymują wartości parametrów. Zmiany avatarów mają ograniczoną częstotliwość. Jeśli budowanie i testowanie następują zbyt szybko po sobie, HUD pokazuje „Switching avatar too fast” i „Others still see your previous avatar”.

Ponowne wczytanie aktywnego lokalnego avatara testowego korzysta z tego samego pliku na dysku. Gra nie pobiera ostatniego opublikowanego avatara. Jeśli pliku już nie ma, ponieważ CCK usunął poprzedni pakiet testowy przy tworzeniu nowego, gra nie wczytuje niczego i zapisuje to w dzienniku.

## Przywoływanie propów offline [#spawning-props-offline]

Opublikowane propy można przywoływać bez połączenia z instancją, na przykład w lokalnym świecie testowym. Gra pobiera szczegóły propa z API i tworzy go tylko lokalnie. Nie synchronizuje go, a logika zastrzeżona dla właściciela działa u gracza, który przywołał propa.

Nadal obowiązują zwykłe kontrole. Świat musi dopuszczać propy i nie może ich ukrywać dla danego gracza, a filtr zawartości tego gracza musi je dopuszczać. Limit propów na gracza obejmuje również propy offline.

Gra usuwa propy offline w chwili połączenia z instancją, a propy przywołane w instancji w chwili rozłączenia.

## Opcje uruchamiania do testów [#launch-options-for-testing]

Dodaj opcje uruchamiania w oknie Properties gry w Steam. Opcje wideo i VR wymienia strona [ChilloutVR w systemie Linux](/linux).

| Opcja uruchamiania | Działanie |
| --- | --- |
| `--xrloader=mockhmd` | Uruchamia grę w trybie MockHMD. |
| `--safe-mode` | Wczytuje domyślny avatar i domyślny świat startowy oraz wyłącza ustawienie serwera OSC. Użyj, jeśli własny avatar lub świat startowy powoduje awarię gry. Aby wczytać domyślny avatar i świat bez opcji uruchamiania, przytrzymaj Left Ctrl, Left Shift i S, gdy gra po zalogowaniu przechodzi do świata. |
| `--profile=<name>` | Przechowuje dane logowania w osobnym pliku danego profilu, co umożliwia zachowanie sesji konta testowego obok konta głównego. Gra usuwa znaki niedozwolone w nazwach plików. |
| `--videoplayer-debug` | Włącza szczegółowe logowanie zaplecza wideo VLC. Przydaje się, gdy odtwarzacz w świecie działa nieprawidłowo. |
