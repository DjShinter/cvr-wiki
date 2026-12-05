---
title: Dziennik zmian WASM CCK
description: Historia CVR WASM CCK od pierwszej wersji testowej do 4.0.3-Preview.2-WASM, sprawdzona na podstawie opublikowanych pakietów.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Znajdziesz tu wszystkie kompilacje CVR WASM CCK wydane na gałęzi zamkniętych testów, od `Preview.N-WASM.M` i `Release-WASM.M` po `4.0.2 Preview.N` i `4.0.3`. Najnowsza to `4.0.3-Preview.2-WASM`. W 4.0.2 Preview.3 przebudowano mechanizm powiązań, przez co wcześniej skompilowana zawartość przestaje działać. Przeczytaj wpis o tej kompilacji przed aktualizacją.

Każdy wpis zawiera zmiany opisane przez deweloperów i identyfikator kompilacji Steam, jeśli go podano. Klucze gałęzi Steam pominięto. Zachowano nazwy gałęzi i identyfikatory kompilacji. Oznaczenia **[zweryfikowano]** i **[nieopublikowane]** wskazują ustalenia z porównania zawartości pakietów z wpisami deweloperów na czacie.

## Wersje

| Strona | Kompilacje |
| --- | --- |
| [Kompilacje 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (najnowsza) |
| [Kompilacje 4.0.2](./4-0-2.md) | Od Preview.1 do Preview.3-Wasm.44 |
| [Kompilacje 4.0.1](./4-0-1.md) | Od Release-WASM.35 do Release-WASM.38 |
| [Kompilacje 4.0.0 Release](./4-0-0-release.md) | Od Release-WASM.28 do Release-WASM.34 |
| [Kompilacje 4.0.0 Preview](./4-0-0-preview.md) | Od Preview.11.WASM.1 do Preview.27-WASM.27 |

## Najważniejsze zmiany

| Wersja | Identyfikator kompilacji | Zmiany |
| --- | --- | --- |
| Preview.11.WASM.1 | brak | Pierwsze wydanie. Moduł Wasm pobiera się automatycznie, a metody WASM można wywoływać przez `[ExternallyVisible]`. |
| Preview.11-WASM.2 | brak | Dodano testy lokalne, poprawiono testy w Play Mode i dodano polecenie menu tworzące WasmBehaviour. |
| Preview.11-WASM.3 | brak | Wywołania metod między Interactable a WASM działają w obie strony. |
| Preview.11-WASM.4 | 20022802 | Włączono zmiany z gałęzi develop i naprawiono inicjalizację `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Podłączono zdarzenia `OnBecameVisible/Invisible`. Dodano `GetPosition/GetRotation` w LocalPlayer. |
| Preview.11-WASM.6 | brak | Naprawiono uszkadzanie danych map oświetlenia podczas kompilacji światów. Dodano deskryptor projektu. Pojawiła się możliwość obsługi Linuksa. |
| Preview.12-WASM.8 | brak | Dodano komponent `CCKWasmProjectDescriptor` i przełącznik szczegółowych logów kompilacji Wasm. |
| Preview.12-WASM.9 | brak | Wygenerowano powiązania od nowa. |
| Preview.12-WASM.10 | (NAK 20249206) | Właściwości `Get/Set` w LocalPlayer i poprawki generatora kodu źródłowego. |
| Preview.12-WASM.12 | brak | Dodano zdarzenia portali i powiązania dla `CustomRenderTexture`, `Texture2DArray` i `Texture3D`. Inicjalizacja WasmBehaviour działa bez refleksji. |
| Preview.12-WASM.13 | 20599241 | Poprawiono serializację `List<Object>` i `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Wprowadzono system uprawnień.** Wyjątki z powiązań trafiają do maszyny wirtualnej. Dodano serializację struktur. |
| Preview.12-WASM.15 | brak | Atrybuty edytora są pomijane w module WASM, chyba że ustawisz symbol kompilacji `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` obsługuje `Instantiate`, `AddComponent` i `GetComponent`. Dodano API CVR Input i tworzenie katalogu FileStorage. |
| Preview.13-WASM.17 | 20940079 | Poprawiono obsługę sterowania VR i pliku nullptr w FileStorage. |
| Preview.13-WASM.18 | 21097861 | Powiązania `GraphicsBuffer`, `GeometryUtility` i `CVRCamera`. Symbole kompilacji skryptów zależne od kontekstu zawartości. |
| Preview.13-WASM.18.1 | brak | Rozwiązano konflikt z biblioteką Newtonsoft.Json. |
| Preview.16-WASM.18.1 | brak | Naprawiono przesyłanie zawartości w wersjach Unity 2022. |
| Preview.16-WASM.19 | brak | Dodano `Unity.Mathematics` i serializację typów złożonych z wielu deklaracji częściowych. Komponenty skryptowe działają bez refleksji. |
| Preview.16-WASM.20 | brak | Obsłużono łańcuchy dziedziczenia prowadzące do WasmBehaviour i poprawiono działanie `Object.Instantiate` bez refleksji. |
| Preview.16-WASM.20.1 | brak | Poprawiono zdarzenia gry. |
| Preview.16-WASM.20.2 | brak | Poprawiono wszystkie zdarzenia WasmBehaviour. |
| Preview.16-WASM.21 | brak | Przebudowano serializację i dodano środowisko testowe. WasmBehaviour obsługuje serializację UnityEvent. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Dostęp do Username i UserId wymaga uprawnienia User-Identity. Przebudowano menedżer uchwytów. Przerwania na podstawie epok zastąpiły licznik paliwa. |
| Preview.27-WASM.23 | 22724834 | API warstw wykluczonych z kolizji rekwizytów. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` pozwala sprawdzać kontekst. Unity zapisuje wyjątki z powiązań w logu. |
| Preview.27-WASM.25 | 22791065 | Metody `IgnoreCollision`, `SetHeadHiddenCamera` i `Respawn` w LocalPlayer. Dodano API WorldSettings i usunięto nieużywane puste implementacje uprawnień FileStorage. |
| Preview.27-WASM.26 | 22792582 | Metody `SetPositionAndRotation` i `SignalDiscontinuity` w LocalPlayer. Metody czasu serwera w Networking. |
| Preview.27-WASM.27 | 22810120 | **Zmiana niezgodna wstecznie.** Właściwości API CVR zastąpiono metodami `Get*()`. Powiązania `CVR.Avatar` są dostępne. Username nie wymaga już uprawnienia User-Identity. |
| Release-WASM.28 | brak | **Pierwszy WASM CCK z oznaczeniem Release.** Wszystkie wyjątki są opakowane w `ScriptException`, który zawiera plik źródłowy i numer wiersza, podgląd wiersza z błędem i stos wywołań dla każdej klatki. Wersja modułu środowiska uruchomieniowego wzrosła z 0.0.65 do 0.0.66. |
| Release-WASM.29 | brak | Naprawiono obsługę wyjątków w projektach z dużą ilością kodu. Wersja modułu środowiska uruchomieniowego wzrosła z 0.0.66 do 0.0.67. |
| Release-WASM.30 | brak | Naprawiono typy matematyczne Unity. Wersja modułu środowiska uruchomieniowego wzrosła z 0.0.67 do 0.0.68. |
| Release-WASM.31 | 23402374 | **Pierwsza zmiana zakresu powiązań od .28.** Dodano powiązania dla `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` i atrybutu `RequireComponent`. Zmieniono sposób przepinania zdarzeń Unity dla właściwości docelowego komponentu Behaviour. Wersja modułu środowiska uruchomieniowego wzrosła z 0.0.68 do 0.0.71. |
| Release-WASM.32 | brak | **Podstawowa wersja CCK wzrosła z 4.0.0 do 4.0.1.** Przebudowano serializację. Poprawiono obsługę pozornego null w Unity, a odwołania opakowano w `.Value`. Dodano generator nazw plików wersji testowych (`PreviewNumber`). W `CVRLineRendererHelper` poprawiono etykietę `[AddComponentMenu]`. Wersja modułu środowiska uruchomieniowego wzrosła z 0.0.71 do 0.0.72. |
| Release-WASM.33 | brak | **Pilna poprawka.** `return` w serializatorze po napotkaniu wartości null zastąpiono przez `continue`. Wcześniej listy były ucinane przy pierwszym elemencie null, co po cichu uszkadzało zapisane dane. Procesor kompilacji serializuje teraz każdy `WasmBehaviour` raz do słownika. Wcześniej robił to osobno dla każdego obiektu docelowego. Zmiana dotyczy tylko edytora CCK. Moduł środowiska uruchomieniowego pozostaje w wersji 0.0.72. |
| Release-WASM.34 | brak | Odwołania do `AnimationCurve` i `Gradient` są zachowywane podczas serializacji `WasmBehaviour`. Wersja modułu środowiska uruchomieniowego wzrosła z 0.0.72 do 0.0.73. |
| Release-WASM.35 | brak | Nazwa pliku zawiera teraz `4.0.1`. Procesor kompilacji zachowuje oryginalny komponent do czasu przemapowania odwołań. Poprawiono indeks pola UnityEvent. |
| Release-WASM.36 | brak | **Zmiana niezgodna wstecznie w kodzie źródłowym.** Składowe `LocalPlayer` związane z ruchem przeniesiono do nowego API `LocalPlayer.CharacterController` (około 140 składowych). Moduł środowiska uruchomieniowego w wersji 0.0.75. |
| Release-WASM.38 | brak | **Zmiana niezgodna wstecznie w kodzie źródłowym.** `BufferReaderWriter` rozdzielono na `BufferReader` i `BufferWriter` z nowym formatem binarnym wiadomości. Czterokrotnie zwiększono budżet sieciowy. Dodano funkcje wywoływane podczas renderowania przez kamerę. Usunięto `GetComponent(string)`. Moduł środowiska uruchomieniowego w wersji 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 z nazwą pliku zaczynającą się od `CCK_WASM_`. Powiązania listy rozwijanej i pola tekstowego TMP oraz `Selectable`, `Slider` i `Toggle` z UGUI. Usunięto stare funkcje hosta `LocalPlayer`. Dodano `CVRContentPlacard` i poprawiono przechowywanie plików. |
| 4.0.2 Preview.2 | 25082814 | Zmiany tylko w CCK. Kompilacja światów nie wymaga już serializacji Force Text. Kopiowanie danych oświetlenia działa także w scenach binarnych. |
| 4.0.2 Preview.3 | 25084587 | **Zmiana niezgodna wstecznie. Przebudowano mechanizm powiązań.** Osobne linkery świata i rekwizytu, nowe nazwy wszystkich funkcji hosta, ciągi znaków w UTF-8, uchwyty z numerem wersji, budżet czasu obliczeń, zabezpieczenia i powiązania Wasmtime skompilowane przez CVR. Wcześniej przesłaną zawartość trzeba ponownie skompilować. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Zmiana niezgodna wstecznie dla rekwizytów.** `GameObject.AddComponent` jest dostępne tylko w światach. Przywrócono `RenderParams`, również tylko w światach. Poprawiono `TriggerScriptEvent` z argumentem obiektowym. Moduł środowiska uruchomieniowego w wersji 0.0.86. |
| 4.0.3-Preview.2-WASM | brak w dokumentacji | CCK 4.0.3 zachowuje dotychczasowe powiązania. Dodano wpisy ekspresji śledzenia twarzy i ich walidację, sprawdzanie Animator Update Mode i nowe typy Parameter Stream. Usprawniono wykrywanie błędów kompilacji WASM. Przebudowa FileStorage dotyczy tylko kopii w CCK. Moduł środowiska uruchomieniowego pozostaje w wersji 0.0.86. |

Wszystkie kompilacje `Preview.27-WASM.2x` wydano na gałęzi Steam `feature_wasm`. Starsze pochodzą sprzed przeniesienia wydań na tę gałąź. `Release-WASM.28` to pierwsza kompilacja bez prefiksu `Preview.N` w nazwie pliku (`CCK_4.0.0_Release-WASM.28.unitypackage`). Zrezygnowano z oznaczenia wersji testowej, chociaż prace nad API wciąż trwały. Od Release-WASM.35 w nazwie pliku widnieje `4.0.1`. W kompilacjach 4.0.2 wróciło oznaczenie wersji testowej, najpierw jako `CCK_WASM_4.0.2_Preview.N.unitypackage`, potem jako `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Od Release-WASM.34 deweloperzy nie publikowali dzienników zmian, więc opisy tych wersji opierają się wyłącznie na zawartości pakietów. W archiwum brakuje pakietu `Release-WASM.37`.

## Kompilacje klienta bez nowego CCK

Te kompilacje klienta z gałęzi `feature_wasm` ogłoszono bez nowego pakietu CCK. Kolumna CCK wskazuje pakiet przeznaczony do współpracy z daną kompilacją.

| Data ogłoszenia | Identyfikator kompilacji | CCK | Zmiana |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Czytelniejsze logi konfiguracji WasmVM. Eksperymentalne wczytywanie modułu z pamięci podręcznej pod Wine i Protonem. Jeśli nie uda się utworzyć instancji WasmBehaviour, wyłącza się tylko ten komponent. Wcześniej wyłączała się cała maszyna wirtualna. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serializacja tablic, list, typów wyliczeniowych i komponentów WasmBehaviour działa tak jak w Unity. Komponenty WasmBehaviour muszą teraz mieć modyfikator `partial` i wymagają ponownej kompilacji. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Poprawiono błędne dopisywanie lokalnego gracza w `GetAllPlayers`. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Każde wywołanie `Object.Instantiate` filtruje teraz komponenty i UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Usunięto znaczne spowolnienie przy opakowywaniu tysięcy komponentów przez system kontekstu skryptów. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Obiekty przekazane jako argumenty metod są teraz sprawdzane pod kątem wymaganego zakresu dostępu. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Obiekty Unity utworzone podczas działania przez konstruktor lub `Object.Instantiate` są niszczone razem z zawartością. W drugiej kompilacji z tego dnia objęto tym również `.materials` i `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Można nadpisywać uprawnienia do powiązań dla poszczególnych składowych. Poprawiono powiązania `GetComponent` w kontekście właściciela Any. Powiązania `Transform` i `Camera` dostępne tylko do odczytu działają w zakresie Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Zsynchronizowano z najnowszą kompilacją nocną. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Zsynchronizowano z najnowszą kompilacją nocną i przyspieszono mapowanie obiektów na indeksy w maszynie wirtualnej. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Zsynchronizowano z najnowszą kompilacją stabilną. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Zsynchronizowano z najnowszą kompilacją stabilną. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Zsynchronizowano z publiczną gałęzią skryptów. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Kompilacja używa GS2, więc nie pozwala dołączyć do graczy na żadnej innej gałęzi. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Ponowna kompilacja z najnowszymi zmianami z gałęzi develop (GS2). Wyświetla ekran startowy Unity. |
| 2026-11-24 | nie podano | 4.0.2 Preview.3-Wasm.44 | Zsynchronizowano z `public-scripting` na potrzeby GS2. Zawartość skompilowaną przed przebudową mechanizmu powiązań w 4.0.2 trzeba skompilować ponownie. |
| 2026-11-27 | nie podano | 4.0.2 Preview.3-Wasm.44 | Zsynchronizowano z najnowszą kompilacją nocną. Dodano tymczasowe powiązania WASM z Unity 2022 dla elementów usuniętych przy przejściu klienta na Unity 6. |

## Uwagi

Fragmenty oznaczone jako **Wpis deweloperów** przytaczają ogłoszenia z kanału zamkniętych testów CVR z czasu publikacji kompilacji. WASM CCK nie ma oficjalnego pliku z dziennikiem zmian. Te wpisy to jedyny chronologiczny zapis wydań.

Oznaczenia **[zweryfikowano]**, **[nieopublikowane]** i **[sprostowanie]** wskazują ustalenia z analizy opublikowanych pakietów i aktualnej kompilacji gry, które nie pochodzą z wpisów deweloperów. Gdy wpis różni się od zawartości kompilacji, opis uwzględnia faktyczne działanie i wskazuje rozbieżność. Klucze gałęzi Steam celowo pominięto. Zachowano nazwy gałęzi (`WASM`, `NAK`, `feature_wasm`) i identyfikatory kompilacji.

## Zobacz też

[Konwencje API](../api-conventions.md) opisują obecny kształt API po tych zmianach, [Architektura](../architecture.md) pokazuje, jak obecnie działa środowisko uruchomieniowe, a w [walidatorze](../validator.mdx) możesz sprawdzić skrypt pod kątem aktualnego zakresu powiązań.
