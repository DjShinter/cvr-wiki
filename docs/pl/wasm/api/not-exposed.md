---
title: Niedostępne API
description: Interfejsy niedostępne dla skryptów WASM w CVR z CCK 4.0.3-Preview.2-WASM, wyniki prób ich wywołania i dostępne zamienniki.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

Skrypt WASM może korzystać wyłącznie z typów Unity, dla których istnieją powiązania, funkcji hosta `CVR` oraz kilku pustych implementacji WASI. W przypadku pozostałych interfejsów kod albo nie kompiluje się ze środowiskiem uruchomieniowym modułu, albo się kompiluje, lecz wywołanie trafia do pustej implementacji zwracającej wyzerowany wynik. Poniżej opisano najczęstsze ograniczenia i dostępne zamienniki.

## Zachowanie przy wywołaniu niedostępnego API [#how-a-missing-api-behaves]

Zakres dozwolonych wywołań określa linker używany przez daną zawartość. Wywołanie działa tylko wtedy, gdy linker zawiera jego import. Importy definiują generowane klasy powiązań Unity w `WasmScripting.Bindings.*` ([Wykaz powiązań API](bindings-surface.mdx)), funkcje hosta `CVR` ([Funkcje hosta CVR](cvr-bindings.md)) oraz puste implementacje WASI i środowiska uruchomieniowego w `WasmStubs`.

Jeśli linker nie zawiera importu wymaganego przez moduł, `WasmVM.FillNonLinkedWithEmptyStubs` podstawia pustą implementację przed utworzeniem instancji modułu. Taka implementacja zeruje wyniki, więc wywołanie zwraca `0`, `false`, wyzerowaną strukturę lub pusty ciąg znaków i nigdy nie zgłasza wyjątku. W przypadku wyniku obiektowego moduł otrzymuje uchwyt `0` i tworzy dla niego obiekt opakowujący różny od null. Ponieważ tylko `-1` oznacza null, porównanie wyniku z null nie wykrywa problemu. To samo dotyczy wywołań funkcji dostępnych wyłącznie w światach ze skryptów avatarów i propów, ponieważ linker propa nie definiuje tych funkcji. Podział powiązań między [dwa linkery](unity-surface.md#two-linkers) opisuje strona Zakres API UnityEngine.

## UnityEngine.Application [#unityengineapplication]

Typ nie ma powiązania.

| Składowa | Ograniczenia i zamienniki |
| --- | --- |
| `Application.platform`, `version`, `productName` | Składowe są niedostępne. Wybierz wariant kodu podczas kompilacji na podstawie symboli preprocesora `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` i `_WORLD`. |
| `Application.Quit`, `OpenURL` | Metody są niedostępne, ponieważ procesem zarządza ChilloutVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Właściwości są niedostępne. Użyj API opisanego na stronie [Przechowywanie plików](../file-storage.md). |

## UnityEngine.Input w avatarach i propach [#unityengineinput-avatars-and-props]

Powiązanie `Input` jest dostępne tylko w światach, gdzie skrypty mogą korzystać z `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` i powiązanych składowych. Gdy CVR blokuje sterowanie, na przykład kiedy menu ma fokus, wszystkie te składowe zwracają `0`, `false` lub pusty ciąg znaków.

Skrypty avatarów i propów nie mają powiązania `Input`. Mogą korzystać z API opisanego na stronie [Sterowanie w CVR](cvr-input.md) albo z komponentów interakcji z trwałymi wywołaniami UnityEvent (zobacz [Przepinanie zdarzeń Unity](../unity-events-rewiring.md)). API sterowania CVR sprawdza się lepiej również w światach, ponieważ `Input` nie dostarcza użytecznych danych o stanie przycisków kontrolerów VR.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Żaden z wymienionych typów nie ma powiązania.

| Typ | Ograniczenia |
| --- | --- |
| `Screen` | ChilloutVR zarządza oknem gry. |
| `PlayerPrefs` | W skryptach światów użyj API opisanego na stronie [Przechowywanie plików](../file-storage.md). Avatary i propy nie obsługują trwałego zapisu danych. |
| `Resources.Load`, `AssetBundle` | Skrypt może wczytać tylko zasoby uwzględnione w przesłanej zawartości. Umieść odwołania do zasobów w serializowanych polach. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

ChilloutVR samodzielnie wczytuje sceny światów, a skrypty nie mają dostępu do powiązań z tej przestrzeni nazw, w tym do struktury `Scene` udostępnianej we wcześniejszych buildach.

## Miksery dźwięku i komponent AudioListener [#audio-mixers-and-audiolistener]

Powiązania dla `AudioMixer`, `AudioMixerSnapshot` i `AudioListener` nie są już dostępne. Typ `AudioMixerGroup` występuje wyłącznie jako wartość właściwości `AudioSource.outputAudioMixerGroup`, którą skrypt może ustawić tylko wtedy, gdy źródło dźwięku i grupa należą do tej samej zawartości co skrypt. Dźwięk ze źródła `AudioSource` dodanego podczas działania gry lub odtwarzany za pomocą `AudioSource.PlayClipAtPoint` gra automatycznie kieruje do grupy miksera świata.

## Korutyny i instrukcje yield [#coroutines-and-yield-instructions]

Ponieważ `Coroutine`, `MonoBehaviour.StartCoroutine` i typy `WaitFor*` nie mają powiązań, operacje zależne od czasu wymagają odliczania we własnym kodzie w `Update` albo prostej maszyny stanów, której kolejne kroki wywołuje skrypt.

## Zakres powiązań UnityEngine.Rendering [#most-of-unityenginerendering]

Powiązania z przestrzeni nazw Rendering obejmują tylko dziewięć typów (`CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` i `SphericalHarmonicsL2`). W porównaniu z wcześniejszymi buildami ubyły między innymi powiązania dla `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` oraz typów do śledzenia promieni z `UnityEngine.Experimental.Rendering`. Bufor poleceń można przypisać do kamery wyłącznie w świecie.

## API dostępne tylko w światach [#world-only-apis]

Te interfejsy udostępnia wyłącznie linker świata, więc ich wywołania ze skryptów avatarów i propów trafiają do pustych implementacji.

| Grupa | Dostępne API |
| --- | --- |
| Tworzenie obiektów | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktory tekstur renderowania i wszystkie konstruktory tekstur z wyjątkiem konstruktora `Texture2D` z ośmioma argumentami, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Zmiany stanu globalnego | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, ustawienia cieni w `QualitySettings`, dane i połączenia siatki nawigacji NavMesh |
| Operacje na GPU i bezpośrednie renderowanie | `Graphics.Blit` i wszystkie przeciążenia `Graphics.DrawMeshInstanced` z wyjątkiem wariantu z dwunastoma argumentami, którego ostatni parametr ma typ `LightProbeProxyVolume`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktory `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Sterowanie i avatary | `Input`, `AvatarBuilder` |
| API światów CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Pełny wykaz zawiera sekcja [Składowe dostępne tylko w światach](unity-surface.md#world-only-members) na stronie Zakres API UnityEngine.

## Dlaczego niektóre wywołania API nie działają mimo udanej kompilacji? [#in-the-module-but-not-callable]

Kilka nazw jest niedostępnych we wszystkich typach zawartości, ponieważ moduł WASM dla CCK i build gry różnią się obsługą tych składowych.

| API | Zachowanie w bieżącym buildzie gry |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` i pozostałe składowe) | Moduł deklaruje ten typ, lecz żaden linker nie definiuje importów `CVRClone_*`, więc w światach, propach i avatarach każde wywołanie trafia do pustej implementacji. Metoda `Create` zwraca obiekt reprezentujący klon z uchwytem `0`, ale nie tworzy kopii. |
| `UnityEngine.PhysicsMaterial` | Gra udostępnia powiązanie pod nazwą `PhysicsMaterial` z Unity 6, a moduł zna tylko nazwę `PhysicMaterial` z Unity 2022, więc kod z nazwą `PhysicsMaterial` nie kompiluje się. Użyj nazwy `PhysicMaterial`. Gra przekazuje wywołania do `PhysicsMaterial` przez importy zapewniające zgodność. Dzięki temu w światach i propach działają `new PhysicMaterial()`, właściwości tarcia i sprężystości odbicia oraz przypisywanie materiału do kolidera w tej samej zawartości co skrypt (zobacz [Nazwy z Unity 2022](#unity-2022-names)). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Powiązania istnieją, lecz każde wywołanie zgłasza `NotImplementedException`. Użyj metod `LocalPlayer.CharacterController.SetPosition` i `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | W światach są powiązania, lecz każde wywołanie zgłasza `NotImplementedException`. Wywołania z propów i avatarów trafiają do pustych implementacji. |

## Nazwy z Unity 2022 [#unity-2022-names]

Moduł WASM dla CCK wygenerowano na podstawie Unity 2022, więc zawiera starsze nazwy (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` i inne), podczas gdy gra działa na Unity 6. Zgodność zapewnia klasa `WasmScripting.Bindings.Legacy2022.Legacy2022Links` w bibliotece `Assembly-CSharp.dll`, która rejestruje importy w linkerze świata i linkerze propa. Dzięki temu nazwy te działają w światach i propach z zachowaniem zwykłych reguł dostępu, a `velocity`, `drag` i `angularDrag` odwołują się odpowiednio do `linearVelocity`, `linearDamping` i `angularDamping` w Unity 6. Pełny wykaz importów i odpowiadających im składowych zawiera sekcja [Importy zapewniające zgodność](unity-surface.md#compatibility-imports) na stronie Zakres API UnityEngine.

W kilku przypadkach obowiązują dodatkowe ograniczenia.

| Przypadek | Zachowanie |
| --- | --- |
| Użycie nazwy z Unity 6, takiej jak `Rigidbody.linearVelocity`, `Rigidbody.linearDamping`, `Rigidbody.angularDamping`, `TMP_Text.textWrappingMode` lub `PhysicsMaterial` | Kod nie kompiluje się, ponieważ moduł nie zawiera tej składowej. Użyj nazwy z Unity 2022. |
| `TMP_TextInfo.Clear` lub `ClearLineInfo` | Powiązania istnieją, ale gra jedynie sprawdza dostęp i nie czyści danych. |
| Wywołanie `Object.GetInstanceID` na obiekcie z innej zawartości | Wywołanie zgłasza `WasmAccessDeniedException`, ponieważ wymaga zakresu `Self`. W przypadku obiektów z innej zawartości porównaj je bezpośrednio lub użyj `GetHashCode()`. |
| Dowolna z tych nazw w skrypcie avatara | Wywołanie zgłasza wyjątek, tak jak każde wywołanie składowej sprawdzającej dostęp (zobacz [Uprawnienia](../permissions.md)). |
| Składowe `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` lub `PointEffector2D` w propie | Powiązania istnieją, ale gra zachowuje te komponenty wyłącznie w światach, więc w propie nie ma komponentu, na którym skrypt mógłby je wywołać. |

## API z ograniczonym dostępem [#things-that-exist-but-are-restricted]

Te składowe mają powiązania, jednak o tym, jakie operacje może wykonać skrypt, decyduje sprawdzenie zakresu dostępu.

Metoda `GameObject.Find` ma powiązanie dla każdego typu zawartości i może zwrócić obiekt z zawartości zewnętrznej. Taki obiekt ma zakres `ExternalContent`, który pozwala skryptowi wyłącznie na odczyt. Metody `Object.Destroy` i `DestroyImmediate` wymagają natomiast, by obiekt docelowy należał do tej samej zawartości co skrypt.

Prefab jako zasób projektu ma zakres `None`, dlatego wywołania korzystające z jego uchwytu są odrzucane nawet przy próbie odczytu. Jedynym sposobem użycia tego zasobu jest wywołanie `Instantiate`, dostępne wyłącznie w światach.

## ScriptableObject [#scriptableobject]

Skrypty nie obsługują obiektów tego typu. `ScriptableObject` występuje jedynie jako typ bazowy, do którego odwołują się inne typy, i sam nie ma powiązania. Pola przechowujące obiekt typu `ScriptableObject` nie są przekazywane do modułu. Umieść wspólne dane w klasach z atrybutem `[WasmSerialized]` na komponencie `WasmBehaviour` albo w zwykłych polach komponentu służącego do konfiguracji. Sposób przekazywania danych opisuje strona [Serializacja](../serialization.md).

## System.IO [#systemio]

Moduł nie ma dostępu do systemu plików, a importy WASI obsługują puste implementacje z `WasmStubs`, których działanie przedstawia tabela.

| Import | Działanie |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Zwracają kod błędu `8` (`EBADF`). |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Zwracają `0`, lecz nie przekazują żadnych danych wyjściowych. |
| `environ_get`, `environ_sizes_get` | Zwracają `0`, a dane wyjściowe są puste. |
| `clock_time_get` | Zwraca odczyt z rzeczywistego zegara. |
| `random_get`, `mono_wasm_browser_entropy` | Zapisują w buforze wartości wygenerowane przez `System.Random`. |
| `sched_yield`, `poll_oneoff` | Zwracają wartość `0`. |

Do trwałego zapisu danych w świecie użyj API opisanego na stronie [Przechowywanie plików](../file-storage.md). Dane losowe z `random_get` nie są bezpieczne kryptograficznie, ponieważ funkcja korzysta z `System.Random`.

## System.Net i gniazda sieciowe [#systemnet-and-sockets]

Skrypty nie mają bezpośredniego dostępu do TCP, UDP ani HTTP. Do wymiany danych z innymi graczami w instancji służy API opisane na stronie [Komunikacja sieciowa](../networking.md). Uprawnienia świata `HttpApiAllowed` i `HttpAllowedDomains` istnieją, jednak w tym buildzie host nie udostępnia funkcji HTTP. Dostępne uprawnienia opisuje strona [Uprawnienia świata](../world-permissions.md).

## Procesy, P/Invoke i Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Obsługa |
| --- | --- |
| `System.Diagnostics.Process` | Moduł nie może uruchamiać procesów potomnych. |
| `[DllImport]` | Linker CVR określa, które funkcje moduł może importować. Importy spoza tego zestawu są zastępowane pustymi implementacjami. |
| `System.Reflection.Emit` | Zestaw narzędzi NativeAOT nie obsługuje tego API. Wygenerowany projekt ustawia też flagę `IlcDisableReflection`, chyba że refleksja jest włączona w deskryptorze `CCKWasmProjectDescriptor`. Włączenie refleksji znacznie zwiększa rozmiar modułu. |

## Wątki i operacje asynchroniczne [#threads-and-async]

Wątki WASM są wyłączone w konfiguracji Wasmtime, a `System.Threading.Thread` nie może uruchomić rzeczywistego wątku. Kod używający `Task` i `async` kompiluje się, lecz wykonuje się w całości w jednym wątku maszyny wirtualnej, w ramach tego samego wywołania zdarzenia, które go uruchomiło. Wywołanie dowolnego powiązania Unity lub CVR poza wątkiem głównym zgłasza `InvalidOperationException`.

## Zdarzenia nieprzekazywane przez hosta [#disallowed-events]

Host nigdy nie przekazuje do skryptów zdarzeń `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ani `OnConnectedToServer`. Przekazywanie zdarzeń opisuje strona [Zdarzenia](../events.md).

## Operacje i dostępne API [#summary]

| Operacja | Dostępny mechanizm |
| --- | --- |
| Odczyt lub zapis pliku | [Przechowywanie plików](../file-storage.md) w świecie z wymaganym uprawnieniem |
| Wysyłanie danych do innych graczy | [Komunikacja sieciowa](../networking.md) |
| Odczyt sygnałów z klawiatury lub myszy | `Input` w skryptach światów lub [Sterowanie w CVR](cvr-input.md) w dowolnym skrypcie |
| Tworzenie obiektów podczas działania gry | `Instantiate` dostępne wyłącznie w skryptach światów, bez obsługi w avatarach i propach |
| Odczyt tożsamości użytkownika | `Player.GetUserId()` w świecie z uprawnieniem `AccessUserIdentity` |
| Wczytanie zasobu podczas działania gry | Dodaj odwołanie do zasobu przed zbudowaniem projektu. |
| Wykonanie kodu w innym wątku | Brak obsługi |

## Powiązane tematy [#related]

[Wykaz powiązań API](bindings-surface.mdx) obejmuje wszystkie składowe, dla których istnieją powiązania. Strona [Zakres API UnityEngine](unity-surface.md) opisuje składowe dostępne wyłącznie w światach i ich zabezpieczenia, a [Uprawnienia](../permissions.md) wyjaśniają, dlaczego wywołanie składowej może zgłosić wyjątek nawet wtedy, gdy istnieje dla niej powiązanie.
