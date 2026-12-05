---
title: 이벤트
description: WasmBehaviour가 받을 수 있는 Unity, 물리, 렌더링 및 CVR 게임 이벤트와 발생하지 않는 이벤트, 실행 순서를 설명합니다.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour에서 `UnityEvents` 또는 `GameEvents` 열거형의 값과 이름이 같은 인스턴스 메서드를 정의하면 해당 이벤트를 받을 수 있습니다. 빌드에서 리플렉션으로 이 메서드를 찾으므로, 정의하지 않은 이벤트는 스크립트에 전달되지 않습니다. Unity 이벤트 중 6개는 스텁으로만 제공되며 발생하지 않습니다. CVR이 추가한 단계 후속 이벤트(`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`)는 모든 Unity 및 CVR 스크립트가 해당 단계를 마친 뒤 실행됩니다.

## 이벤트를 찾는 방식

CCK로 빌드하면 `WasmBuildProcessor.ScanForUnityEvents`와 `ScanForGameEvents`가 `UnityEvents`와 `GameEvents` 열거형을 순회하면서 각 값과 이름이 같은 메서드를 찾습니다.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

이 코드는 `WasmBuildProcessor`의 `ScanForUnityEvents`와 `ScanForGameEvents`에서 가져온 것입니다. 이름만 비교하며, 소스에도 이 부분이 TODO로 표시되어 있습니다. 공개 메서드와 비공개 메서드를 모두 찾지만 파라미터 타입은 검사하지 않으므로, 이름만 맞춰 구현하면 런타임에 파라미터 타입과 맞지 않는 인수가 전달될 수 있습니다. 아래에 나온 시그니처를 그대로 사용하세요.

감지한 이벤트의 비트 마스크는 각 `WasmBehaviourInfo.definedEvents`에 저장합니다. 콘텐츠 루트에 있는 모든 비헤이비어의 `definedGameEvents`를 합친 값은 `WasmVMAnchor.definedGameEvents`에 저장합니다. VM을 설정할 때 `WasmVM.InitializeEvents`는 합친 값에 포함된 `WasmGameEvents` 델리게이트만 구독합니다. `WasmRuntimeBehaviour`도 비헤이비어가 구현한 Unity 이벤트에 대해서만 `BaseEventForwarder` 컴포넌트(`OnAnimatorIKForwarder`, `OnRenderImageForwarder` 등)를 붙입니다. 사용하지 않는 이벤트에는 런타임 비용이 들지 않습니다.

## Unity 생명 주기 이벤트

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `Awake` | `void Awake()` | `Start`보다 먼저 실행됩니다. |
| `Start` | `void Start()` | 직렬화된 상태를 복원한 뒤 실행됩니다. |
| `Update` | `void Update()` | 매 프레임 실행됩니다. |
| `LateUpdate` | `void LateUpdate()` | 애니메이션 처리 후 실행됩니다. |
| `FixedUpdate` | `void FixedUpdate()` | 물리 스텝마다 실행됩니다. CVR에서는 디스플레이 주사율(30~144 Hz)에 맞춰 `Time.fixedDeltaTime`을 조정합니다. 실행 빈도는 주사율에 따라 달라지며, 같은 주사율에서는 각 스텝의 시간 간격이 일정합니다. |
| `OnEnable` | `void OnEnable()` | 비헤이비어가 활성화될 때 실행됩니다. |
| `OnDisable` | `void OnDisable()` | 비헤이비어가 비활성화될 때 실행됩니다. |
| `OnDestroy` | `void OnDestroy()` | 비헤이비어를 해제하기 전에 실행됩니다. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | 현재 상태를 저장하기 전에 실행됩니다. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 상태를 복원한 뒤 실행됩니다. |

### 단계 후속 이벤트

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Unity와 씬에서 호출한 모든 `Update`가 끝난 뒤 실행됩니다. |
| `PostLateUpdate` | `void PostLateUpdate()` | 로컬 Avatar IK와 Network IK를 포함해 모든 `LateUpdate` 호출이 끝난 뒤 실행됩니다. 플레이어의 최종 자세를 읽으려면 이 이벤트를 사용하세요. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | 모든 `FixedUpdate` 호출이 끝난 뒤 실행됩니다. |

CVR이 추가한 이 이벤트를 사용하면 해당 단계의 다른 처리가 끝난 뒤 WASM 스크립트를 실행할 수 있습니다. 씬을 추가 로드할 때 주의할 점은 [실행 순서](#execution-order)에서 설명합니다.

## 물리 이벤트

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D 트리거 진입 이벤트입니다. `other`는 트리거에 들어온 콜라이더입니다. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 트리거 영역 안에 있는 동안 매 프레임 실행됩니다. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D 트리거의 진입 이벤트입니다. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | 3D 콜라이더끼리 접촉할 때 실행됩니다. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D 콜라이더끼리 접촉할 때 실행됩니다. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | 캐릭터 컨트롤러의 충돌 이벤트입니다. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## 렌더링 이벤트

| 이벤트 | 시그니처 |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## 마우스 이벤트

| 이벤트 | 시그니처 |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK는 이 이름들을 인식하지만, 현재 게임 빌드에서는 콘텐츠 유형에 관계없이 데스크톱과 VR 모두에서 이 이벤트를 전달하지 않습니다. Unity는 `OnMouse*` 메시지를 해당 메서드를 구현한 컴포넌트에만 보냅니다. 게임의 `WasmScripting.WasmRuntimeBehaviour`(`Assembly-CSharp.dll`)에는 이 메서드도 이벤트 전달 컴포넌트도 없습니다. 클릭을 처리하려면 `CVRInput.InteractRight`와 `CVRInput.GripRight`를 읽고 시점에서 레이캐스트를 하세요. 방법은 [프롭 스크립팅 가이드](prop-scripting.md#raycasting-from-a-prop)에서 확인할 수 있습니다. `CVRInteractable`이나 UI `Button`으로 `[ExternallyVisible]` 메서드를 호출해도 됩니다([Unity 이벤트 재연결](unity-events-rewiring.md) 참고).

## 애니메이션, 오디오 및 트랜스폼 이벤트

| 이벤트 | 시그니처 |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## 플레이어 이벤트 [#player-events]

플레이어가 이 스크립트의 콘텐츠 루트 안에 있는 트리거를 지나거나 오브젝트에 부딪히면 이 이벤트가 발생합니다. 인수로 플레이어 하나만 받으므로 어느 트리거나 콜라이더에서 발생했는지는 알 수 없습니다. 트리거를 구분해야 한다면 해당 트리거의 GameObject에 Unity의 `OnTriggerEnter(Collider)`를 구현하고, 들어온 콜라이더가 플레이어의 것인지 확인하세요.

| 이벤트 | 시그니처 |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## 프롭 이벤트 [#prop-events]

프롭 이벤트는 `Prop` 핸들과 Unity의 `Collider` 또는 `Collision`을 함께 전달합니다. 프롭 하나가 콘텐츠 안의 여러 트리거에 들어갈 수 있으므로, 이 인수로 어느 트리거에서 이벤트가 발생했는지 구분할 수 있습니다.

| 이벤트 | 시그니처 |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## 포털 이벤트

| 이벤트 | 시그니처 |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## 네트워킹 이벤트 [#networking-events]

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | 게임 서버의 정보 갱신에서 소유자 변경을 알리면 발생합니다(`GSInfoHandler.OnGSInfoUpdate`). `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`로 전달됩니다. 변경될 때만 발생하고, 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로 스크립트가 첫 변경 전에는 소유자를 알 수 없습니다. 처리 권한을 가진 클라이언트를 정하거나 권한을 넘길 때는 이 이벤트를 사용하지 마세요. [네트워킹](networking.md#authority-patterns)에서 가장 낮은 네트워크 ID를 기준으로 정하는 방법을 설명합니다. |
| `OnInputReady` | `void OnInputReady()` | 입력 프레임마다 발생합니다. `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`로 전달됩니다. 전달하기 전에 호스트가 현재 `CVRInputStruct`를 게스트 메모리에 복사합니다. 이 이벤트에서 `CVRInput.Set*`로 덮어쓴 입력은 월드 VM에서만 게임에 반영됩니다. [CVRInput](api/cvr-input.md)을 참고하세요. |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | 월드 VM에서만 발생합니다(`gameObject.scene.buildIndex == -1`). `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`로 전달됩니다. 다른 이벤트에서 사용하는 비헤이비어 목록 대신 인수 하나를 받습니다. 게스트의 디스패처가 이 메서드를 정의한 모든 비헤이비어에 이벤트를 전달합니다. |

`OnReceiveMessage`는 이름으로 자동 감지되지 않으므로 직접 구독하세요.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

호스트는 수신한 페이로드를 게스트의 익스포트 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`에 전달하고(`WasmVM.CallOnReceiveMessage`), 호환 코드가 위 델리게이트를 호출합니다. 자세한 내용은 [네트워킹](networking.md)에서 확인하세요.

## 런타임에 전달되지 않는 이벤트

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)`, `OnApplicationPause(bool)`는 `WasmScripting.WasmBehaviour`의 `#if !CVR_SCRIPTING_ENVIRONMENT` 안에 있는 빈 스텁입니다. Unity에서 컴파일되지만 런타임에는 전달되지 않으므로 정의해도 실행되지 않습니다. 생명 주기에 맞춰 처리하려면 `OnEnable`, `OnDisable`, `OnDestroy`를 사용하세요.

## 실행 순서 [#execution-order]

### `[DefaultExecutionOrder]`

이 특성으로는 Unity나 다른 CVR 시스템에 대한 스크립트의 실행 순서를 바꿀 수 없습니다. 호스트는 갱신 단계마다, 그리고 VM 전체에 전달되는 게임 이벤트마다 순서가 없는 집합에서 활성 비헤이비어의 핸들을 모두 가져와 한 번의 호출로 넘깁니다. 따라서 한 VM 안에서 비헤이비어끼리의 실행 순서는 게스트 런타임이 정하며, 참고 소스에는 그 구현이 포함되어 있지 않습니다. 한 비헤이비어의 처리가 끝난 뒤 다른 비헤이비어가 실행되어야 한다면, 첫 번째 비헤이비어가 두 번째를 직접 호출하도록 작성하세요.

### 단계 후속 이벤트와 추가 로드된 씬

Unity는 씬 단위로 실행 순서를 처리합니다. 씬을 추가로 로드하면 한 씬이 해당 단계를 마친 뒤에 다음 씬이 같은 단계를 실행합니다.

| 순서 | 씬 | 실행되는 이벤트 |
| --- | --- | --- |
| 1 | 월드 씬(활성) | `FixedUpdate`, `Update`, `LateUpdate` 순서로 실행됩니다. |
| 2 | 원격 아바타, 프롭 및 포털 씬(추가 로드) | `FixedUpdate`, `Update`, `LateUpdate` 순서로 실행됩니다. |
| 3 | 로컬 아바타와 `CVRFrameDriver` | `FixedUpdate`는 구독 순서대로 모든 구독자에게 `PostFixedUpdate`를 전달합니다. `Update`는 `PostUpdate`를, `LateUpdate`는 `PostLateUpdate`를 전달합니다. |

로컬 Avatar IK와 Network IK가 모두 적용된 플레이어의 최종 자세는 `PostLateUpdate`에서만 읽을 수 있습니다. 다른 씬이 다음 프레임에 읽을 공유 상태를 쓸 때도 단계 후속 이벤트를 사용하세요.

대부분의 스크립트에서는 이 순서를 따로 고려할 필요가 없습니다. 실행 순서에 따라 동작이 달라지는 스크립트를 작성한다면 [Unity 실행 순서 문서](https://docs.unity3d.com/Manual/ExecutionOrder.html)도 함께 보세요.

## UnityEvent UI 바인딩에서 호출하는 스크립트 이벤트 [#script-defined-events-reachable-from-unityevent-ui-bindings]

`WasmBehaviour`의 공개 메서드는 Unity `UnityEvent`의 영구 호출 대상으로 지정할 수 있습니다. `Button.onClick`과 `Slider.onValueChanged`가 대표적인 예입니다. 빌드 시 영구 호출이 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`로 바뀌고, 이 메서드가 `scripting_call_trigger_script_event*` 익스포트를 호출합니다. 자세한 과정은 [Unity 이벤트 재연결](unity-events-rewiring.md)에서 확인할 수 있습니다. 표에 나온 타입을 인수로 전달할 수 있습니다.

| 타입 | 설정자 | 트리거 |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

인수가 없는 영구 호출은 `TriggerScriptEvent("Method")`로 바뀝니다.

## 소스

| 소스 | 내용 |
| --- | --- |
| `UnityEvents` | 플래그가 47개인 `[Flags]` long 열거형입니다. Unity 이벤트마다 비트 하나를 사용합니다. |
| `GameEvents` | 플래그가 22개인 `[Flags]` long 열거형입니다. CVR 게임 이벤트마다 비트 하나를 사용합니다. |
| `ScriptEvent` | 플래그를 사용하지 않는 `int` 열거형입니다. 이 값은 `scripting_call_event`에 전달됩니다. Unity 이벤트의 ID는 0~49이고 게임 이벤트의 ID는 200~221입니다. |
| `WasmRuntimeBehaviour` | VM으로 이벤트를 전달하는 Unity `MonoBehaviour` 콜백입니다. |
| `WasmVM` | `InitializeEvents`, 이벤트별 `Call*` 메서드, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`가 있습니다. |

`*Forwarder` 클래스는 `WasmScripting.Proxies`에 있으며 엔진에서 Unity 이벤트 9개(`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`)를 전달합니다. `WasmRuntimeBehaviour`가 필요한 컴포넌트를 붙입니다.

## 관련 문서

[런타임 생명 주기](runtime-lifecycle.md)에서는 VM이 각 이벤트 익스포트를 어디에서 찾는지 설명합니다. 이벤트 본문에서 바인딩을 호출할 때 `WasmAccessDeniedException`이 발생하는 이유는 [권한](permissions.md)에서 확인할 수 있습니다. UI 위젯을 스크립트 메서드에 연결하려면 [Unity 이벤트 재연결](unity-events-rewiring.md)을, 이벤트 본문에서 호출할 때 드는 비용을 확인하려면 [성능](performance.md)을 보세요.
