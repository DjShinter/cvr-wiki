---
title: "Narzędzia do testowania i pomiaru wydajności"
description: "Narzędzia gry do testowania i optymalizacji zawartości: Shader Performance Viewer, tryb awaryjny dla zawartości bez SPI, MockHMD, gizma w grze, logi, lokalna zawartość testowa, podgląd modelu Lookalike, propy offline i przydatne opcje uruchamiania."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR udostępnia kilka narzędzi, które pozwalają sprawdzić zawartość bezpośrednio w grze, poza edytorem Unity. Dokumentacja opisuje dostęp do narzędzi i wyświetlane przez nie informacje, wpisy w logach wyjaśniające, co dzieje się z zawartością, oraz to, co podczas testów widzą inni gracze.

Większość narzędzi do badania renderowania znajduje się w szybkim menu (Quick Menu), na karcie Toolbox w kategorii Developer Tools. Są to Toggle MockHMD, Force Multi-Pass oraz strona Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer pokazuje koszt wykonania shaderów na mapie cieplnej nałożonej bezpośrednio na obraz gry, zarówno w trybie desktopowym, jak i w VR. Otwórz Quick Menu, przejdź do Toolbox, wybierz Developer Tools i otwórz stronę Shader Performance Viewer. Duży przełącznik u góry włącza i wyłącza narzędzie.

Włączenie lub wyłączenie narzędzia powoduje ponowne wczytanie bieżącego świata, a po każdym naciśnięciu przełącznik blokuje się na 5 sekund. Przy pierwszym włączeniu w danej sesji gra przygotowuje wszystkie shadery przed wczytaniem świata, więc pierwsze ponowne wczytanie może potrwać znacznie dłużej. Czas przygotowania shaderów podaje wpis w logu rozpoczynający się od `Shader warmup completed in`.

Narzędzie udostępnia cztery widoki. Tylko jeden może być aktywny w danej chwili, a jego przycisk jest wyszarzony. Domyślnie aktywny jest widok Instructions.

| Widok | Znaczenie wartości każdego piksela | Domyślny zakres mapy cieplnej |
| --- | --- | --- |
| Instruction Visualizer | Suma instrukcji shaderów wykonanych dla danego piksela we wszystkich operacjach rysowania, które go objęły. | 8192 |
| Texture Fetch Visualizer | Liczba operacji próbkowania tekstur wykonanych przez shadery dla danego piksela. | 256 |
| Overdraw Visualizer | Liczba zapisów do piksela. | 128 |
| Surface Instruction Visualizer | Liczba instrukcji wykonanych tylko przy ostatniej operacji rysowania zapisującej dany piksel. Pokazuje koszt shadera na widocznej powierzchni bez sumowania kosztów wszystkich powierzchni za nią. | 2048 |

Suwak Heatmap Range określa wartość odpowiadającą górnej granicy mapy cieplnej. Zakres zmienia się wykładniczo według wzoru `2^(16 × slider)`, od 16 w najniższym położeniu suwaka do 65536 w najwyższym. Nad suwakiem widnieje bieżąca wartość. Wszystkie wartości powyżej zakresu są rysowane w kolorze cyjanowym. Wybór widoku przywraca jego domyślne ustawienie zakresu podane w tabeli.

Przykładowy przebieg pomiaru:

1. Wczytaj avatar lub świat i ustaw się w miejscu, z którego zwykle ogląda się badaną zawartość.
2. Włącz narzędzie i poczekaj na ponowne wczytanie świata.
3. Zacznij od widoku Surface Instruction, aby wskazać materiał o największym koszcie renderowania, po czym przełącz na Instructions i oceń łączny koszt nakładających się efektów przezroczystych.
4. Sprawdź widok Overdraw w przypadku cząstek, płaszczyzn tworzących włosy, warstw futra i nakładających się przezroczystych płaszczyzn, ponieważ często powodują wielokrotny zapis tego samego piksela.
5. Po zakończeniu pomiaru wyłącz narzędzie. Gra ponownie wczyta świat.

## Zawartość bez obsługi Single Pass Instanced [#content-without-single-pass-instanced-support]

Gra korzysta w VR z renderowania stereo w trybie Single Pass Instanced (SPI). Starsza zawartość zbudowana przed wprowadzeniem tego trybu może wyświetlać się w VR nieprawidłowo, na przykład tylko w jednym oku. API nadal może oznaczyć przesłaną zawartość jako pozbawioną obsługi SPI, ale gra nie ostrzega już o takiej zawartości ani nie podmienia jej shaderów. Według informacji o wydaniu 2026.6.0 serwery ChilloutVR wprowadzają teraz poprawki, dzięki którym zawartość renderuje się w SPI (patrz [Filtrowanie zawartości](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Flaga pochodzi z przesłanego pakietu. Gra nie sprawdza poszczególnych shaderów.

| Miejsce | Działanie |
| --- | --- |
| Świat bez SPI w VR | Gra korzysta z awaryjnego ręcznego trybu wieloprzebiegowego. Przełączenie na VR w takim świecie nie wymaga już potwierdzenia. |
| Tryb desktopowy | Gra nie stosuje żadnych poprawek zgodności. |

Przełącznik Force Multi-Pass w Developer Tools wymusza awaryjny ręczny tryb wieloprzebiegowy w każdym świecie, tak jak w świecie bez SPI. Działa wyłącznie w VR, dwukrotnie zwiększa nakład pracy przy renderowaniu, a jego pierwsze włączenie wymaga potwierdzenia. Użyj go do porównania wyglądu zawartości z włączonym i wyłączonym trybem awaryjnym.

## MockHMD [#mockhmd]

MockHMD symuluje w trybie desktopowym renderowanie stereo VR dla lewego i prawego oka. Pozwala sprawdzać poprawność działania shaderów w stereo bez zakładania gogli. Naciśnij Toggle MockHMD w kategorii Developer Tools. Gra poprosi o potwierdzenie, a jeśli działa w VR, poprosi o nie ponownie, ponieważ zmiana spowoduje wyjście z VR. Naciśnij ten sam przycisk jeszcze raz, aby powrócić do zwykłego trybu desktopowego.

W trybie MockHMD gra nadal traktuje gracza jak użytkownika trybu desktopowego i stosuje właściwe dla niego sterowanie oraz menu. Nie stosuje poprawek zgodności z SPI opisanych w poprzedniej sekcji. Narzędzie celowo pokazuje shadery zawartości dokładnie tak, jak renderują się w stereo, dlatego starsza zawartość innych twórców może w tym trybie wyświetlać się nieprawidłowo.

Grę można uruchomić od razu w trybie MockHMD za pomocą opcji uruchamiania `--xrloader=mockhmd`. Typ `CVRCameraRenderingMode` z wartością `MockHMD`, który CCK udostępnia w Unity, nie jest częścią API dostępnego podczas budowania skryptów WASM, więc budowanie skryptu korzystającego z tego typu kończy się błędem (patrz [CVR Camera](/wasm/api/cvr-camera)).

## Gizma w grze [#runtime-gizmos]

Gizma wyświetlane podczas działania gry pokazują kształt i stan różnych komponentów CCK, między innymi obszary wyzwalaczy, kształty wskaźników, obszary chwytania obiektów, zasięgi obiektów interaktywnych, obiekty nadrzędne ruchu, komponenty oddziaływania fizycznego i promienie obrażeń. Domyślnie są wyłączone. Włącz je w Settings, na karcie Experimental w sekcji Runtime Gizmos, gdzie każdy typ gizma ma również osobny przełącznik.

| Ustawienie | Wartość domyślna | Działanie |
| --- | --- | --- |
| Enable Gizmos | wyłączone | Główny przełącznik. Po jego wyłączeniu gra nie rysuje żadnych gizm. |
| Render on Top | wyłączone | Rysuje gizma przed geometrią, dzięki czemu geometria ich nie zasłania. |
| Show Text | włączone | Wyświetla etykiety tekstowe niektórych gizm, na przykład tagi wskaźników i wyzwalaczy. |
| Show Own Gizmos | włączone | Rysuje gizma obiektów lokalnego avatara. Wyłącz tę opcję, gdy wyzwalacze i wskaźniki lokalnego avatara zasłaniają obserwowane elementy. |

Przełączniki poszczególnych typów są domyślnie włączone.

| Ustawienie typu gizma | Zakres |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Wszystkie wskaźniki, również te, które gra dodaje graczom (patrz [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Wyzwalacze należące do avatara ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Wyzwalacze należące do propa ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) oraz liczby określające obrażenia na [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) i [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Skrypty Lua rysujące własne gizma, patrz [DebugAPI](/lua/api/debug-api) |

Gra rysuje gizma wskaźników i wyzwalaczy tylko w promieniu 15 metrów od kamery lokalnego gracza. Gizma wyzwalaczy są dostępne na avatarach i propach, ale nie dla wyzwalaczy należących do świata.

Ustawienie „Show Own Gizmos” działa na podstawie warstwy. Po wyłączeniu gra pomija gizma rysowane na warstwie lokalnego gracza (warstwa 8, na której znajduje się jego avatar).

### Ukrywanie gizma pojedynczego obiektu [#hiding-one-objects-gizmo]

Dodaj `[NoGizmo]` w dowolnym miejscu nazwy obiektu GameObject, aby gra nie rysowała gizm komponentów na tym obiekcie. Gra rozróżnia wielkość liter i sprawdza nazwę tylko raz, przy pierwszym włączeniu komponentu, więc późniejsza zmiana nazwy podczas działania gry niczego nie zmienia. Dotyczy to obiektów interaktywnych, obiektów do chwytania, obiektów nadrzędnych ruchu, komponentów oddziaływania fizycznego, aplikatorów siły, promieni obrażeń, nóg, kół i komponentów skryptów Lua. Gizma wskaźników i wyzwalaczy nie uwzględniają nazwy obiektu, więc `[NoGizmo]` ich nie ukrywa.

## Logi wyjaśniające brak zawartości [#logs-that-explain-missing-content]

Dwa dodatkowe przełączniki na karcie Experimental umożliwiają zapisywanie dodatkowych wpisów w `Player.log` (lokalizację pliku podaje strona [Logi gry](/logs/)). Oba generują wiele wpisów w aktywnej instancji, więc wyłącz je po zakończeniu testów.

| Ustawienie | Zapisywane informacje |
| --- | --- |
| Content Filter, Enable Verbose Logging | Każdy komponent usunięty przez grę z avatara, propa lub świata oraz każde wyłączone wywołanie zdarzenia Unity wraz z przyczyną, a także czas sprawdzania przy każdym wczytaniu zawartości. Wykaz wpisów znajduje się w sekcji [Sprawdzanie usuniętych komponentów](/cck/allowed-components#finding-out-what-was-removed). |
| Synced Objects, Enable Verbose Logging | Wpisy zaczynające się od `[sync]` dotyczące synchronizowanych propów i obiektów świata: ich właścicieli i graczy przejmujących własność, pominiętych aktualizacji (`missed 1 relay(s), asking for a resync`) oraz niezgodności synchronizowanej wartości z parametrem komponentu Animator, którą sygnalizuje wpis zakończony tekstem „so something is writing the parameter without going through the spawnable”. |

Pozostałe wpisy gra zapisuje niezależnie od ustawień. Wyszukaj je, gdy avatar lub jego model Lookalike się nie wyświetla.

| Wpis w logu | Znaczenie |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Filtry lokalnego gracza zablokowały pobranie avatara. Przyczyny mają nazwy takie jak `Visibility`, `Explicit`, `MaxDownloadSize` lub `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Serwer powiadomił o avatarze gracza. Jeśli przetwarzanie na serwerze zakończyło się niepowodzeniem, wpis kończy się tekstem `, failed job <id>`. |
| `Lookalike for avatar <id> could not be read: <reason>` | Nie udało się odczytać pobranego pliku Lookalike (błąd pobierania skutkuje natomiast wpisem `Unable to finish download job for lookalike/<id>`). Jeśli nastąpi to przy pierwszej próbie wczytania, lokalny klient pokazuje postać zastępczą danego gracza. |
| `Lookalike for avatar <id> could not be created: <reason>` | Plik Lookalike został odczytany, ale nie udało się przygotować jednego z poziomów szczegółowości. Obowiązuje ta sama zasada. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (lub `its rig could not be built`) | Operacja Wear Lookalike nie powiodła się. |

Przyczyny wymienia strona [Lookalikes](/avatars/lookalikes#log-lines), a sekcja [Przetwarzanie na serwerze](/cck/content-filtering#server-processing) podaje wpisy dotyczące przesłanej zawartości, której przetwarzanie zakończyło się niepowodzeniem.

## Testowanie lokalnych buildów [#testing-local-builds]

Przycisk Build & Test w CCK buduje zawartość i przekazuje jej pakiet uruchomionej grze przez odnośnik `chilloutvr://test/...`, co pozwala przeprowadzić test bez przesyłania zawartości. Funkcja działa w przypadku avatarów i światów, a HUD pokazuje „Loading local test avatar” lub „Loading local test world”. W bieżącym buildzie gry testowanie propów w ten sposób nie działa. HUD pokazuje „Loading local test prop”, ale prop się nie pojawia i inni gracze niczego nie otrzymują. Prześlij więc propa i przywołaj go w grze (działa to również offline, patrz [Przywoływanie propów offline](#spawning-props-offline)).

Przed wczytaniem lokalnego świata testowego gra rozłącza gracza z bieżącą instancją. Gracz pozostaje sam w lokalnej instancji testowej, a strona szczegółów instancji informuje jedynie o braku dostępnych danych.

### Lokalne avatary testowe u innych graczy [#local-test-avatars-and-other-players]

Jeśli gracz wczyta lokalny avatar testowy w instancji online, gra powiadamia serwer o zmianie avatara w ramach lokalnego testu zamiast wysyłać pakiet. Pozostali gracze nigdy nie pobierają buildu testowego. Ich klienci pokazują w miejscu tego gracza postać zastępczą w kolorach ustawionych przez tego gracza (model Lookalike tylko wtedy, gdy serwer go przekaże), z oznaczeniem stanu Incompatible pod plakietką z nazwą gracza.

Gdy gracz korzysta z lokalnego avatara testowego, gra nie wysyła jego ustawień Advanced Avatar Settings (AAS), dlatego inni gracze nie otrzymują wartości parametrów. Częstotliwość zmian avatara jest ograniczona. Jeśli kolejne próby budowania i testowania następują zbyt szybko, HUD pokazuje komunikaty „Switching avatar too fast” i „Others still see your previous avatar”.

Ponowne wczytanie avatara w trakcie korzystania z lokalnego avatara testowego powoduje odczyt tego samego pliku z dysku zamiast pobrania ostatnio przesłanego avatara. Jeśli plik przestał istnieć (CCK usuwa poprzedni pakiet testowy przy tworzeniu nowego), gra nie wczytuje avatara ponownie i zamieszcza stosowny wpis w logu. Gra rozróżnia lokalne pakiety testowe według nazwy pliku, rozmiaru i czasu ostatniego zapisu, więc pakiet z ponownego budowania o tym samym rozmiarze również wczytuje się jako nowy pakiet.

### Podgląd modelu Lookalike [#previewing-your-lookalike]

Przycisk Wear Lookalike w panelu Lookalike na stronie szczegółów jednego z przesłanych przez gracza avatarów pozwala założyć model Lookalike tego avatara u lokalnego klienta (patrz [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). U innych graczy jest to traktowane jak lokalny test. Widzą postać zastępczą ze stanem Incompatible, a gra nie wysyła żadnych ustawień avatara. Przycisk Reload Avatar kończy podgląd, wczytując poprzednio używany avatar. Zmiana avatara również kończy podgląd.

## Przywoływanie propów offline [#spawning-props-offline]

Przesłane przez gracza propy można przywoływać bez połączenia z instancją, na przykład w lokalnym świecie testowym. Podczas przywoływania propa bez połączenia gra pobiera jego szczegóły z API i tworzy go wyłącznie lokalnie. Niczego nie synchronizuje, a gracz jest traktowany jako osoba, która przywołała propa, więc działają u niego operacje dostępne tylko dla właściciela.

Jeśli serwery ChilloutVR nadal przetwarzają propa, HUD wyświetla komunikat Prop is being processed. Prop pojawi się po zakończeniu przetwarzania, o ile gracz nadal znajduje się w tym samym świecie. Jeśli przetwarzanie zakończyło się niepowodzeniem lub zostało wstrzymane, HUD wyświetla Cannot spawn prop wraz z przyczyną (patrz [Przetwarzanie na serwerze](/cck/content-filtering#server-processing)).

Nadal obowiązują standardowe warunki przywoływania. Świat musi zezwalać na propy, filtr zawartości gracza musi je dopuszczać, świat nie może ich ukrywać przed graczem, a limit liczby propów na gracza obejmuje także propy offline.

Propy offline i propy przywołane w instancji nigdy nie występują razem. Gra niszczy propy przywołane offline natychmiast po połączeniu z instancją, a propy przywołane w instancji w chwili rozłączenia.

## Opcje uruchamiania do testów [#launch-options-for-testing]

Wpisz opcje uruchamiania w oknie Właściwości gry w Steam. Opcje dotyczące obrazu i VR wymienia strona [ChilloutVR na Linuksie](/linux).

| Opcja uruchamiania | Działanie |
| --- | --- |
| `--xrloader=mockhmd` | Uruchamia grę w trybie MockHMD. |
| `--safe-mode` | Wczytuje domyślny avatar i domyślny świat startowy w miejsce avatara i świata wybranych przez gracza oraz wyłącza ustawienie serwera OSC. Użyj tej opcji, gdy avatar lub świat startowy powoduje awarię gry. Aby wczytać domyślny avatar i świat bez tej opcji uruchamiania, przytrzymaj Left Ctrl, Left Shift i S podczas przechodzenia gry do świata po zalogowaniu. |
| `--profile=<name>` | Przechowuje zapisane dane logowania w osobnym pliku dla podanej nazwy profilu, co pozwala zachować zalogowane konto testowe obok konta głównego. Gra usuwa znaki niedozwolone w nazwach plików. |
| `--videoplayer-debug` | Włącza szczegółowe logowanie w module wideo VLC. Przydaje się, gdy odtwarzacz wideo w świecie działa nieprawidłowo. |
