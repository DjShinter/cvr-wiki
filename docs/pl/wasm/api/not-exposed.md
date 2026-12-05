---
title: Niedostępne API
description: Sprawdź, których interfejsów API skrypt WASM w CVR nie może używać w CCK 4.0.3-Preview.2-WASM, co się stanie przy próbie wywołania i czego użyć w zamian.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Skrypt WASM ma dostęp tylko do typów Unity, dla których zdefiniowano powiązania, funkcji hosta `CVR` i kilku pustych implementacji WASI. Kod odwołujący się do pozostałych interfejsów albo nie skompiluje się ze środowiskiem uruchomieniowym modułu, albo zostanie powiązany z pustą implementacją zwracającą wyzerowany wynik. Poniżej znajdziesz najczęstsze braki i sposoby na ich obejście.

## Co się dzieje przy wywołaniu niedostępnego API

Dostępne API działa według listy dozwolonych wywołań. Wywołanie działa tylko wtedy, gdy jego import zdefiniowano w linkerze używanym przez daną zawartość. Definicje pochodzą z generowanych klas powiązań Unity w `WasmScripting.Bindings.*` (zobacz [Zakres powiązań](bindings-surface.mdx)), funkcji hosta `CVR` (zobacz [Funkcje hosta CVR](cvr-bindings.md)) oraz pustych implementacji WASI i środowiska uruchomieniowego w `WasmStubs`.

Jeśli moduł potrzebuje importu, którego brakuje w linkerze, `WasmVM.FillNonLinkedWithEmptyStubs` podstawia pustą implementację przed utworzeniem instancji. Wywołanie zwraca wtedy `0`, `false`, wyzerowaną strukturę lub pusty tekst i nigdy nie zgłasza wyjątku. Gdy wynik ma być obiektem, moduł dostaje uchwyt `0` i opakowuje go w obiekt różny od null. Tylko `-1` oznacza null, więc sprawdzenie, czy obiekt jest nullem, nie wykryje problemu. Tak samo zachowuje się skrypt awatara lub rekwizytu, który wywołuje funkcję dostępną tylko w świecie, ponieważ linker rekwizytu jej nie definiuje. Zobacz [Dwa linkery na stronie Dostępne typy UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Brak powiązania.

| Składowa | Czego użyć w zamian |
| --- | --- |
| `Application.platform`, `version`, `productName` | Niedostępne. Wybierz wariant kodu przy kompilacji za pomocą symboli `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` i `_WORLD`. |
| `Application.Quit`, `OpenURL` | Niedostępne. ChilloutVR zarządza procesem. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Niedostępne. Użyj [Przechowywania plików](../file-storage.md). |

## UnityEngine.Input (awatary i rekwizyty)

Powiązanie `Input` jest dostępne tylko w światach. W skryptach świata możesz użyć `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` i powiązanych składowych. Gdy CVR blokuje sterowanie, na przykład gdy menu ma fokus, wszystkie zwracają `0`, `false` lub pusty tekst.

Skrypty awatarów i rekwizytów nie mają powiązania `Input`. Użyj API sterowania CVR (zobacz [Sterowanie w CVR](cvr-input.md)) albo komponentów interakcji z trwałymi wywołaniami UnityEvent (zobacz [Przepinanie zdarzeń Unity](../unity-events-rewiring.md)). W świecie też lepiej sięgnąć po API sterowania CVR, bo `Input` nie daje użytecznych informacji o przyciskach kontrolerów VR.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Żaden z tych typów nie ma powiązania.

| Typ | Uwagi |
| --- | --- |
| `Screen` | Oknem zarządza ChilloutVR. |
| `PlayerPrefs` | W światach użyj [Przechowywania plików](../file-storage.md). Awatary i rekwizyty nie mają trwałego zapisu danych. |
| `Resources.Load`, `AssetBundle` | Skrypt nie może wczytać zasobów, których nie było w przesłanej zawartości. Odwołuj się do zasobów przez serializowane pola. |

## UnityEngine.SceneManagement

Brak powiązań, również dla struktury `Scene` dostępnej we wcześniejszych kompilacjach. ChilloutVR sam wczytuje sceny światów.

## Miksery dźwięku i AudioListener

`AudioMixer`, `AudioMixerSnapshot` i `AudioListener` nie mają już powiązań. `AudioMixerGroup` występuje tylko jako wartość `AudioSource.outputAudioMixerGroup`. Możesz ją ustawić, jeśli źródło dźwięku i grupa należą do twojej zawartości. Dźwięk z `AudioSource` dodanego podczas działania lub odtwarzany przez `AudioSource.PlayClipAtPoint` trafia automatycznie do grupy miksera świata.

## Korutyny i instrukcje yield

`Coroutine`, `MonoBehaviour.StartCoroutine` i typy `WaitFor*` nie mają powiązań. Jeśli chcesz wykonać coś z opóźnieniem, odmierzaj czas we własnym kodzie w `Update` albo użyj prostej maszyny stanów, której kolejne kroki sam wywołujesz.

## Większość typów UnityEngine.Rendering

Powiązania ma tylko 9 typów z przestrzeni nazw Rendering: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` i `SphericalHarmonicsL2`. W porównaniu z wcześniejszymi kompilacjami zniknęły między innymi `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` oraz typy do śledzenia promieni z `UnityEngine.Experimental.Rendering`. Bufor poleceń możesz podpiąć do kamery tylko w świecie.

## API dostępne tylko w światach

Te interfejsy są dostępne wyłącznie w linkerze świata. W skrypcie awatara lub rekwizytu wywołania trafiają do pustych implementacji.

| Grupa | API |
| --- | --- |
| Tworzenie obiektów | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktory tekstur i tekstur renderowania, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Zapis stanu globalnego | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, ustawienia cieni w `QualitySettings`, dane i połączenia siatki nawigacji NavMesh |
| GPU i bezpośrednie renderowanie | `Graphics.Blit` i wszystkie przeciążenia `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktory `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Sterowanie i awatary | `Input`, `AvatarBuilder` |
| API światów CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Pełną listę znajdziesz w sekcji [Składowe dostępne tylko w światach](unity-surface.md#world-only-members) na stronie Dostępne typy UnityEngine.

## API obecne w module bez możliwości wywołania

Kod odwołujący się do poniższych nazw kompiluje się, ale wywołania nigdzie nie działają z powodu rozbieżności między modułem WASM dla CCK a kompilacją gry.

| API | Zachowanie w bieżącej kompilacji gry |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` i pozostałe) | Moduł deklaruje ten typ, ale żaden linker nie definiuje importów `CVRClone_*`. W światach, rekwizytach i awatarach każde wywołanie trafia do pustej implementacji. `Create` zwraca klon z uchwytem `0` i niczego nie klonuje. |
| `UnityEngine.PhysicsMaterial` i `PhysicMaterial` | Gra ma powiązanie `PhysicsMaterial`, ale w module dostępna jest tylko nazwa `PhysicMaterial` z Unity 2022. Kod używający `PhysicsMaterial` nie skompiluje się. Bieżąca kompilacja gry nie ma już powiązania `PhysicMaterial`, więc każde wywołanie `PhysicMaterial` trafia do pustej implementacji. Materiały fizyczne ustawiaj na koliderze w edytorze. Skrypty nie mogą ich tworzyć ani zmieniać. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Mają powiązania, ale zawsze zgłaszają `NotImplementedException`. Użyj `LocalPlayer.CharacterController.SetPosition` i `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Mają powiązania dla światów, ale zawsze zgłaszają `NotImplementedException`. W rekwizytach i awatarach trafiają do pustych implementacji. |

## Nazwy z Unity 2022, które straciły powiązania w grze

Moduł WASM dla CCK wygenerowano na podstawie starszego zestawu powiązań gry z Unity 2022, więc nadal zawiera te nazwy. Z bieżącej kompilacji gry usunięto ten zestaw, przez co w obu linkerach brakuje 125 funkcji hosta. Skrypt, który używa jednej z nich, nadal się kompiluje i wczytuje. W światach, rekwizytach i awatarach wywołanie trafia do pustej implementacji. Nie robi nic i zwraca bez błędu `0`, `false`, wektor zerowy lub obiekt z uchwytem `0`. Nazwy z Unity 6, które zastąpiły część z nich (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), także nie mają powiązań. Takie składowe oznaczono jako niedziałające na ich stronach w [Dokumentacji typów](/wasm/api/types/). Wskazuje je też [walidator](../validator.mdx).

| Usunięte składowe | Czego użyć w zamian |
| --- | --- |
| `Rigidbody.velocity` | Odczytaj prędkość przez `rb.GetPointVelocity(rb.worldCenterOfMass)`. Zmień ją przez `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` nadal działa. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Ustaw tłumienie i masę w panelu Inspector lub użyj `mass`, które nadal ma powiązanie. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Użyj `AddForce` i `bodyType`. Tłumienie ustaw w panelu Inspector. |
| `ArticulationBody.velocity` | Brak zamiennika z powiązaniem. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Porównuj obiekty bezpośrednio, użyj `GetHashCode()` lub odczytaj `RaycastHit.collider`. |
| `PhysicMaterial` (wszystkie składowe) | Ustaw materiał na koliderze w edytorze. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Brak zamiennika z powiązaniem. |
| Metody `Physics2D`: `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` oraz niektóre przeciążenia `RaycastNonAlloc` i `GetRayIntersectionNonAlloc` | Użyj metod rzutowania, które przydzielają pamięć, na przykład `Physics2D.Raycast` i `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter` oraz składowe typów `AreaEffector2D` i `PointEffector2D` o nazwach `drag` i `angularDrag` | Brak zamiennika z powiązaniem. |
| `Light.shape`, `Light.cookieSize` | Ustaw je w panelu Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Brak zamiennika z powiązaniem. |
| `OffMeshLink` (wszystkie składowe), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Użyj `NavMeshLink` z `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Ustaw zawijanie tekstu i kerning w panelu Inspector. `SetText(string)` i `text` nadal działają. |
| W typie `TMP_Asset`: `hashCode`, `instanceID`, `materialHashCode`. Dalej `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, w typie `TMP_CharacterInfo`: `spriteAsset` i `spriteIndex`, oraz `TMP_TextInfo.Clear`, `ClearLineInfo` | Brak zamiennika z powiązaniem. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` z `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Użyj innych przeciążeń tej samej składowej. |

## API z ograniczonym dostępem

Te składowe mają powiązania, ale zakres dostępu ogranicza operacje, które możesz wykonać.

`GameObject.Find` ma powiązanie dla każdego typu zawartości i może zwracać obiekty z innej zawartości. Mają one zakres `ExternalContent` i możesz je tylko odczytywać. `Object.Destroy` i `DestroyImmediate` wymagają, by obiekt docelowy należał do twojej zawartości.

Zasoby typu prefab mają zakres `None`. Każde wywołanie z uchwytem takiego zasobu jest odrzucane, także próba odczytu. Z takiego zasobu możesz skorzystać tylko przez `Instantiate`, dostępne wyłącznie w światach.

## ScriptableObject

Brak obsługi. `ScriptableObject` pojawia się tylko jako typ bazowy i nie ma powiązania. Pola przechowujące `ScriptableObject` nie trafiają do modułu. Wspólne dane umieść w klasach z atrybutem `[WasmSerialized]` na komponencie `WasmBehaviour` albo w zwykłych polach osobnego komponentu przeznaczonego na konfigurację. Zobacz [Serializację](../serialization.md).

## System.IO

Skrypt nie ma dostępu do systemu plików. Importy WASI w `WasmStubs` to puste implementacje o następującym zachowaniu.

| Import | Zachowanie |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Zwracają `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Zwracają `0` bez zapisu danych wyjściowych |
| `environ_get`, `environ_sizes_get` | Zwracają `0` i puste dane wyjściowe |
| `clock_time_get` | Odczytuje rzeczywiste zegary |
| `random_get`, `mono_wasm_browser_entropy` | Wypełniają bufor wartościami z `System.Random` |
| `sched_yield`, `poll_oneoff` | Zwracają `0` |

Do trwałego zapisu danych w świecie użyj [Przechowywania plików](../file-storage.md). Funkcja `random_get` pobiera dane z `System.Random`, więc nie są one bezpieczne kryptograficznie.

## System.Net i gniazda sieciowe

Skrypt nie ma bezpośredniego dostępu do TCP, UDP ani HTTP. Do komunikacji z innymi graczami w instancji użyj [Komunikacji sieciowej](../networking.md). Uprawnienia świata `HttpApiAllowed` i `HttpAllowedDomains` istnieją, ale w tej kompilacji host nie udostępnia funkcji HTTP. Zobacz [Uprawnienia świata](../world-permissions.md).

## Procesy, P/Invoke i Reflection.Emit

| API | Stan |
| --- | --- |
| `System.Diagnostics.Process` | Brak procesów potomnych. |
| `[DllImport]` | Moduł może importować tylko funkcje zdefiniowane przez linker CVR. Resztę zastępują puste implementacje. |
| `System.Reflection.Emit` | Niekompatybilne z narzędziami NativeAOT. Wygenerowany projekt ustawia też `IlcDisableReflection`. Jeśli włączysz refleksję w `CCKWasmProjectDescriptor`, ta flaga nie zostanie ustawiona, a rozmiar modułu znacznie wzrośnie. |

## Wątki i operacje asynchroniczne

Konfiguracja Wasmtime nie włącza wątków WASM, a `System.Threading.Thread` nie może uruchomić rzeczywistego wątku. Kod używający `Task` i `async` kompiluje się, ale całość działa w jednym wątku maszyny wirtualnej, podczas wywołania zdarzenia, które uruchomiło ten kod. Każde powiązanie Unity i CVR zgłasza też `InvalidOperationException`, jeśli wywołasz je spoza wątku głównego.

## Niedozwolone zdarzenia

Host nigdy nie wywołuje `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ani `OnConnectedToServer`. Zobacz [Zdarzenia](../events.md).

## Podsumowanie

| Co chcesz zrobić | Czego użyć |
| --- | --- |
| Odczytać lub zapisać plik | [Przechowywanie plików](../file-storage.md) (tylko w świecie, wymaga uprawnienia) |
| Wysłać dane do innych graczy | [Komunikacja sieciowa](../networking.md) |
| Odczytać sygnały z klawiatury lub myszy | W świecie `Input`, a w dowolnym skrypcie [Sterowanie w CVR](cvr-input.md) |
| Przywołać obiekty podczas działania | `Instantiate` w światach. Awatary i rekwizyty nie mogą tego robić |
| Odczytać tożsamość użytkownika | `Player.GetUserId()` z uprawnieniem świata `AccessUserIdentity` |
| Wczytać zasób podczas działania | Dodaj odwołanie do zasobu przed kompilacją |
| Uruchomić kod w innym wątku | Niedostępne |

## Zobacz też

Na stronie [Zakres powiązań](bindings-surface.mdx) znajdziesz wszystkie powiązane składowe. Strona [Dostępne typy UnityEngine](unity-surface.md) opisuje składowe dostępne tylko w światach i warunki dostępu, a [Uprawnienia](../permissions.md) wyjaśniają, dlaczego wywołanie z powiązaniem wciąż może zgłosić wyjątek.
