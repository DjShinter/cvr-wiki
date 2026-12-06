---
title: Zakres API UnityEngine
description: "Generowanie i nazewnictwo powiązań Unity i TMPro, ich dostępność w skryptach światów oraz ograniczenia wynikające ze sprawdzania dostępu i klasy zabezpieczające."
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Gdy skrypt korzysta z typu Unity, wywołanie przechodzi przez wygenerowaną klasę powiązań. Każdy udostępniony typ ma własną klasę `<Type>Links` z metodami `BindWorld` i `BindProp`, które rejestrują powiązania w dwóch osobnych linkerach. Skrypty światów mają do dyspozycji około 6970 funkcji Unity, a skrypty avatarów i propów około 6640. Różnica polega na tym, że tylko skrypty światów mogą tworzyć obiekty, zmieniać stan globalny, wykonywać obliczenia na GPU i bezpośrednio renderować. W każdym wywołaniu gra sprawdza zakres dostępu, a przy operacjach wymagających dodatkowych zabezpieczeń specjalne klasy ograniczają lub odrzucają wartości argumentów.

Działanie powiązań opisano poniżej, a pełną listę udostępnionych typów zawiera [Wykaz powiązań API](bindings-surface.mdx).

## Klasy powiązań w CCK i grze [#where-the-binders-live]

| Dostępność | Przestrzeń nazw (wszystkie w `Assembly-CSharp.dll`) | Zawartość |
| --- | --- | --- |
| CCK i gra | `WasmScripting.Bindings.<Namespace>` (np. `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Osobna wygenerowana klasa powiązań dla każdego typu |
| CCK i gra | `WasmScripting.Bindings.Manual` | Napisane ręcznie klasy `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK i gra | `WasmScripting` | Klasy zabezpieczające |
| Tylko w grze, w gałęzi public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importy zapewniające zgodność z Unity 2022, pomijane przy rejestracji w buildzie public-scripting |

Rejestracja przez `WasmScripting.Bindings.RegisterBindings` obejmuje każdą klasę powiązań, a nagłówek wskazuje, że kod powstał automatycznie. CCK zawiera osobną kopię, dzięki której skrypty działają w trybie testowym edytora. Klient korzysta z kopii dołączonej do gry.

## Moduły importu i nazwy funkcji [#import-modules-and-names]

Powiązania Unity należą do modułów importu WASM, których nazwy odpowiadają przestrzeniom nazw .NET.

| Moduł importu | Liczba funkcji w linkerze świata |
| --- | --- |
| `UnityEngine` | ok. 5110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Podane liczby obejmują funkcje wygenerowane w buildzie gry. Klasy powiązań napisane ręcznie dodają jeszcze kilka funkcji, w tym `Debug_fn_Log_1` i `Object_fn_Instantiate_1`.

Nazwy funkcji powstają według wzorca `<Type>_<kind>_<Member>_<overload>`.

| Rodzaj | Przykład | Znaczenie |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Metoda odczytu właściwości |
| `set` | `Transform_set_position_1` | Metoda zapisu właściwości |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metoda z numerem przeciążenia na końcu nazwy |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktor |

W przypadku typu zagnieżdżonego podkreślenie oddziela jego nazwę od nazwy typu nadrzędnego (`ParticleSystem_MainModule_get_duration_1`). Skrypt nie musi używać nazw importów bezpośrednio, ponieważ środowisko uruchomieniowe pobierane przez CCK (moduł 0.0.86) udostępnia te funkcje przez zwykłe API Unity.

## Linker świata i linker propa [#two-linkers]

`BindingManager` tworzy oba linkery raz na sesję.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` wywołuje tylko `RegisterBindings.RegisterProp` oraz wspólne dla obu linkerów klasy powiązań napisane ręcznie. Moduły światów korzystają z `WasmManager.WorldLinker`, a moduły avatarów i propów z `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatary nie mają osobnego zestawu powiązań, więc ich skrypty widzą dokładnie to samo API co skrypty propów.

Brak powiązania funkcji w linkerze nie powoduje błędu podczas wczytywania. Przed utworzeniem instancji modułu `WasmVM` podstawia pod każdy nierozwiązany import pustą implementację, która zwraca wyzerowany wynik. Jeśli skrypt propa wywoła funkcję dostępną tylko w światach, otrzyma `0`, `false`, wyzerowaną strukturę lub pusty ciąg znaków, bez zgłoszenia wyjątku. Gdy funkcja ma zwrócić obiekt, wynikiem jest uchwyt `0`. Ponieważ tylko `-1` oznacza null, moduł tworzy dla otrzymanego uchwytu obiekt opakowujący różny od null, który nie reprezentuje żądanego obiektu. Jeśli wspólny kod może działać także w propie, sprawdź typ zawartości, zanim oprzesz działanie skryptu na wywołaniu dostępnym tylko w światach.

## Typy dostępne tylko w światach [#world-only-types]

Siedem klas powiązań ma pustą metodę `BindProp`. Klasy te odpowiadają typom `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` oraz `AvatarBuilder`. Wyłącznie w światach dostępne są również napisane ręcznie powiązania metod `GraphicsBuffer.SetData` i `GetData`. W starszych buildach gra udostępniała propom dwa elementy z tej grupy za pośrednictwem klasy zgodności z Unity 2022. Chodzi o przeciążenie `Graphics.DrawMeshInstanced` z dwunastoma argumentami (trzy ostatnie parametry mają typy `Camera`, `LightProbeUsage` i `LightProbeProxyVolume`) oraz o `RenderParams.lightProbeProxyVolume`. Bieżący build gry nie rejestruje już tej klasy, więc oba importy pozostają bez powiązania, a wszystkie wywołania `Graphics` w propach trafiają do pustych implementacji.

## Składowe dostępne tylko w światach [#world-only-members]

Nawet w klasach powiązań wspólnych dla obu linkerów część składowych nie trafia do linkera propa. Dotyczy to składowych służących do tworzenia obiektów, zmiany stanu globalnego oraz bezpośredniego renderowania.

| Grupa | Składowe |
| --- | --- |
| Tworzenie obiektów | `Object.Instantiate` (wszystkie cztery przeciążenia) oraz `GameObject.AddComponent` (powiązania napisane ręcznie, `BindWorldOnly`) |
| Tworzenie obiektów | Konstruktory typów `GameObject`, `Material`, `Mesh`, `Texture2D` (wszystkie przeciążenia), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` i `RenderParams`. Powiązanie zapewniające zgodność z Unity 2022 udostępniało propom konstruktor `new PhysicMaterial(...)`, którego bieżący build gry nie udostępnia już żadnemu typowi zawartości. |
| Tworzenie obiektów | Metody fabryczne `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` i `ReleaseTemporary`, `Texture2D.PackTextures` oraz `Collider2D.CreateMesh` |
| Stan globalny | Wszystkie metody zapisu właściwości `RenderSettings` (mgła, oświetlenie otoczenia, skybox, słońce i odbicia) |
| Stan globalny | `Shader.SetGlobal*` |
| Stan globalny | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Stan globalny | `Time.timeScale`, `Random.InitState` |
| Stan globalny | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Stan globalny | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Stan globalny | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Stan globalny | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Bezpośrednie renderowanie | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` oraz metody z rodzin `AddCommandBuffer` i `RemoveCommandBuffer` |
| Bezpośrednie renderowanie | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Bezpośrednie renderowanie | `Texture2D.ReadPixels` |

Skrypty wszystkich typów zawartości nadal mogą odczytywać wartości tych właściwości (np. `RenderSettings.fogColor` lub `Time.timeScale`), a prawo zapisu mają tylko skrypty światów.

## Sprawdzanie dostępu [#access-checks]

Przed wykonaniem operacji w Unity każda wygenerowana funkcja ustala, na jakie obiekty wskazują uchwyty, po czym wywołuje `CheckAccess`.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Sprawdzanie dostępu nie wymaga już argumentu określającego typ zawartości, ponieważ to linker rozstrzyga, które funkcje skrypt może wywołać. Sprawdzanie obejmuje zakres uchwytów i kontekst właściciela skryptu.

| Kryterium | Wartości |
| --- | --- |
| Zakres każdego uchwytu użytego w wywołaniu | `Self` (wewnątrz zawartości, do której należy skrypt), `ExternalContent` (pozostałe obiekty na scenie, w tym obiekty CVR) lub `None` (prefaby jako zasoby projektu, zawsze niedostępne) |
| Kontekst właściciela wykonywanego skryptu | `Self` lub `Other` w przypadku propów, `Any` w przypadku światów |

Maski używane przez wygenerowane klasy powiązań zależą od rodzaju składowej.

| Rodzaj składowej | Maska zakresu | Działanie |
| --- | --- | --- |
| Metody odczytu właściwości i pozostałe metody tylko do odczytu | `Self` lub `ExternalContent` | Skrypt może odczytywać dane wszystkich obiektów na scenie, w tym graczy i obiektów samej gry. Jedynym wyjątkiem są prefaby jako zasoby projektu. |
| Metody zapisu właściwości i pozostałe metody zmieniające stan | `Self` | Skrypt może zmieniać tylko obiekty w zawartości, do której należy. Sprawdzeniu podlegają również obiekty przekazane jako argumenty. |
| Składowe statyczne | `Self` lub `Self` / `ExternalContent` | Powiązanie przekazuje zakres obiektu docelowego jako `Any`, więc warunek zakresu jest zawsze spełniony, a o dostępie decyduje sprawdzenie właściciela. |

Każda wygenerowana klasa powiązań przekazuje maskę właściciela `Any`. Ponieważ jednak w tym buildzie gry `CVRScriptContext` rozpoznaje tylko `CVRSpawnable` (prop) i `CVRWorld` (świat), obiekt główny avatara otrzymuje kontekst właściciela `None`, który nie spełnia nawet maski `Any`. W rezultacie gra odmawia skryptom avatarów dostępu do każdego wywołania Unity, które uruchamia `CheckAccess`. Szczegóły opisuje strona [Uprawnienia](../permissions.md).

Jeśli sprawdzanie dostępu wykaże brak uprawnień, moduł WASM zgłasza wyjątek `WasmAccessDeniedException`, na przykład z komunikatem `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Każde powiązanie zgłasza również wyjątek `InvalidOperationException`, gdy skrypt wywoła je poza głównym wątkiem.

### Obiekty zwracane przez rzutowanie promienia i zapytania o kolidery w obszarze [#objects-returned-by-raycasts-and-overlaps]

Zapytania `Physics.Raycast`, `OverlapSphere` i pozostałe zapytania do silnika fizyki mogą zwrócić kolidery graczy, avatarów, innych propów i samej gry. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` przypisuje każdemu istniejącemu obiektowi na scenie zakres `Self`, jeśli należy do tej samej zawartości co skrypt, lub `ExternalContent` w pozostałych przypadkach, w tym dla obiektów oznaczonych tagiem `ABI_INTERNAL_OBJECT`. Dlatego w bieżącym buildzie gry odczyt `transform`, `gameObject`, `parent` lub `position` takiego kolidera jest dozwolony. Typ wyliczeniowy gry zawiera także wartość `GameInternal`, lecz gra nie przypisuje jej żadnemu obiektowi.

Wywołanie kończy się wyjątkiem, gdy uchwyt ma zakres `None` (prefab jako zasób projektu), gdy obiekt został zniszczony po uzyskaniu uchwytu (`WasmInvalidHandleException`, nieaktualny uchwyt) lub gdy skrypt próbuje zapisać właściwość kolidera (do zapisu wymagany jest zakres `Self`). Zanim skrypt przejdzie po hierarchii trafionego obiektu, sprawdź wynik `WasmUtils.GetScopeContext(obj)`. To szybki sposób na uniknięcie wszystkich trzech sytuacji, opisany na stronie [Pisanie skryptów do propów](../prop-scripting.md#raycasting-from-a-prop).

## Zabezpieczenia [#guards]

Niektóre powiązania wykonują operacje Unity za pośrednictwem klas zabezpieczających. Należą do nich `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` oraz `WasmScripting.WasmInputGate`. CCK zawiera odpowiadające im klasy we własnej przestrzeni nazw `WasmScripting` (Assembly-CSharp.dll).

| Klasa zabezpieczająca | Reguły i ograniczenia |
| --- | --- |
| `WasmTextureGuards` | Konstruktory tekstur i `RenderTexture.GetTemporary` odrzucają teksturę, jeśli którykolwiek jej wymiar przekracza 16384 lub jeśli zajmuje ona więcej niż 1 GiB. Próba utworzenia tekstury bez inicjalizacji (`createUninitialized: true`) kończy się wyjątkiem. Tekstury tymczasowe, których skrypt nie zwolnił, gra zwalnia przy wyładowaniu świata. |
| `WasmShaderGuards` | `Shader.SetGlobal*` przyjmuje tylko identyfikatory uzyskane z `Shader.PropertyToID` dla nazw zaczynających się od `_CCK`, `_AudioTexture` lub `_Udon`. Przy wyładowaniu świata gra przywraca początkowe wartości zmienionych właściwości globalnych. |
| `WasmGlobalStateGuards` | Długość wektora przyspieszenia grawitacyjnego musi być skończona i nie może przekraczać 1000. Klasa ogranicza zasięg cieni do przedziału 0..10000, a wartości podziałów kaskad do 0..1. Indeksy warstw i obszarów muszą należeć do przedziału 0..31. Klasa rejestruje dane siatki nawigacji, połączenia i ustawienia agentów dodane przez skrypty, więc `RemoveSettings` usuwa wyłącznie ustawienia utworzone przez dany świat. |
| `WasmEngineGuards` | Przy zapisie `Light.cullingMask` klasa usuwa z maski warstwy od 13 do 15 (maska `57344`). `AudioClip.Create` przyjmuje od 1 do 8 kanałów, częstotliwość od 1000 do 192000 Hz i najwyżej 48 000 000 próbek łącznie. `AudioSource.PlayClipAtPoint` i `GameObject.AddComponent<AudioSource>` kierują dźwięk do grupy miksera dźwięku świata. `Destroy` usuwa obiekt również z listy obiektów przeznaczonych do usunięcia przy wyładowaniu zawartości. |
| `WasmInputGate` | Odczyty z `Input` zwracają `0`, `false` lub pusty ciąg znaków, gdy gra blokuje sterowanie, na przykład gdy menu przejmuje fokus. |

Gdy gra wyładowuje świat, `WasmGlobalStateGuards.RestoreAll` przywraca stan globalny. Ustawia `Time.timeScale = 1` i grawitację na `(0, -9.81, 0)`, odtwarza wszystkie maski kolizji warstw 2D oraz przywraca zasięg i podziały kaskad cieni. Przy wyładowaniu gra również zwalnia tekstury i przywraca stan shaderów oraz siatki nawigacji zgodnie z opisanymi wyżej regułami.

## Importy zapewniające zgodność [#compatibility-imports]

We wcześniejszych buildach gra wywoływała `Legacy2022Links.Register` na końcu zarówno `RegisterWorld`, jak i `RegisterProp`, pozwalając przy tym zastępować definicje w linkerze. Klasa definiowała około 130 nazw importów ze starszych powiązań Unity 2022, dzięki czemu moduły zbudowane z użyciem wcześniejszego API nadal można było połączyć z linkerem. Obejmowała nazwy `PhysicMaterial_*` (w Unity 6 typ nazywa się `PhysicsMaterial`), `OffMeshLink_*` i `NavMeshLinkInstance_*`, starsze składowe `Physics2D` i `Rigidbody2D` oraz kilka składowych `TMP_Text`. Klasa zawsze występowała wyłącznie w grze, bez odpowiednika w CCK.

Opisywany na tej stronie build public-scripting już nie rejestruje klasy zgodności. Rejestracja nadal odbywa się w gałęzi public-nightly. Moduł WASM dostarczany przez CCK nadal importuje te nazwy, więc gra podstawia pod nie puste implementacje. Skrypt korzystający z jednego z tych importów kompiluje się i wczytuje, ale wywołanie nie wykonuje operacji i zwraca wartość domyślną. Listę tych importów i ich zamienników zawiera strona [Niedostępne API](not-exposed.md#unity-2022-names-the-game-no-longer-binds).

## Powiązane strony [#related]

[Wykaz powiązań API](bindings-surface.mdx) obejmuje wszystkie typy z powiązaniami i wskazuje, które są dostępne wyłącznie w światach. Strona [Niedostępne API](not-exposed.md) wymienia elementy pozbawione powiązań. Pełne reguły dotyczące zakresu i właściciela opisują [Uprawnienia](../permissions.md), a dokumentację modułu importu `CVR` zawiera strona [Funkcje hosta CVR](cvr-bindings.md).
