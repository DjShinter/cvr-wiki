---
title: WASM 런타임 구조
description: CVR이 Wasmtime을 내장하고 호스트 바인딩을 월드 링커와 프롭 링커로 나누어 등록하며, 콘텐츠 루트마다 Store를 하나씩 두는 구조를 설명합니다.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

CVR은 세션마다 콘텐츠 전체가 공유하는 Wasmtime `Engine` 하나와 월드용, 프롭용 `Linker`를 하나씩 생성합니다. 월드는 월드 링커로 인스턴스를 생성하고, 프롭과 아바타는 월드 전용 임포트만 빠진 프롭 링커를 사용합니다. 컴파일된 모듈이 있는 콘텐츠 루트에는 각각 별도의 `Store`와 `Instance`가 할당되며, 호출이 밀리초 단위로 정한 연산 한도를 넘기면 Wasmtime의 에포크 기능이 실행을 중단합니다. 이 구조를 알면 같은 호출이 프롭과 월드에서 다르게 동작하는 이유와 오브젝트 핸들이 무엇을 가리키는지 이해할 수 있습니다.

## 런타임 계층 [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| 계층 | 역할과 구성 |
| --- | --- |
| WASM 모듈(게스트) | `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env`, `wasi_snapshot_preview1`에서 기능을 임포트하고, `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` 및 `scripting_call_*` 진입점을 익스포트합니다. |
| Wasmtime ABI | `i32`, `i64`, `f32`, `f64` 값과 모듈의 선형 메모리 |
| `WasmVM`(호스트, 콘텐츠 루트당 하나) | 월드, 프롭 또는 아바타 하나에 속한 `Store`, `Module`, `Instance`, `VMData` |
| 월드 링커와 프롭 링커 | `BindingManager.BindWorld`와 `BindingManager.BindProp`가 각각 바인딩을 등록하며, 월드는 월드 링커에, 프롭과 아바타는 프롭 링커에 연결됩니다. |
| `WasmManager` | `CVR.Wasmtime` 래퍼로 관리하는 공용 `Config`와 `Engine` |

## WasmManager의 공유 오브젝트 [#shared-objects-wasmmanager]

같은 프로세스에서 함께 쓰는 Wasmtime 오브젝트는 `WasmManager`가 관리합니다.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()`에서 에포크 인터럽트, 참조 타입, 다중 반환값, 벌크 메모리, 디버그 정보, SIMD, WASM 예외를 켠 `Config`를 생성하며, WASM 스레드는 항상 비활성 상태로 둡니다. 이어 `Engine`과 두 링커를 만든 다음 예외 테이블을 등록하고(`BindingManager.Initialize`) 각 링커에 바인딩을 등록한 뒤, `WasmEpochTimer`를 백그라운드 스레드로 시작합니다. Windows에서는 연산 한도를 정확히 재기 위해 시스템 타이머 해상도도 1 ms로 높입니다.

CVR은 자체 `CVR.Wasmtime` 어셈블리(`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`)를 Wasmtime 래퍼로 사용합니다. `win-x64`와 `android-aarch64`용 네이티브 런타임은 `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`에 있으며, 이전 CCK에는 이 래퍼 대신 `Wasmtime.Dotnet` 34.0.2 패키지가 들어 있었습니다.

## 월드 링커와 프롭 링커 [#two-linkers-world-and-prop]

게임과 CCK는 같은 `WasmScripting.BindingManager` 클래스를 사용해 두 링커에 바인딩을 등록합니다.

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

`BindProp`에서는 월드 링커와 같은 스텁을 등록한 뒤 `RegisterBindings.RegisterProp`와 `BindManualShared`만 실행합니다. `BindManualShared`는 `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*`와 함께 두 링커가 공통으로 쓰는 CVR API를 등록합니다. 공통 CVR API에는 Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop과 WasmUtils 헬퍼가 포함됩니다.

각 VM에 어떤 링커를 연결할지는 `WasmScriptingBridge`가 결정합니다.

| 콘텐츠 | 로드하는 메서드 | 링커 |
| --- | --- | --- |
| 월드 | 월드 씬을 로드한 뒤 호출하는 `SetupWasmInScene` | `WasmManager.WorldLinker` |
| 프롭 | 콘텐츠 로더에서 호출하는 `SetupWasmOnGameObject` | `WasmManager.PropLinker` |
| 아바타 | 콘텐츠 로더에서 호출하는 `SetupWasmOnGameObject` | `WasmManager.PropLinker` |

브리지는 선택한 링커를 `WasmVM.Setup`에 전달합니다. CCK의 에디터 테스트 모드에서도 `CVRAssetInfo.type`에 따라 같은 링커를 선택합니다(`WasmScripting.WasmVM`).

### 월드 링커 전용 바인딩 [#what-only-the-world-linker-has]

| 분류 | 멤버 |
| --- | --- |
| 바인더 단위 | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. 호환 임포트는 `Graphics.DrawMeshInstanced` 오버로드 하나와 `RenderParams.lightProbeProxyVolume`을 프롭 링커에도 등록합니다. |
| 오브젝트 생성 | `Object.Instantiate*`, `GameObject.AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`(오버로드 하나 제외), `new RenderTexture` 등의 생성자와 `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create` |
| 전역 상태 설정 | `RenderSettings.*` 설정자, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings`의 그림자 설정, `Random.InitState`, `NavMesh` 데이터 및 링크 등록, `NavMeshSurface.BuildNavMesh` |
| 직접 렌더링 | `Camera.Render*`, 카메라 커맨드 버퍼, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData`와 `GetData` |
| CVR API | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

타입별로 제공되는 항목은 [바인딩 목록](api/bindings-surface.mdx)과 [UnityEngine 바인딩 목록](api/unity-surface.md)에 정리되어 있습니다.

프롭이나 아바타 모듈이 월드 전용 함수를 임포트해도 `WasmVM.FillNonLinkedWithEmptyStubs`가 미해결 함수 임포트를 모두 반환값을 0으로 채우는 스텁으로 대체하므로 링크에 성공합니다. 이 스텁은 아무 작업도 하지 않고 반환 타입에 따라 `0`, `false` 또는 `default`를 반환합니다. 오브젝트를 반환하는 함수에서는 핸들 `0`을 받는데, `-1`만 null로 해석하므로 모듈은 이 핸들을 null이 아닌 오브젝트로 래핑합니다. 이 때문에 프롭에서 월드 전용 함수를 호출하면 오브젝트를 받은 뒤 실제로 사용할 때에야 실패할 수 있습니다.

## 바인딩의 자동 생성과 직접 구현 [#generated-and-hand-written-bindings]

자동 생성된 Unity 바인딩은 게임과 CCK 양쪽의 `Assembly-CSharp.dll`에 들어 있으며, `WasmScripting.Bindings.<Namespace>` 아래에 타입마다 클래스가 하나씩 있습니다. `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks`, `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`가 그 예입니다. 각 클래스에는 `BindWorld`와 `BindProp` 메서드가 있으며, `WasmScripting.Bindings.RegisterBindings`는 타입마다 해당 링커에 맞는 메서드를 호출합니다.

별도의 마샬링이나 호출 제한이 필요하면 `WasmScripting.Bindings.Manual`의 클래스(`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`)에서 직접 구현한 바인딩을 사용합니다. CVR 바인딩(`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` 등)도 모두 직접 구현하며, CCK에도 같은 구현이 들어 있습니다.

별도 제한이 필요한 Unity 호출에는 인수를 검사하고 허용 범위로 조정하는 가드(`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`)가 적용됩니다. 각 가드가 적용하는 제한은 [제한의 가드 항목](limits.md#guards)에 정리되어 있습니다.

게임에는 Unity 2022 호환 바인더인 `WasmScripting.Bindings.Legacy2022.Legacy2022Links`도 있습니다. `RegisterWorld`와 `RegisterProp`은 링커가 기존 정의를 덮어쓸 수 있도록 설정한 상태에서 마지막에 이 바인더를 호출합니다. 두 링커 모두 CCK 모듈이 여전히 쓰는 이전 임포트 이름(`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` 외 약 130개)을 같은 방식으로 처리하며, 해당 Unity 6 멤버를 호출합니다. 전체 목록은 [Unity 2022 호환 임포트](api/unity-surface.md#compatibility-imports)에 나와 있습니다.

임포트 이름은 `<Type>_<kind>_<Member>_<overload>` 형식을 따르며, `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1`, `GameObject_ctor_2`처럼 붙입니다. CVR API는 `CVR` 모듈에서 임포트하고(예: `Player_fn_GetUserId_1`), Unity API는 네임스페이스와 같은 이름의 모듈에서 임포트합니다(`UnityEngine`, `TMPro` 등).

## 콘텐츠 루트별 WasmVM 런타임 [#per-root-runtime-wasmvm]

`WasmVMAnchor`가 있는 콘텐츠 루트에는 `WasmVM` 컴포넌트가 하나씩 생성됩니다. `WasmVM`이 보유하는 `Module`은 모듈 바이트의 해시가 일치할 때 디스크 캐시에서 읽어 옵니다. VM은 공유 `Engine`에서 생성한 `Store`와 `linker.Instantiate(store, module)`이 반환한 `Instance`도 보유합니다. `VMData`에는 `WasmAccessManager`, 게스트의 `memory`, 게스트의 익스포트인 `scripting_alloc`과 `scripting_raise_exception`, 그리고 VM을 다시 가리키는 참조가 들어 있습니다.

VM이 게스트를 호출하기 전에 설정하는 `VMData.Current`는 스레드별 정적 변수이며, 모든 바인딩이 이 값을 읽습니다. 메인 스레드 밖에서 바인딩을 호출하면 `InvalidOperationException`이 발생합니다(`WasmBindingUtils.ThrowIfNotMainThread`).

## 연산 한도 초과 시 실행 중단 [#preemption]

`WasmVM.StartEpochTimer`는 VM별 연산 예산을 바탕으로 이번 호출에 허용할 시간을 밀리초 단위로 계산한 뒤 `WasmManager.StartEpochTimer(store, budgetMs)`를 호출해 스토어의 에포크 기한을 1로 설정하고 타이머 스레드를 깨웁니다. 할당된 시간이 지나도 게스트 호출이 끝나지 않으면 타이머 스레드가 `Engine.IncrementEpoch()`를 호출해 게스트에서 트랩을 일으킵니다. 월드는 프롭이나 아바타보다 연산 예산이 크며, 구체적인 수치는 [제한의 연산 한도 항목](limits.md#compute-budget)에 나와 있습니다.

## 오브젝트 핸들 [#object-handles]

호스트 오브젝트는 `WasmAccessManager`가 만든 64비트 핸들로 ABI를 통해 전달됩니다. 하위 32비트는 슬롯 인덱스, 상위 32비트는 버전을 나타내며 `-1`은 null 핸들입니다. 각 슬롯에는 오브젝트를 래핑할 때 판정한 범위(`Self`, `ExternalContent` 등)도 기록합니다. 이미 파괴되었거나 교체된 오브젝트의 핸들을 사용하면 `WasmInvalidHandleException`이 발생합니다("Handle ... is stale").

## 빌드 과정 [#build-time-summary]

CCK 빌드에서 `WasmBuildProcessor`는 모든 `WasmBehaviour`와 `CCKWasmProjectDescriptor`에 등록된 스크립트를 수집한 다음 `WasmModule.csproj`를 생성합니다. 이어 `dotnet publish`를 실행한 뒤 콘텐츠 루트의 `WasmVMAnchor`에 결과물인 `Assets/WasmModule.wasm`을 저장합니다. 각 단계의 세부 동작은 [빌드 파이프라인](build-pipeline.md)에 나와 있습니다.

## 소스 [#source]

| 타입 | 담당 기능 |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, 두 링커와 에포크 타이머 스레드 관리 |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared` 구현 |
| `RegisterBindings` | 타입별 `BindWorld` 또는 `BindProp`를 통한 등록 |
| `WasmVM` | Store, 모듈 캐시, 연산 예산, 미해결 임포트의 스텁 처리 |
| `WasmAccessManager` | 핸들 테이블 관리 및 범위 판정 |
| `WasmScriptingBridge` | 콘텐츠 유형에 따른 링커 선택 |

## 관련 문서 [#related]

[런타임 생명 주기](runtime-lifecycle.md)는 모듈의 로드부터 종료 처리까지를 다룹니다. 각 바인딩이 수행하는 소유자와 범위 검사는 [권한](permissions.md)에, 연산 한도와 가드, 할당량은 [제한](limits.md)에 나와 있습니다.
