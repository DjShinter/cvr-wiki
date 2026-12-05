---
title: 런타임 생명 주기
description: CVR WASM 스크립트가 WasmVMAnchor의 모듈에서 시작해 호스트의 이벤트를 받고 종료되기까지 어떤 과정을 거치는지 설명합니다.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

스크립트 실행은 콘텐츠 루트에 붙은 `WasmVMAnchor`에서 시작합니다. 이 컴포넌트는 컴파일된 `WasmModuleAsset`을 갖고 있습니다. 콘텐츠가 로드되면 CVR은 `WasmVM`을 추가하고 모듈을 로드하거나 컴파일합니다. 이어서 월드 또는 프롭 링커를 사용해 모듈 인스턴스를 만들고, 각 비헤이비어에 대해 `scripting_create_instance`와 `scripting_deserialize_instance`를 호출합니다. 이후 호스트는 Unity 이벤트, 물리 이벤트, 게임 이벤트가 발생할 때마다 `scripting_call_*` 익스포트를 호출해 스크립트를 실행합니다.

## 실행 단계

1. 빌드. [빌드 파이프라인](build-pipeline.md)은 C# 코드를 `Assets/WasmModule.wasm`으로 컴파일하고, 각 `WasmBehaviour`를 `WasmRuntimeBehaviour`로 교체합니다. 그런 다음 `WasmVMAnchor`의 `behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`을 채웁니다.
2. 콘텐츠 로드. `WasmScriptingBridge`는 두 경로에 연결됩니다. 프롭과 아바타는 콘텐츠 로더 작업(`SetupWasmOnGameObject`)을 거치며, 이 작업에서 `WasmManager.PropLinker`로 `WasmVM.Setup`을 실행합니다. 월드는 씬 로드 이벤트가 발생한 뒤 `WasmManager.WorldLinker`를 사용해 `SetupWasmInScene`을 실행합니다. 이때 월드 필터링 중에 수집한 모든 `WasmRuntimeBehaviour`를 초기화합니다.
3. VM 초기화. 모듈을 로드하고 Store와 모듈 인스턴스를 만듭니다. 초기화 익스포트를 호출한 뒤 모든 비헤이비어를 생성하고 역직렬화합니다.
4. 이벤트 전달. `WasmVM`과 `WasmRuntimeBehaviour`의 Unity 콜백과 CVR 게임 이벤트가 게스트를 호출합니다.
5. 종료 처리. `WasmVM.OnDestroy`는 Store와 Module을 해제합니다. 게임을 종료할 때는 `WasmManager.OnDestroy`가 링커, Engine, Config를 해제합니다.

월드 처리가 늦어지면(`FilteredInCVRWorldAwake`가 false이면) 브리지는 "World processing was done late, WASM will not be available for this world."를 로그에 남기고 초기화를 건너뜁니다.

## VM별 초기화

`WasmVM`에 있는 `WasmVM.Setup`의 주요 부분입니다.

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

프롭과 아바타에서는 콘텐츠 로더의 워커 작업이 모듈을 로드하고 스텁을 채웁니다. 모듈 인스턴스 생성과 모든 게스트 호출은 메인 스레드에서 실행합니다. 초기화 중에 예외가 발생하면 로그에 기록하고 VM에 `IsCrashed`를 설정합니다.

### 모듈 캐시

`LoadCachedWasmModule`은 모듈의 바이트를 FNV-1a로 해시하고 콘텐츠의 캐시 경로에서 직렬화된 모듈을 찾습니다. 캐시에 있으면 `Module.DeserializeFile`로 로드합니다. 클라이언트가 Wine이나 Proton으로 실행 중이면 바이트 배열을 `Module.Deserialize`에 넘겨 로드합니다. 캐시에 없으면 `Module.FromBytes`로 컴파일하고 `module.Serialize()`의 결과를 캐시에 씁니다. 캐시 읽기에 실패한 경우에도 모듈을 컴파일합니다.

### 스텁 채우기

`FillNonLinkedWithEmptyStubs`는 모듈이 임포트하는 함수를 훑어보고 링커에 정의되지 않은 함수마다 결과 슬롯을 초기값으로 비우는 스텁을 제공합니다. 덕분에 월드 전용 함수를 임포트하는 프롭 모듈도 로드되며, 새 CCK로 빌드한 모듈도 이전 클라이언트에서 실행할 수 있습니다.

## 비헤이비어별 인스턴스 생성

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId`는 빌드에서 해당 비헤이비어 클래스에 할당한 인덱스입니다. `WasmBuildProcessor`는 클래스 이름의 FNV-1a 해시를 기준으로 클래스를 정렬한 뒤 0부터 번호를 붙입니다. 게스트는 이 ID로 생성할 하위 클래스를 찾습니다. 두 호출 중 하나라도 트랩이 발생하면 "WasmVM threw a trap exception"을 로그에 남기고 `IsCrashed`를 설정한 뒤 `WasmVM` 컴포넌트를 비활성화합니다.

런타임에 `WasmUtils.AddWasmBehaviour`로 추가한 비헤이비어는 `WasmRuntimeBehaviour.LateInitialize`를 통해 초기화됩니다.

## 이벤트 익스포트 표

`WasmVM.InitializeEvents`는 다음 게스트 익스포트를 한 번 찾아 캐시합니다.

### Unity 생명 주기

비헤이비어별 이벤트(`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, 렌더링 이벤트, 마우스 이벤트 등)는 모두 하나의 익스포트인 `scripting_call_event(handle, scriptEventId)`를 거칩니다. 여기서 `scriptEventId`는 `WasmScripting.Enums.ScriptEvent`에서 가져옵니다.

업데이트 계열 이벤트는 한 번의 호출로 활성 비헤이비어 모두에 전달됩니다.

| 게스트 익스포트 | 호출하는 곳 |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr`는 비헤이비어 핸들이 담긴 `long[count]` 배열을 가리킵니다. 호스트는 호출할 때마다 게스트 메모리에 이 배열을 할당합니다.

### 물리

| 게스트 익스포트 | 의미 |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId`는 `TypeMap`에서 가져옵니다. 게스트는 이 값으로 실제 콜라이더 타입에 맞는 래퍼를 만들 수 있습니다.

### 스크립트 이벤트

재연결된 UnityEvents와 `TriggerScriptEvent`는 다음 익스포트를 사용합니다.

| 게스트 익스포트 | 인수 |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | 없음 |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | i32로 전달되는 bool |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | 래퍼로 감싼 오브젝트 |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | 호스트 측 이벤트 구독 |

### 게임 이벤트

| 게스트 익스포트 | 의미 |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, 플레이어 트리거 및 충돌 이벤트 |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | 프롭 트리거 이벤트 |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | 프롭 충돌 이벤트 |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | 인스턴스 소유자가 바뀔 때만 `OnInstanceOwnerChange`를 전달합니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로 처리 권한을 정할 때 이 값에 의존하지 마세요([네트워킹](networking.md#authority-patterns) 참고). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | 수신한 네트워크 메시지 |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | 월드 VM 전용 |
| `CVR_Input_GetInputPointer() -> i32` | 초기화할 때 한 번 읽습니다. 호스트가 `CVRInputStruct`를 쓰는 위치입니다. |

호스트는 모듈 내 비헤이비어 중 하나라도 해당 게임 이벤트를 정의했을 때만 구독합니다(`WasmVMAnchor.definedGameEvents`). 스크립트에서 사용할 수 있는 이벤트 전체 목록은 [이벤트](events.md)에서 확인하세요.

## 호출 순서

이벤트를 전달할 때마다 다음 네 단계를 거칩니다.

1. `IsCrashed`가 설정되어 있으면 바로 반환합니다. 업데이트 계열 이벤트와 게임 이벤트는 활성 비헤이비어가 없어도 바로 반환합니다.
2. `StartEpochTimer()`를 호출합니다. 이 함수는 `VMData.Current`를 설정하고 연산 예산을 채운 뒤 연산 한도를 적용합니다([제한](limits.md#compute-budget) 참고).
3. 인수를 게스트 메모리로 마샬링하고 익스포트를 호출합니다.
4. `StopEpochTimer()`를 호출합니다. 이 함수는 소요된 시간을 연산 예산에서 빼고 타이머 스레드를 대기 상태로 전환합니다.

이 빌드에서는 초기화, 인스턴스 생성, 역직렬화 과정에서만 `TrapException`을 잡습니다. 일반 이벤트를 처리하다 트랩이 발생하면 Unity 로그에 기록되지만 VM에는 충돌 상태가 설정되지 않습니다.

## 예외 처리 흐름

모든 바인딩은 본문을 `try`/`catch`로 감싸고 예외를 `WasmBindingUtils.RaiseException`에 전달합니다.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException`은 예외를 오류로 기록하고, 필요하면 기반 타입을 따라 올라가 예외 타입의 숫자 ID를 찾습니다. 그런 다음 `scripting_alloc`으로 확보한 게스트 메모리에 UTF-8로 인코딩한 메시지를 쓰고 `scripting_raise_exception(id, msgPtr, msgLen)`을 호출합니다. 이 빌드의 `BindingManager.Initialize`는 `System.Exception`만 ID 1로 등록합니다. 따라서 스크립트는 항상 호스트 메시지를 담은 일반 예외를 받습니다. 스크립트에서 이 예외를 처리할 때는 메시지로 구분하세요.

## 종료 처리

`WasmRuntimeBehaviour`는 비헤이비어에 `OnDestroy`가 정의되어 있으면 해당 이벤트를 게스트로 전달합니다. 이어서 `WasmVM.OnDestroy`는 `Disposed`를 설정하고 프레임 드라이버, 게임 이벤트, 입력, 월드 권한 구독을 해제합니다. 그런 다음 호스트 이벤트 핸들러를 분리하고 `VMData.Current`를 비우고 Store와 Module을 해제한 뒤 `WasmNetworkManager.UnregisterVM`을 호출합니다. 게임 종료 시에는 `WasmManager.OnDestroy`가 두 링커와 Engine, Config를 해제하고 타이머 스레드를 중지합니다.

월드가 언로드될 때는 `WasmGlobalStateGuards.RestoreAll()`도 호출되어 월드 스크립트가 바꾼 전역 상태를 복원합니다([제한](limits.md#guards) 참고).

## 소스

| 소스 | 내용 |
| --- | --- |
| `WasmVM` | 초기화, 모듈 캐시, 이벤트, 연산 예산, 종료 처리 |
| `WasmRuntimeBehaviour` | 비헤이비어별 Unity 콜백 |
| `VMData` | 바인딩이 읽는 VM별 데이터 |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | 콘텐츠 로드 연결 및 링커 선택 |

## 관련 문서

[이벤트](events.md)에서는 스크립트에서 받을 수 있는 이벤트를, [WASM 런타임 구조](architecture.md)에서는 런타임 구성 요소의 연결 구조를, [권한과 접근 제어](permissions.md)에서는 바인딩이 일으킬 수 있는 예외를 확인할 수 있습니다.
