---
title: Limity skryptów WASM
description: Limity czasu obliczeń, pamięci, miejsca na pliki i przepustowości skryptów WASM w CVR, ograniczenia wywołań Unity i wyłączone funkcje WASM.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Maszyna wirtualna przydziela każdemu wywołaniu skryptu budżet czasu obliczeń w milisekundach. W świecie przydział wynosi od 10 do 200 ms z puli 10 s, a w propie lub avatarze od 2 do 50 ms z puli 0,5 s. Po przekroczeniu budżetu pułapka WASM przerywa wykonanie skryptu. Klasy zabezpieczające ograniczają również bardziej ryzykowne wywołania Unity. Domyślnie na każdy świat przypada 4 MB miejsca na pliki, a limit wysyłania danych przez sieć wynosi 8 KB/s na maszynę wirtualną.

## Budżet czasu obliczeń [#compute-budget]

Za odmierzanie czasu odpowiada `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). W tabeli podano nazwy zmiennych lokalnych z wersji tej klasy w CCK.

Każda `WasmVM` utrzymuje pulę czasu obliczeń w milisekundach. Przed wywołaniem uzupełnia ją proporcjonalnie do rzeczywistego czasu, który upłynął od poprzedniego wywołania, najwyżej do jej pojemności. Budżet wywołania odpowiada stanowi puli po ograniczeniu go do ustalonego przedziału. Po powrocie z wywołania maszyna odejmuje od puli czas, jaki faktycznie zajęło wykonanie.

| Ustawienie | Maszyna wirtualna świata | Maszyna wirtualna propa lub avatara |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms na sekundę | 50 ms na sekundę |
| `minEpochTime` (minimum na wywołanie) | 10 ms | 2 ms |
| `maxEpochTime` (maksimum na wywołanie) | 200 ms | 50 ms |

W praktyce na sekundę czasu rzeczywistego skrypt świata może wykorzystać średnio 200 ms czasu obliczeń (20%), a skrypt propa lub avatara 50 ms (5%). Większe zużycie wyczerpuje pulę, więc kolejne wywołania otrzymują minimalny przydział. Po pierwszej klatce przydział na jedno wywołanie zawsze mieści się między minimum a maksimum, nawet gdy w puli zabraknie czasu.

Do końca pierwszej obsługi zdarzenia `PostFixedUpdate` budżet obejmuje całą dostępną pulę, bez dolnego i górnego ograniczenia na wywołanie. Nowa maszyna wirtualna zaczyna z pełną pulą, więc na inicjalizację (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) i obsługę zdarzeń pierwszej klatki przypada do 10 s w świecie lub do 0,5 s w propie albo avatarze. Do budżetu wlicza się cały rzeczywisty czas od wejścia do kodu modułu WASM do powrotu z niego, w tym czas spędzony w kodzie powiązań hosta.

Wątek `WasmEpochTimer` w `WasmManager` odmierza przydzielony czas i po jego upływie wywołuje `Engine.IncrementEpoch()`. Dla obiektu Store w Wasmtime limit wynosi jedną epokę, więc przy następnym sprawdzeniu epoki pułapka WASM przerywa wykonanie kodu modułu.

### Skutki pułapki WASM [#what-a-trap-does]

Skutek pułapki zależy od etapu wykonania. Podczas inicjalizacji (`CreateInstance` lub `DeserializeInstance`) maszyna wirtualna przechwytuje wyjątek `TrapException`, odnotowuje go w logu i ustawia `IsCrashed = true`, po czym przestaje otrzymywać zdarzenia.

Podczas obsługi zdarzeń (`Update` oraz zdarzenia fizyki, gry i skryptów) `WasmVM` w bieżącym buildzie gry nie przechwytuje wyjątku. Wyjątek trafia do logu Unity, a maszyna nadal otrzymuje zdarzenia. Skrypt, który przekracza budżet w każdej klatce, w każdej z nich napotka więc pułapkę WASM.

Aby celowo zatrzymać maszynę wirtualną, wywołaj `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`), która oznaczy ją jako zatrzymaną z powodu błędu.

### Częstotliwość wywołań FixedUpdate [#variable-fixedupdate-rate]

CVR dostosowuje `Time.fixedDeltaTime` do częstotliwości odświeżania ekranu użytkownika, więc klienci mogą mieć różne wartości tego parametru. Odczytaj `Time.fixedDeltaTime`, ponieważ domyślna wartość Unity wynosząca `0.02` może tu nie obowiązywać.

## Konfiguracja funkcji WASM [#wasm-feature-flags]

Konfigurację funkcji ustala `WasmManager.Awake()`.

| Funkcja | Ustawienie |
| --- | --- |
| Przerywanie wykonania na podstawie epok | Włączone |
| Typy referencyjne | Włączone |
| Zwracanie wielu wartości | Włączone |
| Operacje blokowe na pamięci | Włączone |
| Informacje na potrzeby debugowania | Włączone |
| SIMD | Włączone |
| Wyjątki WASM | Włączone (`WithWasmExceptions(true)` w konfiguracji `CVR.Wasmtime`) |
| Wątki | Wyłączone |

## Limity pamięci [#memory]

Gra nie ustawia limitu pamięci ani ogranicznika zasobów obiektu Store, więc obowiązują domyślne ustawienia Wasmtime. Gdy `memory.grow` niekontrolowanie zwiększa zużycie pamięci, wzrost ograniczają wyłącznie limity samego Wasmtime i procesu hosta.

## Zabezpieczenia [#guards]

Wygenerowane powiązania przekazują wywołania części składowych Unity przez klasy zabezpieczające z przestrzeni nazw `WasmScripting`, a CCK dostarcza kopie tych klas. Jeśli wywołanie naruszy któreś z ograniczeń, klasa zabezpieczająca zgłasza `InvalidOperationException`, który skrypt otrzymuje jako zwykły wyjątek.

| Zabezpieczenie | Ograniczenia i działanie |
| --- | --- |
| `WasmTextureGuards` | Ogranicza każdy wymiar do 16384, a rozmiar pojedynczej tekstury lub tekstury renderowania do 1 GiB. Blokuje tworzenie tekstur bez inicjalizacji (`createUninitialized: true`) i rejestruje tekstury zwrócone przez `RenderTexture.GetTemporary`, żeby zwolnić je przy wyładowaniu świata. |
| `WasmShaderGuards` | `Shader.SetGlobal*` przyjmuje wyłącznie identyfikatory zwrócone przez `Shader.PropertyToID` dla właściwości o nazwach zaczynających się od `_CCK`, `_AudioTexture` lub `_Udon`. Przy wyładowaniu świata gra resetuje zapisane w ten sposób wartości globalne. |
| `WasmGlobalStateGuards` | Ogranicza długość wektorów `Physics.gravity` i `Physics2D.gravity` do 1000, zasięg cieni do zakresu od 0 do 10000, a granice kaskad cieni do zakresu od 0 do 1. Dopuszcza wyłącznie wartości skończone. Rejestruje też utworzone przez skrypty dane NavMesh, połączenia i ustawienia agentów. |
| `WasmEngineGuards` | `Light.cullingMask` zawsze wyklucza warstwy od 13 do 15 (maska `57344`). `AudioClip.Create` dopuszcza od 1 do 8 kanałów przy częstotliwości próbkowania od 1000 do 192000 Hz, przy czym iloczyn liczby próbek i liczby kanałów może wynosić najwyżej 48 000 000. `AddComponent<AudioSource>` przypisuje źródło dźwięku do grupy SFX miksera świata. `Destroy` wykreśla obiekt z listy obiektów usuwanych przy zwalnianiu zasobów zawartości. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` i podobne metody zwracają wartości domyślne, dopóki flaga `WasmInputGate.BlockInput` jest ustawiona. |

Gdy świat jest wyładowywany, `WorldManager` wywołuje `WasmGlobalStateGuards.RestoreAll()`. Metoda przywraca wartość `Time.timeScale` równą 1, grawitację `(0, -9.81, 0)`, maski kolizji warstw 2D i ustawienia cieni. Usuwa również wszystkie dane NavMesh, połączenia i ustawienia agentów utworzone przez skrypt.

Już sam podział API sprawia, że większość zabezpieczonych składowych udostępnia wyłącznie linker świata. Ich wykaz znajduje się na stronie [Architektura WASM](architecture.md#what-only-the-world-linker-has).

## Przechowywanie plików [#file-storage]

Strona [Przechowywanie plików](file-storage.md) opisuje pełne API. Poniżej zebrano limity i wymagane uprawnienia.

| Ograniczenie | Wartość lub warunek |
| --- | --- |
| Domyślny limit miejsca | `4194304` bajty (4 MB) na świat (`WorldPermissions.FileStorageStorageLimit`). Limit można zmienić na stronie uprawnień świata. |
| Dostęp do API | API udostępnia wyłącznie linker świata i tylko po przyznaniu światu uprawnienia `FileStorageApiAllowed`. W bieżącym buildzie gry do utworzenia pliku potrzeba także `FileStorageReadRawFiles`. |
| Długość nazw i liczba plików | `MaxFileNameCharacterLimit` ogranicza nazwę do 100 znaków, a `MaxFileLimit` liczbę plików do 1000 (`FileStorageManager`). Przed sprawdzeniem długości nazwy gra usuwa znaki zwracane przez `Path.GetInvalidFileNameChars()`. |

## Komunikacja sieciowa [#networking]

Poniższe stałe definiuje `WasmNetworkManager`. Strona [Komunikacja sieciowa](networking.md) wyjaśnia, jak gra stosuje te wartości przy kolejkowaniu i grupowaniu wiadomości.

| Stała | Wartość | Zastosowanie |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Stała szybkość wysyłania dostępna jednej maszynie wirtualnej. W tym tempie maleje licznik wysłanych bajtów. |
| `MaxBytesSendSpike` | 32768 | Partia wiadomości czeka, aż jej wysłanie będzie możliwe bez przekroczenia tej wartości na liczniku. |
| `MaxBytesQueued` | 262144 | Gra odrzuca wiadomości, które zwiększyłyby rozmiar kolejki maszyny wirtualnej ponad tę wartość. |
| `MaxBatchBytes` | 8128 | Maksymalny rozmiar partii wiadomości. Ponieważ w partii musi się zmieścić cała wiadomość wraz z 15 bajtami nagłówków, gra odrzuca wiadomości zawierające więcej niż 8113 bajtów danych. |

## Koszt pierwszego budowania i wczytywania [#startup-cost]

Przy pierwszym budowaniu na danym komputerze CCK pobiera .NET SDK, WASI SDK i własny moduł WASM do katalogu narzędzi budowania CVR, a przy kolejnych korzysta z pobranych plików. Podobnie działa klient gry. Przy pierwszym wczytaniu kompiluje moduł i zapisuje jego zserializowaną kopię w pamięci podręcznej, więc przy kolejnych wczytaniach wystarcza znacznie szybsza deserializacja tej kopii.

## Operacje niewskazane w skryptach [#things-to-avoid]

| Operacja | Skutek lub zalecenie |
| --- | --- |
| Długie pętle w obsłudze pojedynczego zdarzenia | W propach i avatarach budżet wywołania nie przekracza 50 ms, a po wyczerpaniu puli wynosi 2 ms. |
| Przydzielanie pamięci na duże tablice w każdej klatce | Pamięć modułu WASM się powiększa i nigdy nie maleje. |
| Wiele wywołań hosta z jednego komponentu skryptu w każdej klatce | Każde wywołanie przekazuje sterowanie do kodu hosta, więc zachowuj wartości w pamięci podręcznej i grupuj operacje. |
| Odpytywanie każdego gracza w każdej klatce | Prowadź listę graczy i aktualizuj ją na podstawie zdarzeń `OnPlayerJoined` i `OnPlayerLeft`. |

## Kod źródłowy [#source]

| Typ | Zakres |
| --- | --- |
| `WasmVM` | Zarządzanie pulą czasu obliczeń i obsługa pułapek WASM. |
| `WasmManager` | Konfiguracja funkcji WASM i wątek przerywający wykonanie na podstawie epok. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Zabezpieczenia wywołań Unity. |
| `WasmNetworkManager` | Stałe wykorzystywane przy wysyłaniu wiadomości. |
| `FileStorageManager` | Ograniczenia liczby plików i długości ich nazw. |

## Powiązane strony [#related]

[Architektura WASM](architecture.md) opisuje, gdzie w środowisku uruchomieniowym działają licznik czasu i linkery, a [Cykl życia skryptu](runtime-lifecycle.md) wskazuje wywołania korzystające z puli czasu obliczeń. Strona [Wydajność](performance.md) opisuje sposoby pracy w ramach przydzielonego budżetu.
