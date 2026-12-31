---
title: Zakres API UnityEngine
description: Działanie API Unity w skryptach WASM ChilloutVR, typy i składowe dostępne tylko w światach, ograniczenia dotyczące tekstur, shaderów, fizyki i dźwięku, przywracanie ustawień po opuszczeniu świata oraz nazwy z Unity 2022.
tags: [wasm, api, unity]
sourceHash: "11708eeb6cd0"
---

Skrypt korzysta ze zwykłego API Unity: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` i `UnityEngine.EventSystems`. Większość API działa tak samo jak w Unity. Strona opisuje różnice dotyczące dostępu do cudzych obiektów, składowych dostępnych tylko w skryptach światów, ograniczeń niektórych wywołań i wymaganych starszych nazw z Unity. [Wykaz powiązań API](bindings-surface.mdx) zawiera wszystkie składowe z powiązaniami, a każdy typ ma osobną stronę w [Dokumentacji typów](/wasm/api/types/).

## Odczyt i modyfikacja obiektów [#reading-and-changing-objects]

Składowe służące do odczytu (metody odczytu właściwości i metody, które jedynie zwracają wartość) przyjmują zarówno obiekty z zawartości, do której należy skrypt, jak i z pozostałej zawartości na scenie. Składowe zmieniające stan (metody zapisu właściwości i metody takie jak `SetActive`, `AddForce` czy `Play`) wymagają obiektów z własnej zawartości. Ta sama reguła dotyczy przekazywanych obiektów, więc przy `renderer.sharedMaterial = material` zarówno renderer, jak i materiał muszą należeć do zawartości skryptu. Składowe statyczne, takie jak `Physics.Raycast`, `Time.time` czy `Camera.main`, nie mają obiektu docelowego i działają w każdym skrypcie świata i propa. [Dokumentacja API](index.md#your-own-content) wyjaśnia, co zalicza się do własnej zawartości skryptu.

Zasoby, do których skrypt ma referencje w polach (materiały, siatki, tekstury, klipy dźwiękowe), liczą się jako własna zawartość. Zasób odczytany z innego obiektu należy do zawartości tego obiektu. Materiał odczytany z renderera innego propa jest zawartością zewnętrzną, więc skrypt może odczytywać jego właściwości, ale nie może go zmieniać ani przypisywać do własnych rendererów.

Odrzucone wywołanie zgłasza wyjątek z komunikatem takim jak `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` W obecnym buildzie gry w skryptach avatarów każda składowa sprawdzająca dostęp zgłasza wyjątek, również przy odczycie. Działają tam tylko `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` i `Object.GetHashCode`.

### Obiekty zwracane przez rzutowanie promienia i zapytania o kolidery w obszarze [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` i inne zapytania mogą zwracać kolidery graczy, avatarów, innych propów i samej gry. Skrypt może odczytać `transform`, `gameObject`, `parent` lub `position` takiego kolidera niezależnie od jego przynależności. Wywołanie na nim zgłasza wyjątek przy próbie jego zmiany (jest zawartością zewnętrzną) oraz gdy obiekt został zniszczony po wykonaniu zapytania. Przed zmianą trafionego obiektu sprawdź `WasmUtils.GetScopeContext(hit.collider)`. [Skrypty WASM w propach](../prop-scripting.md) zawiera działający przykład rzutowania promienia.

## Typy dostępne tylko w światach [#world-only-types]

Wszystkie składowe tych typów działają tylko w skryptach świata. W propach i avatarach przechodzą kompilację, ale nic nie robią.

| Typ | Działanie |
| --- | --- |
| `Input` | Odczyt klawiatury, myszy i przycisków (patrz [Sterowanie](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | Bufory GPU i uruchamianie obliczeń, w tym `GraphicsBuffer.SetData` i `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` i `BuildGenericAvatar` |
| `Graphics` | Bezpośrednie rysowanie i `Blit`. Jedno przeciążenie jest dostępne również w propach: `DrawMeshInstanced` z dwunastoma argumentami, z których ostatnie to `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. W propie siatka, materiał, blok właściwości, kamera i obszar sond oświetlenia muszą należeć do zawartości skryptu lub mieć wartość `null` |
| `RenderParams` | Wszystkie konstruktory i właściwości poza `lightProbeProxyVolume`, dostępną również w propach |

## Składowe dostępne tylko w światach [#world-only-members]

Poniższe składowe wspólnych typów działają tylko w skryptach świata. Tworzą obiekty, zmieniają stan współdzielony przez całą instancję lub bezpośrednio renderują. W propach i avatarach przechodzą kompilację, ale nic nie robią.

| Grupa | Składowe |
| --- | --- |
| Tworzenie obiektów | `Object.Instantiate` (wszystkie przeciążenia) i `GameObject.AddComponent` |
| Tworzenie obiektów | Konstruktory typów `GameObject`, `Material`, `Mesh`, `Texture2D` (wszystkie przeciążenia poza `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Tworzenie obiektów | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` i `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Wspólny stan | Wszystkie metody zapisu właściwości `RenderSettings` (mgła, oświetlenie otoczenia, skybox, słońce, odbicia) |
| Wspólny stan | `Shader.SetGlobal*` |
| Wspólny stan | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Wspólny stan | `Time.timeScale`, `Random.InitState` |
| Wspólny stan | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Wspólny stan | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` i metoda zapisu właściwości `avoidancePredictionTime` |
| Wspólny stan | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Wspólny stan | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Bezpośrednie renderowanie | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` oraz `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Bezpośrednie renderowanie | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Bezpośrednie renderowanie | `Texture2D.ReadPixels` |
| Ustawienia dźwięku | Metody zapisu właściwości `AudioSource.priority` i `AudioSource.spatialize` |

Odczyt tych właściwości nadal działa w propach, na przykład `RenderSettings.fogColor`, `Time.timeScale` czy `AudioSource.priority`. Tylko zapis jest ograniczony do światów. Dwie składowe o starszych nazwach z Unity 2022 działają również w propach, choć należą do grupy dostępnej tylko w światach: `new PhysicMaterial(...)` i konstruktor `Texture2D` z ośmioma argumentami. Konstruktory wartości takie jak `new MaterialPropertyBlock()`, `new Gradient()` czy `new Keyframe(...)` także działają w propach.

`AudioSource.SetSpatializerFloat` nie wykonuje żadnej operacji w żadnym typie zawartości i zwraca `false` (patrz [Niedostępne API](not-exposed.md#in-the-module-but-not-callable)).

## Limity i zasady bezpieczeństwa [#limits-and-safety-rules]

Gra sprawdza lub ogranicza wartości w niektórych wywołaniach. Wartości spoza dopuszczalnego zakresu powodują wyjątek z podanym komunikatem (gra zapisuje go w logu jako `InvalidOperationException`) lub są ograniczane bez komunikatu.

| Obszar | Reguła | Skutek przekroczenia limitu |
| --- | --- | --- |
| Rozmiar tekstury | Szerokość, wysokość i głębokość od 1 do 16384, maksymalnie 1 GiB na teksturę lub teksturę renderowania (wraz z poziomami mipmap) | Zgłasza wyjątek `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` lub dla tekstury renderowania `RenderTexture size is too large: ...` |
| Niezainicjalizowane tekstury | `createUninitialized: true` jest odrzucane | Zgłasza wyjątek `Uninitialized texture creation is not allowed ...` |
| Globalne właściwości shaderów | `Shader.SetGlobal*` przyjmuje tylko identyfikator zwrócony przez `Shader.PropertyToID` dla nazwy zaczynającej się od `_CCK`, `_AudioTexture` lub `_Udon`. Istnieją tylko przeciążenia przyjmujące identyfikator | Zgłasza wyjątek `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Grawitacja | `Physics.gravity` i `Physics2D.gravity` muszą mieć skończone wartości i długość wektora nie większą niż 1000 | Zgłasza wyjątek `Physics.gravity magnitude is capped at 1000.` lub `Physics.gravity must be a finite number.` (dla grawitacji 2D: `Physics2D.gravity magnitude is capped at 1000.` i `Physics2D.gravity must be a finite number.`, odpowiednio dla `Physics2D.gravity`) |
| Cienie | `QualitySettings.shadowDistance` jest ograniczane do zakresu od 0 do 10000, a granice kaskad do zakresu od 0 do 1 | Ograniczenie wartości |
| Warstwy i obszary | Indeksy warstw w `Physics2D.SetLayerCollisionMask` i obszarów w `NavMesh.SetAreaCost` od 0 do 31 | Zgłasza wyjątek `Layer index must be 0..31.` lub `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` jest ograniczane do zakresu od 0 do 60. `NavMesh.RemoveSettings` usuwa tylko ustawienia agentów utworzone przez skrypty danego świata | Ograniczenie wartości lub wyjątek `Only agent settings created by this world's scripts can be removed.` |
| Światła | `Light.cullingMask` pomija warstwy 13, 14 i 15 zarezerwowane przez grę | Bity tych warstw są zerowane |
| Klipy dźwiękowe | `AudioClip.Create` wymaga od 1 do 8 kanałów, częstotliwości od 1000 do 192000 Hz i maksymalnie 48 000 000 próbek łącznie we wszystkich kanałach | Zgłasza wyjątek `AudioClip.Create: invalid length/channels/frequency.` lub `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` odtwarza klip w pełni przestrzennie, z głośnością ograniczoną do zakresu od 0 do 1, przez wyjście efektów dźwiękowych świata. Gra ustawia priorytet i uprzestrzennienie dźwięku tak samo jak dla własnych dźwięków świata lub propa, zależnie od rodzaju skryptu, który odtworzył klip. Komponent `AudioSource` dodany przez skrypt świata za pomocą `AddComponent` również korzysta z wyjścia efektów dźwiękowych świata.

Poniższy skrypt świata steruje globalną właściwością shadera, którą każdy materiał w świecie może odczytać jako `_CCKPulse`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Przywracanie ustawień po opuszczeniu świata [#what-resets-when-the-world-unloads]

Gdy gracz opuszcza świat, gra przywraca wspólny stan, aby nie wpływał na kolejny świat. `Time.timeScale` wraca do 1, grawitacja do `(0, -9.81, 0)` w 3D i 2D, wszystkie maski kolizji warstw 2D obejmują ponownie wszystkie warstwy, a odległość renderowania cieni wraca do 50 z czterema kaskadami i domyślnymi granicami. Gra zeruje globalne właściwości shaderów zapisane przez skrypty, zwalnia niezwolnione przez nie tymczasowe tekstury renderowania oraz usuwa dane siatki nawigacji NavMesh, połączenia i ustawienia agentów dodane przez skrypty. Przywraca też ustawienia ruchu lokalnego gracza, patrz [LocalPlayer.CharacterController](character-controller.md). W trakcie pobytu w świecie ustawienia nie wracają samoczynnie do wartości początkowych, więc przywróć je po zakończeniu sceny sterowanej skryptem.

## Sterowanie [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` i pozostałe) działa tylko w skryptach świata. W obecnym buildzie gry nic nie blokuje tych odczytów, więc klawisz naciśnięty przez gracza podczas korzystania z menu dociera również do skryptu. Jeśli ma to znaczenie, ignoruj naciśnięcia klawiszy, gdy gracz nie korzysta z interfejsu obsługiwanego przez skrypt. `Input` nie zapewnia użytecznych informacji o kontrolerach VR, a w propach i avatarach w ogóle nie jest dostępne, dlatego zwykle lepiej sprawdza się [Sterowanie w CVR](cvr-input.md).

## Nazwy z Unity 2022 [#unity-2022-names]

Moduł WASM CCK powstał na podstawie Unity 2022, natomiast gra działa na Unity 6, w którym zmieniono nazwy kilku składowych. Skrypt musi używać nazw z Unity 2022, a gra przekazuje wywołania do odpowiednich składowych Unity 6. Działają one w światach i propach zgodnie ze zwykłymi regułami dostępu do własnej zawartości, a w avatarach zgłaszają wyjątek, jak każda składowa sprawdzająca dostęp.

| Nazwa w skrypcie | Odpowiednik w grze |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` i te same właściwości w `Rigidbody2D`, `AreaEffector2D` i `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, jego konstruktory i wszystkie właściwości | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (tylko do odczytu) | `Physics2D.bounceThreshold` |

Pod nazwami z wersji 2022 działają również `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` i `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` i `GetPhysicsShapePointCount`, `Physics.BakeMesh`, metody odczytu w `Physics` i `Physics2D` dla właściwości `autoSyncTransforms`, metody rzutowania w `Physics2D`: `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` i `GetRayIntersectionNonAlloc`, a także `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` i `valid`, `NavMeshLink.costModifier` (w skrypcie typu `int`), konstruktor `GlobalKeyword`, `Create`, `name` i `ToString` oraz metody operujące na słowach kluczowych w `CommandBuffer`, które przyjmują ten typ, składowe `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` i `TMP_CharacterInfo`, takie jak `TMP_Text.enableWordWrapping` i `enableKerning`, oraz przeciążenia `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` i `BaseMeshEffect.ModifyMesh(Mesh)`.

| Sytuacja | Skutek |
| --- | --- |
| Użycie nazwy z Unity 6, takiej jak `linearVelocity`, `linearDamping`, `textWrappingMode` lub `PhysicsMaterial` | Budowanie kończy się błędem, ponieważ moduł nie ma takiej składowej |
| `Object.GetInstanceID`, metody odczytu w `TMP_Asset` dla właściwości `hashCode`, `instanceID` i `materialHashCode`, `TMP_FontAsset.version` lub `TMP_SpriteAsset.version` na zawartości zewnętrznej | Zgłasza wyjątek, ponieważ te odczyty wymagają własnej zawartości. Porównuj obiekty za pomocą `==` lub użyj `GetHashCode()` |
| `TMP_TextInfo.Clear` lub `ClearLineInfo` | Działają, ale niczego nie czyszczą |

## Powiązane strony [#related]

[Wykaz powiązań API](bindings-surface.mdx) zawiera wszystkie typy i składowe z powiązaniami, strona [Niedostępne API](not-exposed.md) opisuje brakujące składowe, a [API CVR](cvr-bindings.md) dokumentuje typy ChilloutVR.
