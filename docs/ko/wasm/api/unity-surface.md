---
title: UnityEngine 바인딩 목록
description: Unity와 TMPro 바인딩의 생성 방식과 이름 규칙, 월드 전용 바인딩, 접근 검사와 가드의 제한을 설명합니다.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

스크립트가 Unity 타입의 멤버를 호출하면 자동 생성된 바인더를 거칩니다. 바인딩된 타입마다 `<Type>Links` 클래스가 하나씩 있으며, 이 클래스의 `BindWorld`와 `BindProp` 메서드는 서로 다른 두 링커에 바인딩을 등록합니다. 스크립트에서 쓸 수 있는 Unity 함수는 월드에서 약 7,100개, 아바타와 프롭에서 약 6,770개입니다. 오브젝트 생성, 전역 상태 변경, GPU 연산, 직접 렌더링 기능은 월드에만 제공되기 때문에 차이가 납니다. 모든 호출에서 대상의 범위를 검사하며, 별도 제한이 필요한 호출은 가드 클래스를 통해 값을 허용 범위로 조정하거나 거부합니다.

바인딩된 타입 전체는 [바인딩 목록](bindings-surface.mdx)에 있으며, 이 문서에서는 그 바인딩이 어떻게 동작하는지 설명합니다.

## 바인더 위치 [#where-the-binders-live]

| 위치 | 네임스페이스(모두 `Assembly-CSharp.dll`에 포함) | 구성 |
| --- | --- | --- |
| CCK와 게임 | `WasmScripting.Bindings.<Namespace>`(예: `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | 타입당 하나씩 자동 생성되는 바인더 |
| CCK와 게임 | `WasmScripting.Bindings.Manual` | 직접 구현한 `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK와 게임 | `WasmScripting` | 가드 클래스 |
| 게임 전용 | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | 두 링커에 등록되는 Unity 2022 호환 임포트 |

`WasmScripting.Bindings.RegisterBindings`는 모든 바인더를 호출하며, 코드 헤더에는 이 코드가 자동 생성되었다고 표시합니다. CCK에는 에디터 테스트 모드에서 스크립트를 실행할 수 있도록 같은 코드가 별도로 들어 있으며, 클라이언트에서는 게임에 포함된 코드를 실행합니다.

## 임포트 모듈과 함수 이름 [#import-modules-and-names]

Unity 바인딩을 정의하는 WASM 임포트 모듈의 이름은 해당 .NET 네임스페이스와 같습니다.

| 임포트 모듈 | 함수 수 (월드 링커) |
| --- | --- |
| `UnityEngine` | 약 5,200개 |
| `TMPro` | 639개 |
| `UnityEngine.UI` | 559개 |
| `UnityEngine.Rendering` | 248개 |
| `UnityEngine.AI` | 224개 |
| `UnityEngine.Animations` | 137개 |
| `Unity.AI.Navigation` | 71개 |
| `UnityEngine.Playables` | 17개 |
| `UnityEngine.EventSystems` | 6개 |

표에 표시된 함수 수는 게임 빌드에서 자동 생성되는 함수와 [호환 임포트](#compatibility-imports)를 집계한 값입니다. 직접 구현한 바인더는 `Debug_fn_Log_1`, `Object_fn_Instantiate_1` 같은 함수를 몇 개 더 등록합니다.

바인더는 각 함수에 `<Type>_<kind>_<Member>_<overload>` 형식으로 이름을 붙입니다.

| 종류 | 예 | 의미 |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | 속성의 읽기 접근자 |
| `set` | `Transform_set_position_1` | 속성 설정자 |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | 메서드이며, 접미사의 숫자로 오버로드를 구분합니다. |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | 생성자 |

중첩 타입의 경우 함수 이름에서 타입에 해당하는 부분을 밑줄로 이어 씁니다(`ParticleSystem_MainModule_get_duration_1`). CCK가 다운로드하는 게스트 런타임(모듈 0.0.86)이 이 함수들을 일반 Unity API로 감싸므로, 스크립트에서는 임포트 이름을 직접 쓸 필요가 없습니다.

## 월드 링커와 프롭 링커 [#two-linkers]

`BindingManager`는 세션마다 두 링커를 한 번씩 구성합니다.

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

`BindProp` 메서드는 `RegisterBindings.RegisterProp`와 두 링커가 공유하는 수동 바인더만 호출합니다. 월드는 `WasmManager.WorldLinker`에, 아바타와 프롭은 모두 `WasmManager.PropLinker`에 연결됩니다(`WasmScriptingBridge`). 아바타용 바인딩은 따로 없으므로 아바타 스크립트에 노출되는 API는 프롭 스크립트와 정확히 같습니다.

링커에 함수가 빠져 있어도 `WasmVM`이 인스턴스를 생성하기 전에 미해결 임포트를 모두 0에 해당하는 값을 반환하는 스텁으로 채우므로 로드 오류는 발생하지 않습니다. 프롭에서 월드 전용 함수를 호출하면 예외 없이 반환 타입에 따라 `0`, `false`, 모든 필드의 값이 0인 구조체 또는 빈 문자열을 받습니다. 오브젝트 반환값은 핸들 `0`인데, 모듈은 `-1`만 null로 해석하므로 이 핸들을 null이 아닌 오브젝트로 래핑합니다. 이때 받은 오브젝트는 요청한 오브젝트와 다릅니다. 여러 콘텐츠 유형에서 공유하는 코드가 프롭에서도 실행될 수 있다면, 월드 전용 호출의 결과에 의존하기 전에 콘텐츠 유형부터 확인합니다.

## 월드 전용 타입 [#world-only-types]

`BindProp` 메서드가 비어 있는 바인더는 `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`에 해당하는 일곱 개이며, 직접 구현한 `GraphicsBuffer.SetData`와 `GetData`도 월드에서만 쓸 수 있습니다. 호환 바인더는 같은 함수를 두 링커에 등록하므로 인수 12개를 받는 `Graphics.DrawMeshInstanced` 오버로드(마지막 세 인수는 `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`)와 `RenderParams.lightProbeProxyVolume`은 프롭에서도 사용할 수 있습니다. 프롭에서 이 `DrawMeshInstanced` 오버로드를 호출할 때는 메시, 머티리얼, 프로퍼티 블록, 카메라, 프로브 볼륨이 각각 스크립트가 속한 콘텐츠 안에 있거나 null이어야 합니다. 프롭에서 나머지 `Graphics` 호출과 모든 `RenderParams` 생성자는 스텁으로 동작합니다.

## 월드 전용 멤버 [#world-only-members]

월드 링커와 프롭 링커가 같은 바인더를 쓰더라도, 오브젝트 생성과 전역 상태 변경, 직접 렌더링에 해당하는 일부 멤버는 월드 링커에만 등록합니다.

| 분류 | 멤버 |
| --- | --- |
| 오브젝트 생성 | `Object.Instantiate`의 오버로드 네 개 전체와 `GameObject.AddComponent`(직접 구현한 `BindWorldOnly` 바인딩) |
| 오브젝트 생성 | `GameObject`, `Material`, `Mesh`, `Texture2D`(`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`을 제외한 모든 오버로드), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`의 생성자. 호환 바인더는 `new PhysicMaterial(...)`과 인수 8개를 받는 `Texture2D` 생성자를 두 링커에 모두 등록하므로 프롭에서도 사용할 수 있습니다. |
| 오브젝트 생성 | 팩터리 메서드인 `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary`와 `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| 전역 상태 | `RenderSettings`의 모든 설정자(안개, 환경광, 스카이박스, 태양, 반사) |
| 전역 상태 | `Shader.SetGlobal*` |
| 전역 상태 | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| 전역 상태 | `Time.timeScale`, `Random.InitState` |
| 전역 상태 | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| 전역 상태 | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| 전역 상태 | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| 전역 상태 | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 직접 렌더링 | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, 그리고 `AddCommandBuffer`와 `RemoveCommandBuffer` 계열 |
| 직접 렌더링 | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| 직접 렌더링 | `Texture2D.ReadPixels` |

`RenderSettings.fogColor`나 `Time.timeScale` 같은 속성은 모든 콘텐츠 유형에서 읽을 수 있으며, 값을 쓸 수 있는 쪽은 월드뿐입니다.

## 접근 검사 [#access-checks]

자동 생성된 함수는 Unity에 접근하기 전에 먼저 각 핸들이 가리키는 오브젝트를 찾은 뒤, 예제처럼 `CheckAccess`를 호출합니다.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

호출할 수 있는 함수는 링커가 이미 결정하므로 이제 접근 검사에 콘텐츠 유형을 인수로 넘기지 않습니다. 대신 아래 두 항목을 검사합니다.

| 검사 항목 | 값 |
| --- | --- |
| 호출에서 사용하는 각 핸들의 범위 | `Self`(스크립트가 속한 콘텐츠 내부), `ExternalContent`(CVR 오브젝트를 포함한 씬의 나머지 오브젝트), `None`(접근이 허용되지 않는 프리팹 에셋) |
| 현재 실행 중인 스크립트의 소유자 | 프롭의 경우 `Self` 또는 `Other`, 월드의 경우 `Any` |

자동 생성된 바인더에 적용하는 마스크는 멤버 종류에 따라 달라집니다.

| 멤버 종류 | 범위 마스크 | 동작 |
| --- | --- | --- |
| 읽기 접근자 및 읽기 전용 메서드 | `Self` 또는 `ExternalContent` | 플레이어와 게임 자체의 오브젝트를 비롯해 씬에 있는 오브젝트를 모두 읽을 수 있으며, 프리팹 에셋은 제외됩니다. |
| 설정자 및 값을 변경하는 메서드 | `Self` | 스크립트가 속한 콘텐츠 안의 오브젝트만 변경할 수 있으며, 인수로 받은 오브젝트의 범위도 검사합니다. |
| 정적 멤버 | `Self` 또는 `Self` / `ExternalContent` | 대상의 범위를 `Any`로 넘겨 범위 검사는 항상 통과하므로 실제로 적용되는 것은 소유자 검사뿐입니다. |

자동 생성된 바인더가 넘기는 소유자 마스크는 모두 `Any`입니다. 다만 현재 게임 빌드의 `CVRScriptContext`는 `CVRSpawnable`(프롭)과 `CVRWorld`(월드)만 인식하므로 아바타 루트의 소유자를 `None`으로 판정하며, 이 값은 `Any` 마스크로도 검사를 통과하지 못합니다. 그 결과 아바타 스크립트에서 `CheckAccess`를 실행하는 Unity 호출은 모두 거부됩니다. 소유자 판정 규칙은 [권한](../permissions.md)에 나와 있습니다.

접근 검사를 통과하지 못하면 게스트에서 `WasmAccessDeniedException`이 발생하고 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` 같은 메시지가 표시됩니다. 메인 스레드 밖에서 바인딩을 호출해도 예외가 발생하며, 이때 예외는 항상 `InvalidOperationException`입니다.

### 레이캐스트와 겹침 검사 결과 [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` 등의 쿼리는 플레이어, 아바타, 다른 프롭 또는 게임 자체에 속한 콜라이더를 반환할 수 있습니다. `WasmScripting.WasmAccessManager.GetWrappedObjectScope`는 씬에 있는 오브젝트에 `Self`(스크립트가 속한 콘텐츠 내부) 또는 `ExternalContent`(`ABI_INTERNAL_OBJECT` 태그가 붙은 오브젝트를 포함한 나머지)를 지정합니다. 따라서 현재 게임 빌드에서는 쿼리로 얻은 콜라이더의 `transform`, `gameObject`, `parent`, `position`을 읽는 호출이 범위 검사를 통과합니다. 게임의 열거형에 `GameInternal`도 선언되어 있지만, 실제로 이 값을 할당하는 곳은 없습니다.

호출에서 예외가 발생하는 경우는 세 가지입니다. 핸들 범위가 `None`인 프리팹 에셋에 접근하거나, 핸들을 얻은 뒤 오브젝트가 파괴되어 핸들이 무효가 되었거나(`WasmInvalidHandleException`), `Self` 범위가 필요한 설정자를 호출할 때입니다. 쿼리에 검출된 오브젝트의 계층을 따라가기 전에 `WasmUtils.GetScopeContext(obj)`로 범위를 확인하면 세 경우 모두에 간단히 대비할 수 있습니다. 쿼리 결과를 다루는 방법은 [프롭 스크립팅 가이드](../prop-scripting.md#raycasting-from-a-prop)에 나와 있습니다.

## 가드 [#guards]

일부 바인딩은 Unity API를 직접 호출하는 대신 가드 클래스를 거칩니다. 여기에 해당하는 클래스는 `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards`, `WasmScripting.WasmInputGate`이며, CCK의 `WasmScripting` 네임스페이스(Assembly-CSharp.dll)에도 같은 클래스가 들어 있습니다.

| 가드 | 검사와 제한 |
| --- | --- |
| `WasmTextureGuards` | 텍스처 생성자와 `RenderTexture.GetTemporary`는 어느 한 축의 크기가 16384를 초과하거나 용량이 1 GiB를 초과하는 텍스처를 거부하며, 초기화 없이 생성하려고 해도(`createUninitialized: true`) 예외가 발생합니다. 스크립트가 미처 해제하지 않은 임시 텍스처는 월드가 언로드될 때 해제됩니다. |
| `WasmShaderGuards` | `Shader.SetGlobal*`는 `Shader.PropertyToID`로 얻은 ID 가운데 속성 이름이 `_CCK`, `_AudioTexture`, `_Udon` 중 하나로 시작하는 경우만 허용합니다. 스크립트가 쓴 전역 값은 월드가 언로드될 때 초기화됩니다. |
| `WasmGlobalStateGuards` | 중력의 크기는 유한한 값이어야 하며 상한은 1000입니다. 그림자 거리는 0~10000, 캐스케이드 분할 값은 0~1로 제한하며 레이어와 영역의 인덱스는 모두 0~31이어야 합니다. 가드는 스크립트가 추가한 NavMesh 데이터, 링크, 에이전트 설정을 추적하고, `RemoveSettings`는 이 월드에서 만든 설정만 제거합니다. |
| `WasmEngineGuards` | `Light.cullingMask`에 값을 쓸 때 13~15번 레이어(마스크 `57344`)를 제외합니다. `AudioClip.Create`로 클립을 만들려면 채널 수가 1~8개, 샘플 레이트가 1000~192000 Hz, 전체 샘플 수가 48,000,000개 이하여야 합니다. `AudioSource.PlayClipAtPoint`와 `GameObject.AddComponent<AudioSource>`의 오디오 출력은 월드 오디오 믹서 그룹으로 보내며, `Destroy`로 오브젝트를 제거하면 콘텐츠의 정리 목록에서도 해당 오브젝트를 뺍니다. |
| `WasmInputGate` | 메뉴에 포커스가 있을 때처럼 CVR이 입력을 차단하는 동안에는 `Input`을 읽어도 `0`, `false` 또는 빈 문자열만 반환됩니다. |

월드가 언로드되면 `WasmGlobalStateGuards.RestoreAll`이 전역 상태를 복원합니다. `Time.timeScale = 1`을 적용하고 중력을 `(0, -9.81, 0)`으로 되돌리며, 모든 2D 레이어 충돌 마스크와 그림자 거리 및 캐스케이드를 복구합니다. 이때 위에서 설명한 셰이더, 텍스처, NavMesh 정리도 함께 수행합니다.

## Unity 2022 호환 임포트 [#compatibility-imports]

CCK WASM 모듈은 Unity 2022를 기준으로 생성되었지만, 게임은 Unity 6에서 실행되며 이 버전에서는 일부 멤버의 이름이나 시그니처가 달라졌습니다. `RegisterBindings.RegisterWorld`와 `RegisterBindings.RegisterProp`은 링커가 기존 정의를 덮어쓸 수 있도록 설정한 상태에서 마지막에 `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`를 호출합니다. 이렇게 월드 링커와 프롭 링커에 같은 함수 134개를 등록합니다. 이 바인더는 게임에만 포함되며, public-scripting과 public-nightly 빌드 모두에서 등록됩니다.

이 함수의 대부분은 Unity 6 바인더에 정의가 없는 임포트를 처리하며, 이름이 바뀐 멤버로 호출을 전달합니다.

| CCK 모듈의 이름 | 게임이 호출하는 멤버 |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`(`Rigidbody2D`, `AreaEffector2D`, `PointEffector2D`에도 해당) | `linearDamping`, `angularDamping` |
| `PhysicMaterial`(생성자와 모든 속성) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold`(읽기 전용) | `Physics2D.bounceThreshold` |

나머지 함수는 이름이 같은 멤버를 호출합니다. 여기에는 `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape`과 `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount`와 `GetPhysicsShapePointCount`, `Physics.BakeMesh`, `Physics`와 `Physics2D`의 `autoSyncTransforms` 읽기 접근자가 포함됩니다. `Physics2D`의 캐스트 메서드인 `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`과 `RaycastNonAlloc` 오버로드 4개, `GetRayIntersectionNonAlloc` 오버로드 2개도 여기에 해당합니다. 그 밖에 `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid`, `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset`, `TMP_CharacterInfo`의 멤버와 일부 오버로드(`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, 인수 8개를 받는 `Texture2D` 생성자, `BaseMeshEffect.ModifyMesh(Mesh)`)가 있습니다. `TMP_TextInfo.Clear`와 `ClearLineInfo`도 바인딩되지만 접근 검사만 수행하므로 데이터를 지우지 않습니다.

모듈이 다른 시그니처로 호출하는 함수 9개는 자동 생성된 바인더의 기존 정의를 덮어씁니다. 여기에는 모듈에서 정수이고 Unity 6에서는 부동 소수점 값인 `NavMeshLink.costModifier`, `GlobalKeyword`를 인수로 받는 `CommandBuffer`의 `EnableKeyword`, `DisableKeyword`, `SetKeyword` 오버로드, `GlobalKeyword`의 생성자와 `Create`, `name`, `ToString`이 포함됩니다. 모듈은 `GlobalKeyword`를 핸들로 표현하며, 호환 함수도 이를 핸들로 처리합니다.

모든 호환 함수는 소유자 조건으로 `Any`를 사용하고 일반적인 범위 마스크를 적용합니다. 대부분의 읽기 접근자는 `Self` 또는 `ExternalContent` 범위의 대상을 허용하며, 설정자와 상태를 변경하는 메서드는 `Self` 범위의 대상만 허용합니다. 일부 읽기 호출도 `Self`가 필요합니다. `Object.GetInstanceID`, `TMP_Asset`의 `hashCode`, `instanceID`, `materialHashCode` 읽기 접근자, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`이 여기에 해당합니다. 따라서 다른 플레이어 또는 다른 프롭의 오브젝트에 `GetInstanceID`를 호출하면 예외가 발생합니다. 아바타에서는 접근 검사를 거치는 다른 호출과 마찬가지로 이 함수도 모두 예외를 발생시킵니다.

## 관련 문서 [#related]

[바인딩 목록](bindings-surface.mdx)에는 바인딩된 타입이 모두 실려 있으며 월드 전용 타입에는 표시가 붙어 있습니다. 바인딩이 없는 API는 [노출되지 않은 API](not-exposed.md)에, 범위와 소유자에 관한 전체 규칙은 [권한](../permissions.md)에 나와 있습니다. `CVR` 임포트 모듈은 [CVR 호스트 함수](cvr-bindings.md)에서 설명합니다.
