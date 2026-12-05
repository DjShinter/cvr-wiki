---
title: Architektura
description: Jak CVR osadza Wasmtime, rozdziela powiązania hosta między linker świata i linker rekwizytu oraz tworzy osobny Store dla głównego obiektu każdej zawartości.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

W każdej sesji CVR tworzy jeden współdzielony `Engine` Wasmtime i dwa linkery (`Linker`), jeden dla światów i drugi dla rekwizytów. Przy tworzeniu instancji moduły światów korzystają z pierwszego. Moduły rekwizytów i awatarów korzystają z drugiego, który udostępnia wspólny zestaw importów. Każdy główny obiekt zawartości ze skompilowanym modułem dostaje własne `Store` i `Instance`. Jeśli wywołanie przekroczy budżet czasu obliczeń wyrażony w milisekundach, mechanizm epok Wasmtime je przerwie. Taki podział wyjaśnia, dlaczego to samo wywołanie może zachowywać się inaczej w świecie i w rekwizycie.

## Warstwy

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Warstwa | Co zawiera |
| --- | --- |
| Twój moduł WASM (gość) | Importy z `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` i `wasi_snapshot_preview1`. Eksporty `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` i punkty wejścia `scripting_call_*`. |
| ABI Wasmtime | Wartości `i32`, `i64`, `f32` i `f64` oraz pamięć liniowa modułu. |
| `WasmVM` (host, jeden na główny obiekt zawartości) | `Store`, `Module`, `Instance` i `VMData` jednego świata, rekwizytu lub awatara. |
| Linker świata i linker rekwizytu | Powiązania rejestrują w nich `BindingManager.BindWorld` i `BindingManager.BindProp`. Z pierwszego korzystają światy, z drugiego rekwizyty i awatary. |
| `WasmManager` | Współdzielone `Config` i `Engine`, dostępne za pośrednictwem biblioteki opakowującej `CVR.Wasmtime`. |

## Obiekty współdzielone w WasmManager

`WasmManager` zarządza obiektami Wasmtime współdzielonymi przez cały proces.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` tworzy `Config` z włączoną obsługą przerwań opartych na epokach, typów referencyjnych, wielu wartości zwracanych, operacji blokowych na pamięci, informacji debugowania, SIMD i wyjątków WASM. Obsługa wątków w WASM pozostaje wyłączona. Następnie tworzy `Engine` i oba linkery, rejestruje tabelę wyjątków (`BindingManager.Initialize`), wypełnia oba linkery powiązaniami i uruchamia w tle wątek `WasmEpochTimer`. W Windows ustawia też rozdzielczość zegara systemowego na 1 ms, żeby dokładnie pilnować budżetu czasu obliczeń.

CVR dostarcza bibliotekę `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), która opakowuje Wasmtime. Natywne biblioteki środowiska uruchomieniowego dla `win-x64` i `android-aarch64` są w `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Starsze wydania CCK zawierały pakiet `Wasmtime.Dotnet` 34.0.2.

## Linker świata i linker rekwizytu

`WasmScripting.BindingManager` rejestruje powiązania w linkerach. Ta sama klasa jest też w CCK.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` rejestruje tylko te same puste implementacje i wywołuje `RegisterBindings.RegisterProp` oraz `BindManualShared`. `BindManualShared` dodaje powiązania dla `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` oraz API CVR wspólnego dla obu linkerów. Są to Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop i funkcje pomocnicze WasmUtils.

`WasmScriptingBridge` wybiera linker dla maszyny wirtualnej.

| Zawartość | Co ładuje moduł | Linker |
| --- | --- | --- |
| Świat | `SetupWasmInScene` po załadowaniu sceny świata | `WasmManager.WorldLinker` |
| Rekwizyt | `SetupWasmOnGameObject` (zadanie ładowania zawartości) | `WasmManager.PropLinker` |
| Awatar | `SetupWasmOnGameObject` (zadanie ładowania zawartości) | `WasmManager.PropLinker` |

W trybie testowym edytora CCK dokonuje tego samego wyboru na podstawie `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Co udostępnia wyłącznie linker świata

| Grupa | Składowe |
| --- | --- |
| Całe klasy powiązań | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Tworzenie obiektów | `Object.Instantiate*`, `GameObject.AddComponent`, konstruktory takie jak `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture` oraz metody `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Zmiana stanu globalnego | Metody zapisu `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, ustawienia cieni w `QualitySettings`, `Random.InitState`, rejestracja danych i połączeń w `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Bezpośrednie renderowanie | `Camera.Render*`, bufory poleceń kamery, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` i `GetData`. |
| API CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Listy według typów znajdziesz na stronach [Zakres powiązań](api/bindings-surface.mdx) i [Zakres API UnityEngine](api/unity-surface.md).

Moduł rekwizytu lub awatara nadal można zlinkować, nawet jeśli importuje funkcję dostępną tylko dla światów. `WasmVM.FillNonLinkedWithEmptyStubs` podstawia pod każdy nierozwiązany import funkcji pustą implementację, która zeruje wyniki. Wywołanie nic nie robi i zwraca `0`, `false` albo `default`. Gdy spodziewasz się obiektu, dostajesz uchwyt `0`. Tylko `-1` oznacza null, więc moduł tworzy dla zera obiekt opakowujący. Błąd może się ujawnić dopiero, gdy spróbujesz użyć tego obiektu.

## Powiązania generowane i pisane ręcznie

Generowane powiązania Unity mają po jednej klasie na typ w `WasmScripting.Bindings.<Namespace>`, w `Assembly-CSharp.dll` gry i CCK. Przykłady to `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` i `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Każda z tych klas ma metody `BindWorld` i `BindProp`, a `WasmScripting.Bindings.RegisterBindings` wywołuje odpowiednią dla każdego typu.

Jeśli wywołanie wymaga specjalnego przygotowania danych do przekazania lub dodatkowych ograniczeń dostępu, powiązanie jest napisane ręcznie w jednej z klas `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Wszystkie powiązania CVR napisano ręcznie (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` itd.), a CCK zawiera ich odpowiedniki.

Wywołania Unity, które wymagają dodatkowych zabezpieczeń, przechodzą przez klasy zabezpieczające (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). Klasy te sprawdzają argumenty i ograniczają ich wartości. Listę znajdziesz w [sekcji o zabezpieczeniach na stronie Limity](limits.md#guards).

Wcześniejsze kompilacje rejestrowały w obu linkerach także klasę zgodności z Unity 2022, `Legacy2022Links`. W bieżącej kompilacji gry starsze nazwy importów trafiają już do pustych implementacji. Ich listę znajdziesz na stronie [Niedostępne API](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Nazwy importów mają postać `<Type>_<kind>_<Member>_<overload>`, na przykład `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` i `GameObject_ctor_2`. API CVR korzysta z modułu importu `CVR` (`Player_fn_GetUserId_1`), a API Unity z modułów nazwanych według przestrzeni nazw (`UnityEngine`, `TMPro` itd.).

## WasmVM dla każdego głównego obiektu

Każdy główny obiekt z `WasmVMAnchor` dostaje jeden komponent `WasmVM` (`WasmVM`). Maszyna wirtualna zarządza `Module`, który wczytuje z pamięci podręcznej na dysku, jeśli zgadza się skrót bajtów modułu. Ma też własny `Store` utworzony na współdzielonym `Engine`, `Instance` zwracane przez `linker.Instantiate(store, module)` i `VMData`. W tych danych znajdują się `WasmAccessManager`, pamięć gościa `memory`, jego eksporty `scripting_alloc` i `scripting_raise_exception` oraz odwołanie do maszyny wirtualnej.

`VMData.Current` to pole statyczne z osobną wartością dla każdego wątku. Każde powiązanie je odczytuje, a maszyna wirtualna ustawia je przed każdym wywołaniem kodu gościa. Powiązanie wywołane poza głównym wątkiem zgłasza wyjątek `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Przerywanie obliczeń

`WasmVM.StartEpochTimer` oblicza limit w milisekundach z puli czasu obliczeń danej maszyny wirtualnej i wywołuje `WasmManager.StartEpochTimer(store, budgetMs)`. To wywołanie ustawia próg przerwania względem bieżącej epoki na 1 w magazynie Wasmtime i budzi wątek zegara. Jeśli wywołanie po stronie gościa nadal trwa po wyczerpaniu limitu, wątek wywołuje `Engine.IncrementEpoch()` i wykonanie kodu gościa zostaje przerwane. Światy mają większą pulę niż rekwizyty i awatary. Wartości znajdziesz w [sekcji o budżecie czasu obliczeń na stronie Limity](limits.md#compute-budget).

## Uchwyty obiektów

Obiekty hosta przekazywane przez ABI mają postać 64-bitowych uchwytów tworzonych przez `WasmAccessManager`. Młodsze 32 bity to indeks slotu, starsze 32 bity to wersja, a `-1` oznacza uchwyt pusty. Slot przechowuje też zakres obiektu (`Self`, `ExternalContent` itd.) z chwili utworzenia obiektu opakowującego. Użycie uchwytu do zniszczonego lub zastąpionego obiektu zgłasza wyjątek `WasmInvalidHandleException` ("Handle ... is stale").

## Co dzieje się podczas kompilacji

Gdy kompilujesz zawartość w CCK, `WasmBuildProcessor` zbiera wszystkie `WasmBehaviour` i skrypty wymienione w `CCKWasmProjectDescriptor`, generuje `WasmModule.csproj`, uruchamia `dotnet publish` i zapisuje `Assets/WasmModule.wasm` w komponencie `WasmVMAnchor` głównego obiektu. Strona [Proces kompilacji](build-pipeline.md) opisuje każdy krok.

## Źródło

| Typ | Zakres |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, oba linkery i wątek zegara epok. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Rejestracja przez `BindWorld` lub `BindProp` dla każdego typu. |
| `WasmVM` | Magazyn Wasmtime, pamięć podręczna modułów, pula czasu obliczeń i uzupełnianie brakujących importów pustymi implementacjami. |
| `WasmAccessManager` | Tablica uchwytów i ustalanie zakresu. |
| `WasmScriptingBridge` | Wybór linkera według typu zawartości. |

## Powiązane strony

[Cykl życia modułu](runtime-lifecycle.md) opisuje, co dzieje się od załadowania do zwolnienia modułu. [Uprawnienia](permissions.md) wyjaśniają, jak powiązania sprawdzają właściciela i zakres. Na stronie [Limity](limits.md) znajdziesz budżet czasu obliczeń, zabezpieczenia i ograniczenia zasobów.
