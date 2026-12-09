---
title: Dokumentacja API
description: API dostępne dla skryptów WASM w CVR, nazewnictwo importów oraz różnice między powiązaniami dostępnymi w światach, propach i avatarach.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Skrypt C# może korzystać z typów Unity i niewielkiej grupy typów CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking` i innych). Kompilator zamienia każde takie wywołanie na import WASM, który gra rozwiązuje za pomocą linkera świata w skryptach światów albo linkera propa w skryptach propów i avatarów. Linker świata zawiera wszystkie powiązania linkera propa, a dodatkowo udostępnia tworzenie obiektów, globalny stan renderowania i fizyki, obliczenia na GPU, `Input` oraz interfejsy World, WorldSettings, WorldPermissions i FileStorage.

Dokumentacja dotyczy CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) w połączeniu z buildem gry (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów).

## Strony dokumentacji API [#pages-in-this-section]

| Strona | Tematyka |
| --- | --- |
| [Wykaz powiązań API](bindings-surface.mdx) | Pełny spis typów Unity, dla których istnieją powiązania, według przestrzeni nazw i z informacją o dostępności w światach i propach |
| [Funkcje hosta CVR](cvr-bindings.md) | Pełny wykaz importów modułu `CVR` według interfejsu API wraz z warunkami dostępu |
| [LocalPlayer.CharacterController](character-controller.md) | Sterowanie ruchem, grawitacją, skokami i teleportacją lokalnego gracza |
| [Zakres API UnityEngine](unity-surface.md) | Praktyczne zastosowania typów Unity w skryptach |
| [Niedostępne API](not-exposed.md) | Ograniczenia środowiska izolowanego i dostępne zamienniki |
| [Atrybuty C# w skryptach WASM](available-attributes.md) | Atrybuty rozpoznawane przez zestaw narzędzi WASM |
| [BufferReader i BufferWriter](buffer-reader-writer.md) | Pakowanie danych do postaci binarnej na potrzeby wiadomości sieciowych i plików |
| [Sterowanie w CVR](cvr-input.md) | Interfejs `CVR.CVRInput` do odczytu i nadpisywania sygnałów sterowania lokalnego gracza |
| [Kamery CVR](cvr-camera.md) | Puste implementacje `CVR.CVRCamera` i zakres ich obsługi w bieżącym buildzie |
| [Ustawienia świata](world-settings.md) | Widoczność propów i graczy na lokalnym kliencie ustawiana przez `CVR.WorldSettings` |

## Przekazywanie wywołań do gry [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Skrypt kompiluje się z warstwą pośrednią modułu WASM dla CCK, która zamienia odwołania do składowych Unity i CVR na importy WASM, na przykład import modułu `UnityEngine` o nazwie `Transform_set_position_1`. W grze taki import obsługuje delegat hosta zarejestrowany w linkerze świata lub propa. Delegat wywołuje `WasmAccessManager.CheckAccess`, by sprawdzić kontekst właściciela, wymagany zakres dostępu i zakres obiektu docelowego, a następnie wykonuje właściwe wywołanie Unity lub CVR.

Warstwa pośrednia jest częścią modułu WASM pobieranego przez CCK podczas budowania projektu. Po stronie hosta odpowiednikiem tej warstwy są klasy generowane osobno dla każdego typu według wzorca `WasmScripting.Bindings.<Namespace>.<Type>Links`, takie jak `WasmScripting.Bindings.UnityEngine.TransformLinks` w `Assembly-CSharp.dll`. Zarówno CCK, jak i gra mają własną kopię tych klas. Kilka powiązań Unity napisano ręcznie w `WasmScripting.Bindings.Manual`, a powiązania API CVR definiują klasy takie jak `WasmScripting.PlayerBindings`.

## Nazwy importów [#import-naming]

Moduł WASM zawierający import nosi nazwę przestrzeni nazw typu C#, którego dotyczy powiązanie. Występują moduły `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` oraz `CVR` dla API CVR. Nazwę samego importu tworzy się według wzorca zależnego od rodzaju składowej.

| Wzorzec nazwy | Przykład | Rodzaj składowej |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metoda z numerem przeciążenia `<n>` |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Metoda odczytu właściwości |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Metoda zapisu właściwości |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktor |

W nazwach typów zagnieżdżonych podkreślenie oddziela nazwę typu zewnętrznego od wewnętrznego (`ParticleSystem_MainModule`). Warstwa pośrednia nadaje te nazwy automatycznie, więc pojawiają się one tylko w logu budowania, w komunikatach o błędach wykonania WASM lub w [danych o powiązaniach](bindings-surface.mdx).

## Linker świata i linker propa [#world-linker-versus-prop-linker]

Przy uruchomieniu gry `WasmManager` tworzy dwa obiekty `Linker`, które korzystają z tego samego obiektu `Engine`. Powiązania w linkerze świata rejestruje `BindingManager.BindWorld`, a w linkerze propa `BindingManager.BindProp`. Gdy gra wczytuje zawartość, `WasmScriptingBridge` tworzy instancję modułu świata za pomocą `WasmManager.WorldLinker`, natomiast do utworzenia instancji modułów avatarów i propów używa `WasmManager.PropLinker`.

| Grupa powiązań | Skrypty światów | Skrypty propów | Skrypty avatarów |
| --- | --- | --- | --- |
| Generowane powiązania Unity (większość typów) | Tak | Tak, z kontrolą dostępu | Wyjątek (szczegóły poniżej) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktory `RenderParams` i wszystkie wywołania `Graphics` z wyjątkiem przeciążenia `DrawMeshInstanced` z dwunastoma argumentami | Tak | Nie (puste implementacje) | Nie (puste implementacje) |
| Składowe wspólnych typów dostępne wyłącznie w światach (konstruktory obiektów, zapis stanu globalnego, bezpośrednie renderowanie) | Tak | Nie (puste implementacje) | Nie (puste implementacje) |
| `Object.Instantiate`, `GameObject.AddComponent` (powiązania napisane ręcznie) | Tak | Nie (puste implementacje) | Nie (puste implementacje) |
| Importy zapewniające zgodność z Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` i inne, zobacz [Importy zapewniające zgodność](unity-surface.md#compatibility-imports)) | Tak | Tak, z kontrolą dostępu | Wyjątek |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (powiązania napisane ręcznie, bez sprawdzania dostępu) | Tak | Tak | Tak |
| `Object.Destroy`, `GameObject.GetComponent*` (powiązania napisane ręcznie) | Tak | Tak, z kontrolą dostępu | Wyjątek |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Tak | Tak | Tak (szczegóły poniżej) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Tak (każda składowa `World` zgłasza `NotImplementedException`) | Nie (puste implementacje) | Nie (puste implementacje) |

W typach udostępnianych przez oba linkery tylko skrypty światów mogą wywoływać składowe Unity, które tworzą obiekty lub zmieniają stan globalny. Należą do nich między innymi `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (wszystkie przeciążenia z wyjątkiem jednego), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, wszystkie metody zapisu właściwości `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, metody zapisu ustawień cieni w `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` i metody bufora poleceń. [Wykaz powiązań API](bindings-surface.mdx) podaje te składowe według typu.

Moduł propa lub avatara wczyta się nawet wtedy, gdy importuje funkcję dostępną tylko w świecie, ponieważ przed utworzeniem instancji `WasmVM.FillNonLinkedWithEmptyStubs` przypisuje pustą implementację do każdego nierozwiązanego importu. Taka implementacja zwraca `0`, `false`, wyzerowaną strukturę lub pusty ciąg znaków, nie wykonując operacji ani nie zgłaszając wyjątku. Jeśli funkcja ma zwrócić obiekt, moduł otrzymuje uchwyt `0` i tworzy dla niego obiekt opakowujący różny od null. Tylko `-1` oznacza null, więc porównanie wyniku z null nie wykryje, że skrypt nie otrzymał żądanego obiektu.

W tym buildzie gry `CVRScriptContext` rozpoznaje tylko obiekty główne propa (`CVRSpawnable`) i świata (`CVRWorld`), więc dla obiektu głównego avatara zarówno kontekst obiektu, jak i kontekst właściciela przyjmują wartość `None`. Metoda `CheckAccess` wymaga, by maska właściciela i kontekst właściciela skryptu miały co najmniej jedną wspólną flagę. Ponieważ `None` nie zawiera żadnej flagi, każde powiązanie sprawdzające dostęp zgłasza w skrypcie avatara `WasmAccessDeniedException`, nawet jeśli dopuszcza dowolny obiekt docelowy. Dotyczy to wszystkich składowych Unity z wyjątkiem `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` i `Object.ToString`, a także wszystkich operacji API CVR zmieniających stan. Nadal działają składowe, które nie sprawdzają dostępu, w tym metody odczytu właściwości w API `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` i `LocalPlayer.CharacterController`, a także `Networking.SendMessage`, pozostałe wywołania `Networking` oraz `WasmUtils.GetOwnerContext`. Każdą z około 137 powiązanych składowych działających w skryptach avatarów oznaczono w [dokumentacji typów](types/). Kod bez wywołań hosta, na przykład obliczenia z użyciem `Vector3`, `Quaternion` i `Mathf`, wykonuje się w całości wewnątrz modułu, dlatego działa w każdym rodzaju skryptu.

## Sprawdzanie dostępu [#access-checks]

Metoda `CheckAccess` przyjmuje wymaganą maskę właściciela, wymaganą maskę zakresu dostępu oraz zakres obiektu docelowego. Kontekst obiektu nie jest osobnym wymiarem sprawdzania dostępu, ponieważ uwzględnia go już wybór jednego z dwóch linkerów.

| Wymiar dostępu | Wartości | Sposób ustalania wartości |
| --- | --- | --- |
| Właściciel | `Self`, `Other`, `Any` | Prop otrzymuje `Self` w kliencie gracza, który go przywołał, oraz `Other` w pozostałych klientach. Świat otrzymuje `Any`, a avatar `None`. |
| Zakres | `Self`, `ExternalContent`, `GameInternal`, `Any` | Ustalany dla każdego uchwytu. Zawartość, do której należy skrypt, ma zakres `Self`, zawartość zewnętrzna `ExternalContent`, a prefab będący zasobem projektu `None`. |

Odczyt właściwości Unity zwykle wymaga zakresu `Self | ExternalContent`, a zapis zakresu `Self`. Skrypt może więc odczytywać również zawartość zewnętrzną, ale modyfikować tylko tę, do której należy. Składowe statyczne i składowe typów wartościowych zwykle nie mają obiektu docelowego, więc sprawdzany jest wyłącznie kontekst właściciela. Wtedy wywołanie działa w każdym skrypcie świata i propa, natomiast w skrypcie avatara nadal zgłasza wyjątek. Dokumentacja typów oznacza te składowe jako „dowolny obiekt docelowy”. Szczegółowe reguły opisuje strona [Uprawnienia](../permissions.md).

## Oznaczenia w tabelach [#reading-the-tables]

| Kolumna | Zawartość |
| --- | --- |
| Import | Nazwa importu w module `CVR` z pominięciem przedrostka modułu. |
| Właściciel / Zakres | Maski przekazywane do `CheckAccess`. Oznaczenie `none` wskazuje powiązanie, które pomija wywołanie `CheckAccess`. |

W sygnaturach występują typy WASM. Typ `i32` mieści wartość 32-bitową, na przykład wskaźnik do pamięci modułu lub długość, a `i64` wartość 64-bitową, używaną między innymi jako uchwyt obiektu. Typy `f32` i `f64` reprezentują wartości zmiennoprzecinkowe.

## Uchwyty i pamięć [#handles-and-memory]

Obiekty hosta są przekazywane między hostem a modułem w postaci 64-bitowych uchwytów, które `WasmAccessManager` przypisuje do obiektów w tabeli. Młodsze 32 bity uchwytu zawierają indeks slotu, a starsze 32 bity jego numer wersji.

Uchwyt nie jest wskaźnikiem, więc nie wykonuj na nim działań arytmetycznych ani nie zapisuj go na stałe. Zwolnienie slotu zmienia jego numer wersji, dlatego próba użycia nieaktualnego uchwytu kończy się wyjątkiem `WasmInvalidHandleException` („Handle ... is stale”). Wartość `-1` oznacza pusty uchwyt.

Jeśli wynik ma zmienną długość, jak ciąg znaków lub tablica, host wywołuje eksportowaną przez moduł funkcję `scripting_alloc(size)`, zapisuje dane w otrzymanym buforze i zwraca wskaźnik wraz z długością. Host przekazuje wyjątki do modułu przez `scripting_raise_exception`, dzięki czemu w C# można je przechwycić za pomocą `try`/`catch`.

## Typy i składowe w kodzie źródłowym [#source]

| Typ | Składowe lub zadania |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Wybór linkera na podstawie rodzaju zawartości. |
| `CVRScriptContext` | Określanie kontekstu obiektu i kontekstu właściciela. |
| `WasmAccessManager` | Obsługa uchwytów i ustalanie zakresu dostępu, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` i `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Rejestracja importów zapewniających zgodność z Unity 2022 w obu linkerach. |

## Powiązane tematy [#related]

Uzupełnieniem dokumentacji API są strony [Architektura](../architecture.md), [Uprawnienia](../permissions.md) i [Limity](../limits.md).
