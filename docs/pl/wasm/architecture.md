---
title: Architektura WASM
description: Jak CVR osadza Wasmtime, rozdziela powiązania hosta między linker świata i linker propa oraz tworzy osobny Store dla każdego obiektu głównego zawartości.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

Na początku każdej sesji CVR tworzy jeden współdzielony silnik Wasmtime (`Engine`) i dwa linkery (`Linker`). Gra tworzy instancje modułów światów przy użyciu linkera świata, a modułów propów i avatarów przy użyciu linkera propa, który zawiera ten sam zestaw powiązań z pominięciem importów dostępnych wyłącznie w światach. Każdy obiekt główny zawartości ze skompilowanym modułem ma własne `Store` i `Instance`. Jeśli wywołanie przekroczy budżet czasu obliczeń wyrażony w milisekundach, Wasmtime przerwie je za pomocą mechanizmu epok. Podział ten wyjaśnia różnice w działaniu wywołań w światach i propach. Strona opisuje również, jak działają uchwyty obiektów.

## Warstwy środowiska WASM [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Warstwa | Zawartość |
| --- | --- |
| Moduł WASM | Importuje funkcje z `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` i `wasi_snapshot_preview1`. Eksportuje funkcje `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` oraz punkty wejścia `scripting_call_*`. |
| ABI Wasmtime | Wartości typów `i32`, `i64`, `f32` i `f64` oraz pamięć liniowa modułu. |
| `WasmVM` (host, po jednym komponencie na obiekt główny zawartości) | `Store`, `Module`, `Instance` i `VMData` przypisane do jednego świata, propa lub avatara. |
| Linker świata i linker propa | Powiązania rejestrują odpowiednio `BindingManager.BindWorld` i `BindingManager.BindProp`. Z linkera świata korzystają światy, a z linkera propa korzystają zarówno propy, jak i avatary. |
| `WasmManager` | Współdzielone obiekty `Config` i `Engine` udostępniane przez bibliotekę `CVR.Wasmtime`, która opakowuje Wasmtime. |

## Obiekty współdzielone w WasmManager [#shared-objects-wasmmanager]

`WasmManager` przechowuje obiekty Wasmtime, z których korzysta cały proces.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

Metoda `Awake()` tworzy `Config` z włączoną obsługą przerwań opartych na epokach, typów referencyjnych, zwracania wielu wartości, operacji blokowych na pamięci, informacji debugowania, SIMD i wyjątków WASM. Obsługa wątków WASM jest zawsze wyłączona. Po utworzeniu `Engine` i obu linkerów metoda rejestruje tabelę wyjątków (`BindingManager.Initialize`), dodaje powiązania do każdego linkera i uruchamia w tle wątek `WasmEpochTimer`. W systemie Windows zwiększa też rozdzielczość zegara systemowego do 1 ms, aby dokładnie odmierzać budżet czasu obliczeń.

CVR opakowuje Wasmtime we własnej bibliotece `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Natywne środowiska uruchomieniowe dla platform `win-x64` i `android-aarch64` znajdują się w katalogu `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Starsze wydania CCK dostarczały w tym celu pakiet `Wasmtime.Dotnet` 34.0.2.

## Linker świata i linker propa [#two-linkers-world-and-prop]

Za rejestrację powiązań w obu linkerach odpowiada klasa `WasmScripting.BindingManager`, którą zawiera również CCK.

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

`BindProp` ogranicza się do rejestracji tych samych pustych implementacji oraz wywołania `RegisterBindings.RegisterProp` i `BindManualShared`. Metoda `BindManualShared` rejestruje powiązania dla `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` oraz tych części API CVR, z których korzystają oba linkery. Są to Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop oraz funkcje pomocnicze WasmUtils.

O tym, z którego linkera skorzysta maszyna wirtualna, decyduje `WasmScriptingBridge`.

| Zawartość | Wczytywanie modułu | Linker |
| --- | --- | --- |
| Świat | `SetupWasmInScene` po wczytaniu sceny świata | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` w ramach zadania wczytywania zawartości | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` w ramach zadania wczytywania zawartości | `WasmManager.PropLinker` |

Ten mechanizm przekazuje wybrany linker do `WasmVM.Setup`. W trybie testowym edytora CCK stosuje tę samą regułę, wybierając linker na podstawie `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Powiązania dostępne wyłącznie w linkerze świata [#what-only-the-world-linker-has]

| Grupa | Składowe |
| --- | --- |
| Pełne klasy powiązań | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Importy zapewniające zgodność udostępniają w linkerze propa jedno przeciążenie `Graphics.DrawMeshInstanced` oraz `RenderParams.lightProbeProxyVolume`. |
| Tworzenie obiektów | `Object.Instantiate*` i `GameObject.AddComponent`, a także konstruktory takie jak `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (wszystkie przeciążenia z wyjątkiem jednego) i `new RenderTexture` oraz metody `RenderTexture.GetTemporary`, `Sprite.Create` i `AudioClip.Create`. |
| Zapis stanu globalnego | Metody zapisu właściwości `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, ustawienia cieni w `QualitySettings`, `Random.InitState`, rejestracja danych i połączeń w `NavMesh` oraz `NavMeshSurface.BuildNavMesh`. |
| Bezpośrednie renderowanie | `Camera.Render*`, bufory poleceń kamery, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` oraz `GraphicsBuffer.SetData` i `GetData`. |
| API CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Strony [Wykaz powiązań API](api/bindings-surface.mdx) i [Zakres API UnityEngine](api/unity-surface.md) przedstawiają powiązania według typów.

Import funkcji dostępnej tylko w światach nie przeszkadza w połączeniu modułu propa lub avatara z linkerem. `WasmVM.FillNonLinkedWithEmptyStubs` pod każdy nierozwiązany import funkcji podstawia pustą implementację, która zeruje wyniki. Wywołanie nie wykonuje operacji i zwraca `0`, `false` lub `default`. Jeśli wynikiem ma być obiekt, wywołanie zwraca uchwyt `0`. Pusty uchwyt ma wartość `-1`, dlatego moduł tworzy dla otrzymanego uchwytu obiekt opakowujący różny od null. W efekcie wywołanie funkcji dostępnej tylko w światach może zwrócić w propie obiekt, przy którego użyciu dopiero ujawni się błąd.

## Powiązania generowane i pisane ręcznie [#generated-and-hand-written-bindings]

Zarówno w grze, jak i w CCK każdemu typowi Unity odpowiada jedna wygenerowana klasa powiązań w przestrzeni nazw `WasmScripting.Bindings.<Namespace>` w bibliotece `Assembly-CSharp.dll`. Należą do nich na przykład `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` i `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Każda klasa udostępnia metody `BindWorld` i `BindProp`, a `WasmScripting.Bindings.RegisterBindings` wywołuje dla każdego typu metodę odpowiadającą linkerowi.

Wywołania, które wymagają specjalnego przygotowania danych do przekazania lub dodatkowej kontroli dostępu, obsługują powiązania napisane ręcznie w klasach z przestrzeni nazw `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Wszystkie powiązania CVR również napisano ręcznie (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` itd.). CCK zawiera ich odpowiedniki.

Wywołania Unity wymagające dodatkowych zabezpieczeń przechodzą przez klasy `WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards` i `WasmInputGate`, które sprawdzają argumenty i ograniczają ich wartości. Ich wykaz zawiera [sekcja o zabezpieczeniach na stronie Limity](limits.md#guards).

Gra zawiera także klasę `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, która zapewnia zgodność z Unity 2022. Zarówno `RegisterWorld`, jak i `RegisterProp` wywołują ją na końcu rejestracji i pozwalają jej zastępować istniejące definicje w linkerze. W obu linkerach klasa obsługuje ten sam zestaw starszych importów, których nadal używa moduł CCK (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` i około 130 innych), przekazując wywołania do składowych Unity 6. Wykaz zawiera sekcja [Importy zapewniające zgodność](api/unity-surface.md#compatibility-imports).

Nazwy importów mają format `<Type>_<kind>_<Member>_<overload>`, czego przykładami są `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` i `GameObject_ctor_2`. API CVR korzysta z modułu importu `CVR` (`Player_fn_GetUserId_1`), a API Unity korzystają z modułów, których nazwy odpowiadają przestrzeniom nazw (`UnityEngine`, `TMPro` itd.).

## Komponent WasmVM na obiekcie głównym [#per-root-runtime-wasmvm]

Do każdego obiektu głównego z `WasmVMAnchor` gra dodaje jeden komponent `WasmVM` (`WasmVM`). Maszyna wirtualna zarządza obiektem `Module`, który wczytuje z pamięci podręcznej na dysku, jeśli zgadza się skrót bajtów modułu, oraz własnym obiektem `Store`, utworzonym na współdzielonym `Engine`. Przechowuje także obiekt `Instance` utworzony przez `linker.Instantiate(store, module)` oraz dane `VMData`. Zawiera ona `WasmAccessManager`, pamięć modułu WASM (`memory`), jego eksportowane funkcje `scripting_alloc` i `scripting_raise_exception` oraz odwołanie z powrotem do maszyny wirtualnej.

Pole statyczne `VMData.Current` przechowuje osobną wartość dla każdego wątku. Maszyna wirtualna ustawia je przed każdym wywołaniem kodu modułu WASM, a każde powiązanie je odczytuje. Wywołanie powiązania poza głównym wątkiem kończy się wyjątkiem `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Przerywanie obliczeń [#preemption]

`WasmVM.StartEpochTimer` wylicza budżet w milisekundach z puli czasu obliczeń danej maszyny wirtualnej, po czym wywołuje `WasmManager.StartEpochTimer(store, budgetMs)`. Ta metoda ustawia w magazynie Wasmtime próg przerwania o jedną epokę od bieżącej i budzi wątek zegara. Jeżeli po wyczerpaniu budżetu kod modułu WASM nadal się wykonuje, wątek wywołuje `Engine.IncrementEpoch()`, co przerywa wykonanie pułapką WASM. Światy mają większą pulę niż propy i avatary, a konkretne wartości podaje [sekcja o budżecie czasu obliczeń na stronie Limity](limits.md#compute-budget).

## Uchwyty obiektów [#object-handles]

ABI przekazuje obiekty hosta w postaci 64-bitowych uchwytów tworzonych przez `WasmAccessManager`. Młodsze 32 bity zawierają indeks slotu, a starsze 32 bity numer wersji. Wartość `-1` oznacza pusty uchwyt. Slot przechowuje również zakres dostępu obiektu (`Self`, `ExternalContent` itd.) z chwili utworzenia obiektu opakowującego. Próba użycia uchwytu do zniszczonego lub zastąpionego obiektu kończy się wyjątkiem `WasmInvalidHandleException` („Handle ... is stale”).

## Budowanie modułu w CCK [#build-time-summary]

Podczas budowania zawartości w CCK procesor `WasmBuildProcessor` zbiera wszystkie komponenty `WasmBehaviour` oraz skrypty wskazane w `CCKWasmProjectDescriptor`, generuje `WasmModule.csproj` i uruchamia `dotnet publish`. Następnie zapisuje `Assets/WasmModule.wasm` w komponencie `WasmVMAnchor` obiektu głównego. Poszczególne etapy opisuje strona [Proces budowania modułu](build-pipeline.md).

## Kod źródłowy [#source]

| Typ | Zakres odpowiedzialności |
| --- | --- |
| `WasmManager` | Zarządzanie obiektami `Config` i `Engine`, oboma linkerami oraz wątkiem zegara epok. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Rejestracja powiązań każdego typu przez `BindWorld` lub `BindProp`. |
| `WasmVM` | Magazyn Wasmtime, pamięć podręczna modułów, pula czasu obliczeń i podstawianie pustych implementacji za nierozwiązane importy. |
| `WasmAccessManager` | Przechowywanie tablicy uchwytów i ustalanie zakresu dostępu. |
| `WasmScriptingBridge` | Dobór linkera do typu zawartości. |

## Powiązane strony [#related]

[Cykl życia modułu](runtime-lifecycle.md) opisuje pracę modułu od wczytania po zwolnienie zasobów, a [Uprawnienia](permissions.md) wyjaśniają, jak każde powiązanie sprawdza właściciela i zakres dostępu. Strona [Limity](limits.md) podaje budżety czasu obliczeń i limity zasobów oraz opisuje zabezpieczenia.
