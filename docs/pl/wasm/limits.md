---
title: Limity
description: Ile czasu, pamięci, miejsca na dysku i przepustowości dostaje skrypt WASM w CVR, które wywołania Unity podlegają ograniczeniom i które funkcje WASM są wyłączone.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Każde wywołanie skryptu ma budżet czasu wykonywania w milisekundach, przydzielany z puli jego maszyny wirtualnej. Świat dostaje od 10 do 200 ms na wywołanie z puli 10 s, a rekwizyt lub awatar od 2 do 50 ms z puli 0,5 s. Przekroczenie budżetu wywołuje pułapkę WASM i przerywa wykonanie. Klasy zabezpieczeń ograniczają też bardziej ryzykowne wywołania Unity. Domyślny limit miejsca na pliki to 4 MB na świat, a limit przesyłania danych przez sieć to 8 KB/s na maszynę wirtualną.

## Budżet czasu wykonywania

Źródłem jest `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). Wersja tej klasy z CCK używa poniższych nazw zmiennych lokalnych.

Każda `WasmVM` ma pulę czasu obliczeń mierzoną w milisekundach. Przed wywołaniem pula uzupełnia się proporcjonalnie do rzeczywistego czasu od ostatniego wywołania, do maksymalnej pojemności. Budżet wywołania wynika z aktualnego stanu puli i mieści się między ustalonym minimum a maksimum. Gdy wywołanie się zakończy, z puli odejmowany jest rzeczywisty czas jego trwania.

| Ustawienie | Maszyna wirtualna świata | Maszyna wirtualna rekwizytu lub awatara |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms na sekundę | 50 ms na sekundę |
| `minEpochTime` (minimum na wywołanie) | 10 ms | 2 ms |
| `maxEpochTime` (maksimum na wywołanie) | 200 ms | 50 ms |

W praktyce skrypt świata może zużywać średnio 200 ms czasu wykonywania na sekundę czasu rzeczywistego (20%), a skrypt rekwizytu lub awatara 50 ms na sekundę (5%). Jeśli przekraczasz tę średnią, pula się wyczerpie i kolejne wywołania dostaną tylko minimum. Po pierwszej klatce budżet pojedynczego wywołania zawsze mieści się między minimum a maksimum, nawet gdy pula jest pusta.

Pierwsza klatka jest wyjątkiem. Do końca pierwszej obsługi `PostFixedUpdate` budżet obejmuje całą pulę, bez ograniczenia do minimum i maksimum. Nowa maszyna wirtualna zaczyna z pełną pulą, więc inicjalizacja (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) i obsługa zdarzeń pierwszej klatki mogą zająć do 10 s w świecie albo do 0,5 s w rekwizycie lub awatarze. Budżet obejmuje rzeczywisty czas od wejścia do kodu gościa do powrotu, więc wlicza się też czas spędzony w powiązaniach hosta.

Za egzekwowanie budżetu odpowiada wątek `WasmEpochTimer` w `WasmManager`. Czeka, aż upłynie przydzielony czas, po czym wywołuje `Engine.IncrementEpoch()`. Limit wynosi jedną epokę dla obiektu Store w Wasmtime, więc przy następnym sprawdzeniu epoki kod gościa trafia na pułapkę WASM.

### Co się dzieje po wystąpieniu pułapki WASM

Zależy to od tego, kiedy wystąpi pułapka. Podczas inicjalizacji (`CreateInstance` lub `DeserializeInstance`) maszyna wirtualna przechwytuje `TrapException`, zapisuje go w logu i ustawia `IsCrashed = true`. Od tej chwili maszyna nie dostaje kolejnych zdarzeń.

Podczas obsługi zdarzeń (`Update`, zdarzenia fizyki, gry i skryptów) `WasmVM` w tej kompilacji gry nie przechwytuje wyjątku. Wyjątek trafia do logu Unity, a maszyna wirtualna nadal dostaje kolejne zdarzenia. Jeśli skrypt przekracza budżet w każdej klatce, jego wykonanie będzie przerywane w każdej klatce.

Jeśli chcesz celowo zatrzymać maszynę wirtualną, wywołaj `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`). Oznaczy ją jako zatrzymaną z powodu błędu.

### Zmienna częstotliwość FixedUpdate

W CVR `Time.fixedDeltaTime` zależy od częstotliwości odświeżania ekranu użytkownika, więc jego wartość może się różnić między klientami. Odczytaj `Time.fixedDeltaTime`, bo domyślna wartość Unity, `0.02`, może tu nie obowiązywać.

## Flagi funkcji WASM

Ustawienia pochodzą z `WasmManager.Awake()`.

| Funkcja | Ustawienie |
| --- | --- |
| Przerywanie według epok | Włączone |
| Typy referencyjne | Włączone |
| Wiele wartości zwracanych | Włączone |
| Operacje blokowe na pamięci | Włączone |
| Informacje debugowania | Włączone |
| SIMD | Włączone |
| Wyjątki WASM | Włączone (`WithWasmExceptions(true)` w konfiguracji `CVR.Wasmtime`) |
| Wątki | Wyłączone |

## Pamięć

Gra nie konfiguruje limitu pamięci ani mechanizmu limitowania zasobów obiektu Store w Wasmtime, więc obowiązują domyślne ustawienia Wasmtime. Niekontrolowane wywołania `memory.grow` mogą zwiększać zużycie pamięci aż do limitów Wasmtime lub procesu hosta.

## Zabezpieczenia

Wygenerowane powiązania kierują wywołania niektórych składowych Unity przez klasy zabezpieczeń z przestrzeni nazw `WasmScripting`. CCK zawiera kopie tych klas. Naruszenie ograniczenia zgłasza `InvalidOperationException`, który twój skrypt widzi jako zwykły wyjątek.

| Zabezpieczenie | Co sprawdza |
| --- | --- |
| `WasmTextureGuards` | Wymiar tekstury może wynosić najwyżej 16384 na każdej osi. Tekstura lub tekstura renderowania może zajmować najwyżej 1 GiB. Tworzenie tekstur bez inicjalizacji (`createUninitialized: true`) jest blokowane. Gra śledzi wyniki `RenderTexture.GetTemporary` i zwalnia je przy wyładowaniu świata. |
| `WasmShaderGuards` | `Shader.SetGlobal*` przyjmuje tylko identyfikatory właściwości uzyskane przez `Shader.PropertyToID` dla nazw zaczynających się od `_CCK`, `_AudioTexture` lub `_Udon`. Zapisane wartości globalne są resetowane przy wyładowaniu świata. |
| `WasmGlobalStateGuards` | Długość wektorów `Physics.gravity` i `Physics2D.gravity` jest ograniczona do 1000, zasięg cieni do przedziału od 0 do 10000, a granice kaskad cieni do przedziału od 0 do 1. Wartości muszą być skończone. Gra śledzi dane NavMesh, połączenia i ustawienia agentów utworzone przez skrypty. |
| `WasmEngineGuards` | `Light.cullingMask` zawsze wyłącza warstwy od 13 do 15 (maska `57344`). `AudioClip.Create` wymaga od 1 do 8 kanałów i częstotliwości od 1000 do 192000 Hz. Iloczyn liczby próbek i kanałów może wynosić najwyżej 48 000 000. `AddComponent<AudioSource>` kieruje źródło do grupy SFX miksera świata. `Destroy` usuwa obiekt z listy obiektów sprzątanych po wyładowaniu zawartości. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` i podobne metody zwracają wartości domyślne, gdy ustawione jest `WasmInputGate.BlockInput`. |

Przy wyładowaniu świata `WorldManager` wywołuje `WasmGlobalStateGuards.RestoreAll()`. Przywraca to `Time.timeScale` do 1 i grawitację do `(0, -9.81, 0)`. Metoda przywraca też maski kolizji warstw 2D i ustawienia cieni oraz usuwa dane NavMesh, połączenia i ustawienia agentów utworzone przez skrypt.

Większość składowych objętych zabezpieczeniami jest dostępna tylko w światach. Ich listę znajdziesz na stronie [Architektura](architecture.md#what-only-the-world-linker-has).

## Przechowywanie plików

Pełny opis API znajdziesz na stronie [Przechowywanie plików](file-storage.md). Obowiązują poniższe limity.

| Ograniczenie | Wartość |
| --- | --- |
| Domyślny limit miejsca | `4194304` bajty (4 MB) na świat (`WorldPermissions.FileStorageStorageLimit`). Użytkownik może zmienić limit na stronie uprawnień świata. |
| Uprawnienie | API jest dostępne tylko w linkerze świata i wymaga uprawnienia świata `FileStorageApiAllowed`. Tworzenie pliku w bieżącej kompilacji gry wymaga też `FileStorageReadRawFiles`. |
| Nazwy i liczba plików | `MaxFileNameCharacterLimit` wynosi 100, a `MaxFileLimit` to 1000 plików (`FileStorageManager`). Znaki zwracane przez `Path.GetInvalidFileNameChars()` są usuwane przed sprawdzeniem długości nazwy. |

## Komunikacja sieciowa

Poniższe stałe pochodzą z `WasmNetworkManager`. Strona [Komunikacja sieciowa](networking.md) opisuje, jak kolejka i grupowanie wiadomości korzystają z tych wartości.

| Stała | Wartość | Znaczenie |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Szybkość wysyłania, którą może utrzymać jedna maszyna wirtualna. Licznik wysłanych bajtów maleje w tym tempie. |
| `MaxBytesSendSpike` | 32768 | Wysyłka partii wiadomości jest wstrzymana, dopóki podniosłaby licznik powyżej tej wartości. |
| `MaxBytesQueued` | 262144 | Wiadomości są odrzucane, jeśli po ich dodaniu kolejka maszyny wirtualnej przekroczyłaby tę wartość. |
| `MaxBatchBytes` | 8128 | Maksymalny rozmiar partii wiadomości. Musi się w niej zmieścić pojedyncza wiadomość wraz z 15 bajtami nagłówków, więc wiadomości z danymi o rozmiarze ponad 8113 bajtów są odrzucane. |

## Koszt uruchomienia

Przy pierwszej kompilacji na danym komputerze CCK pobiera .NET SDK, WASI SDK i moduł WASM CCK do folderu narzędzi kompilacji CVR. Kolejne kompilacje korzystają z tych samych plików. Klient przy pierwszym wczytaniu kompiluje moduł i zapisuje zserializowaną kopię w pamięci podręcznej. Przy kolejnych wczytaniach deserializuje tę kopię, co jest znacznie szybsze.

## Czego unikać

| Unikaj | Dlaczego i co możesz zrobić |
| --- | --- |
| Długich pętli w obsłudze jednego zdarzenia | W rekwizytach i awatarach wywołanie ma najwyżej 50 ms, a gdy pula się wyczerpie, dostajesz 2 ms. |
| Przydzielania pamięci na duże tablice w każdej klatce | Pamięć gościa rośnie i nigdy się nie kurczy. |
| Wielu wywołań hosta z jednego komponentu skryptu w każdej klatce | Każde wywołanie oznacza przejście do kodu hosta. Przechowuj odczytane wartości i grupuj operacje. |
| Odpytywania każdego gracza w każdej klatce | Utrzymuj własną listę graczy na podstawie `OnPlayerJoined` i `OnPlayerLeft`. |

## Źródło

| Typ | Zakres |
| --- | --- |
| `WasmVM` | Pula czasu obliczeń i obsługa pułapek WASM. |
| `WasmManager` | Flagi funkcji i wątek licznika czasu epok. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Zabezpieczenia. |
| `WasmNetworkManager` | Stałe komunikacji sieciowej. |
| `FileStorageManager` | Limity liczby plików i długości nazw. |

## Zobacz też

[Architektura](architecture.md) opisuje, gdzie działają licznik czasu i linkery. [Cykl życia skryptu](runtime-lifecycle.md) wymienia wywołania korzystające z puli, a [Wydajność](performance.md) pokazuje, jak zmieścić się w budżecie.
