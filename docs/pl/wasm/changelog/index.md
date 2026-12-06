---
title: Dziennik zmian WASM CCK
description: Pełna historia CVR WASM CCK od pierwszej wersji testowej do 4.0.3-Preview.2-WASM, zweryfikowana na podstawie wydanych pakietów.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Dziennik obejmuje wszystkie buildy CVR WASM CCK wydane na gałęzi zamkniętych testów, od `Preview.N-WASM.M` i `Release-WASM.M` po `4.0.2 Preview.N` i `4.0.3`. Najnowszy z nich to `4.0.3-Preview.2-WASM`. Przebudowa mechanizmu powiązań w 4.0.2 Preview.3 sprawia, że wcześniej zbudowana zawartość przestaje działać, dlatego przed aktualizacją przeczytaj wpis o tym buildzie.

Wpisy przytaczają zmiany ogłoszone przez deweloperów oraz identyfikatory buildów Steam, jeśli je podano. Zachowano nazwy gałęzi i identyfikatory buildów, a klucze gałęzi Steam pominięto. Oznaczenia **[zweryfikowano]** i **[nieopublikowane]** wskazują ustalenia z porównania zawartości pakietów z ogłoszeniami deweloperów na czacie.

## Wersje [#versions]

| Strona | Zakres wersji |
| --- | --- |
| [Buildy 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (najnowszy) |
| [Buildy 4.0.2](./4-0-2.md) | Od Preview.1 do Preview.3-Wasm.44 |
| [Buildy 4.0.1](./4-0-1.md) | Od Release-WASM.35 do Release-WASM.38 |
| [Buildy 4.0.0 Release](./4-0-0-release.md) | Od Release-WASM.28 do Release-WASM.34 |
| [Buildy 4.0.0 Preview](./4-0-0-preview.md) | Od Preview.11.WASM.1 do Preview.27-WASM.27 |

## Najważniejsze zmiany [#at-a-glance]

| Wersja | Identyfikator buildu | Najważniejsze zmiany |
| --- | --- | --- |
| Preview.11.WASM.1 | brak | W pierwszym wydaniu moduł WASM pobiera się automatycznie, a atrybut `[ExternallyVisible]` umożliwia wywoływanie metod modułu. |
| Preview.11-WASM.2 | brak | Wprowadzono testowanie lokalne, poprawiono działanie testów w trybie Play Mode i dodano polecenie menu do tworzenia komponentu WasmBehaviour. |
| Preview.11-WASM.3 | brak | Zaczęły działać wywołania metod w obie strony między Interactable a WASM. |
| Preview.11-WASM.4 | 20022802 | Uwzględniono zmiany z gałęzi develop i poprawiono inicjalizację `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Podłączono zdarzenia `OnBecameVisible/Invisible`, a w LocalPlayer udostępniono `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | brak | Usunięto błąd, przez który budowanie świata uszkadzało dane map oświetlenia. Dodano deskryptor projektu i odnotowano możliwość obsługi Linuksa. |
| Preview.12-WASM.8 | brak | Do pakietu trafił komponent `CCKWasmProjectDescriptor`, a opcja szczegółowego logowania pozwala uzyskać więcej informacji o budowaniu WASM. |
| Preview.12-WASM.9 | brak | Ponownie wygenerowano powiązania. |
| Preview.12-WASM.10 | (NAK 20249206) | W LocalPlayer udostępniono właściwości `Get/Set` i poprawiono generator kodu źródłowego. |
| Preview.12-WASM.12 | brak | Dodano zdarzenia portali i powiązania dla `CustomRenderTexture`, `Texture2DArray` i `Texture3D`, a inicjalizacja komponentu WasmBehaviour obywa się już bez refleksji. |
| Preview.12-WASM.13 | 20599241 | Usunięto błędy serializacji `List<Object>` i `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Nowy system uprawnień.** Maszyna wirtualna otrzymuje wyjątki z powiązań, a serializacja obejmuje również struktury. |
| Preview.12-WASM.15 | brak | Moduł WASM zawiera atrybuty edytora tylko wtedy, gdy ustawiono symbol preprocesora `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` obsługuje `Instantiate`, `AddComponent` i `GetComponent`. Dodano również API CVR Input i obsługę tworzenia katalogu dla FileStorage. |
| Preview.13-WASM.17 | 20940079 | Poprawiono odczyt sygnałów sterowania VR i obsługę pliku nullptr w FileStorage. |
| Preview.13-WASM.18 | 21097861 | Dodano powiązania dla `GraphicsBuffer`, `GeometryUtility` i `CVRCamera` oraz symbole preprocesora odpowiadające kontekstowi zawartości skryptu. |
| Preview.13-WASM.18.1 | brak | Usunięto konflikt dotyczący zestawu Newtonsoft.Json. |
| Preview.16-WASM.18.1 | brak | Przesyłanie zawartości znów działa w wersjach Unity 2022. |
| Preview.16-WASM.19 | brak | Dodano `Unity.Mathematics` i obsługę serializacji typów zadeklarowanych w kilku częściach. Komponent skryptu działa bez refleksji. |
| Preview.16-WASM.20 | brak | Dodano obsługę pośredniego dziedziczenia po WasmBehaviour i poprawiono działanie `Object.Instantiate` bez refleksji. |
| Preview.16-WASM.20.1 | brak | Usunięto błędy w obsłudze zdarzeń gry. |
| Preview.16-WASM.20.2 | brak | Poprawka obejmuje obsługę wszystkich zdarzeń WasmBehaviour. |
| Preview.16-WASM.21 | brak | Przebudowano serializację i dodano środowisko do testów. Komponenty WasmBehaviour obsługują teraz serializację UnityEvent. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Dostęp do Username i UserId wymaga uprawnienia User-Identity. Przebudowano menedżer uchwytów, a przerywanie wykonywania na podstawie epok zastąpiło dotychczasowy licznik paliwa. |
| Preview.27-WASM.23 | 22724834 | Dodano API do określania warstw wykluczonych z kolizji propów. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` pozwala sprawdzić kontekst, a Unity zapisuje w logu wyjątki zgłaszane przez powiązania. |
| Preview.27-WASM.25 | 22791065 | W LocalPlayer dodano metody `IgnoreCollision`, `SetHeadHiddenCamera` i `Respawn`. Udostępniono także API WorldSettings i usunięto nieużywane deklaracje API uprawnień FileStorage. |
| Preview.27-WASM.26 | 22792582 | W LocalPlayer dodano `SetPositionAndRotation` i `SignalDiscontinuity`, a w Networking metody do odczytu czasu serwera. |
| Preview.27-WASM.27 | 22810120 | **Zmiana niezgodna wstecznie.** Metody `Get*()` zastąpiły właściwości w API CVR. Udostępniono powiązania `CVR.Avatar`, a Username nie wymaga już uprawnienia User-Identity. |
| Release-WASM.28 | brak | **Pierwszy build WASM CCK z oznaczeniem Release.** Każdy wyjątek trafia do `ScriptException` wraz z nazwą pliku źródłowego, numerem i podglądem wiersza z błędem oraz stosem wywołań danej klatki. Moduł uruchomieniowy zaktualizowano z 0.0.65 do 0.0.66. |
| Release-WASM.29 | brak | Usunięto usterkę obsługi wyjątków w projektach z dużą ilością kodu, a moduł uruchomieniowy zaktualizowano z 0.0.66 do 0.0.67. |
| Release-WASM.30 | brak | Poprawiono działanie typów matematycznych Unity, a moduł uruchomieniowy zaktualizowano z 0.0.67 do 0.0.68. |
| Release-WASM.31 | 23402374 | **Pierwsza zmiana zakresu powiązań od .28.** Dodano powiązania dla `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` i atrybutu `RequireComponent`. Zmieniono sposób przepinania wywołań zdarzeń Unity kierowanych do właściwości docelowego komponentu Behaviour. Moduł uruchomieniowy zaktualizowano z 0.0.68 do 0.0.71. |
| Release-WASM.32 | brak | **Wersja bazowa CCK zmieniła się z 4.0.0 na 4.0.1.** Przebudowany serializator poprawnie obsługuje pozorne wartości null w Unity, a odwołania są teraz opakowane i udostępniane przez `.Value`. Dodano generator nazw plików wersji testowych (`PreviewNumber`) i poprawiono etykietę komponentu `CVRLineRendererHelper` w atrybucie `[AddComponentMenu]`. Moduł uruchomieniowy zaktualizowano z 0.0.71 do 0.0.72. |
| Release-WASM.33 | brak | **Pilna poprawka.** Serializator po napotkaniu wartości null przechodzi do następnego elementu. Zamiana `return` na `continue` zapobiega ucinaniu list i uszkadzaniu zapisanych danych bez komunikatu. Procesor budowania raz serializuje każdy `WasmBehaviour` do słownika, zamiast robić to osobno dla każdego obiektu docelowego. Zmiany dotyczą tylko edytora CCK, a moduł uruchomieniowy pozostaje w wersji 0.0.72. |
| Release-WASM.34 | brak | Odwołania do obiektów `AnimationCurve` i `Gradient` są teraz zachowywane przy serializacji `WasmBehaviour`. Moduł uruchomieniowy zaktualizowano z 0.0.72 do 0.0.73. |
| Release-WASM.35 | brak | W nazwie pliku pojawia się `4.0.1`. Procesor budowania zachowuje oryginalny komponent do czasu podmiany odwołań, a poprawka UnityEvent dotyczy indeksu pola. |
| Release-WASM.36 | brak | **Zmiana niezgodna wstecznie w kodzie źródłowym.** Około 140 składowych `LocalPlayer` związanych z ruchem przeniesiono do nowego API `LocalPlayer.CharacterController`. Moduł uruchomieniowy ma wersję 0.0.75. |
| Release-WASM.38 | brak | **Zmiana niezgodna wstecznie w kodzie źródłowym.** Typ `BufferReaderWriter` rozdzielono na `BufferReader` i `BufferWriter`, które korzystają z nowego formatu binarnego wiadomości. Czterokrotnie zwiększono budżet sieciowy, dodano funkcje obsługi zdarzeń renderowania przez kamerę i usunięto `GetComponent(string)`. Moduł uruchomieniowy ma wersję 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | Nazwa pliku CCK 4.0.2 zaczyna się od `CCK_WASM_`. Dodano powiązania dla listy rozwijanej i pola tekstowego TMP oraz dla `Selectable`, `Slider` i `Toggle` z UGUI. Usunięto starsze funkcje hosta `LocalPlayer`, dodano `CVRContentPlacard` i wzmocniono zabezpieczenia mechanizmu przechowywania plików. |
| 4.0.2 Preview.2 | 25082814 | Zmiany dotyczą wyłącznie CCK. Budowanie światów obywa się bez serializacji w trybie Force Text, a kopiowanie danych oświetlenia działa także w przypadku scen binarnych. |
| 4.0.2 Preview.3 | 25084587 | **Zmiana niezgodna wstecznie w mechanizmie powiązań.** Przebudowa wprowadza osobne linkery świata i propa, nowe nazwy wszystkich funkcji hosta, ciągi znaków w UTF-8, uchwyty z numerem wersji, budżet czasu obliczeń, zabezpieczenia oraz powiązanie z Wasmtime skompilowane przez CVR. Wcześniej przesłaną zawartość trzeba zbudować ponownie. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Zmiana niezgodna wstecznie dla propów.** Metoda `GameObject.AddComponent` jest teraz dostępna tylko w światach. Przywrócono `RenderParams`, także wyłącznie dla światów, i poprawiono działanie `TriggerScriptEvent` z argumentem będącym obiektem. Moduł uruchomieniowy ma wersję 0.0.86. |
| 4.0.3-Preview.2-WASM | nie odnotowano | CCK 4.0.3 zachowuje dotychczasowe powiązania, a zmiany obejmują wpisy ekspresji śledzenia twarzy i ich walidację, sprawdzanie pola Update Mode komponentu Animator oraz nowe typy strumieni w komponencie Parameter Stream. Budowanie WASM jest teraz przerywane przy większej liczbie błędów. Przebudowa mechanizmu przechowywania plików dotyczy wyłącznie CCK. Moduł uruchomieniowy pozostaje w wersji 0.0.86. |

Wszystkie buildy `Preview.27-WASM.2x` wydano na gałęzi Steam `feature_wasm`. Starsze buildy pochodzą z okresu sprzed przeniesienia wydań na tę gałąź. W `Release-WASM.28` po raz pierwszy usunięto prefiks `Preview.N` z nazwy pliku (`CCK_4.0.0_Release-WASM.28.unitypackage`), rezygnując z oznaczenia wersji testowej, choć projektowanie API wciąż trwało. Od Release-WASM.35 nazwa pliku zawiera `4.0.1`, a w linii 4.0.2 powróciło oznaczenie wersji testowej, najpierw w nazwach takich jak `CCK_WASM_4.0.2_Preview.N.unitypackage`, a następnie w `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Począwszy od Release-WASM.34, deweloperzy nie publikowali dzienników zmian, więc opisy tych buildów opierają się wyłącznie na zawartości pakietów. W archiwum brakuje pakietu `Release-WASM.37`.

## Buildy klienta bez nowego pakietu CCK [#client-builds-without-a-cck]

Buildy klienta z gałęzi `feature_wasm` wymienione poniżej ogłoszono bez nowego pakietu CCK. W kolumnie CCK podano pakiet przewidziany dla każdego z nich.

| Data ogłoszenia | Identyfikator buildu | CCK | Zmiana |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Wpisy w logu dotyczące inicjalizacji WasmVM są czytelniejsze. Dodano też eksperymentalne wczytywanie modułu z pamięci podręcznej pod Wine i Protonem. Jeśli nie uda się utworzyć instancji WasmBehaviour, klient wyłącza teraz tylko ten komponent. Wcześniej wyłączał całą maszynę wirtualną. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serializacja tablic, list, typów wyliczeniowych i komponentów WasmBehaviour działa teraz tak jak w Unity. Komponenty WasmBehaviour wymagają odtąd modyfikatora `partial` i ponownej kompilacji. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Usunięto błąd, przez który `GetAllPlayers` nieprawidłowo dopisywało lokalnego gracza. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Filtrowanie komponentów i zdarzeń UnityEvent odbywa się teraz przy każdym wywołaniu `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Usunięto znaczne spowolnienie, które występowało, gdy system kontekstu skryptów opakowywał tysiące komponentów. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Przy wywołaniu metody klient sprawdza teraz, czy obiekty przekazane jako argumenty mieszczą się w wymaganym zakresie dostępu. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Gdy klient usuwa zawartość, niszczy także obiekty Unity utworzone podczas działania przez konstruktor lub `Object.Instantiate`. W drugim buildzie z tego dnia mechanizm objął również `.materials` i `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Uprawnienia powiązań można nadpisywać dla poszczególnych składowych. Poprawiono działanie `GetComponent` w kontekście właściciela Any, a powiązania `Transform` i `Camera` służące tylko do odczytu udostępniono w zakresie Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Klient uwzględnia zmiany z najnowszego buildu nocnego. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Klient uwzględnia zmiany z najnowszego buildu nocnego i przyspiesza mapowanie obiektów na indeksy w maszynie wirtualnej. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Build uwzględnia zmiany z najnowszego wydania stabilnego. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Build uwzględnia zmiany z najnowszego wydania stabilnego. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Build uwzględnia zmiany z publicznej gałęzi skryptowej. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Klient korzysta z GS2, dlatego nie pozwala dołączyć do graczy korzystających z innych gałęzi. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Klient został ponownie zbudowany z najnowszymi zmianami z gałęzi develop (GS2) i wyświetla ekran startowy Unity. |
| 2026-11-24 | nie podano | 4.0.2 Preview.3-Wasm.44 | Na potrzeby GS2 uwzględniono zmiany z `public-scripting`. Zawartość przygotowaną przed przebudową mechanizmu powiązań w 4.0.2 trzeba zbudować ponownie. |
| 2026-11-27 | nie podano | 4.0.2 Preview.3-Wasm.44 | Klient uwzględnia zmiany z najnowszego buildu nocnego i tymczasowo udostępnia powiązania WASM z Unity 2022 dla wszystkich elementów usuniętych przy przejściu klienta na Unity 6. |

## Uwagi [#notes]

Sekcje oznaczone jako **Wpis deweloperów** przytaczają ogłoszenia z kanału zamkniętych testów CVR w brzmieniu z czasu wydania poszczególnych buildów. Projekt WASM CCK nie ma oficjalnego pliku z dziennikiem zmian, więc te ogłoszenia są jedynym chronologicznym zapisem wydań.

Oznaczenia **[zweryfikowano]**, **[nieopublikowane]** i **[sprostowanie]** wyróżniają ustalenia z analizy udostępnionych pakietów oraz aktualnego buildu gry, które nie pochodzą z wpisów deweloperów. Gdy ogłoszenie odbiega od zawartości buildu, opis oddaje rzeczywiste działanie i wskazuje rozbieżność. Klucze gałęzi Steam pominięto celowo, a nazwy gałęzi (`WASM`, `NAK`, `feature_wasm`) i identyfikatory buildów zachowano.

## Powiązane strony [#related]

[Konwencje API](../api-conventions.md) opisują API w formie, jaką przyjęło po tych przebudowach. Strona [Architektura](../architecture.md) przedstawia obecne środowisko uruchomieniowe, a [walidator](../validator.mdx) pozwala interaktywnie sprawdzić skrypt na podstawie aktualnego stanu powiązań.
