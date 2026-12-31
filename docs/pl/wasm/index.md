---
title: Skrypty WASM
description: "Skrypty WASM w ChilloutVR: czym są, możliwości skryptów światów, propów i avatarów, częste nieporozumienia oraz odsyłacze do poradników, API i przykładów."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

WASM pozwala dodawać skrypty C# do światów, propów i avatarów. Skrypt oparty na `WasmBehaviour` pisze się podobnie jak skrypt Unity oparty na `MonoBehaviour`. Podczas budowania CCK kompiluje wszystkie skrypty danej zawartości do modułu WebAssembly, a gra uruchamia ten moduł w środowisku izolowanym u każdego klienta, który wczytuje zawartość.

Cała dokumentacja w tej sekcji odpowiada wersji CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) i buildowi gry public-scripting z 2026-12-31 (build 27800895).

> Stan prac: zawartość ze skryptami WASM działa już w gałęzi public-scripting, aktualizowanej zgodnie z wydaniem stabilnym, oraz w gałęzi public-nightly. Wersja CCK z obsługą WASM, potrzebna do budowania takiej zawartości, nadal jest w zamkniętych testach. WASM ma docelowo zastąpić obsługę skryptów Lua w CVR, a API i narzędzia kompilacji wciąż zmieniają się między wydaniami CCK.

## Skrypty światów, propów i avatarów [#world-prop-and-avatar-scripts]

| | Świat | Prop | Avatar |
| --- | --- | --- | --- |
| Maksymalny czas pojedynczego wywołania | 200 ms | 50 ms | 50 ms |
| Modyfikowanie obiektów w zawartości, do której należy skrypt | Tak | Tak | Nie, w bieżącym buildzie gry zgłasza wyjątek |
| Odczyt danych innych obiektów, graczy i propów | Tak | Tak | Tylko przez metody odczytu CVR, które nie sprawdzają dostępu |
| Tworzenie obiektów (`Instantiate`, `new GameObject`, `new Material`, metoda Unity `AddComponent`) | Tak | Nie | Nie |
| Dodawanie własnych klas skryptów przez `AddComponent<T>()` | Nie, w bieżącym buildzie gry zgłasza wyjątek | Nie, zgłasza wyjątek | Nie |
| Ustawienia globalne (renderowanie, fizyka, czas, jakość), `Input`, shadery obliczeniowe | Tak | Nie | Nie |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Tak | Nie | Nie |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Tak | Tak | Tylko większość metod odczytu oraz `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` u każdego klienta | `Self` u klienta gracza, który przywołał propa, `Other` u pozostałych | `None` |

Wywołanie funkcji dostępnej wyłącznie w światach nie zakłóca kompilacji ani wczytywania skryptu propa lub avatara. Podczas działania skryptu takie wywołanie nie wykonuje żadnej operacji i zwraca wartość domyślną. Skrypty avatarów podlegają jeszcze większym ograniczeniom. W bieżącym buildzie gry każda składowa sprawdzająca dostęp zgłasza w nich wyjątek, co dotyczy niemal wszystkich składowych Unity, nawet `transform.position` i `Time.deltaTime`. Zasady opisano na stronach [Działanie skryptów](architecture.md) oraz [Uprawnienia i kontrola dostępu](permissions.md).

Pracę nad skryptem propa zacznij od [poradnika pisania skryptów propów](/wasm/prop-scripting/). Opisuje on dostępne wywołania, celowanie i rzutowanie promieni z perspektywy gracza, odczyt kliknięć oraz wywołania, które nie dają efektu i nie zgłaszają błędu.

## Dostępność API w skryptach [#before-you-write-code]

Nie wszystkie składowe Unity są dostępne, a ich brak może ujawnić się na dwa sposoby. Użycie składowej, której nie zawiera moduł CCK, uniemożliwia zbudowanie zawartości, najczęściej z błędem `CS1061`, `CS0117`, `CS0103` lub `CS0246`. Jeśli składowa kompiluje się, ale nie działa w danym typie zawartości, jak w przypadku wywołania dostępnego wyłącznie w światach ze skryptu propa, błąd pozostaje niewidoczny. Składowa zwraca `0`, `false`, wektor zerowy, `null` lub referencję do obiektu, która mimo wartości innej niż `null` zawodzi już przy pierwszej próbie użycia. W żadnym z tych przypadków w logu nie pojawia się błąd. Przed użyciem składowej sprawdź jej dostępność na odpowiedniej stronie [dokumentacji typów](/wasm/api/types/) lub w [wykazie powiązań](/wasm/api/bindings-surface/). Tabela przedstawia przypadki, które najczęściej sprawiają trudność twórcom i asystentom AI.

| Pytanie | Odpowiedź dla bieżącego buildu gry |
| --- | --- |
| Czy prop może odczytywać stan myszy lub klawiatury? | Nie przez `UnityEngine.Input`, które jest dostępne tylko w światach. Użyj `CVR.CVRInput`. W trybie desktopowym lewemu przyciskowi myszy odpowiada `InteractRight`, a prawemu `GripRight`. Zobacz [Sterowanie w CVR](/wasm/api/cvr-input/). |
| Czy gra wywołuje `OnMouseDown` i pozostałe zdarzenia `OnMouse*`? | Nie, w żadnym typie zawartości. Zobacz [Zdarzenia](/wasm/events/#mouse-events). |
| Czy skrypt propa może rzutować promienie? | Tak. Wszystkie zapytania `Physics` mają powiązania dostępne w propach, w tym przeciążenia z `Ray` oraz `QueryTriggerInteraction`. Tylko ustawianie `Physics.gravity` jest zastrzeżone dla światów. |
| Z jakiego punktu prop celuje? | Z punktu wyznaczonego przez `Camera.main` (dostępne tylko do odczytu) lub zastępczo przez `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Który klient wykonuje kod obsługi sterowania? | Każdy klient uruchamiający skrypt. W przypadku świata wszyscy klienci, w przypadku propa ci, u których zezwala na to filtr zawartości Scripts. W skrypcie propa obsługuj sygnały sterowania tylko wtedy, gdy spełniony jest warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Jest on prawdziwy wyłącznie u gracza, który przywołał propa. W świecie `GetOwnerContext()` zwraca `Any` u każdego klienta, więc każdy klient powinien odczytywać sygnały sterowania lokalnego gracza i przesyłać pozostałym klientom potrzebne dane. |
| Czy skrypt propa może tworzyć obiekty lub dodawać komponenty? | Nie może tworzyć obiektów Unity. Wywołania `Instantiate`, `AddComponent` dla komponentów Unity, `new GameObject()`, `new Material(...)`, `new Mesh()` i konstruktorów tekstur nie wykonują żadnej operacji w propie. Umieść wszystkie potrzebne elementy w propie, a potem je włączaj i wyłączaj. Działają niewielkie obiekty przechowujące wartości, na przykład `new MaterialPropertyBlock()` i `new Keyframe(...)`, a także `new PhysicMaterial()` oraz przeciążenie `new Texture2D(...)` z ośmioma argumentami. Dodanie własnej klasy skryptu przez `AddComponent<T>()` również zgłasza wyjątek w bieżącym buildzie gry (działa tylko w trybie testowym CCK w edytorze), więc dodaj skrypt do obiektu w Unity, w razie potrzeby pozostaw go wyłączony i włącz za pomocą `enabled`. |
| Z których składowych może korzystać skrypt avatara? | Tylko ze składowych, które nie sprawdzają dostępu. Są to metody odczytu CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` oraz metody odczytu `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` i `Debug.Log*`. Wszystkie pozostałe zgłaszają wyjątek, w tym `transform.position`, `SetActive`, `Time.deltaTime` i `Player.GetUsername()`. Umieść logikę odpowiedzialną za widoczne efekty lub komunikację sieciową w dołączonym propie. Zobacz [Skrypty avatarów](/wasm/permissions/#avatar-scripts) i [Przełączanie akcesorium](/wasm/examples/avatar/accessory-toggle/). |
| Czy można przechwycić `WasmAccessDeniedException`? | Nie. Każdy błąd z gry trafia do skryptu jako `WasmScripting.WasmRemoteException` z komunikatem gry. Przechwyć `Exception` i odczytaj komunikat. Zobacz [Wyjątki zgłaszane przez skrypt](/wasm/architecture/#when-your-script-throws). |
| Czy `[WasmSerialized]` zachowuje wartość między sesjami? | Nie. Przenosi jedynie wartość z edytora do buildu. Żadne zmiany wprowadzone podczas działania skryptu nie zostają zapisane. Skrypt świata może zapisywać dane przez `FileStorage`. Zobacz [Serializacja](/wasm/serialization/). |
| Czy działa `Rigidbody.velocity`? | Tak, w światach i propach pod nazwą z Unity 2022. Używaj `velocity`, `drag` i `angularDrag`. Moduł CCK nie zawiera nazw z Unity 6, czyli `linearVelocity`, `linearDamping` i `angularDamping`, więc ich użycie powoduje błąd `CS1061`. Gra kieruje wywołania korzystające ze starych nazw do składowych Unity 6. W ten sam sposób działają `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` i około 60 innych składowych. Jak w przypadku każdej metody zapisu, do zmiany wartości obiekt docelowy musi należeć do tej samej zawartości co skrypt. Zobacz [Niedostępne elementy API](/wasm/api/not-exposed/#unity-2022-names). |
| Czy skrypt może sterować komponentem CVR Wheel Hub Controller? | Nie bezpośrednio, ponieważ komponenty pojazdów z CCK nie mają powiązań WASM. Przekazuj do nich sygnały sterowania przez komponent Animator, odczytuj prędkość przez komponent CVR Parameter Stream lub steruj bezpośrednio komponentem `WheelCollider`. Zobacz [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Czy prop może ustawiać właściwości komponentu `AudioSource`, takie jak `priority` lub `spatialize`? | Nie. Obie metody zapisu są dostępne wyłącznie w światach i nie wykonują żadnej operacji w propie, choć odczyt tych właściwości działa. Metoda `SetSpatializerFloat` nie wykonuje żadnej operacji w żadnym typie zawartości i zwraca `false`. Do kształtowania dźwięku propa użyj `spatialBlend`, `spread`, `minDistance` i `maxDistance`. Zobacz [Niedostępne elementy API](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Czy skrypt świata może zapisywać pliki? | Tak, przez `FileStorage`, gdy gracz przyzna uprawnienie `FileStorageApiAllowed`. W bieżącym buildzie gry utworzenie pliku wymaga również `FileStorageReadRawFiles`, a tryb testowy edytora korzysta z nowszego kodu obsługi plików, przez co problem pozostaje niewidoczny. Zobacz [Przechowywanie plików](/wasm/file-storage/#differences-in-the-current-game-build). |
| Czy gracze dołączający później otrzymują wcześniejsze wiadomości sieciowe? | Nie. Poproś klienta zarządzającego stanem o jego bieżącą wartość w `Start`. Zobacz [Komunikacja sieciowa](/wasm/networking/). |

## Strony w formacie Markdown [#reading-these-pages-as-plain-text]

Każda strona ma wersję Markdown pod tym samym adresem z dopisanym `.md`, na przykład https://cvr.wiki/wasm/events.md lub https://cvr.wiki/wasm/prop-scripting.md. Tę samą wersję serwer zwraca dla zwykłego adresu, jeśli żądanie zawiera nagłówek `Accept: text/markdown`. Plik https://cvr.wiki/llms.txt zawiera wykaz wszystkich stron, a pliki https://cvr.wiki/wasm/llms-full.txt i https://cvr.wiki/wasm/api/llms-full.txt zawierają po jednej kompletnej sekcji. Te wersje przydają się, gdy narzędzie zwraca jedynie streszczenie wyrenderowanej strony lub pomija bloki kodu.

## Przewodnik po dokumentacji WASM [#how-this-section-is-organized]

### Pierwsze kroki [#start-here]

Poradnik [Pierwszy skrypt WASM](/wasm/quickstart/) pokazuje, jak w kilka minut uruchomić skrypt „Hello, world!”. Do pracy z pomocą narzędzia AI skorzystaj z poradnika [Pisanie skryptów z pomocą AI](/wasm/ai-assisted-authoring/) oraz [generatora promptów](/wasm/prompt-builder/).

### Podstawowe pojęcia [#concepts]

| Strona | Zakres |
| --- | --- |
| [Konwencje API WASM](/wasm/api-conventions/) | Metody odczytu i zapisu (Get i Set), przestrzenie nazw do zaimportowania, listy zwracane jako kopie, składowe o zmienionych nazwach. |
| [Działanie skryptów](/wasm/architecture/) | Jeden moduł na element zawartości, referencje do obiektów, budżet czasu obliczeń i wyjątki. |
| [Cykl życia skryptu](/wasm/runtime-lifecycle/) | Kolejność wczytywania, zdarzenia klatek, klienci uruchamiający kod, usuwanie i ponowne wczytywanie. |
| [Pisanie skryptów](/wasm/authoring/) | Zasady dotyczące klas skryptów, współpraca skryptów i symbole preprocesora. |
| [Zdarzenia](/wasm/events/) | Wszystkie zdarzenia wraz z sygnaturami, momentem wywołania oraz informacją, u których klientów są wywoływane. |
| [Uprawnienia i kontrola dostępu](/wasm/permissions/) | Zawartość, do której należy skrypt, wywołanie dostępne tylko dla właściciela, odrzucane wywołania i ograniczenia avatarów. |
| [Uprawnienia świata](/wasm/world-permissions/) | Okno, w którym gracz udziela zgody na dostęp do identyfikatorów użytkowników, przechowywanie plików i żądania internetowe. |
| [Serializacja](/wasm/serialization/) | Wartości z panelu Inspector przekazywane do pól skryptu, obsługiwane typy i pola UnityEvent. |
| [Limity skryptów WASM](/wasm/limits/) | Budżet czasu obliczeń, zabezpieczenia i limity miejsca. |
| [Przepinanie wywołań zdarzeń Unity](/wasm/unity-events-rewiring/) | Wywoływanie metod skryptu przez przyciski, przełączniki, suwaki i komponenty CVR Interactable. |

W razie problemów skorzystaj ze stron [Rozwiązywanie problemów](/wasm/troubleshooting/) i [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/) oraz z [walidatora](/wasm/validator/). Przy przejściu z VRChat przeczytaj [Odpowiedniki funkcji UdonSharp](/wasm/udonsharp-mapping/).

### Budowanie modułu [#build]

[Budowanie](/wasm/build-pipeline/) wyjaśnia, co dzieje się po naciśnięciu przycisku Build & Test lub Build & Upload, co jest instalowane przy pierwszym budowaniu, jak odczytywać błędy budowania oraz jakie ustawienia zawiera deskryptor projektu.

### Wejście i wyjście [#io]

[Komunikacja sieciowa](/wasm/networking/) omawia `SendType`, grupowanie wiadomości, budżety i skrypty diagnostyczne, a strona [Przechowywanie plików](/wasm/file-storage/) opisuje pliki przechowywane osobno dla każdego świata i obowiązujące w nim limity miejsca.

### Wydajność [#performance]

Strona [Wydajność](/wasm/performance/) omawia koszt wywołań funkcji gry, korzystanie z pamięci podręcznej, grupowanie operacji i ograniczanie przydziałów pamięci.

### Dokumentacja API [#api-reference]

Lekturę dokumentacji zacznij od strony [Przegląd API](/wasm/api/).

| Strona | Zakres |
| --- | --- |
| [Wykaz powiązań](/wasm/api/bindings-surface/) | Wszystkie typy Unity z powiązaniami, z oznaczeniem typów dostępnych wyłącznie w światach. |
| [API CVR](/wasm/api/cvr-bindings/) | Wszystkie wywołania API CVR wraz z obsługiwanymi typami zawartości i regułami dostępu. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Ruch lokalnego gracza i jego interakcje z fizyką. |
| [Zakres API UnityEngine](/wasm/api/unity-surface/) | Składowe Unity, dla których istnieją powiązania, oraz składowe dostępne tylko w światach. |
| [Niedostępne elementy API](/wasm/api/not-exposed/) | Ograniczenia środowiska izolowanego i dostępne zamienniki. |

### Przykłady [#examples]

[Spis przykładów](/wasm/examples/) obejmuje zestawy przykładów według kontekstu dla [avatarów](/wasm/examples/avatar/), [propów](/wasm/examples/prop/) i [światów](/wasm/examples/world/) oraz [porty skryptów UdonSharp](/wasm/examples/ports/). Skrypty innych twórców zebrano w sekcji [Przykłady od społeczności](/wasm/community-examples/).
