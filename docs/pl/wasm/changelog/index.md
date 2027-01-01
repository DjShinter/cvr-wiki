---
title: Dziennik zmian WASM CCK
description: Pełna historia CVR WASM CCK od pierwszego buildu testowego do 4.0.3-Preview.2-WASM, zweryfikowana na podstawie wydanych pakietów.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Na tej stronie zebrano wszystkie buildy CVR WASM CCK wydane na gałęzi zamkniętych testów, od serii `Preview.N-WASM.M` i `Release-WASM.M` po `4.0.2 Preview.N` i `4.0.3` (najnowszy build to `4.0.3-Preview.2-WASM`). W 4.0.2 Preview.3 przebudowano mechanizm powiązań, przez co wcześniej zbudowana zawartość przestaje działać. Przed aktualizacją zapoznaj się z opisem tego buildu.

Opisy poszczególnych buildów zawierają dzienniki zmian opublikowane przez deweloperów i identyfikatory buildów Steam, jeśli są dostępne. Pominięto klucze gałęzi Steam, zachowując ich nazwy i identyfikatory buildów. Oznaczenia **[zweryfikowano]** i **[nieopublikowane]** wskazują ustalenia z porównania zawartości pakietów z wpisami deweloperów na czacie.

## Wersje [#versions]

| Strona | Zakres |
| --- | --- |
| [Buildy 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (najnowszy) |
| [Buildy 4.0.2](./4-0-2.md) | Od Preview.1 do Preview.3-Wasm.44 |
| [Buildy 4.0.1](./4-0-1.md) | Od Release-WASM.35 do Release-WASM.38 |
| [Buildy 4.0.0 Release](./4-0-0-release.md) | Od Release-WASM.28 do Release-WASM.34 |
| [Buildy 4.0.0 Preview](./4-0-0-preview.md) | Od Preview.11.WASM.1 do Preview.27-WASM.27 |

## Najważniejsze zmiany [#at-a-glance]

| Wersja | Identyfikator buildu | Zmiany |
| --- | --- | --- |
| Preview.11.WASM.1 | brak | Pierwsze wydanie. Automatyczne pobieranie modułu WASM i wywoływanie metod WASM za pomocą `[ExternallyVisible]`. |
| Preview.11-WASM.2 | brak | Testowanie lokalne, poprawka testowania w trybie Play Mode oraz polecenie menu do tworzenia WasmBehaviour. |
| Preview.11-WASM.3 | brak | Poprawiono działanie wywołań metod między komponentem Interactable a WASM w obu kierunkach. |
| Preview.11-WASM.4 | 20022802 | Uwzględniono zmiany z gałęzi develop i poprawiono inicjalizację `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Podłączono zdarzenia `OnBecameVisible/Invisible` oraz metody LocalPlayer `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | brak | Naprawiono uszkadzanie danych map oświetlenia przy budowaniu świata. Dodano deskryptor projektu i potencjalną obsługę Linuksa. |
| Preview.12-WASM.8 | brak | Dodano komponent `CCKWasmProjectDescriptor` i przełącznik szczegółowego logowania podczas budowania WASM. |
| Preview.12-WASM.9 | brak | Ponownie wygenerowano powiązania API. |
| Preview.12-WASM.10 | (NAK 20249206) | Dostęp do właściwości LocalPlayer przez `Get/Set` i poprawki generatora kodu źródłowego. |
| Preview.12-WASM.12 | brak | Zdarzenia portali i powiązania `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. Inicjalizacja WasmBehaviour bez refleksji. |
| Preview.12-WASM.13 | 20599241 | Poprawiono serializację `List<Object>` i `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Wprowadzono system uprawnień.** Wyjątki powiązań trafiają do maszyny wirtualnej. Dodano serializację struktur. |
| Preview.12-WASM.15 | brak | Moduł WASM pomija atrybuty edytora, chyba że zdefiniowano symbol preprocesora `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` obsługuje `Instantiate`/`AddComponent`/`GetComponent`. Dodano API CVR Input i tworzenie katalogów w FileStorage. |
| Preview.13-WASM.17 | 20940079 | Poprawki sterowania VR oraz obsługi pliku z pustym wskaźnikiem w FileStorage. |
| Preview.13-WASM.18 | 21097861 | Powiązania `GraphicsBuffer`, `GeometryUtility` i `CVRCamera`. Symbole preprocesora zależne od rodzaju zawartości. |
| Preview.13-WASM.18.1 | brak | Rozwiązano konflikt zestawów Newtonsoft.Json. |
| Preview.16-WASM.18.1 | brak | Poprawiono przesyłanie zawartości w wersjach Unity 2022. |
| Preview.16-WASM.19 | brak | Dodano `Unity.Mathematics`, serializację typów z wieloma deklaracjami częściowymi oraz działanie komponentów skryptów bez refleksji. |
| Preview.16-WASM.20 | brak | Poprawki łańcuchów dziedziczenia po WasmBehaviour i działania `Object.Instantiate` bez refleksji. |
| Preview.16-WASM.20.1 | brak | Poprawiono zdarzenia gry. |
| Preview.16-WASM.20.2 | brak | Poprawiono wszystkie zdarzenia WasmBehaviour. |
| Preview.16-WASM.21 | brak | Przebudowano serializację i dodano platformę testową. Serializacja UnityEvent w komponentach WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Username i UserId wymagają uprawnienia User-Identity. Przebudowano zarządzanie uchwytami. Mechanizm przerywania wykonania na podstawie epok zastąpił licznik instrukcji. |
| Preview.27-WASM.23 | 22724834 | API do wykluczania warstw z kolizji propów. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` (zapytania o kontekst). Zapisywanie wyjątków powiązań w logu po stronie Unity. |
| Preview.27-WASM.25 | 22791065 | Metody LocalPlayer `IgnoreCollision`, `SetHeadHiddenCamera`, `Respawn`. API WorldSettings. Usunięto nieużywane puste implementacje uprawnień FileStorage. |
| Preview.27-WASM.26 | 22792582 | Metody LocalPlayer `SetPositionAndRotation`, `SignalDiscontinuity` oraz metody czasu serwera w Networking. |
| Preview.27-WASM.27 | 22810120 | **Zmiana niezgodna wstecznie.** Metody `Get*()` zastępują właściwości API CVR. Aktywne powiązania `CVR.Avatar`. Username przestaje wymagać uprawnienia User-Identity. |
| Release-WASM.28 | brak | **Pierwsze wydanie WASM CCK oznaczone jako Release.** Wszystkie wyjątki są opakowane w `ScriptException` z nazwą pliku źródłowego i numerem wiersza, podglądem wiersza, w którym wystąpił błąd, oraz stosem wywołań dla danej klatki. Moduł uruchomieniowy zaktualizowano z 0.0.65 do 0.0.66. |
| Release-WASM.29 | brak | Naprawiono obsługę wyjątków w projektach zawierających dużo kodu. Moduł uruchomieniowy zaktualizowano z 0.0.66 do 0.0.67. |
| Release-WASM.30 | brak | Naprawiono działanie typów matematycznych Unity. Moduł uruchomieniowy zaktualizowano z 0.0.67 do 0.0.68. |
| Release-WASM.31 | 23402374 | **Pierwsza zmiana zakresu API od .28.** Dodano powiązania `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` i atrybutu `RequireComponent`. Przebudowano przepinanie wywołań zdarzeń Unity dotyczących właściwości docelowego komponentu Behaviour. Moduł uruchomieniowy zaktualizowano z 0.0.68 do 0.0.71. |
| Release-WASM.32 | brak | **Zmiana wersji bazowej CCK z 4.0.0 na 4.0.1.** Przebudowano serializator, który poprawnie obsługuje pozorną wartość null w Unity. Referencje są teraz opakowane w `.Value`. Dodano generator nazw plików buildów testowych (`PreviewNumber`). W `CVRLineRendererHelper` poprawiono etykietę `[AddComponentMenu]`. Moduł uruchomieniowy zaktualizowano z 0.0.71 do 0.0.72. |
| Release-WASM.33 | brak | **Pilna poprawka.** W serializatorze przy wartości null zastąpiono `return` instrukcją `continue`. Wcześniej lista była ucinana przy pierwszym elemencie null, co prowadziło do uszkodzenia zapisanych danych bez komunikatu o błędzie. Procesor budowania serializuje każdy `WasmBehaviour` z wyprzedzeniem jeden raz do słownika, zamiast osobno dla każdego celu. Zmiana dotyczy tylko edytora CCK. Moduł uruchomieniowy pozostaje w wersji 0.0.72. |
| Release-WASM.34 | brak | Referencje do `AnimationCurve` i `Gradient` są zachowywane podczas serializacji `WasmBehaviour`. Moduł uruchomieniowy zaktualizowano z 0.0.72 do 0.0.73. |
| Release-WASM.35 | brak | Nazwa pliku zawiera teraz `4.0.1`. Procesor budowania zachowuje oryginalny komponent do czasu przemapowania referencji. Poprawiono indeksy pól UnityEvent. |
| Release-WASM.36 | brak | **Zmiana niezgodna wstecznie w kodzie źródłowym.** Składowe `LocalPlayer` odpowiedzialne za ruch przeniesiono do nowego API `LocalPlayer.CharacterController` (około 140 składowych). Moduł uruchomieniowy 0.0.75. |
| Release-WASM.38 | brak | **Zmiana niezgodna wstecznie w kodzie źródłowym.** Typ `BufferReaderWriter` rozdzielono na `BufferReader` / `BufferWriter` i zmieniono format binarny wiadomości. Czterokrotnie zwiększono budżet sieciowy. Dodano funkcje obsługi zdarzeń renderowania kamery. Usunięto `GetComponent(string)`. Moduł uruchomieniowy 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, nazwa pliku zaczyna się od `CCK_WASM_`. Powiązania list rozwijanych i pól tekstowych TMP oraz UGUI `Selectable`/`Slider`/`Toggle`. Usunięto stare funkcje hosta `LocalPlayer`. Dodano `CVRContentPlacard` i wzmocniono zabezpieczenia FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Zmiany tylko w CCK. Budowanie światów nie wymaga już serializacji Force Text. Dodano kopiowanie danych oświetlenia scen zapisanych w formacie binarnym. |
| 4.0.2 Preview.3 | 25084587 | **Zmiana niezgodna wstecznie, przebudowa mechanizmu powiązań.** Osobne mechanizmy udostępniania API dla światów i propów, zmiana nazw wszystkich funkcji hosta, ciągi znaków UTF-8, uchwyty z numerem wersji, budżet czasu obliczeń, zabezpieczenia i powiązanie Wasmtime przygotowane przez CVR. Przesłaną wcześniej zawartość trzeba zbudować ponownie. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Zmiana niezgodna wstecznie dla propów.** Metoda `GameObject.AddComponent` działa odtąd tylko w światach. Przywrócono `RenderParams` (tylko w światach). Poprawiono `TriggerScriptEvent` z obiektem jako argumentem. Moduł uruchomieniowy 0.0.86. |
| 4.0.3-Preview.2-WASM | brak danych | CCK 4.0.3, bez zmian powiązań. Wpisy ekspresji śledzenia twarzy i ich walidacja, sprawdzanie pola Update Mode komponentu Animator, nowe typy strumieni Parameter Stream, bardziej rygorystyczna obsługa błędów budowania WASM i przebudowa FileStorage wyłącznie w wersji zawartej w CCK. Moduł uruchomieniowy pozostaje w wersji 0.0.86. |

Wszystkie buildy `Preview.27-WASM.2x` ukazały się na gałęzi Steam `feature_wasm`. Wcześniejsze wydania pochodzą sprzed przeniesienia buildów na wspólną gałąź. W nazwie pliku buildu `Release-WASM.28` po raz pierwszy pominięto prefiks `Preview.N` (`CCK_4.0.0_Release-WASM.28.unitypackage`). Zrezygnowano z oznaczania wersji testowych, choć projektowanie API nadal trwało. Począwszy od Release-WASM.35, nazwa pliku zawiera `4.0.1`. W serii 4.0.2 wróciło oznaczenie wersji testowych w nazwach `CCK_WASM_4.0.2_Preview.N.unitypackage`, a następnie `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Od wydania Release-WASM.34 deweloperzy nie publikowali dzienników zmian, więc opisy opierają się wyłącznie na zawartości pakietów. W archiwum nie ma pakietu `Release-WASM.37`.

## Buildy klienta bez nowego pakietu CCK [#client-builds-without-a-cck]

Poniższe buildy klienta z gałęzi `feature_wasm` ogłoszono bez wydania nowego pakietu CCK. Kolumna CCK wskazuje, którego pakietu należało używać z danym buildem.

| Data ogłoszenia | Identyfikator buildu | CCK | Zmiana |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Uporządkowano wpisy w logu dotyczące konfiguracji WasmVM. Eksperymentalne wczytywanie modułu z pamięci podręcznej pod Wine i Protonem. Gdy nie uda się utworzyć instancji WasmBehaviour, klient wyłącza tylko ten komponent, zamiast całej maszyny wirtualnej. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serializacja tablic, list, typów wyliczeniowych i komponentów WasmBehaviour na takich samych zasadach jak w Unity. Komponenty WasmBehaviour muszą odtąd mieć modyfikator `partial` i wymagają ponownej kompilacji. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Poprawiono nieprawidłowe dodawanie lokalnego gracza do listy przez `GetAllPlayers`. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Każde wywołanie `Object.Instantiate` uruchamia teraz filtrowanie komponentów i UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Usunięto poważny spadek wydajności przy opakowywaniu tysięcy komponentów z uwzględnieniem kontekstu skryptów. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Klient sprawdza teraz, czy obiekty przekazywane jako argumenty metod mieszczą się we właściwym zakresie dostępu. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Obiekty Unity tworzone podczas działania gry przez konstruktor lub `Object.Instantiate` są niszczone razem z zawartością. W drugim buildzie z tego dnia rozszerzono ten mechanizm o `.materials` i `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Możliwość nadpisania uprawnień powiązań poszczególnych składowych. Poprawiono powiązania `GetComponent` w kontekście właściciela Any. Powiązania `Transform` i `Camera` przeznaczone do odczytu udostępniono w zakresie Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Zaktualizowano klienta do najnowszego buildu nocnego. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Uwzględniono najnowszy build nocny i przyspieszono mapowanie obiektów na indeksy w maszynie wirtualnej. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Zaktualizowano klienta do najnowszego wydania stabilnego. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Zaktualizowano klienta do najnowszego wydania stabilnego. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Uwzględniono zmiany z publicznej gałęzi skryptowej. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Klient zbudowano z GS2, więc nie może dołączyć do graczy na żadnej innej gałęzi. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Ponownie zbudowano klienta z najnowszymi zmianami z gałęzi develop (GS2). Gra wyświetla ekran startowy Unity. |
| 2026-11-24 | nie podano | 4.0.2 Preview.3-Wasm.44 | Uwzględniono zmiany z `public-scripting` na potrzeby GS2. Zawartość zbudowana przed przebudową mechanizmu powiązań w 4.0.2 wymaga ponownego zbudowania. |
| 2026-11-27 | nie podano | 4.0.2 Preview.3-Wasm.44 | Uwzględniono najnowszy build nocny. Tymczasowo udostępniono powiązania WASM z Unity 2022 dla elementów usuniętych przy aktualizacji klienta do Unity 6. |

## Buildy klienta na gałęzi public-scripting [#public-scripting-client-builds]

Te buildy klienta z gałęzi `public-scripting` wydano bez nowego pakietu CCK i bez wpisu deweloperów, dlatego opisy dotyczą zmian w działaniu samej gry.

### 2027-01-01 [#2027-01-01]

Build 27823568 nadal korzysta z tego samego API WASM i CCK 4.0.3-Preview.2-WASM. Zobacz [poprawki dźwięku w wersji 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895 współpracuje z CCK 4.0.3-Preview.2-WASM. Zakres powiązań pozostał bez zmian. Filtr zawartości Scripts usuwa teraz skrypty WASM z avatarów i propów u graczy korzystających z tego filtra. Metody odczytu punktów avatara uwzględniają model Lookalike innego gracza. Więcej informacji w opisie [buildów 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724 współpracuje z CCK 4.0.3-Preview.2-WASM. Usunięto powiązanie `AudioSource.SetSpatializerFloat`, a metody zapisu `priority` i `spatialize` są odtąd dostępne tylko w światach. Więcej informacji w opisie [buildów 4.0.3](./4-0-3.md#game-build-27542724).

## Uwagi [#notes]

Sekcje **Wpis deweloperów** zawierają cytaty z ogłoszeń na kanale zamkniętych testów CVR, zachowane w brzmieniu z dnia wydania buildów. Deweloperzy nie prowadzą oficjalnego dziennika zmian WASM CCK w osobnym pliku, więc jedyny chronologiczny zapis stanowią te ogłoszenia.

Oznaczenia **[zweryfikowano]**, **[nieopublikowane]** i **[sprostowanie]** wskazują ustalenia z przeglądu wydanych buildów oraz aktualnego buildu gry, które wykraczają poza treść wpisów deweloperów. Jeśli ogłoszenie różni się od faktycznej zawartości buildu, opis opiera się na buildzie i wskazuje rozbieżność. Klucze gałęzi Steam celowo pominięto, a nazwy gałęzi (`WASM`, `NAK`, `feature_wasm`) i identyfikatory buildów zachowano.

## Powiązane strony [#related]

[Konwencje API](../api-conventions.md) opisują aktualną postać API po kolejnych przebudowach. Strona [Architektura](../architecture.md) przedstawia obecne środowisko uruchomieniowe, a [walidator](../validator.mdx) umożliwia interaktywną weryfikację na podstawie aktualnego wykazu powiązań.
