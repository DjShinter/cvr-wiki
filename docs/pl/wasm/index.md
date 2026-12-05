---
title: Pisanie skryptów WASM
description: Jak ChilloutVR uruchamia skrypty C# jako izolowane moduły WebAssembly w Wasmtime i gdzie znajdziesz opis architektury, zasady pisania skryptów, uprawnienia, dokumentację API i przykłady.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR uruchamia twoje skrypty C# jako moduły WebAssembly w osadzonym środowisku uruchomieniowym Wasmtime. CCK kompiluje je za pomocą narzędzi NativeAOT z .NET 10 w wersji zapoznawczej oraz WASI SDK 25. Klient wczytuje jeden moduł na główny obiekt zawartości, czyli jeden na świat, rekwizyt lub awatara. Światy mają dostęp do całego API. W rekwizytach i awatarach zakres API jest mniejszy i nie obejmuje tworzenia obiektów, ustawień globalnych ani usług świata.

Ta sekcja opisuje CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) oraz kompilację gry z gałęzi public-scripting z 2026-11-28 (identyfikator kompilacji 27001621).

> Zawartość ze skryptami WASM działa już na gałęzi public-scripting, która podąża za wydaniem stabilnym, oraz na gałęzi public-nightly. CCK z obsługą WASM, potrzebny do jej kompilacji, nadal przechodzi zamknięte testy. Skrypty WASM mają docelowo zastąpić skrypty Lua w CVR. Zakres API i narzędzia do kompilacji wciąż zmieniają się między wydaniami CCK.

## Skrypty światów, rekwizytów i awatarów

| | Świat | Rekwizyt | Awatar |
| --- | --- | --- | --- |
| Linker hosta | Linker świata | Linker rekwizytów | Linker rekwizytów |
| Budżet czasu wykonywania na wywołanie | od 10 do 200 ms | od 2 do 50 ms | od 2 do 50 ms |
| Tworzenie obiektów (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Tak | Nie | Nie |
| Globalne ustawienia renderowania, fizyki, czasu i jakości | Tak | Nie | Nie |
| `Input`, shadery obliczeniowe, `Graphics` | Tak | Nie | Nie |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Tak | Nie | Nie |
| API Player, Prop, Portal, Networking i LocalPlayer | Tak | Tak | Tylko składowe bez sprawdzania dostępu (metody odczytu i `Networking`) |
| Składowe Unity ze sprawdzaniem dostępu (prawie wszystkie, w tym `transform.position`) | Tak | Tak, dla obiektów docelowych, do których skrypt ma dostęp | Nie, zgłaszają wyjątek |
| Kontekst właściciela | `Any` | `Self` u gracza, który przywołał obiekt, `Other` u pozostałych | `None` w tej kompilacji |

Wywołanie funkcji dostępnej tylko w świecie kompiluje się i wczytuje w skrypcie rekwizytu lub awatara, ale nic nie robi. Awatary mają dodatkowe ograniczenie. W bieżącej kompilacji gry skrypt awatara zgłasza wyjątek przy każdej składowej sprawdzającej dostęp. W Unity dotyczy to wszystkich składowych z wyjątkiem `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`. W skryptach awatarów działa około 137 składowych udostępnianych przez powiązania, głównie metody odczytu CVR. Szczegóły znajdziesz na stronach [Architektura](architecture.md) i [Uprawnienia](permissions.md).

Jeśli piszesz skrypt rekwizytu, zacznij od [poradnika pisania skryptów rekwizytów](/wasm/prop-scripting/). Dowiesz się, co może wywołać rekwizyt, jak celować i rzutować promień z punktu widzenia gracza, jak odczytywać kliknięcia i które wywołania nic nie robią ani nie zgłaszają błędu.

## Zanim zaczniesz pisać kod

Część składowych Unity nie ma powiązań albo działa tylko w światach. Nadal możesz skompilować odwołania do tych składowych, ale zwrócą `0`, `false`, wektor zerowy albo uchwyt różny od `null`, który zawiedzie przy pierwszym użyciu. Żaden z tych przypadków nie zostawia błędu w logu. Zanim użyjesz składowej, sprawdź ją w [dokumentacji typów](/wasm/api/types/) lub w [wykazie powiązań](/wasm/api/bindings-surface/). Przeczytaj też stronę o swoim typie zawartości, bo Unity może się tu zachowywać inaczej niż zwykle. W tabeli znajdziesz przypadki, w których najczęściej mylą się twórcy i asystenci AI.

| Pytanie | Odpowiedź dla bieżącej kompilacji gry |
| --- | --- |
| Czy rekwizyt może odczytać sygnały z myszy lub klawiatury? | `UnityEngine.Input` działa tylko w światach. Użyj `CVR.CVRInput`. W trybie desktopowym lewy przycisk myszy to `InteractRight`, a prawy to `GripRight`. Zobacz [Sterowanie w CVR](/wasm/api/cvr-input/). |
| Czy `OnMouseDown` i inne zdarzenia `OnMouse*` są wywoływane? | Nie, w żadnym typie zawartości. Zobacz [Zdarzenia](/wasm/events/). |
| Czy rekwizyt może rzutować promień? | Tak. Wszystkie zapytania `Physics` mają powiązania dla rekwizytów, w tym przeciążenia z `Ray` i warianty z `QueryTriggerInteraction`. Jedynie ustawianie `Physics.gravity` jest zastrzeżone dla światów. |
| Skąd rekwizyt ma celować? | Użyj `Camera.main` (tylko do odczytu) albo, gdy kamera jest niedostępna, `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Kto wykonuje kod obsługi sterowania? | Każdy klient uruchamia skrypt. Obsługuj sygnały sterowania tylko wtedy, gdy `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Ten warunek jest spełniony tylko u gracza, który przywołał obiekt. |
| Czy rekwizyt może tworzyć obiekty lub dodawać komponenty? | Nie. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` i wszystkie konstruktory tekstur to w rekwizycie puste implementacje. Umieść potrzebne obiekty i komponenty w rekwizycie, a potem włączaj je i wyłączaj. Nadal możesz tworzyć małe obiekty przechowujące wartości, takie jak `new MaterialPropertyBlock()` i `new Keyframe(...)`. |
| Co może wywołać skrypt awatara? | Tylko składowe bez sprawdzania dostępu. Są to metody odczytu CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` i metody odczytu `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` oraz `Debug.Log*`. Pozostałe składowe, w tym `transform.position` i `SetActive`, zgłaszają `WasmAccessDeniedException` w bieżącej kompilacji gry. `GetOwnerContext()` zwraca `None`, a wiadomości z kopii skryptu uruchomionej u gracza używającego awatara nie docierają do innych klientów. Logikę z efektami widocznymi w grze lub korzystającą z sieci umieść w dołączonym rekwizycie. Zobacz [Przełączanie akcesorium](/wasm/examples/avatar/accessory-toggle/). |
| Czy `Rigidbody.velocity` działa? | Nie. Bieżąca kompilacja gry usunęła powiązania dla nazw z Unity 2022, które moduł CCK nadal udostępnia (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` i około 110 innych). Nazwy z Unity 6, takie jak `linearVelocity`, też nie mają powiązań. Wywołania kompilują się, ale nic nie robią i zwracają wartości domyślne, również w światach. Odczytaj prędkość przez `rb.GetPointVelocity(rb.worldCenterOfMass)` i zmień ją przez `AddForce(..., ForceMode.VelocityChange)`. Zobacz [Niedostępne elementy API](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Czy skrypt może sterować komponentem CVR Wheel Hub Controller? | Pośrednio. Komponenty pojazdów z CCK nie mają powiązań WASM. Przekazuj im sygnały sterowania przez komponent Animator, odczytuj prędkość przez CVR Parameter Stream albo samodzielnie steruj `WheelCollider`. Zobacz [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Czy świat może zapisywać pliki? | Tak, przez `FileStorage`, gdy użytkownik przyzna `FileStorageApiAllowed`. W bieżącej kompilacji gry utworzenie pliku wymaga też `FileStorageReadRawFiles`. Tryb testowy w edytorze używa nowszego kodu zapisu plików, w którym ten problem nie występuje. Zobacz [Przechowywanie plików](/wasm/file-storage/#differences-in-the-current-game-build). |
| Czy gracze dołączający później otrzymują wcześniejsze wiadomości sieciowe? | Nie. Poproś właściciela o aktualny stan w `Start`. Zobacz [Komunikacja sieciowa](/wasm/networking/). |

## Czytanie stron jako zwykłego tekstu

Kopię strony w formacie Markdown znajdziesz pod jej adresem z dopisanym `.md`, na przykład https://cvr.wiki/wasm/events.md lub https://cvr.wiki/wasm/prop-scripting.md. Żądanie pod zwykły adres z nagłówkiem `Accept: text/markdown` zwraca tę samą kopię. https://cvr.wiki/llms.txt zawiera listę wszystkich stron, a https://cvr.wiki/wasm/llms-full.txt i https://cvr.wiki/wasm/api/llms-full.txt zbierają całe sekcje w osobnych plikach. Przydaje się to, gdy narzędzie zwraca tylko streszczenie wyrenderowanej strony albo pomija bloki kodu.

## Układ sekcji

### Na początek

W poradniku [Pierwszy skrypt WASM](/wasm/quickstart/) uruchomisz w pięć minut skrypt „Hello, world!”. Jeśli chcesz skorzystać z pomocy narzędzia AI, przeczytaj [Pisanie skryptów z pomocą AI](/wasm/ai-assisted-authoring/) i użyj [Generatora promptów](/wasm/prompt-builder/).

### Pojęcia

| Strona | Zawartość |
| --- | --- |
| [Konwencje API](/wasm/api-conventions/) | API oparte na metodach, przestrzenie nazw, nazewnictwo. |
| [Architektura](/wasm/architecture/) | Integracja Wasmtime, linkery światów i rekwizytów, jeden obiekt Store na główny obiekt zawartości. |
| [Cykl życia skryptu](/wasm/runtime-lifecycle/) | Wczytywanie, tworzenie instancji, przekazywanie zdarzeń i zwalnianie zasobów. |
| [Pisanie skryptów](/wasm/authoring/) | Dziedziczenie po `WasmBehaviour`, wykrywanie zdarzeń, `CCKWasmProjectDescriptor`. |
| [Zdarzenia](/wasm/events/) | Zdarzenia Unity, fizyki i gry. |
| [Uprawnienia](/wasm/permissions/) | Podział linkerów, sprawdzanie właściciela i zakresu. |
| [Uprawnienia świata](/wasm/world-permissions/) | Możliwości wymagające zgody użytkownika (tożsamość, przechowywanie plików, domeny HTTP). |
| [Serializacja](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]`, wartości domyślne. |
| [Limity](/wasm/limits/) | Budżet czasu wykonywania, zabezpieczenia i limity miejsca. |
| [Przepinanie zdarzeń Unity](/wasm/unity-events-rewiring/) | Jak `Button.onClick` trafia do twojego skryptu. |

Gdy coś pójdzie nie tak, zajrzyj na strony [Rozwiązywanie problemów](/wasm/troubleshooting/), [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/) oraz [Walidator](/wasm/validator/). Jeśli masz doświadczenie z VRChat, przeczytaj [Odpowiedniki funkcji UdonSharp](/wasm/udonsharp-mapping/).

### Kompilacja

[Proces kompilacji](/wasm/build-pipeline/) opisuje generowany plik `WasmModule.csproj`, krok `dotnet publish` i instalowanie narzędzi wtedy, gdy są potrzebne.

### Wejście i wyjście

[Komunikacja sieciowa](/wasm/networking/) opisuje `SendType`, grupowanie wiadomości, budżety i skrypty diagnostyczne, a [Przechowywanie plików](/wasm/file-storage/) wyjaśnia, jak działa osobny dla każdego świata magazyn plików w układzie klucz-wartość i jakie ma limity.

### Wydajność

Na stronie [Wydajność](/wasm/performance/) przeczytasz o koszcie wywołań między hostem a gościem, pamięci podręcznej, grupowaniu operacji i ograniczaniu przydziałów pamięci.

### Dokumentacja API

Zacznij od strony [Przegląd API](/wasm/api/).

| Strona | Zawartość |
| --- | --- |
| [Wykaz powiązań](/wasm/api/bindings-surface/) | Wszystkie typy Unity z powiązaniami, ze wskazaniem typów dostępnych tylko w światach. |
| [Funkcje hosta CVR](/wasm/api/cvr-bindings/) | Moduł importu `CVR` (`Player_fn_GetUserId_1` i podobne funkcje). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Ruch i fizyka lokalnego gracza. |
| [Zakres API UnityEngine](/wasm/api/unity-surface/) | Jak powstają powiązania Unity, jak są podzielone i jakim podlegają zabezpieczeniom. |
| [Niedostępne elementy API](/wasm/api/not-exposed/) | Czego nie udostępnia izolowane środowisko i z czego możesz skorzystać w zamian. |

### Przykłady

W [spisie przykładów](/wasm/examples/) znajdziesz zestawy materiałów dla [awatarów](/wasm/examples/avatar/), [rekwizytów](/wasm/examples/prop/) i [światów](/wasm/examples/world/) oraz [skrypty przeniesione z UdonSharp](/wasm/examples/ports/). Skrypty innych twórców znajdziesz w sekcji [Przykłady od społeczności](/wasm/community-examples/).

## Źródła

W grze środowisko uruchomieniowe hosta znajduje się w przestrzeni nazw `WasmScripting` w `Assembly-CSharp.dll` (maszyna wirtualna, powiązania i zabezpieczenia) oraz w `ABI_RC.Systems.WasmScripting` (połączenie z mechanizmem wczytywania zawartości i strona uprawnień). Wygenerowane powiązania Unity znajdziesz w `WasmScripting.Bindings.*`.

W CCK kod edytora i kompilacji trafia do `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Odpowiednik środowiska uruchomieniowego, atrybuty, typy wyliczeniowe, puste implementacje i powiązania trafiają do `Assembly-CSharp.dll`, głównie do przestrzeni nazw `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` i `CVR`.

Wasmtime jest dostarczany z CCK w folderze `Assets/CVR.CCK.Wasm/Wasmtime/` jako `CVR.Wasmtime.dll` wraz z natywnymi bibliotekami dla `win-x64` i `android-aarch64`.
