---
title: WASM 런타임 구조
description: CVR에서 Wasmtime을 내장하고 호스트 바인딩을 월드 링커와 프롭 링커로 나누는 방식과 콘텐츠 루트마다 Store를 하나씩 사용하는 구조를 설명합니다.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

CVR은 세션마다 공유 Wasmtime `Engine` 하나와 `Linker` 두 개를 만듭니다. 월드의 인스턴스는 월드 링커로, 프롭과 아바타의 인스턴스는 프롭 링커로 생성합니다. 프롭 링커에는 월드 전용 임포트만 빠져 있습니다. 컴파일된 모듈을 가진 콘텐츠 루트마다 별도의 `Store`와 `Instance`가 생깁니다. 호출이 밀리초 단위의 연산 한도를 넘으면 Wasmtime의 에포크 기능이 실행을 중단합니다. 프롭에서 호출이 월드와 다르게 동작하는 이유나 핸들이 무엇인지 알고 싶을 때 이 페이지를 참고하세요.

## 계층

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| 계층 | 구성 요소 |
| --- | --- |
| 작성한 WASM 모듈 (게스트) | `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env`, `wasi_snapshot_preview1`에서 임포트합니다. `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception`, `scripting_call_*` 진입점을 익스포트합니다. |
| Wasmtime ABI | `i32`, `i64`, `f32`, `f64` 값과 모듈의 선형 메모리입니다. |
| `WasmVM` (호스트, 콘텐츠 루트당 하나) | 월드, 프롭, 아바타 각각의 `Store`, `Module`, `Instance`, `VMData`입니다. |
| 월드 링커와 프롭 링커 | `BindingManager.BindWorld`와 `BindingManager.BindProp`가 바인딩을 등록합니다. 월드는 월드 링커에, 프롭과 아바타는 프롭 링커에 연결됩니다. |
| `WasmManager` | `CVR.Wasmtime` 래퍼를 통해 공유하는 `Config`와 `Engine`입니다. |

## WasmManager가 관리하는 공유 오브젝트

`WasmManager`는 프로세스 전체에서 공유하는 Wasmtime 오브젝트를 관리합니다.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()`는 에포크 인터럽트, 참조 타입, 다중 반환값, 벌크 메모리, 디버그 정보, SIMD, WASM 예외를 활성화한 `Config`를 만듭니다. WASM 스레드는 활성화하지 않습니다. 이어서 `Engine`과 두 링커를 만들고, 예외 테이블을 등록하고 (`BindingManager.Initialize`), 각 링커에 바인딩을 등록한 뒤 백그라운드에서 `WasmEpochTimer` 스레드를 시작합니다. Windows에서는 연산 한도 타이머의 정확도를 높이기 위해 시스템 타이머 해상도를 1 ms로 설정합니다.

Wasmtime 래퍼는 CVR 자체 `CVR.Wasmtime` 어셈블리 (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`)입니다. `win-x64`와 `android-aarch64`용 네이티브 런타임은 `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`에 있습니다. 이전 CCK에는 `Wasmtime.Dotnet` 34.0.2 패키지가 들어 있었습니다.

## 월드 링커와 프롭 링커

링커에 바인딩을 등록하는 `WasmScripting.BindingManager` 클래스는 CCK에도 들어 있습니다.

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

`BindProp`는 같은 스텁을 등록하고 `RegisterBindings.RegisterProp`와 `BindManualShared`만 실행합니다. `BindManualShared`는 `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*`와 두 링커에서 공통으로 쓰는 CVR API를 등록합니다. 공통 CVR API에는 Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop과 WasmUtils 헬퍼가 있습니다.

`WasmScriptingBridge`가 VM에서 사용할 링커를 결정합니다.

| 콘텐츠 | 로드하는 메서드 | 링커 |
| --- | --- | --- |
| 월드 | 월드 씬 로드 후 `SetupWasmInScene` | `WasmManager.WorldLinker` |
| 프롭 | `SetupWasmOnGameObject` (콘텐츠 로더 작업) | `WasmManager.PropLinker` |
| 아바타 | `SetupWasmOnGameObject` (콘텐츠 로더 작업) | `WasmManager.PropLinker` |

CCK 에디터 테스트 모드에서도 `CVRAssetInfo.type`을 기준으로 같은 방식으로 선택합니다 (`WasmScripting.WasmVM`).

### 월드 링커 전용 바인딩

| 분류 | 멤버 |
| --- | --- |
| 바인더 전체 | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| 오브젝트 생성 | `Object.Instantiate*`, `GameObject.AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture` 같은 생성자와 `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| 전역 상태 설정자 | `RenderSettings.*` 설정자, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings`의 그림자 설정, `Random.InitState`, `NavMesh` 데이터와 링크 등록, `NavMeshSurface.BuildNavMesh`. |
| 직접 렌더링 | `Camera.Render*`, 카메라 커맨드 버퍼, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` 및 `GetData`. |
| CVR API | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

타입별 목록은 [바인딩 목록](api/bindings-surface.mdx)과 [UnityEngine 바인딩 목록](api/unity-surface.md)에서 확인하세요.

프롭이나 아바타 모듈에서도 월드 전용 함수를 임포트한 채 링크할 수 있습니다. `WasmVM.FillNonLinkedWithEmptyStubs`가 연결되지 않은 함수 임포트를 모두 결과를 0으로 채우는 스텁으로 정의하기 때문입니다. 호출은 아무 작업도 하지 않고 `0`, `false` 또는 `default`를 반환합니다. 오브젝트 반환값은 핸들 `0`으로 돌아옵니다. `-1`만 null을 뜻하므로 모듈은 이를 null이 아닌 오브젝트로 감쌉니다. 그래서 프롭에서 월드 전용 함수를 호출하면 오브젝트를 받을 수는 있어도 나중에 사용하려 할 때 오류가 날 수 있습니다.

## 자동 생성 바인딩과 직접 작성한 바인딩

자동 생성되는 Unity 바인딩은 게임과 CCK 양쪽의 `Assembly-CSharp.dll`에 있으며, `WasmScripting.Bindings.<Namespace>`에 타입당 클래스가 하나씩 있습니다. 예를 들어 `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks`, `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`가 있습니다. 각 클래스에는 `BindWorld`와 `BindProp` 메서드가 있으며, `WasmScripting.Bindings.RegisterBindings`는 모든 타입에 대해 두 메서드 중 하나를 호출합니다.

별도의 마샬링이나 호출 제한이 필요한 경우 `WasmScripting.Bindings.Manual`의 클래스에서 직접 작성한 바인딩을 사용합니다 (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). CVR 바인딩은 모두 직접 작성되며 (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` 등), CCK에도 동일한 바인딩이 있습니다.

제한이 필요한 Unity 호출은 가드 (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`)를 거칩니다. 가드는 인수를 검사하고 허용 범위에 맞게 조정합니다. 목록은 [제한의 가드 항목](limits.md#guards)에서 확인하세요.

이전 빌드에서는 Unity 2022 호환 바인더인 `Legacy2022Links`를 두 링커에 모두 등록했습니다. 현재 게임 빌드에서는 등록하지 않으므로 이전 임포트 이름은 빈 스텁으로 연결됩니다. 해당 이름은 [노출되지 않은 API](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds)에 정리되어 있습니다.

임포트 이름은 `<Type>_<kind>_<Member>_<overload>` 형식을 따릅니다. 예를 들어 `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1`, `GameObject_ctor_2`가 있습니다. CVR API는 `CVR` 임포트 모듈을 사용하며 (`Player_fn_GetUserId_1`), Unity API는 네임스페이스와 같은 이름의 모듈을 사용합니다 (`UnityEngine`, `TMPro` 등).

## 콘텐츠 루트별 런타임 WasmVM

`WasmVMAnchor`가 있는 루트마다 `WasmVM` 컴포넌트 (`WasmVM`)가 하나씩 생깁니다. VM은 `Module`과 공유 `Engine`으로 생성한 `Store`를 보유합니다. 모듈 바이트의 해시가 일치하면 모듈을 디스크 캐시에서 읽습니다. VM은 `linker.Instantiate(store, module)`이 반환하는 `Instance`도 보유합니다. `VMData`에는 `WasmAccessManager`, 게스트의 `memory`, 게스트가 익스포트하는 `scripting_alloc`과 `scripting_raise_exception`, 그리고 VM을 다시 가리키는 참조가 들어 있습니다.

`VMData.Current`는 모든 바인딩이 읽는 스레드별 정적 변수입니다. VM은 게스트를 호출할 때마다 먼저 이 값을 설정합니다. 메인 스레드 밖에서 실행되는 바인딩은 `InvalidOperationException`을 던집니다 (`WasmBindingUtils.ThrowIfNotMainThread`).

## 실행 중단

`WasmVM.StartEpochTimer`는 VM별 연산 예산에서 이번 호출에 쓸 한도를 밀리초 단위로 계산하고 `WasmManager.StartEpochTimer(store, budgetMs)`를 호출합니다. 이 호출은 스토어의 에포크 기한을 1로 설정하고 타이머 스레드를 깨웁니다. 한도를 다 썼는데도 게스트 호출이 실행 중이면 스레드가 `Engine.IncrementEpoch()`를 호출하여 게스트에서 트랩을 일으킵니다. 월드에는 프롭이나 아바타보다 큰 연산 예산이 주어집니다. 구체적인 수치는 [제한의 연산 한도 항목](limits.md#compute-budget)에서 확인하세요.

## 오브젝트 핸들

호스트 오브젝트는 `WasmAccessManager`가 만든 64비트 핸들로 ABI 경계를 넘습니다. 하위 32비트는 슬롯 인덱스이고, 상위 32비트는 버전입니다. `-1`은 null 핸들입니다. 각 슬롯에는 오브젝트를 래핑할 당시의 범위 (`Self`, `ExternalContent` 등)도 기록됩니다. 이미 파괴되었거나 교체된 오브젝트의 핸들을 사용하면 `WasmInvalidHandleException`이 발생합니다 ("Handle ... is stale").

## 빌드 과정

CCK로 빌드하면 `WasmBuildProcessor`가 모든 `WasmBehaviour`와 `CCKWasmProjectDescriptor`에 등록된 스크립트를 모읍니다. 이어서 `WasmModule.csproj`를 생성하고 `dotnet publish`를 실행한 뒤 루트의 `WasmVMAnchor`에 `Assets/WasmModule.wasm`을 저장합니다. 각 단계는 [빌드 파이프라인](build-pipeline.md)에서 확인하세요.

## 소스

| 타입 | 담당 기능 |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, 두 링커, 에포크 타이머 스레드. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | 타입별 `BindWorld` 및 `BindProp` 등록. |
| `WasmVM` | Store, 모듈 캐시, 연산 예산, 스텁 등록. |
| `WasmAccessManager` | 핸들 테이블과 범위 판정. |
| `WasmScriptingBridge` | 콘텐츠 유형별 링커 선택. |

## 관련 문서

[런타임 생명 주기](runtime-lifecycle.md)에서는 모듈이 로드되어 해제되기까지의 과정을 설명합니다. 바인딩마다 수행하는 소유자와 범위 검사는 [권한](permissions.md)에서, 연산 한도와 가드 및 할당량은 [제한](limits.md)에서 확인하세요.
