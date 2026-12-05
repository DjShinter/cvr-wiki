---
title: Zakres API UnityEngine
description: Jak gra generuje i nazywa powiązania Unity i TMPro, które z nich udostępnia tylko skryptom świata oraz jak ogranicza je przez sprawdzanie dostępu i argumentów.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Gdy twój skrypt używa typu Unity, wywołanie przechodzi przez wygenerowaną klasę powiązań. Każdy udostępniony typ ma jedną klasę `<Type>Links` z metodami `BindWorld` i `BindProp`, które rejestrują powiązania w dwóch osobnych linkerach. Skrypty światów mają do dyspozycji około 6970 funkcji Unity, a skrypty awatarów i rekwizytów około 6640. Tylko światy mogą tworzyć obiekty, zmieniać stan globalny, wykonywać obliczenia na GPU i bezpośrednio sterować renderowaniem. Każde wywołanie przechodzi sprawdzanie zakresu dostępu. Przy operacjach wymagających dodatkowych zabezpieczeń klasy zabezpieczające ograniczają lub odrzucają wartości argumentów.

Pełną listę udostępnionych typów znajdziesz na stronie [Zakres powiązań](bindings-surface.mdx). Tu dowiesz się, jak działają te powiązania.

## Gdzie są klasy powiązań

| Gdzie | Przestrzeń nazw (wszystkie w `Assembly-CSharp.dll`) | Co zawiera |
| --- | --- | --- |
| CCK i gra | `WasmScripting.Bindings.<Namespace>` (na przykład `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Jedna wygenerowana klasa powiązań na typ |
| CCK i gra | `WasmScripting.Bindings.Manual` | Napisane ręcznie `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK i gra | `WasmScripting` | Klasy zabezpieczające |
| Tylko gra, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importy zapewniające zgodność z Unity 2022. Kompilacja public-scripting ich nie rejestruje. |

`WasmScripting.Bindings.RegisterBindings` wywołuje każdą klasę powiązań, a nagłówek oznacza ten kod jako wygenerowany automatycznie. Kopia w CCK umożliwia uruchamianie skryptów w trybie testowym edytora. Z kopii dołączonej do gry korzysta klient.

## Moduły importu i nazwy funkcji

Powiązania Unity są zdefiniowane w modułach importu WASM nazwanych według przestrzeni nazw .NET.

| Moduł importu | Funkcje (linker świata) |
| --- | --- |
| `UnityEngine` | około 5110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Tabela uwzględnia funkcje wygenerowane w kompilacji gry. Ręcznie napisane klasy powiązań dodają jeszcze kilka funkcji (`Debug_fn_Log_1`, `Object_fn_Instantiate_1` itd.).

Nazwy funkcji mają postać `<Type>_<kind>_<Member>_<overload>`.

| Rodzaj | Przykład | Znaczenie |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Odczyt właściwości |
| `set` | `Transform_set_position_1` | Zapis właściwości |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metoda, końcowy numer oznacza przeciążenie |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktor |

W typach zagnieżdżonych nazwy w części odpowiadającej typowi oddziela podkreślenie (`ParticleSystem_MainModule_get_duration_1`). W skrypcie używasz zwykłego API Unity, bo środowisko uruchomieniowe modułu pobierane przez CCK (moduł 0.0.86) udostępnia te funkcje pod standardowymi nazwami.

## Dwa linkery

`BindingManager` tworzy linkery raz na sesję.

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

`BindProp` wywołuje tylko `RegisterBindings.RegisterProp` oraz współdzielone klasy powiązań napisane ręcznie. Światy korzystają z `WasmManager.WorldLinker`, a awatary i rekwizyty z `WasmManager.PropLinker` (`WasmScriptingBridge`). Skrypt awatara widzi więc dokładnie to samo API co skrypt rekwizytu.

Brak funkcji w linkerze nie powoduje błędu przy ładowaniu. Przed utworzeniem instancji `WasmVM` podstawia pod każdy nierozwiązany import pustą implementację zwracającą wyzerowany wynik. Jeśli skrypt rekwizytu wywoła funkcję dostępną tylko dla światów, dostanie `0`, `false`, wyzerowaną strukturę lub pusty ciąg znaków. Wyjątek nie zostanie zgłoszony. Jeśli funkcja ma zwrócić obiekt, zwraca uchwyt `0`. Moduł tworzy dla niego obiekt opakowujący, który nie odpowiada żądanemu obiektowi i nie jest nullem, bo null oznacza tylko `-1`. Jeśli wspólny kod może działać w rekwizycie, sprawdź typ zawartości, zanim użyjesz wyniku wywołania przeznaczonego dla światów.

## Typy dostępne tylko w światach

Siedem klas powiązań ma pustą metodę `BindProp`. Dotyczy to typów `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` i `AvatarBuilder`. Ręcznie napisane powiązania `GraphicsBuffer.SetData` i `GetData` też są dostępne tylko dla światów. W starszych kompilacjach powiązania zapewniające zgodność z Unity 2022 udostępniały rekwizytom dwie pozycje z tej grupy. Były to dwunastoargumentowe przeciążenie `Graphics.DrawMeshInstanced` (ostatnie parametry to `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) oraz `RenderParams.lightProbeProxyVolume`. Bieżąca kompilacja gry już nie rejestruje tych powiązań, więc oba importy pozostają nierozwiązane, a każde wywołanie `Graphics` w rekwizycie trafia do pustej implementacji.

## Składowe dostępne tylko w światach

Nawet w klasach powiązań wspólnych dla obu linkerów część składowych jest pomijana w linkerze rekwizytu. Dotyczy to tworzenia obiektów, stanu globalnego i bezpośredniego renderowania.

| Grupa | Składowe |
| --- | --- |
| Tworzenie obiektów | `Object.Instantiate` (wszystkie cztery przeciążenia) i `GameObject.AddComponent` (powiązania napisane ręcznie, `BindWorldOnly`) |
| Tworzenie obiektów | Konstruktory `GameObject`, `Material`, `Mesh`, `Texture2D` (wszystkie przeciążenia), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. Konstruktor `new PhysicMaterial(...)` był dostępny dla rekwizytów przez powiązania zgodności. W bieżącej kompilacji gry nie ma powiązania dla żadnego typu zawartości. |
| Tworzenie obiektów | Metody fabryczne `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` i `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Stan globalny | Wszystkie metody zapisu właściwości `RenderSettings` (mgła, oświetlenie otoczenia, skybox, słońce i odbicia) |
| Stan globalny | `Shader.SetGlobal*` |
| Stan globalny | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Stan globalny | `Time.timeScale`, `Random.InitState` |
| Stan globalny | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Stan globalny | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Stan globalny | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Stan globalny | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Bezpośrednie renderowanie | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` oraz rodzina metod `AddCommandBuffer` i `RemoveCommandBuffer` |
| Bezpośrednie renderowanie | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Bezpośrednie renderowanie | `Texture2D.ReadPixels` |

Te właściwości (na przykład `RenderSettings.fogColor` lub `Time.timeScale`) możesz odczytywać w każdym typie zawartości. Zapis jest dostępny tylko dla światów.

## Sprawdzanie dostępu

Każda wygenerowana funkcja ustala, do czego odsyłają uchwyty, i wywołuje `CheckAccess`, zanim wykona operację w Unity.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Funkcja nie przyjmuje już argumentu określającego typ zawartości, ponieważ o dostępnych wywołaniach decyduje linker. Sprawdzanie obejmuje dwie rzeczy.

| Co podlega sprawdzeniu | Wartości |
| --- | --- |
| Zakres każdego uchwytu używanego w wywołaniu | `Self` (wewnątrz twojej zawartości), `ExternalContent` (pozostałe obiekty w scenie, w tym obiekty CVR) albo `None` (zasoby typu prefab, zawsze niedostępne) |
| Właściciel działającego skryptu | `Self` lub `Other` dla rekwizytów, `Any` dla światów |

Generowane klasy powiązań używają poniższych masek.

| Rodzaj składowej | Maska zakresu | Działanie |
| --- | --- | --- |
| Odczyt właściwości i metody tylko do odczytu | `Self` lub `ExternalContent` | Możesz odczytać wszystko w scenie poza zasobami typu prefab, w tym graczy i obiekty samej gry. |
| Zapis właściwości i metody zmieniające stan | `Self` | Możesz zmieniać tylko obiekty we własnej zawartości. Argumenty będące obiektami też podlegają sprawdzaniu. |
| Składowe statyczne | `Self` lub `Self` / `ExternalContent` | Zakres obiektu docelowego jest przekazywany jako `Any`, więc warunek zakresu jest zawsze spełniony. Pozostaje sprawdzenie właściciela. |

Każda generowana klasa powiązań przekazuje maskę właściciela `Any`. W tej kompilacji gry `CVRScriptContext` rozpoznaje jednak tylko `CVRSpawnable` (rekwizyt) i `CVRWorld` (świat). Główny obiekt awatara dostaje kontekst właściciela `None`, który nie spełnia nawet maski `Any`. Skrypty awatarów nie mają więc dostępu do żadnego wywołania Unity, które uruchamia `CheckAccess`. Zobacz [Uprawnienia](../permissions.md).

Gdy sprawdzenie dostępu się nie powiedzie, kod po stronie gościa zgłasza wyjątek `WasmAccessDeniedException` z komunikatem takim jak `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Każde powiązanie zgłasza również `InvalidOperationException`, jeśli wywołasz je poza głównym wątkiem.

### Obiekty zwracane przez rzutowanie promieni i zapytania o nakładanie

`Physics.Raycast`, `OverlapSphere` i inne zapytania mogą zwracać kolidery graczy, awatarów, innych rekwizytów i samej gry. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` nadaje każdemu istniejącemu obiektowi sceny zakres `Self` (wewnątrz twojej zawartości) albo `ExternalContent` (wszystkie pozostałe obiekty, w tym oznaczone tagiem `ABI_INTERNAL_OBJECT`). W bieżącej kompilacji gry możesz więc odczytać `transform`, `gameObject`, `parent` lub `position` takiego kolidera. Typ wyliczeniowy gry zawiera też wartość `GameInternal`, ale gra jej nie przypisuje.

Wywołanie zgłosi wyjątek w trzech przypadkach. Pierwszy to uchwyt o zakresie `None` (zasób typu prefab), drugi to obiekt zniszczony od chwili otrzymania uchwytu (`WasmInvalidHandleException`, nieaktualny uchwyt), a trzeci to próba zapisu właściwości (wymagany zakres `Self`). Sprawdzenie `WasmUtils.GetScopeContext(obj)` przed przejściem po hierarchii trafionego obiektu pomaga uniknąć wszystkich trzech problemów. Zobacz [Poradnik pisania skryptów rekwizytów](../prop-scripting.md#raycasting-from-a-prop).

## Zabezpieczenia

Niektóre powiązania wywołują Unity za pośrednictwem klas zabezpieczających. Są to `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` i `WasmScripting.WasmInputGate`. CCK ma ich kopie we własnej przestrzeni nazw `WasmScripting` (Assembly-CSharp.dll).

| Klasa zabezpieczająca | Co sprawdza lub ogranicza |
| --- | --- |
| `WasmTextureGuards` | Konstruktory tekstur i `RenderTexture.GetTemporary` odrzucają tekstury, których którykolwiek wymiar przekracza 16384 lub których rozmiar przekracza 1 GiB. Utworzenie tekstury bez inicjalizacji (`createUninitialized: true`) zgłasza wyjątek. Tekstury tymczasowe, których skrypt nie zwolnił, są zwalniane przy wyładowaniu świata. |
| `WasmShaderGuards` | `Shader.SetGlobal*` przyjmuje tylko identyfikator z `Shader.PropertyToID` dla nazwy zaczynającej się od `_CCK`, `_AudioTexture` lub `_Udon`. Zmienione wartości globalne wracają do wartości początkowych przy wyładowaniu świata. |
| `WasmGlobalStateGuards` | Długość wektora przyspieszenia grawitacyjnego musi być skończona i nie może przekraczać 1000. Zasięg cieni jest ograniczany do przedziału 0..10000, a podział kaskad do 0..1. Indeksy warstw i obszarów muszą mieścić się w przedziale 0..31. Klasa zapamiętuje dane siatki nawigacji, połączenia i ustawienia agentów dodane przez skrypty, a `RemoveSettings` usuwa tylko ustawienia utworzone przez bieżący świat. |
| `WasmEngineGuards` | Przy zapisie `Light.cullingMask` klasa usuwa z maski warstwy od 13 do 15 (maska `57344`). `AudioClip.Create` wymaga od 1 do 8 kanałów, częstotliwości od 1000 do 192000 Hz i najwyżej 48 000 000 próbek łącznie. `AudioSource.PlayClipAtPoint` i `GameObject.AddComponent<AudioSource>` kierują dźwięk do grupy miksera dźwięku świata. `Destroy` usuwa też obiekt z listy obiektów do posprzątania po wyładowaniu zawartości. |
| `WasmInputGate` | Odczyty z `Input` zwracają `0`, `false` lub pusty ciąg znaków, gdy CVR blokuje sterowanie, na przykład kiedy menu ma fokus. |

Przy wyładowaniu świata `WasmGlobalStateGuards.RestoreAll` przywraca stan globalny. Ustawia `Time.timeScale = 1` i grawitację na `(0, -9.81, 0)`, przywraca wszystkie maski kolizji warstw 2D, zasięg i kaskady cieni oraz porządkuje dane shaderów, tekstur i siatki nawigacji zgodnie z opisem powyżej.

## Importy zapewniające zgodność

Wcześniejsze kompilacje gry wywoływały `Legacy2022Links.Register` na końcu zarówno `RegisterWorld`, jak i `RegisterProp`, z włączoną możliwością zastępowania definicji w linkerze. Klasa definiowała około 130 nazw importów ze starszych powiązań Unity 2022, dzięki czemu moduły skompilowane dla wcześniejszego API nadal dało się zlinkować. Były to nazwy `PhysicMaterial_*` (w Unity 6 typ nazywa się `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, starsze składowe `Physics2D` i `Rigidbody2D` oraz kilka składowych `TMP_Text`. Klasa istniała tylko w grze.

Opisywana tu kompilacja public-scripting już jej nie rejestruje (public-nightly nadal to robi). Moduł CCK WASM wciąż importuje te nazwy, więc gra podstawia pod nie puste implementacje. Skrypt z takim wywołaniem kompiluje się i ładuje, lecz samo wywołanie nic nie robi i zwraca wartość domyślną. Na stronie [Niedostępne API](not-exposed.md#unity-2022-names-the-game-no-longer-binds) znajdziesz ich listę wraz z zamiennikami.

## Powiązane strony

[Zakres powiązań](bindings-surface.mdx) zawiera listę wszystkich udostępnionych typów z oznaczeniem tych dostępnych tylko w światach. [Niedostępne API](not-exposed.md) opisuje elementy bez powiązań, [Uprawnienia](../permissions.md) przedstawiają pełne zasady dotyczące zakresu i właściciela, a [Funkcje hosta CVR](cvr-bindings.md) opisują moduł importu `CVR`.
