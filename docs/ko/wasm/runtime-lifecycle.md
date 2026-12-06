---
title: 런타임 생명 주기
description: CVR이 WasmVMAnchor의 모듈을 준비하고 스크립트에 이벤트를 전달한 뒤 VM 리소스를 해제하기까지의 과정을 설명합니다.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

콘텐츠 루트의 `WasmVMAnchor`에는 스크립트를 컴파일한 결과인 `WasmModuleAsset`이 들어 있습니다. 콘텐츠가 로드되면 CVR은 `WasmVM`을 추가해 모듈을 로드하거나 컴파일한 뒤, 월드 링커나 프롭 링커로 모듈 인스턴스를 만들고 비헤이비어마다 `scripting_create_instance`와 `scripting_deserialize_instance`를 호출합니다. 초기화가 끝나면 호스트가 `scripting_call_*` 익스포트를 호출해 Unity, 물리, 게임 이벤트를 스크립트에 전달합니다.

## 실행 단계 [#stages]

1. 빌드 단계에서는 [빌드 파이프라인](build-pipeline.md)에서 C# 코드를 `Assets/WasmModule.wasm`으로 컴파일한 뒤 각 `WasmBehaviour`를 `WasmRuntimeBehaviour`로 교체하고, `WasmVMAnchor`의 `behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`을 채웁니다.
2. 콘텐츠를 로드할 때는 `WasmScriptingBridge`를 통해 콘텐츠 유형에 맞는 경로로 초기화합니다. 프롭과 아바타는 콘텐츠 로더 작업인 `SetupWasmOnGameObject`에서 `WasmManager.PropLinker`를 사용해 `WasmVM.Setup`을 실행합니다. 월드는 씬 로드 이벤트 후 `WasmManager.WorldLinker`로 `SetupWasmInScene`을 실행해 월드 필터링 중에 수집한 모든 `WasmRuntimeBehaviour`를 초기화합니다.
3. VM을 초기화할 때는 모듈을 로드하고 Store와 모듈 인스턴스를 생성한 뒤 초기화 익스포트를 호출하고 각 비헤이비어를 생성해 역직렬화합니다.
4. 이벤트는 `WasmVM`과 `WasmRuntimeBehaviour`의 Unity 콜백 및 CVR 게임 이벤트를 통해 게스트를 호출하는 방식으로 전달합니다.
5. VM이 종료될 때는 `WasmVM.OnDestroy`에서 Store와 Module을 해제하고, 게임을 종료할 때는 `WasmManager.OnDestroy`에서 링커와 Engine, Config를 해제합니다.

월드가 뒤늦게 처리되어 `FilteredInCVRWorldAwake`가 false이면, 브리지는 "World processing was done late, WASM will not be available for this world."라는 메시지를 남기고 VM 초기화 전체를 건너뜁니다.

## VM별 초기화 [#setup-per-vm]

다음은 `WasmVM`의 `WasmVM.Setup`에서 초기화 흐름을 보여 주는 부분만 추린 코드입니다.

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

프롭과 아바타는 콘텐츠 로더의 워커 작업에서 모듈을 로드하고 누락된 임포트를 스텁으로 채우며, 모듈 인스턴스 생성부터 게스트 호출까지는 모두 메인 스레드에서 처리합니다. 초기화 중에 예외가 발생하면 예외를 로그에 남기고 해당 VM의 `IsCrashed`를 설정합니다.

### 모듈 캐시 [#module-cache]

`LoadCachedWasmModule`은 모듈의 바이트에서 FNV-1a 해시를 구한 뒤 콘텐츠의 캐시 경로에서 직렬화된 모듈을 찾습니다. 캐시에 모듈이 있으면 `Module.DeserializeFile`로 불러오되, 클라이언트가 Wine이나 Proton에서 실행 중이면 바이트 배열을 `Module.Deserialize`에 넘겨 불러옵니다. 캐시에 모듈이 없으면 `Module.FromBytes`로 컴파일한 뒤 `module.Serialize()`의 결과를 캐시에 저장하며, 캐시를 읽지 못했을 때도 컴파일로 전환합니다.

### 링커에 없는 함수의 스텁 처리 [#stub-filling]

`FillNonLinkedWithEmptyStubs`는 모듈이 임포트하는 함수를 확인해 링커에 정의되지 않은 함수마다 결과 슬롯을 비우는 스텁을 연결합니다. 이렇게 하면 월드 전용 함수를 임포트하는 프롭 모듈도 로드할 수 있고, 더 최신 CCK에서 빌드한 모듈도 이전 버전의 클라이언트에서 실행할 수 있습니다.

## 비헤이비어별 인스턴스 생성 [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId`는 빌드에서 비헤이비어 클래스에 매긴 인덱스입니다. `WasmBuildProcessor`가 클래스 이름의 FNV-1a 해시 순으로 클래스를 정렬해 0부터 번호를 붙이면, 게스트는 그 ID에 해당하는 하위 클래스의 인스턴스를 생성합니다. 위의 생성 호출이나 역직렬화 호출에서 트랩이 발생하면 "WasmVM threw a trap exception"을 로그에 남기고 `IsCrashed`를 설정한 뒤 `WasmVM` 컴포넌트를 비활성화합니다.

런타임에 `WasmUtils.AddWasmBehaviour`로 추가한 비헤이비어는 별도의 `WasmRuntimeBehaviour.LateInitialize` 경로에서 초기화됩니다.

## 이벤트별 익스포트 [#event-export-table]

`WasmVM.InitializeEvents`는 초기화할 때 아래 게스트 익스포트를 한 번씩 조회해 캐시에 보관합니다.

### Unity 생명 주기 [#unity-lifecycle]

각 비헤이비어에 개별적으로 전달하는 이벤트(`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, 렌더링 및 마우스 이벤트 등)는 모두 `scripting_call_event(handle, scriptEventId)` 한 곳을 거치며, `scriptEventId`에는 `WasmScripting.Enums.ScriptEvent`의 값을 사용합니다.

업데이트 계열은 익스포트를 한 번 호출하면 활성 비헤이비어 전체에 이벤트가 전달됩니다.

| 게스트 익스포트 | 호출 위치 |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr`는 비헤이비어 핸들을 담은 `long[count]` 배열을 가리키며, 호스트는 호출할 때마다 게스트 메모리에 이 배열을 할당합니다.

### 물리 이벤트 [#physics]

| 게스트 익스포트 | 대응 이벤트 |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

호스트가 `colliderTypeId`에 `TypeMap`에서 가져온 타입 ID를 넘기므로 게스트는 실제 콜라이더 타입에 맞는 래퍼를 만들 수 있습니다.

### 스크립트 이벤트 [#script-events]

빌드에서 호출 대상을 다시 연결한 Unity 이벤트와 `TriggerScriptEvent`는 다음 익스포트를 사용합니다.

| 게스트 익스포트 | 전달하는 인수 |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | 없음 |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | i32로 전달하는 bool 값 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | 래퍼에 담긴 오브젝트 |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | 호스트 측 이벤트 구독 |

### 게임 이벤트 [#game-events]

| 게스트 익스포트 | 대응 이벤트 또는 용도 |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`와 플레이어의 트리거 및 충돌 이벤트 |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | 프롭 트리거 이벤트 |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | 프롭 충돌 이벤트 |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | 소유자가 실제로 바뀔 때만 `OnInstanceOwnerChange`를 전달합니다. 현재 게임 빌드에서는 `Networking.GetInstanceOwner()`가 실제 플레이어를 반환하지 않으므로 이 반환값으로 처리 권한을 정하면 안 됩니다([네트워킹](networking.md#authority-patterns) 참고). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | 수신한 네트워크 메시지 |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | 월드 VM 전용 |
| `CVR_Input_GetInputPointer() -> i32` | 초기화할 때 한 번 읽어 호스트가 `CVRInputStruct`를 기록할 위치를 확인합니다. |

호스트는 모듈 안의 비헤이비어가 하나라도 정의한 게임 이벤트만 구독합니다(`WasmVMAnchor.definedGameEvents`). 스크립트에서 사용할 수 있는 이벤트의 전체 목록은 [이벤트](events.md)에 나와 있습니다.

## 이벤트 호출 순서 [#per-call-sequence]

호스트는 모든 이벤트를 다음 네 단계에 따라 전달합니다.

1. `IsCrashed`가 설정되어 있으면 즉시 반환합니다. 업데이트 계열 이벤트와 게임 이벤트는 활성 비헤이비어가 없는 경우에도 즉시 반환합니다.
2. `StartEpochTimer()`를 호출해 `VMData.Current`를 설정하고, 연산 예산을 보충한 뒤 호출에 연산 한도를 적용합니다([제한](limits.md#compute-budget) 참고).
3. 인수를 게스트 메모리로 마샬링한 뒤 익스포트를 호출합니다.
4. `StopEpochTimer()`를 호출해 이번 호출에 걸린 시간을 연산 예산에서 빼고 타이머 스레드를 대기 상태로 돌립니다.

이 빌드에서 `TrapException`을 잡는 곳은 초기화, 인스턴스 생성, 역직렬화 경로뿐입니다. 일반 이벤트를 처리하다 트랩이 발생하면 Unity 로그에는 기록되지만 VM은 비정상 종료 상태로 표시되지 않습니다.

## 예외 처리 흐름 [#exception-flow]

모든 바인딩은 본문을 `try`/`catch`로 감싸 예외가 발생하면 `WasmBindingUtils.RaiseException`에 넘깁니다.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException`은 예외를 오류로 기록하고 기본 타입을 거슬러 올라가며 예외 타입에 해당하는 숫자 ID를 찾습니다. 이어 `scripting_alloc`으로 할당한 게스트 메모리에 UTF-8 메시지를 쓴 뒤 `scripting_raise_exception(id, msgPtr, msgLen)`을 호출합니다. 이 빌드에서는 `BindingManager.Initialize`가 `System.Exception`만 ID 1로 등록하므로 스크립트에는 호스트 메시지를 담은 일반 예외만 전달됩니다. 스크립트에서 예외를 잡아 구분할 때는 타입 대신 메시지를 비교합니다.

## 종료 처리 [#teardown]

`WasmRuntimeBehaviour`는 비헤이비어가 `OnDestroy`를 정의한 경우에 해당 이벤트를 게스트에 전달합니다. 이어 `WasmVM.OnDestroy`는 `Disposed`를 설정한 뒤 프레임 드라이버, 게임 이벤트, 입력, 월드 권한 구독을 해제합니다. 호스트 이벤트 핸들러를 분리하고 `VMData.Current`를 비운 다음에는 Store와 Module을 해제하고 `WasmNetworkManager.UnregisterVM`을 호출합니다. 게임이 종료되면 `WasmManager.OnDestroy`가 두 링커와 Engine, Config를 해제하고 타이머 스레드를 멈춥니다.

월드를 언로드할 때는 `WasmGlobalStateGuards.RestoreAll()`도 호출해 월드 스크립트가 변경한 전역 상태를 되돌립니다([제한](limits.md#guards) 참고).

## 소스 [#source]

| 소스 | 내용 |
| --- | --- |
| `WasmVM` | VM 초기화, 모듈 캐시, 이벤트 전달, 연산 예산, 종료 처리 |
| `WasmRuntimeBehaviour` | 각 비헤이비어의 Unity 콜백 |
| `VMData` | 바인딩이 참조하는 VM별 데이터 |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | 콘텐츠 로드 경로 연결과 링커 선택 |

## 관련 문서 [#related]

스크립트에서 사용할 수 있는 이벤트는 [이벤트](events.md)에 정리되어 있으며, 런타임 구성 요소가 어떻게 연결되는지는 [WASM 런타임 구조](architecture.md)에서 다룹니다. 바인딩에서 발생할 수 있는 예외는 [권한과 접근 제어](permissions.md)에 나와 있습니다.
