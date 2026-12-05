---
title: Dokumentacja API
description: Sprawdź, co może wywołać skrypt WASM w CVR, jak nazywają się importy i jakie powiązania mają skrypty światów, rekwizytów i awatarów.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

W skrypcie C# możesz korzystać z typów Unity oraz kilku typów CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking` i innych). Po kompilacji każde takie wywołanie staje się importem WASM. Gra rozwiązuje go za pomocą linkera świata albo linkera rekwizytu, który obsługuje też awatary. Linker świata udostępnia wszystko, co linker rekwizytu, a także tworzenie obiektów, globalny stan renderowania i fizyki, obliczenia na GPU, `Input` oraz API World, WorldSettings, WorldPermissions i FileStorage.

Ta sekcja opisuje CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) w połączeniu z kompilacją gry 27001621 z 2026-11-28 z gałęzi public-scripting.

## Strony w tej sekcji

| Strona | Zakres |
| --- | --- |
| [Zakres powiązań](bindings-surface.mdx) | Wszystkie powiązane typy Unity według przestrzeni nazw, z informacją o dostępności w światach i rekwizytach |
| [Funkcje hosta CVR](cvr-bindings.md) | Wszystkie importy w module `CVR` według API, z regułami sprawdzania dostępu |
| [LocalPlayer.CharacterController](character-controller.md) | Ruch, grawitacja, skoki i teleportacja lokalnego gracza |
| [Dostępne typy UnityEngine](unity-surface.md) | Praktyczny przewodnik po typach Unity używanych w skryptach |
| [Niedostępne API](not-exposed.md) | Czego nie udostępnia środowisko izolowane i czego użyć w zamian |
| [Dostępne atrybuty](available-attributes.md) | Atrybuty obsługiwane przez narzędzia WASM |
| [BufferReader i BufferWriter](buffer-reader-writer.md) | Narzędzia do pakowania danych binarnych w wiadomościach sieciowych i plikach |
| [Sterowanie w CVR](cvr-input.md) | Odczyt i nadpisywanie sygnałów sterowania lokalnego gracza przez `CVR.CVRInput` |
| [Kamery CVR](cvr-camera.md) | Puste implementacje `CVR.CVRCamera` i ich stan w tej kompilacji |
| [Ustawienia świata](world-settings.md) | Sterowanie widocznością rekwizytów i graczy na lokalnym kliencie przez `CVR.WorldSettings` |

## Jak wywołanie trafia do gry

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Skrypt kompilujesz z warstwą pośrednią modułu WASM dla CCK. Zamienia ona odwołania do składowych Unity i CVR na importy WASM, na przykład w module `UnityEngine` pod nazwą `Transform_set_position_1`. W grze import obsługuje delegat hosta w linkerze świata lub rekwizytów. Najpierw uruchamia `WasmAccessManager.CheckAccess`, które sprawdza właściciela, zakres i zakres obiektu docelowego, po czym wykonuje właściwe wywołanie Unity lub CVR.

Warstwa pośrednia po stronie skryptu jest częścią modułu WASM, który CCK pobiera podczas kompilacji. Po stronie hosta dla każdego typu generowana jest klasa `WasmScripting.Bindings.<Namespace>.<Type>Links`, na przykład `WasmScripting.Bindings.UnityEngine.TransformLinks`, w `Assembly-CSharp.dll`. Swoją kopię mają zarówno CCK, jak i gra. Kilka powiązań Unity zapisano ręcznie w `WasmScripting.Bindings.Manual`. Powiązania API CVR definiują klasy takie jak `WasmScripting.PlayerBindings`.

## Nazwy importów

Każdy import znajduje się w module WASM nazwanym według przestrzeni nazw powiązanego typu C#. Są to `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` oraz `CVR` dla API CVR. Nazwy importów mają stały schemat.

| Wzorzec | Przykład | Znaczenie |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metoda, a `<n>` to numer przeciążenia |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Odczyt właściwości |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Zapis właściwości |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktor |

W nazwach typów zagnieżdżonych używa się podkreślenia (`ParticleSystem_MainModule`). Warstwa pośrednia wpisuje te nazwy za ciebie. Zobaczysz je tylko w logu kompilacji, w komunikacie o błędzie wykonania WASM lub w [danych powiązań](bindings-surface.mdx).

## Linker świata i linker rekwizytu

Przy uruchomieniu `WasmManager` tworzy dwa obiekty `Linker` w ramach jednego współdzielonego `Engine`. `BindingManager.BindWorld` rejestruje powiązania w linkerze świata, a `BindingManager.BindProp` w linkerze rekwizytu. Podczas wczytywania zawartości `WasmScriptingBridge` tworzy instancję modułu świata z użyciem `WasmManager.WorldLinker`, a instancje modułów awatarów i rekwizytów z użyciem `WasmManager.PropLinker`.

| Grupa powiązań | Skrypty światów | Skrypty rekwizytów | Skrypty awatarów |
| --- | --- | --- | --- |
| Generowane powiązania Unity (większość typów) | Tak | Tak, po sprawdzeniu dostępu | Zgłaszają wyjątek (patrz uwaga poniżej) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktory `RenderParams` i wszystkie wywołania `Graphics` | Tak | Nie (puste implementacje) | Nie (puste implementacje) |
| Składowe wspólnych typów dostępne tylko w światach (konstruktory obiektów, zapis stanu globalnego, bezpośrednie renderowanie) | Tak | Nie (puste implementacje) | Nie (puste implementacje) |
| `Object.Instantiate`, `GameObject.AddComponent` (powiązania ręczne) | Tak | Nie (puste implementacje) | Nie (puste implementacje) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (powiązania ręczne bez sprawdzania dostępu) | Tak | Tak | Tak |
| `Object.Destroy`, `GameObject.GetComponent*` (powiązania ręczne) | Tak | Tak, po sprawdzeniu dostępu | Zgłaszają wyjątek |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Tak | Tak | Tak (patrz uwaga poniżej) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Tak (każda składowa `World` zgłasza `NotImplementedException`) | Nie (puste implementacje) | Nie (puste implementacje) |

Składowe wspólnych typów dostępne tylko w światach to składowe Unity, które tworzą obiekty lub zmieniają stan globalny. Należą do nich `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, wszystkie operacje zapisu właściwości `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, zapis ustawień cieni w `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` i metody bufora poleceń. Na stronie [Zakres powiązań](bindings-surface.mdx) znajdziesz je według typu.

Moduł rekwizytu lub awatara wczyta się nawet wtedy, gdy importuje funkcję dostępną tylko w świecie. Przed utworzeniem instancji `WasmVM.FillNonLinkedWithEmptyStubs` zastępuje nierozwiązane importy pustymi implementacjami. Takie wywołanie nic nie robi i zwraca `0`, `false`, wyzerowaną strukturę lub pusty tekst. Nie zgłasza wyjątku. Uważaj na wywołania zwracające obiekt. Dostają uchwyt `0`, który moduł opakowuje w obiekt różny od null. Tylko `-1` oznacza null, więc sprawdzenie przejdzie, choć nie masz obiektu, o który prosił skrypt.

Uwaga dotycząca awatarów. W tej kompilacji gry `CVRScriptContext` rozpoznaje jako główne obiekty tylko `CVRSpawnable` (Prop) i `CVRWorld` (World). Dla głównego obiektu awatara zarówno kontekst obiektu, jak i kontekst właściciela mają wartość `None`. `CheckAccess` wymaga co najmniej jednej wspólnej flagi w masce właściciela i kontekście właściciela skryptu, a `None` nie zawiera żadnej flagi. Każde powiązanie, które sprawdza dostęp, zgłasza więc w skrypcie awatara `WasmAccessDeniedException`, nawet jeśli dopuszcza dowolny obiekt docelowy. Dotyczy to wszystkich składowych Unity poza `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` i `Object.ToString`, a także wszystkich operacji zmieniających stan w API CVR. Nadal działają składowe, które nie sprawdzają dostępu. Możesz odczytywać właściwości typów `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` i `LocalPlayer.CharacterController`. Działają też wywołanie `Networking.SendMessage` i inne wywołania `Networking` oraz `WasmUtils.GetOwnerContext`. W awatarze działa około 137 powiązanych składowych. Każdą z nich oznaczono w [Dokumentacji typów](types/). Kod, który w ogóle nie wywołuje funkcji hosta, na przykład obliczenia z użyciem `Vector3`, `Quaternion` i `Mathf`, wykonuje się wewnątrz modułu i działa wszędzie.

## Sprawdzanie dostępu

`CheckAccess` przyjmuje trzy argumenty: wymaganą maskę właściciela, wymaganą maskę zakresu i zakres obiektu docelowego. Kontekst obiektu jest już uwzględniony przez opisany wyżej podział na dwa linkery.

| Wymiar dostępu | Wartości | Od czego zależy |
| --- | --- | --- |
| Właściciel | `Self`, `Other`, `Any` | Rekwizyty: `Self` na kliencie gracza, który przywołał rekwizyt, `Other` na pozostałych klientach. Światy: `Any`. Awatary: `None` |
| Zakres | `Self`, `ExternalContent`, `GameInternal`, `Any` | Zależy od uchwytu. `Self` we własnej zawartości, `ExternalContent` poza nią, `None` dla zasobów typu prefab |

Odczyt właściwości Unity zwykle wymaga zakresu `Self | ExternalContent`, a zapis wymaga `Self`. Możesz więc odczytać cudzą zawartość, a zmieniać tylko własną. Składowe statyczne i składowe typów wartościowych zwykle nie mają obiektu docelowego. Sprawdzany jest wtedy tylko kontekst właściciela, więc wywołanie przechodzi w każdym skrypcie świata i rekwizytu, a w awatarze nadal zgłasza wyjątek. Na stronach typów zobaczysz wtedy oznaczenie „dowolny obiekt docelowy”. Zobacz [Uprawnienia](../permissions.md).

## Jak czytać tabele

| Kolumna | Znaczenie |
| --- | --- |
| Import | Nazwa w module `CVR`, bez przedrostka modułu. |
| Właściciel / Zakres | Maski przekazywane do `CheckAccess`. Wartość `none` oznacza, że powiązanie w ogóle nie wywołuje `CheckAccess`. |

Sygnatury posługują się typami WASM. `i32` to wartość 32-bitowa, używana też jako wskaźnik do pamięci modułu lub długość. `i64` to wartość 64-bitowa, używana między innymi jako uchwyt obiektu, a `f32` i `f64` to wartości zmiennoprzecinkowe.

## Uchwyty i pamięć

Obiekty hosta są przekazywane przez granicę modułu jako 64-bitowe uchwyty. Młodsze 32 bity uchwytu zawierają indeks slotu, a starsze 32 bity zawierają wersję. Tabela przypisująca uchwyty do obiektów znajduje się w `WasmAccessManager`.

Uchwyt nie jest wskaźnikiem. Nie wykonuj na nim działań arytmetycznych ani nie zapisuj go na stałe. Gdy slot zostanie zwolniony, jego wersja się zmienia. Użycie starego uchwytu zgłasza `WasmInvalidHandleException` („Handle ... is stale”). `-1` oznacza uchwyt null.

Gdy wynik ma zmienną długość, jak tekst lub tablica, host wywołuje eksportowaną przez moduł funkcję `scripting_alloc(size)` i zapisuje dane w uzyskanym buforze. Następnie zwraca wskaźnik i długość. Wyjątki hosta trafiają do modułu przez `scripting_raise_exception`, więc możesz je przechwycić w C# za pomocą `try`/`catch`.

## Kod źródłowy

| Typ | Istotne składowe |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Dobór linkera dla każdego rodzaju zawartości. |
| `CVRScriptContext` | Ustalanie kontekstu obiektu i właściciela. |
| `WasmAccessManager` | Uchwyty, ustalanie zakresu, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` i `RegisterProp`. |

## Zobacz też

Zobacz [Architekturę](../architecture.md), [Uprawnienia](../permissions.md) i [Limity](../limits.md).
