---
title: Skrypty WASM
description: Skrypty C# uruchamiane w ChilloutVR jako izolowane moduły WebAssembly w Wasmtime oraz przewodnik po architekturze, pisaniu skryptów, uprawnieniach, API i przykładach.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

CVR uruchamia skrypty C# jako moduły WebAssembly w osadzonym środowisku Wasmtime. CCK kompiluje je przy użyciu NativeAOT z wersji zapoznawczej .NET 10 oraz WASI SDK 25, a klient wczytuje po jednym module na obiekt główny zawartości, czyli na każdy świat, prop lub avatar. Pełne API jest dostępne w światach. W propach i avatarach jego zakres jest węższy i nie obejmuje tworzenia obiektów, ustawień globalnych ani usług świata.

Dokumentacja w tej sekcji dotyczy CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) oraz buildu gry (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów).

> Zawartość ze skryptami WASM działa już w gałęzi public-scripting, która jest aktualizowana zgodnie z wydaniem stabilnym, oraz w gałęzi public-nightly. Wersja CCK z obsługą WASM, potrzebna do zbudowania tej zawartości, wciąż jest w zamkniętych testach. WASM ma docelowo zastąpić obsługę skryptów Lua w CVR, a zakres API i narzędzia kompilacji nadal zmieniają się między wydaniami CCK.

## Skrypty światów, propów i avatarów [#world-prop-and-avatar-scripts]

| | Świat | Prop | Avatar |
| --- | --- | --- | --- |
| Linker hosta | Linker świata | Linker propa | Linker propa |
| Budżet czasu obliczeń na wywołanie | od 10 do 200 ms | od 2 do 50 ms | od 2 do 50 ms |
| Tworzenie obiektów (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` i większość przeciążeń `new Texture2D`) | Tak | Nie | Nie |
| Globalne ustawienia renderowania, fizyki, czasu i jakości | Tak | Nie | Nie |
| `Input`, shadery obliczeniowe, `Graphics` (z wyjątkiem jednego przeciążenia `DrawMeshInstanced`) | Tak | Nie | Nie |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Tak | Nie | Nie |
| API Player, Prop, Portal, Networking i LocalPlayer | Tak | Tak | Tylko składowe, które nie sprawdzają dostępu (metody odczytu i `Networking`) |
| Składowe Unity sprawdzające dostęp (prawie wszystkie, w tym `transform.position`) | Tak | Tak, dla obiektów, do których skrypt ma dostęp | Wywołanie zgłasza wyjątek |
| Kontekst właściciela | `Any` | `Self` u gracza, który przywołał propa, `Other` u pozostałych | `None` w tym buildzie |

Wywołanie funkcji dostępnej tylko w światach nie zakłóca kompilacji ani wczytywania skryptu propa lub avatara, a podczas działania skryptu nie daje żadnego efektu. Avatary podlegają dodatkowym ograniczeniom. W bieżącym buildzie gry wywołanie z takiego skryptu każdej składowej sprawdzającej dostęp zgłasza wyjątek. Dotyczy to wszystkich składowych Unity poza `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`. W skryptach avatarów działa około 137 składowych udostępnianych przez powiązania, głównie metod odczytu CVR. Szczegóły opisano na stronach [Architektura WASM](architecture.md) i [Uprawnienia i kontrola dostępu](permissions.md).

Pracę nad skryptem propa zacznij od [poradnika pisania skryptów propów](/wasm/prop-scripting/). Poradnik opisuje dostępne wywołania, celowanie i rzutowanie promieni z perspektywy gracza, odczyt kliknięć oraz przypadki, w których wywołanie nie daje efektu i nie zgłasza błędu.

## Dostępność API w skryptach [#before-you-write-code]

Część składowych Unity nie ma powiązań, a część działa wyłącznie w światach. Niedostępność składowej nie powoduje błędu kompilacji. Jej wywołanie zwraca `0`, `false`, wektor zerowy lub uchwyt inny niż `null`, którego już przy pierwszej próbie nie da się użyć. W żadnym z tych przypadków w logu nie pojawia się błąd. Przed użyciem składowej sprawdź jej dostępność na odpowiedniej stronie [dokumentacji typów](/wasm/api/types/) lub w [wykazie powiązań](/wasm/api/bindings-surface/). Przeczytaj też stronę poświęconą danemu typowi zawartości, ponieważ poszczególne składowe mogą działać inaczej niż w zwykłym skrypcie Unity. Tabela przedstawia przypadki, które najczęściej wprowadzają w błąd twórców i asystentów AI.

| Pytanie | Odpowiedź dla bieżącego buildu gry |
| --- | --- |
| Czy prop może odczytywać stan myszy i klawiatury? | `UnityEngine.Input` jest dostępne wyłącznie w światach, więc użyj `CVR.CVRInput`. W trybie desktopowym lewemu przyciskowi myszy odpowiada `InteractRight`, a prawemu `GripRight`. Zobacz [Sterowanie w CVR](/wasm/api/cvr-input/). |
| Czy gra wywołuje `OnMouseDown` i pozostałe zdarzenia `OnMouse*`? | Gra nie wywołuje tych zdarzeń w żadnym typie zawartości. Zobacz [Zdarzenia](/wasm/events/). |
| Czy skrypt propa może rzutować promienie? | Tak, w propach działają wszystkie zapytania `Physics`, w tym przeciążenia z `Ray` i warianty z `QueryTriggerInteraction`. Jedynie ustawianie `Physics.gravity` jest zastrzeżone dla światów. |
| Z jakiego punktu skrypt propa może celować? | Użyj `Camera.main`, dostępnej tylko do odczytu, a jeśli kamera jest niedostępna, wywołaj `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Który klient wykonuje kod obsługi sterowania? | Skrypt działa u każdego klienta, więc obsługuj sygnały sterowania tylko wtedy, gdy zachodzi warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Spełnia go wyłącznie klient gracza, który przywołał propa. |
| Czy skrypt propa może tworzyć obiekty lub dodawać komponenty? | `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` oraz konstruktory tekstur mają w propach puste implementacje. Umieść więc wszystkie potrzebne obiekty i komponenty w propie, a podczas działania skryptu włączaj je i wyłączaj. Nadal da się tworzyć niewielkie obiekty przechowujące wartości, na przykład przez `new MaterialPropertyBlock()` i `new Keyframe(...)`. W propach działają też `new PhysicMaterial()` oraz przeciążenie `new Texture2D(...)` z ośmioma argumentami, dla których gra udostępnia powiązania przez importy zapewniające zgodność z Unity 2022. |
| Z których składowych może korzystać skrypt avatara? | Działają tylko składowe, które nie sprawdzają dostępu. Są to metody odczytu CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` i metody odczytu `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` oraz `Debug.Log*`. W bieżącym buildzie gry wywołanie którejkolwiek z pozostałych składowych, w tym `transform.position` i `SetActive`, zgłasza `WasmAccessDeniedException`. Ponieważ `GetOwnerContext()` zwraca `None`, a wiadomości z kopii skryptu działającej u gracza korzystającego z avatara nie docierają do innych klientów, umieść logikę odpowiedzialną za widoczne efekty lub komunikację sieciową w dołączonym propie. Zobacz [Przełączanie akcesorium](/wasm/examples/avatar/accessory-toggle/). |
| Czy działa `Rigidbody.velocity`? | Tak, w światach i propach. Gra rejestruje w obu linkerach importy zapewniające zgodność z Unity 2022. Dzięki temu wywołania korzystające z nazw dostępnych w module CCK trafiają do odpowiednich składowych Unity 6. Odczyt i zapis `velocity` dotyczą `linearVelocity`, a `drag` i `angularDrag` odpowiadają właściwościom `linearDamping` i `angularDamping`. Tak samo działają `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` i około 60 innych składowych. Zmiana wartości właściwości wymaga, by obiekt docelowy należał do tej samej zawartości co skrypt. Dotyczy to również wywołania `GetInstanceID`. W avatarach wywołania tych składowych zgłaszają wyjątek, tak jak wszystkie wywołania sprawdzające dostęp. Zobacz [Niedostępne elementy API](/wasm/api/not-exposed/#unity-2022-names). |
| Czy skrypt może sterować komponentem CVR Wheel Hub Controller? | Komponenty pojazdów z CCK nie mają powiązań WASM, więc można nimi sterować tylko pośrednio. Przekazuj im sygnały przez komponent Animator, odczytuj prędkość przez komponent CVR Parameter Stream lub steruj bezpośrednio komponentem `WheelCollider`. Zobacz [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Czy skrypt świata może zapisywać pliki? | Skrypt może zapisywać pliki przez `FileStorage`, gdy użytkownik przyzna uprawnienie `FileStorageApiAllowed`. W bieżącym buildzie gry utworzenie pliku wymaga także `FileStorageReadRawFiles`. W trybie testowym edytor korzysta z nowszego kodu przechowywania plików, więc problem pozostaje niewidoczny. Zobacz [Przechowywanie plików](/wasm/file-storage/#differences-in-the-current-game-build). |
| Czy gracze dołączający później otrzymują wysłane wcześniej wiadomości sieciowe? | Te wiadomości do nich nie docierają. Poproś właściciela o aktualny stan w `Start`. Zobacz [Komunikacja sieciowa](/wasm/networking/). |

## Strony w formacie Markdown [#reading-these-pages-as-plain-text]

Każda strona ma wersję Markdown pod tym samym adresem z dopisanym `.md`, na przykład https://cvr.wiki/wasm/events.md lub https://cvr.wiki/wasm/prop-scripting.md. Tę samą wersję serwer zwraca dla zwykłego adresu, jeśli żądanie zawiera nagłówek `Accept: text/markdown`. Plik https://cvr.wiki/llms.txt zawiera wykaz wszystkich stron, a pliki https://cvr.wiki/wasm/llms-full.txt i https://cvr.wiki/wasm/api/llms-full.txt zawierają po jednej kompletnej sekcji. Te wersje przydają się, gdy narzędzie zwraca jedynie streszczenie wyrenderowanej strony albo pomija bloki kodu.

## Przewodnik po dokumentacji WASM [#how-this-section-is-organized]

### Pierwsze kroki [#start-here]

Poradnik [Pierwszy skrypt WASM](/wasm/quickstart/) pokazuje, jak w pięć minut uruchomić skrypt „Hello, world!”. Przy pracy z narzędziem AI skorzystaj z poradnika [Pisanie skryptów z pomocą AI](/wasm/ai-assisted-authoring/) oraz [generatora promptów](/wasm/prompt-builder/).

### Podstawowe pojęcia [#concepts]

| Strona | Zakres |
| --- | --- |
| [Konwencje API WASM](/wasm/api-conventions/) | Metody w API, przestrzenie nazw i zasady nazewnictwa. |
| [Architektura WASM](/wasm/architecture/) | Integracja Wasmtime z grą, linker świata i linker propa oraz jeden Store na obiekt główny zawartości. |
| [Cykl życia skryptu](/wasm/runtime-lifecycle/) | Wczytywanie modułu, tworzenie instancji, przekazywanie zdarzeń i zwalnianie zasobów. |
| [Pisanie skryptów](/wasm/authoring/) | Dziedziczenie po `WasmBehaviour`, wykrywanie zdarzeń i deskryptor projektu `CCKWasmProjectDescriptor`. |
| [Zdarzenia](/wasm/events/) | Zdarzenia Unity, silnika fizyki i gry. |
| [Uprawnienia i kontrola dostępu](/wasm/permissions/) | Podział API między linkery oraz sprawdzanie właściciela i zakresu dostępu. |
| [Uprawnienia świata](/wasm/world-permissions/) | Dostęp wymagający zgody użytkownika, w tym do danych o tożsamości, przechowywania plików i domen HTTP. |
| [Serializacja](/wasm/serialization/) | Atrybuty `[WasmSerialized]` i `[NonWasmSerialized]` oraz wartości domyślne. |
| [Limity skryptów WASM](/wasm/limits/) | Budżet czasu obliczeń, zabezpieczenia i limity miejsca. |
| [Przepinanie zdarzeń Unity](/wasm/unity-events-rewiring/) | Przekazywanie zdarzenia `Button.onClick` do skryptu. |

W razie problemów skorzystaj ze stron [Rozwiązywanie problemów](/wasm/troubleshooting/) i [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/) oraz z [walidatora](/wasm/validator/). Przy przejściu z VRChat przeczytaj [Odpowiedniki funkcji UdonSharp](/wasm/udonsharp-mapping/).

### Budowanie modułu [#build]

[Proces budowania modułu WASM](/wasm/build-pipeline/) wyjaśnia, jak powstaje plik `WasmModule.csproj`, kiedy CCK uruchamia `dotnet publish` i jak instaluje narzędzia w miarę potrzeby.

### Wejście i wyjście [#io]

[Komunikacja sieciowa](/wasm/networking/) omawia `SendType`, grupowanie wiadomości, budżety i skrypty diagnostyczne. Strona [Przechowywanie plików](/wasm/file-storage/) wyjaśnia, jak działa magazyn klucz-wartość dostępny osobno dla każdego świata i jakie obowiązują w nim limity miejsca.

### Wydajność [#performance]

Strona [Wydajność](/wasm/performance/) omawia koszt wywołań między hostem a modułem WASM oraz wykorzystanie pamięci podręcznej, grupowanie operacji i ograniczanie przydziałów pamięci.

### Dokumentacja API [#api-reference]

Lekturę dokumentacji zacznij od strony [Przegląd API](/wasm/api/).

| Strona | Zakres |
| --- | --- |
| [Wykaz powiązań](/wasm/api/bindings-surface/) | Wszystkie typy Unity z powiązaniami, z oznaczeniem typów dostępnych wyłącznie w światach. |
| [Funkcje hosta CVR](/wasm/api/cvr-bindings/) | Funkcje modułu importu `CVR`, w tym `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Sterowanie ruchem lokalnego gracza i jego interakcje z fizyką. |
| [Zakres API UnityEngine](/wasm/api/unity-surface/) | Generowanie i podział powiązań Unity oraz stosowane w nich zabezpieczenia. |
| [Niedostępne elementy API](/wasm/api/not-exposed/) | Ograniczenia środowiska izolowanego i dostępne zamienniki. |

### Przykłady [#examples]

[Spis przykładów](/wasm/examples/) obejmuje zestawy materiałów dla [avatarów](/wasm/examples/avatar/), [propów](/wasm/examples/prop/) i [światów](/wasm/examples/world/) oraz [porty skryptów UdonSharp](/wasm/examples/ports/). Skrypty innych twórców zebrano w sekcji [Przykłady od społeczności](/wasm/community-examples/).

## Kod źródłowy [#reference-sources]

Środowisko uruchomieniowe hosta w grze obejmuje przestrzeń nazw `WasmScripting` w `Assembly-CSharp.dll`, gdzie znajdują się maszyna wirtualna, powiązania i zabezpieczenia, oraz `ABI_RC.Systems.WasmScripting`, która odpowiada za integrację z mechanizmem wczytywania zawartości i za stronę uprawnień. Wygenerowane powiązania Unity znajdują się w `WasmScripting.Bindings.*`.

Kod CCK odpowiedzialny za obsługę edytora i budowanie trafia do `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Z kolei `Assembly-CSharp.dll` zawiera odpowiednik środowiska uruchomieniowego, atrybuty, typy wyliczeniowe, deklaracje API i powiązania, głównie w przestrzeniach nazw `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` i `CVR`.

CCK dostarcza Wasmtime w katalogu `Assets/CVR.CCK.Wasm/Wasmtime/`, w postaci biblioteki `CVR.Wasmtime.dll` i natywnych bibliotek dla `win-x64` oraz `android-aarch64`.
