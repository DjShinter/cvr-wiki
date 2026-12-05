---
title: UnityEngine 바인딩 목록
description: 게임에서 Unity와 TMPro 바인딩을 생성하고 이름을 붙이는 방식, 월드 전용 바인딩, 접근 검사와 가드가 적용하는 제한을 설명합니다.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

스크립트에서 Unity 타입을 사용하면 호출은 자동으로 생성된 바인더를 거칩니다. 바인딩된 타입마다 `<Type>Links` 클래스가 하나씩 있으며, 그 안의 `BindWorld`와 `BindProp` 메서드가 각 링커에 바인딩을 등록합니다. 월드 스크립트에서는 Unity 함수 약 6,970개를, 아바타와 프롭 스크립트에서는 약 6,640개를 쓸 수 있습니다. 이 차이는 오브젝트 생성, 전역 상태, GPU 연산, 직접 렌더링을 월드에서만 제공하기 때문에 생깁니다. 호출할 때마다 범위를 검사하며, 별도 제한이 필요한 호출은 가드 클래스를 거쳐 값을 허용 범위로 조정하거나 거부합니다.

바인딩된 타입 전체는 [바인딩 목록](bindings-surface.mdx)에서 확인하세요. 이 페이지에서는 바인딩의 동작 방식을 설명합니다.

## 바인더가 있는 위치

| 포함된 곳 | 네임스페이스 (모두 `Assembly-CSharp.dll`에 포함) | 내용 |
| --- | --- | --- |
| CCK와 게임 | `WasmScripting.Bindings.<Namespace>` (예: `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | 타입마다 자동으로 생성된 바인더 하나 |
| CCK와 게임 | `WasmScripting.Bindings.Manual` | 직접 작성한 `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK와 게임 | `WasmScripting` | 가드 클래스 |
| 게임의 public-nightly 브랜치 | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 호환 임포트입니다. public-scripting 빌드에서는 등록하지 않습니다. |

`WasmScripting.Bindings.RegisterBindings`는 모든 바인더를 호출하며, 헤더에는 자동 생성되었다고 표시되어 있습니다. CCK에 있는 코드는 에디터 테스트 모드에서 스크립트를 실행하는 데 쓰이고, 게임에 있는 코드는 클라이언트에서 실행됩니다.

## 임포트 모듈과 이름

Unity 바인딩은 .NET 네임스페이스와 같은 이름의 WASM 임포트 모듈에 정의됩니다.

| 임포트 모듈 | 함수 수 (월드 링커) |
| --- | --- |
| `UnityEngine` | 약 5,110개 |
| `TMPro` | 620개 |
| `UnityEngine.UI` | 558개 |
| `UnityEngine.Rendering` | 248개 |
| `UnityEngine.AI` | 203개 |
| `UnityEngine.Animations` | 137개 |
| `Unity.AI.Navigation` | 71개 |
| `UnityEngine.Playables` | 17개 |
| `UnityEngine.EventSystems` | 6개 |

표에 나온 수는 게임 빌드에서 자동 생성된 함수만 센 것입니다. 직접 작성한 바인더에서 `Debug_fn_Log_1`, `Object_fn_Instantiate_1` 같은 함수를 몇 개 더 등록합니다.

함수 이름은 `<Type>_<kind>_<Member>_<overload>` 형식을 따릅니다.

| 종류 | 예 | 의미 |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | 속성 접근자 |
| `set` | `Transform_set_position_1` | 속성 설정자 |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | 메서드입니다. 끝에 붙는 숫자로 오버로드를 구분합니다. |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | 생성자 |

중첩 타입은 타입 이름 부분을 밑줄로 이어 씁니다 (`ParticleSystem_MainModule_get_duration_1`). CCK가 다운로드하는 게스트 런타임 (모듈 0.0.86)이 이 함수들을 일반 Unity API로 감싸므로 이 이름을 직접 쓸 일은 없습니다.

## 두 링커

`BindingManager`는 세션마다 링커를 한 번 구성합니다.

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

`BindProp`는 `RegisterBindings.RegisterProp`와 공통으로 쓰는 수동 바인더만 호출합니다. 월드 콘텐츠는 `WasmManager.WorldLinker`에 연결되고, 아바타와 프롭은 둘 다 `WasmManager.PropLinker`에 연결됩니다 (`WasmScriptingBridge`). 별도의 아바타용 바인딩 목록은 없으므로 아바타 스크립트에는 프롭 스크립트와 같은 API가 노출됩니다.

링커에 함수가 없어도 로드할 때 오류는 발생하지 않습니다. 인스턴스를 만들기 전에 `WasmVM`이 연결되지 않은 임포트를 모두 0에 해당하는 값을 반환하는 스텁으로 채웁니다. 프롭에서 월드 전용 함수를 호출하면 예외 없이 `0`, `false`, 모든 필드가 0인 구조체 또는 빈 문자열을 받습니다. 오브젝트의 반환값은 핸들 `0`입니다. `-1`만 null을 뜻하므로, 모듈은 이를 요청한 오브젝트와 다른 null이 아닌 오브젝트로 감쌉니다. 공용 코드가 프롭에서 실행될 수 있다면 월드 전용 호출에 의존하기 전에 콘텐츠 유형을 확인하세요.

## 월드 전용 타입

바인더 일곱 개에는 빈 `BindProp` 메서드가 있습니다. 해당 바인더는 `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`입니다. 직접 작성한 `GraphicsBuffer.SetData`와 `GetData`도 월드 전용입니다. 이전 빌드에서는 Unity 2022 호환 바인더를 통해 그중 두 멤버를 프롭에도 제공했습니다. 하나는 인수 12개를 받는 `Graphics.DrawMeshInstanced` 오버로드 (마지막 세 인수가 `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`인 오버로드)이고, 다른 하나는 `RenderParams.lightProbeProxyVolume`입니다. 현재 게임 빌드는 그 바인더를 등록하지 않으므로 두 멤버 모두 바인딩되지 않으며 프롭에서 `Graphics`를 호출하면 모두 스텁으로 처리됩니다.

## 월드 전용 멤버

두 링커가 공유하는 바인더에도 프롭 링커에서 제외되는 멤버가 있습니다. 오브젝트 생성, 전역 상태, 직접 렌더링에 해당하는 멤버입니다.

| 분류 | 멤버 |
| --- | --- |
| 오브젝트 생성 | `Object.Instantiate` (오버로드 네 개 모두), `GameObject.AddComponent` (직접 작성한 `BindWorldOnly` 바인딩) |
| 오브젝트 생성 | 생성자 `GameObject`, `Material`, `Mesh`, `Texture2D` (모든 오버로드), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. 예전에는 호환 바인더를 통해 프롭에서 `new PhysicMaterial(...)`을 사용할 수 있었으나, 현재 게임 빌드에서는 어느 링커에도 바인딩하지 않습니다. |
| 오브젝트 생성 | 팩터리 메서드 `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` 및 `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| 전역 상태 | 모든 `RenderSettings` 설정자 (안개, 환경 조명, 스카이박스, 태양, 반사) |
| 전역 상태 | `Shader.SetGlobal*` |
| 전역 상태 | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| 전역 상태 | `Time.timeScale`, `Random.InitState` |
| 전역 상태 | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| 전역 상태 | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| 전역 상태 | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| 전역 상태 | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 직접 렌더링 | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, `AddCommandBuffer` 및 `RemoveCommandBuffer` 계열 |
| 직접 렌더링 | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| 직접 렌더링 | `Texture2D.ReadPixels` |

`RenderSettings.fogColor`나 `Time.timeScale` 같은 속성은 모든 콘텐츠 유형에서 읽을 수 있습니다. 값을 쓰는 동작만 월드 전용입니다.

## 접근 검사

자동 생성된 함수는 모두 Unity API에 접근하기 전에 핸들이 가리키는 오브젝트를 확인하고, 다음과 같이 `CheckAccess`를 호출합니다.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

스크립트에서 어떤 함수를 호출할 수 있는지는 링커가 이미 결정하므로 이제 콘텐츠 유형을 인수로 넘기지 않습니다. 접근 검사에서는 두 가지를 확인합니다.

| 검사 항목 | 값 |
| --- | --- |
| 호출에 쓰이는 각 핸들의 범위 | `Self` (스크립트가 속한 콘텐츠 내부), `ExternalContent` (CVR 오브젝트를 포함한 씬의 나머지 오브젝트), `None` (접근할 수 없는 프리팹 에셋) |
| 실행 중인 스크립트의 소유자 | 프롭은 `Self` 또는 `Other`, 월드는 `Any` |

자동 생성된 바인더는 다음 마스크를 사용합니다.

| 멤버 종류 | 범위 마스크 | 동작 |
| --- | --- | --- |
| 접근자와 읽기 전용 메서드 | `Self` 또는 `ExternalContent` | 씬의 플레이어와 게임 자체 오브젝트를 포함해 프리팹 에셋을 제외한 모든 오브젝트를 읽을 수 있습니다. |
| 설정자와 값을 변경하는 메서드 | `Self` | 스크립트가 속한 콘텐츠 내부의 오브젝트만 바꿀 수 있습니다. 인수로 받은 오브젝트도 검사합니다. |
| 정적 멤버 | `Self` 또는 `Self` / `ExternalContent` | 대상 범위를 `Any`로 넘기므로 범위 검사는 항상 통과하며, 소유자 검사만 적용됩니다. |

자동 생성된 바인더는 모두 소유자 마스크로 `Any`를 넘깁니다. 다만 현재 게임 빌드에서 `CVRScriptContext`는 `CVRSpawnable` (프롭)과 `CVRWorld` (월드)만 인식합니다. 아바타 루트의 소유자는 `None`으로 판정되며 `Any` 소유자 마스크로도 검사를 통과하지 못합니다. 따라서 아바타 스크립트에서는 `CheckAccess`를 실행하는 모든 Unity 호출이 거부됩니다. [권한](../permissions.md)을 참고하세요.

검사에 실패하면 게스트에서 `WasmAccessDeniedException`이 발생하며, `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` 같은 메시지가 표시됩니다. 메인 스레드 밖에서 바인딩을 호출하면 모두 `InvalidOperationException`을 던집니다.

### 레이캐스트와 겹침 검사에서 반환되는 오브젝트

`Physics.Raycast`, `OverlapSphere` 같은 쿼리는 플레이어, 아바타, 다른 프롭 또는 게임 자체에 속한 콜라이더를 반환할 수 있습니다. `WasmScripting.WasmAccessManager.GetWrappedObjectScope`는 씬에 존재하는 오브젝트의 범위를 `Self` (스크립트가 속한 콘텐츠 내부) 또는 `ExternalContent` (`ABI_INTERNAL_OBJECT` 태그가 붙은 오브젝트를 포함한 나머지)로 지정합니다. 따라서 현재 게임 빌드에서는 그런 콜라이더의 `transform`, `gameObject`, `parent`, `position`을 읽을 때 검사에 통과합니다. 게임의 열거형에는 `GameInternal`도 선언되어 있지만 이 값이 지정되는 경우는 없습니다.

다음 세 가지 경우에는 호출에서 예외가 발생합니다. 핸들의 범위가 `None`인 경우 (프리팹 에셋), 핸들을 얻은 뒤 오브젝트가 파괴된 경우 (`WasmInvalidHandleException`, 무효가 된 핸들), 해당 오브젝트의 설정자를 호출하는 경우 (`Self` 범위 필요)입니다. 레이캐스트로 맞힌 오브젝트의 계층을 탐색하기 전에 `WasmUtils.GetScopeContext(obj)`를 호출하면 세 경우 모두에 대비할 수 있습니다. [프롭 스크립팅 가이드](../prop-scripting.md#raycasting-from-a-prop)를 참고하세요.

## 가드

일부 바인딩은 Unity API를 호출하기 전에 가드 클래스를 거칩니다. `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards`, `WasmScripting.WasmInputGate`가 여기에 해당합니다. CCK의 `WasmScripting` 네임스페이스 (Assembly-CSharp.dll)에도 동일한 클래스가 있습니다.

| 가드 | 적용하는 제한 |
| --- | --- |
| `WasmTextureGuards` | 텍스처 생성자와 `RenderTexture.GetTemporary`는 어느 한 축의 크기가 16384를 넘거나 용량이 1 GiB를 넘는 텍스처를 거부합니다. 초기화하지 않은 텍스처를 생성하면 (`createUninitialized: true`) 예외가 발생합니다. 스크립트에서 해제하지 않은 임시 텍스처는 월드가 언로드될 때 해제됩니다. |
| `WasmShaderGuards` | `Shader.SetGlobal*`는 `Shader.PropertyToID`로 얻은 ID 중 이름이 `_CCK`, `_AudioTexture`, `_Udon`으로 시작하는 것만 받습니다. 변경한 전역 값은 월드가 언로드될 때 초기화됩니다. |
| `WasmGlobalStateGuards` | 중력의 크기는 유한해야 하며 최대 1000입니다. 그림자 거리는 0~10000, 캐스케이드 분할 값은 0~1 범위로 조정됩니다. 레이어 및 영역 인덱스는 0~31이어야 합니다. 스크립트가 추가한 NavMesh 데이터, 링크, 에이전트 설정은 추적되며, `RemoveSettings`는 현재 월드에서 만든 설정만 제거합니다. |
| `WasmEngineGuards` | `Light.cullingMask`에 값을 쓸 때는 13~15번 레이어 (마스크 `57344`)를 제외합니다. `AudioClip.Create`에는 채널 1~8개, 1000~192000 Hz, 전체 샘플 최대 48,000,000개가 허용됩니다. `AudioSource.PlayClipAtPoint`와 `GameObject.AddComponent<AudioSource>`의 출력은 월드 오디오 믹서 그룹으로 전달됩니다. `Destroy`는 콘텐츠의 정리 목록에서도 해당 오브젝트를 제거합니다. |
| `WasmInputGate` | 메뉴에 포커스가 있는 경우처럼 CVR이 입력을 차단하는 동안 `Input`을 읽으면 `0`, `false` 또는 빈 문자열이 반환됩니다. |

월드가 언로드되면 `WasmGlobalStateGuards.RestoreAll`이 전역 상태를 초기화합니다. `Time.timeScale = 1`을 적용하고, 중력을 `(0, -9.81, 0)`으로 되돌리며, 모든 2D 레이어의 충돌 마스크와 그림자 거리 및 캐스케이드를 복구합니다. 위에서 설명한 셰이더, 텍스처, NavMesh 정리도 수행합니다.

## 호환 임포트

이전 게임 빌드에서는 `RegisterWorld`와 `RegisterProp` 끝에서 `Legacy2022Links.Register`를 실행하고 링커에서 기존 정의를 덮어쓸 수 있게 했습니다. 이전 바인딩을 기준으로 빌드한 모듈도 계속 링크할 수 있도록, 이전 Unity 2022 바인더의 임포트 이름 약 130개를 이 바인더에서 정의했습니다. `PhysicMaterial_*` 계열 (Unity 6의 타입 이름은 `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, 이전 `Physics2D`와 `Rigidbody2D` 멤버, 여러 `TMP_Text` 멤버가 여기에 해당합니다. 이 바인더는 게임에만 있었고 CCK에는 포함된 적이 없습니다.

이 사이트에서 다루는 public-scripting 빌드에서는 더 이상 이 바인더를 등록하지 않습니다. public-nightly에서는 계속 등록합니다. CCK WASM 모듈은 여전히 그 이름을 임포트하므로, 게임은 빈 스텁으로 채웁니다. 이런 임포트를 사용하는 스크립트는 컴파일과 로드에 성공하지만, 호출하면 아무 작업도 하지 않고 기본값을 반환합니다. 이름과 대체 API는 [노출되지 않은 API](not-exposed.md#unity-2022-names-the-game-no-longer-binds)에서 확인하세요.

## 관련 문서

[바인딩 목록](bindings-surface.mdx)에는 바인딩된 모든 타입과 월드 전용 표시가 있으며, [노출되지 않은 API](not-exposed.md)에서는 바인딩이 없는 API를 다룹니다. 범위와 소유자에 관한 전체 규칙은 [권한](../permissions.md)에서, `CVR` 임포트 모듈은 [CVR 호스트 함수](cvr-bindings.md)에서 확인하세요.
