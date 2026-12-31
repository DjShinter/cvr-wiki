---
title: Niedostępne API
description: "Elementy niedostępne w WASM ChilloutVR, skutki prób ich użycia (błąd budowania, wywołanie bez efektu lub wyjątek) i zamienniki."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

Skrypt WASM może korzystać wyłącznie z typów Unity, dla których istnieją powiązania, API ChilloutVR i zwykłego kodu C#. Na tej stronie opisano najczęściej spotykane braki, skutki prób użycia niedostępnych składowych oraz dostępne zamienniki.

## Zachowanie niedostępnego API [#how-a-missing-api-behaves]

Unity kompiluje skrypt z użyciem pełnego API Unity, dlatego edytor akceptuje kod korzystający z elementów niedostępnych w grze. Dalsze zachowanie zależy od tego, czego brakuje.

| Brak | Skutek |
| --- | --- |
| Typ lub składowa nie występuje w API buildu (`Application`, `StartCoroutine`, `FindObjectOfType` i pozostałe wymienione na tej stronie) | Budowanie kończy się błędem CS0103, CS0117, CS0246 lub CS1061, mimo że Unity skompilowało skrypt |
| Składowa istnieje, ale jest dostępna tylko w światach, a skrypt należy do propa lub avatara | Kod kompiluje się, ale wywołanie nie wykonuje operacji. Wynikiem jest 0, `false`, wyzerowana struktura, `null` (również dla ciągów znaków i tablic zwracanych przez składowe Unity) albo obiekt, który nie odpowiada rzeczywistemu obiektowi |
| Składowa istnieje, ale gra jej nie obsługuje | Zgłasza wyjątek lub niczego nie wykonuje w żadnym rodzaju zawartości, zobacz [Składowe obecne w module, których nie można użyć](#in-the-module-but-not-callable) |

Strona [Dokumentacja API](index.md#when-a-call-does-not-work-where-you-are) opisuje poszczególne wyniki i komunikaty o błędach.

## Application, Screen, PlayerPrefs i wczytywanie zasobów [#application-screen-playerprefs-and-loading]

Żaden z poniższych elementów nie ma powiązania. Kod, który się do nich odwołuje, nie przechodzi budowania.

| API | Zamiennik |
| --- | --- |
| `Application.platform`, `version`, `productName` | Rozdziel kod podczas budowania za pomocą `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` lub `_AVATAR` albo wywołaj `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Brak możliwości. Proces należy do gry |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Przechowywanie plików](../file-storage.md) w światach. Propy i avatary nie mają dostępu do magazynu danych |
| `Screen`, `Cursor` | Niedostępne. Okno należy do gry |
| `Resources.Load`, `AssetBundle` | Przypisz zasoby do pól skryptu. Zawartość nie może wczytywać zasobów, których nie przesłano wraz z nią |
| `SceneManager`, `Scene` | Niedostępne. Gra samodzielnie wczytuje sceny światów |

## Wyszukiwanie obiektów [#finding-objects]

`GameObject.Find(string)` działa w światach i propach oraz przeszukuje aktywne obiekty wszystkich wczytanych scen. Może więc zwrócić obiekty zawartości zewnętrznej, które można odczytywać, ale których nie można modyfikować. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` i `DontDestroyOnLoad` nie istnieją w buildzie. Przypisz potrzebne obiekty do pól lub przeszukaj hierarchię pod obiektem głównym zawartości, do której należy skrypt, za pomocą `Transform.Find` i `GetComponentsInChildren<T>()`.

## Sterowanie w propach i avatarach [#input-in-props-and-avatars]

`UnityEngine.Input` jest dostępne wyłącznie w światach. W propach i avatarach każde wywołanie odczytu kompiluje się i zwraca `0`, `false` lub `null` w przypadku `Input.inputString`. Do odczytu sygnałów sterowania gracza służy [Sterowanie w CVR](cvr-input.md), dostępne dla każdego rodzaju zawartości. Można też użyć komponentów interakcji wykorzystujących zdarzenia UnityEvents, zobacz [Przepinanie wywołań zdarzeń Unity](../unity-events-rewiring.md).

## Miksery dźwięku i AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` i `AudioListener` nie mają powiązań. `AudioMixerGroup` występuje wyłącznie jako wartość `AudioSource.outputAudioMixerGroup`, a jej zapis wymaga, aby zarówno źródło dźwięku, jak i grupa miksera należały do tej samej zawartości co skrypt. Dźwięk z komponentu `AudioSource` dodanego przez skrypt świata podczas działania gry i ze źródła tworzonego przez `AudioSource.PlayClipAtPoint` trafia na wyjście efektów dźwiękowych świata.

## Korutyny i Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` i typy `WaitFor*` nie występują w buildzie. Operacje zależne od czasu wykonuj w `Update` przy użyciu własnego timera albo aktualizuj tam niewielką maszynę stanów.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Większość typów UnityEngine.Rendering [#most-of-unityenginerendering]

Powiązania istnieją dla dziewięciu typów z przestrzeni nazw `UnityEngine.Rendering`. Są to `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` i `SphericalHarmonicsL2`. Nie ma powiązań dla `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` i typów związanych ze śledzeniem promieni. Dołączenie bufora poleceń do kamery jest możliwe tylko w światach.

## API dostępne tylko w światach [#world-only-apis]

Poniższe API istnieją, ale umożliwiają wykonywanie operacji wyłącznie skryptom światów. W avatarach i propach kod kompiluje się, lecz wywołania niczego nie wykonują.

| Grupa | API |
| --- | --- |
| Tworzenie obiektów | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktory tekstur renderowania, wszystkie konstruktory tekstur poza ośmioargumentowym konstruktorem `Texture2D`, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Wspólny stan | Metody zapisu właściwości `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, metody zapisu ustawień cieni w `QualitySettings`, dane i połączenia siatki nawigacji NavMesh |
| GPU i bezpośrednie renderowanie | `Graphics` (z wyjątkiem jednego przeciążenia `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktory `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Ustawienia źródła dźwięku | Metody zapisu właściwości `AudioSource.priority` i `AudioSource.spatialize` (odczyt działa w propach) |
| Sterowanie i avatary | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Pełny wykaz zawiera sekcja [Składowe dostępne tylko w światach](unity-surface.md#world-only-members).

## Składowe obecne w module, których nie można użyć [#in-the-module-but-not-callable]

Poniższe nazwy występują tylko w jednym z dwóch środowisk kompilacji skryptu albo występują w obu, lecz nie działają w grze.

| API | Zachowanie w bieżącym buildzie gry |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` i pozostałe składowe) | Istnieje w buildzie, lecz brakuje go w Unity, więc skrypt korzystający z tego typu nie kompiluje się w Unity. Nawet w buildzie gra nie obsługuje tego API. Wywołania niczego nie wykonują, a `Create` zwraca klon, który nie odpowiada rzeczywistemu obiektowi |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Istnieją w Unity, lecz nie w buildzie, więc budowanie kończy się błędem. Zobacz [Kamery CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` i pozostałe składowe) | Istnieje w buildzie, lecz nie w Unity. Każda składowa ma pustą implementację, zwraca `null` lub `0` i niczego nie wykonuje |
| `CVR.CVRUtils.CrashVM()` | Istnieje w buildzie, lecz nie w Unity, więc umieść wywołanie wewnątrz `#if CVR_SCRIPTING_ENVIRONMENT`. W grze działa i zatrzymuje na lokalnym kliencie wszystkie skrypty danego świata lub danej kopii propa lub avatara aż do ponownego wczytania zawartości (zobacz [Limity](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Klasa istnieje w Unity, ale w buildzie nie występuje pod tą nazwą, więc budowanie kończy się błędem. Przechwytuj `Exception` |
| `UnityEngine.PhysicsMaterial` | Budowanie kończy się błędem. Użyj nazwy z Unity 2022, czyli `PhysicMaterial`, która działa w światach i propach (zobacz [Nazwy z Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Zawsze zgłaszają wyjątek. Gra zapisuje w logu `NotImplementedException`, ale skrypt otrzymuje wyjątek z komunikatem `The method or operation is not implemented.` (w avatarze jest to błąd dostępu), więc przechwytuj `Exception`. Użyj `LocalPlayer.CharacterController.SetPosition` i `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Dostępne tylko w skryptach świata, w których zawsze zgłaszają ten sam błąd braku implementacji, więc przechwytuj `Exception`. W propie lub avatarze `GetCurrentWorld` zwraca obiekt nieodpowiadający rzeczywistemu obiektowi, a `Name` i `ContentId` zgłaszają `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Zwraca obiekt gracza, który nie odpowiada rzeczywistemu graczowi, zobacz [Komunikacja sieciowa](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Nie wykonuje operacji w żadnym rodzaju zawartości i zwraca `false`. Odczyt przez `GetSpatializerFloat` nadal działa. Kształtuj dźwięk przestrzenny za pomocą `spatialBlend`, `spread`, `minDistance` i `maxDistance` |
| `GameObject.AddComponent<T>()` z własną klasą dziedziczącą po `WasmBehaviour` | Zgłasza wyjątek w światach i propach. Działa w trybie Play Mode w Unity, więc błąd ujawnia się dopiero podczas testów w grze. Dodaj komponent skryptu do obiektu w Unity i włączaj go w razie potrzeby przez `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Zobacz [Atrybuty C# w skryptach WASM](available-attributes.md) |

## Nazwy z Unity 2022 [#unity-2022-names]

Moduł WASM dla CCK powstał na podstawie Unity 2022, więc udostępnia starsze nazwy (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` i inne), podczas gdy gra korzysta z Unity 6. Gra przekazuje wywołania tych składowych do odpowiedników w Unity 6, więc `velocity`, `drag` i `angularDrag` odpowiadają za `linearVelocity`, `linearDamping` i `angularDamping`. Działają w światach i propach zgodnie ze zwykłymi zasadami dostępu do zawartości, do której należy skrypt. Pełny wykaz zawiera sekcja [Nazwy z Unity 2022](unity-surface.md#unity-2022-names) na stronie Zakres API UnityEngine.

| Sytuacja | Skutek |
| --- | --- |
| Użycie nazwy z Unity 6, takiej jak `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` lub `PhysicsMaterial` | Budowanie kończy się błędem. Użyj nazwy z Unity 2022 |
| `TMP_TextInfo.Clear` lub `ClearLineInfo` | Wywołanie działa, lecz niczego nie czyści |
| `Object.GetInstanceID` na obiekcie zawartości zewnętrznej | Zgłasza wyjątek, ponieważ obiekt musi należeć do tej samej zawartości co skrypt. Porównuj obiekty za pomocą `==` lub użyj `GetHashCode()` |
| Dowolna z tych nazw w skrypcie avatara | Zgłasza wyjątek, podobnie jak każda składowa sprawdzająca dostęp |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` lub `PointEffector2D` w propie | Składowe istnieją, ale gra zachowuje te komponenty tylko w światach, więc prop nie ma obiektów, na których można je wywołać |

## Powiązania z ograniczeniami [#bound-but-restricted]

Poniższe operacje działają w określonych granicach. `Object.Destroy` i `DestroyImmediate` wymagają, by obiekt należał do tej samej zawartości co skrypt. Wywołania na obiektach zawartości zewnętrznej pozwalają na odczyt bez możliwości modyfikacji. Każde wywołanie na prefabie będącym zasobem projektu poza sceną jest odrzucane, w tym przy odczycie i użyciu `Instantiate`. Aby przywoływać kopie obiektów w świecie, umieść na jego scenie nieaktywny obiekt wzorcowy i twórz jego instancje.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject i Gizmos [#scriptableobject-and-gizmos]

Kod korzystający z `ScriptableObject` kompiluje się, lecz typ ten nie ma żadnych powiązanych składowych, więc skrypt nie może odczytywać danych z zasobu typu ScriptableObject. Przechowuj wspólne ustawienia w klasach z atrybutem `[Serializable]` i modyfikatorem `partial` lub w komponencie skryptu służącym do konfiguracji (zobacz [Serializacja](../serialization.md#your-own-classes-and-structs)). `Gizmos` istnieje, aby kod `OnDrawGizmos` przechodził budowanie, lecz każde wywołanie `Gizmos` w grze niczego nie wykonuje.

## Dostęp do plików, sieci i systemu [#files-network-and-system-access]

Skrypty nie mają dostępu do systemu plików. `System.IO` kompiluje się, lecz żadne dane nie trafiają na dysk. Do zapisywania danych w światach użyj API opisanego na stronie [Przechowywanie plików](../file-storage.md). Nie ma też dostępu do sieci poza [komunikacją sieciową](../networking.md) pomiędzy kopiami skryptu, w tym dostępu do gniazd sieciowych i HTTP. Uprawnienia świata `HttpApiAllowed` i `HttpAllowedDomains` istnieją, ale bieżący build gry nie udostępnia odpowiedniego API HTTP.

`DateTime.UtcNow` i `Stopwatch` odczytują rzeczywiste zegary. Wartości losowe żądane przez środowisko uruchomieniowe od systemu, np. przez `Guid.NewGuid()`, `RandomNumberGenerator` oraz przy domyślnym inicjowaniu generatorów, pochodzą z generatora, który nie jest bezpieczny kryptograficznie. Nie używaj ich do generowania poufnych wartości. Do zapisu komunikatów w logu gry użyj `Debug.Log`.

| API | Obsługa |
| --- | --- |
| `System.Diagnostics.Process` | Brak dostępu do procesów |
| `[DllImport]` | Kompiluje się, ale wywołanie metody zgłasza `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Nie ma dostępnego kodu natywnego do wywołania |
| `System.Reflection.Emit` | Brak obsługi w kompilatorze używanym przez CCK. Zwykła refleksja jest wyłączona, chyba że włączono ją w `CCKWasmProjectDescriptor`, co znacznie zwiększa rozmiar modułu |
| `System.Threading.Thread`, `Task`, `async` | Kompilują się, lecz skrypt ma tylko jeden wątek, więc żadne operacje nie wykonują się równolegle. Każde wywołanie Unity i CVR musi pochodzić z wątku głównego |

## Zdarzenia, których gra nie wywołuje [#events-that-never-run]

Gra nigdy nie wywołuje `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ani `OnConnectedToServer` w komponencie `WasmBehaviour`. Wykaz wywoływanych zdarzeń znajduje się na stronie [Zdarzenia](../events.md).

## Operacje i dostępne API [#summary]

| Operacja | Dostępny mechanizm |
| --- | --- |
| Odczyt lub zapis pliku | [Przechowywanie plików](../file-storage.md) (w świecie, za zgodą gracza) |
| Wysyłanie danych do innych graczy | [Komunikacja sieciowa](../networking.md) |
| Odczyt sygnałów z klawiatury, myszy lub kontrolerów | [Sterowanie w CVR](cvr-input.md) w dowolnej zawartości, `Input` w światach |
| Przywoływanie obiektów podczas działania gry | Tworzenie kopii obiektu wzorcowego ze sceny za pomocą `Instantiate` w światach. Brak obsługi w propach i avatarach |
| Opóźnienie wykonania operacji | Timer w `Update` |
| Odczyt tożsamości gracza | `Player.GetUserId()` z uprawnieniem świata `AccessUserIdentity` |
| Wczytywanie zasobu podczas działania gry | Przypisz zasób do pola przed zbudowaniem projektu |
| Wykonywanie kodu w innym wątku | Brak możliwości |

## Powiązane tematy [#related]

[Wykaz powiązań API](bindings-surface.mdx) zawiera wszystkie elementy, dla których istnieją powiązania. Strona [Zakres API UnityEngine](unity-surface.md) opisuje składowe dostępne wyłącznie w światach i ich limity, a [Uprawnienia](../permissions.md) wyjaśniają, dlaczego wywołanie składowej może zgłosić wyjątek mimo istnienia powiązania.
