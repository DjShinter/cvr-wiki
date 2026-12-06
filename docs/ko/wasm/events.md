---
title: 이벤트
description: WasmBehaviour에서 처리할 수 있는 Unity, 물리, 렌더링 및 CVR 게임 이벤트를 정리하고, 전달되지 않는 이벤트와 실행 순서를 설명합니다.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour는 `UnityEvents` 또는 `GameEvents` 열거형의 값과 이름이 같은 인스턴스 메서드가 있으면 해당 이벤트를 받습니다. 빌드 시 리플렉션으로 이 메서드를 찾기 때문에 스크립트에는 메서드를 정의한 이벤트만 전달되며, 스텁으로만 제공되는 Unity 이벤트 6개는 발생하지 않습니다. CVR이 추가한 단계 후속 이벤트(`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`)는 모든 Unity 및 CVR 스크립트가 해당 단계를 끝낸 뒤에 실행됩니다.

## 이벤트 메서드 탐색 [#how-detection-works]

CCK가 빌드할 때 `WasmBuildProcessor.ScanForUnityEvents`와 `ScanForGameEvents`는 `UnityEvents`와 `GameEvents` 열거형의 각 값을 살펴보고, 그 값과 이름이 같은 메서드를 찾습니다.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

위 코드는 `WasmBuildProcessor`의 `ScanForUnityEvents`와 `ScanForGameEvents`에서 가져왔습니다. 공개 여부와 관계없이 메서드를 찾지만 이름만 비교하고 매개변수 타입은 검사하지 않으며, 소스에서도 이 제한을 TODO로 표시합니다. 이름이 맞더라도 매개변수 타입이 다르면 런타임에 타입이 맞지 않는 인수가 넘어올 수 있으므로, 아래 표의 시그니처를 그대로 사용합니다.

빌드 과정에서 찾은 이벤트는 비헤이비어별로 비트 마스크를 만들어 각 `WasmBehaviourInfo.definedEvents`에 저장하고, 콘텐츠 루트의 모든 비헤이비어에서 `definedGameEvents`를 모아 그 합집합을 `WasmVMAnchor.definedGameEvents`에 저장합니다. VM을 설정할 때 `WasmVM.InitializeEvents`는 이 합집합에 포함된 `WasmGameEvents` 델리게이트만 구독합니다. `WasmRuntimeBehaviour`도 비헤이비어가 구현한 Unity 이벤트에만 `BaseEventForwarder` 컴포넌트(`OnAnimatorIKForwarder`, `OnRenderImageForwarder` 등)를 추가하므로, 사용하지 않는 이벤트에는 런타임 비용이 들지 않습니다.

## Unity 생명 주기 이벤트 [#unity-lifecycle-events]

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `Awake` | `void Awake()` | `Start` 실행 전 |
| `Start` | `void Start()` | 직렬화된 상태 복원 후 |
| `Update` | `void Update()` | 매 프레임 |
| `LateUpdate` | `void LateUpdate()` | 애니메이션 처리 후 |
| `FixedUpdate` | `void FixedUpdate()` | 물리 스텝마다 실행됩니다. CVR은 디스플레이 주사율(30~144 Hz)에 맞춰 `Time.fixedDeltaTime`을 조정하므로 실행 빈도는 주사율에 따라 달라지지만, 같은 주사율에서는 스텝 사이의 시간 간격이 일정합니다. |
| `OnEnable` | `void OnEnable()` | 비헤이비어 활성화 시 |
| `OnDisable` | `void OnDisable()` | 비헤이비어 비활성화 시 |
| `OnDestroy` | `void OnDestroy()` | 비헤이비어 해제 전 |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | 현재 상태의 스냅샷을 만들기 전 |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 상태 복원 후 |

### 단계 후속 이벤트 [#post-phase-events]

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Unity와 씬의 `Update` 호출이 모두 끝난 뒤 실행됩니다. |
| `PostLateUpdate` | `void PostLateUpdate()` | 로컬 Avatar IK와 Network IK를 포함한 모든 `LateUpdate` 호출이 끝난 뒤 실행되므로, 플레이어의 최종 자세를 읽기에 가장 적합합니다. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | `FixedUpdate` 호출이 모두 끝난 뒤 실행됩니다. |

CVR에서 제공하는 단계 후속 이벤트를 사용하면 해당 단계의 다른 처리가 모두 끝난 다음 WASM 스크립트에서 작업을 이어갈 수 있습니다. 씬을 추가로 로드할 때의 예외는 [실행 순서](#execution-order)에 설명되어 있습니다.

## 물리 이벤트 [#physics-events]

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 콜라이더가 3D 트리거에 들어올 때 실행되며, `other`에는 들어온 콜라이더가 전달됩니다. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 콜라이더가 트리거 안에 머무는 동안 매 프레임 실행됩니다. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D 트리거 진입 |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | 트리거가 아닌 3D 콜라이더끼리의 접촉 |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 트리거가 아닌 2D 콜라이더끼리의 접촉 |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | 캐릭터 컨트롤러 충돌 |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## 렌더링 이벤트 [#rendering-events]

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

## 마우스 이벤트 [#mouse-events]

| 이벤트 | 시그니처 |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK는 이 이름을 인식하지만 현재 게임 빌드는 콘텐츠 유형과 관계없이 데스크톱과 VR 어디에서도 마우스 이벤트를 전달하지 않습니다. Unity는 `OnMouse*` 메시지를 해당 메서드를 구현한 컴포넌트에만 보내는데, 게임의 `WasmScripting.WasmRuntimeBehaviour`(`Assembly-CSharp.dll`)는 이 메서드를 하나도 구현하지 않으며 마우스 이벤트를 전달할 컴포넌트도 없습니다. 클릭을 처리하려면 `CVRInput.InteractRight`와 `CVRInput.GripRight`를 읽은 뒤 시점에서 레이캐스트를 실행합니다. 이 방법은 [프롭 스크립팅 가이드](prop-scripting.md#raycasting-from-a-prop)에 나와 있습니다. `CVRInteractable`이나 UI `Button`으로 `[ExternallyVisible]` 메서드를 호출하는 방법도 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있습니다.

## 애니메이션, 오디오, 트랜스폼 이벤트 [#animation-audio-and-transform-events]

| 이벤트 | 시그니처 |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## 플레이어 이벤트 [#player-events]

어느 플레이어든 스크립트의 콘텐츠 루트 안에서 트리거를 통과하거나 오브젝트와 충돌하면 이 이벤트가 발생합니다. 인수는 플레이어 하나뿐이므로 어느 트리거나 콜라이더에서 이벤트가 발생했는지는 알 수 없습니다. 어떤 트리거가 반응했는지 알아야 한다면 해당 트리거의 게임 오브젝트에 Unity의 `OnTriggerEnter(Collider)`를 구현하고, 들어온 콜라이더 중 플레이어의 콜라이더만 처리합니다.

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

프롭 하나가 콘텐츠 안의 여러 트리거에 들어갈 수 있으므로, 프롭 이벤트는 `Prop` 핸들과 함께 관련 Unity `Collider` 또는 `Collision`을 전달합니다.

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

## 포털 이벤트 [#portal-events]

| 이벤트 | 시그니처 |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## 네트워킹 이벤트 [#networking-events]

| 이벤트 | 시그니처 | 설명 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | 게임 서버의 정보가 갱신되면서 인스턴스 소유자가 바뀌었다는 통지가 오면(`GSInfoHandler.OnGSInfoUpdate`), 호스트가 `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`을 호출해 이벤트를 전달합니다. 이 이벤트는 소유자가 바뀔 때만 발생하며, 현재 게임 빌드에서는 `Networking.GetInstanceOwner()`도 실제 플레이어를 반환하지 않으므로 스크립트는 첫 변경 전까지 소유자를 알 수 없습니다. 처리 권한을 부여하거나 인계할 때는 이 이벤트를 사용하지 않습니다. 가장 낮은 네트워크 ID를 기준으로 처리 권한을 정하는 방법은 [네트워킹](networking.md#authority-patterns)에 나와 있습니다. |
| `OnInputReady` | `void OnInputReady()` | 입력 프레임마다 `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`를 통해 전달되며, 호스트는 전달에 앞서 현재 `CVRInputStruct`를 게스트 메모리에 복사합니다. 이벤트 처리 중 `CVRInput.Set*`로 덮어쓴 입력은 월드 VM에서만 게임에 반영됩니다. 입력을 읽고 덮어쓰는 방법은 [CVR 입력](api/cvr-input.md)에 나와 있습니다. |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | 월드 VM에서만 발생합니다(`gameObject.scene.buildIndex == -1`). 이벤트를 전달하는 `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`는 다른 이벤트와 달리 비헤이비어 목록을 받지 않고 인수 하나만 받으며, 게스트의 디스패처가 해당 메서드를 정의한 모든 비헤이비어에 이벤트를 보냅니다. |

`OnReceiveMessage`는 메서드 이름으로 자동 등록되는 이벤트가 아니므로 스크립트에서 직접 구독합니다.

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

호스트가 수신한 페이로드를 게스트 익스포트 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`에 넘기면(`WasmVM.CallOnReceiveMessage`), 호환 코드가 위 예제에서 등록한 델리게이트를 호출합니다. 나머지 메시지 처리 과정은 [네트워킹](networking.md)에 나와 있습니다.

## 런타임에서 지원하지 않는 이벤트 [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)`, `OnApplicationPause(bool)`는 `WasmScripting.WasmBehaviour`의 `#if !CVR_SCRIPTING_ENVIRONMENT` 조건부에 있는 빈 스텁입니다. 이 메서드를 정의해도 Unity에서 컴파일만 될 뿐 런타임에는 해당 이벤트가 전달되지 않으므로, 생명 주기에 맞춰 작업을 처리하려면 `OnEnable`, `OnDisable`, `OnDestroy`를 사용합니다.

## 실행 순서 [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

이 특성으로는 스크립트가 Unity나 다른 CVR 시스템보다 먼저 또는 나중에 실행되도록 순서를 바꿀 수 없습니다. 호스트는 각 갱신 단계와 VM 전체에 적용되는 각 게임 이벤트를 전달할 때, 순서가 정해져 있지 않은 집합에서 활성 비헤이비어의 핸들을 모두 모아 한 번의 호출로 넘깁니다. 같은 VM 안의 비헤이비어 실행 순서는 게스트 런타임이 정하며, 참고 소스에는 그 구현이 포함되어 있지 않습니다. 실행 순서에 의존하는 로직은 피하고, 두 비헤이비어가 순서대로 동작해야 한다면 먼저 실행할 비헤이비어가 다음 비헤이비어를 직접 호출하도록 작성합니다.

### 단계 후속 이벤트와 씬 추가 로드 [#post-phase-events-and-additive-scenes]

Unity는 실행 순서를 씬 단위로 처리하므로, 씬을 추가로 로드한 경우 한 씬에서 해당 단계의 처리를 모두 마친 뒤에 다음 씬에서 같은 단계를 시작합니다.

| 순서 | 씬 | 실행 이벤트 |
| --- | --- | --- |
| 1 | 활성 월드 씬 | `FixedUpdate`, `Update`, `LateUpdate` 순 |
| 2 | 추가로 로드된 원격 아바타, 프롭, 포털 씬 | `FixedUpdate`, `Update`, `LateUpdate` 순 |
| 3 | 로컬 아바타와 `CVRFrameDriver` | `FixedUpdate`는 모든 구독자에게 구독 순서대로 `PostFixedUpdate`를 전달하며, `Update`는 `PostUpdate`를, `LateUpdate`는 `PostLateUpdate`를 전달합니다. |

로컬 Avatar IK와 Network IK가 모두 반영된 플레이어의 최종 자세를 읽을 수 있는 시점은 `PostLateUpdate`뿐입니다. 다른 씬이 다음 프레임에 읽을 공유 상태를 기록할 때도 단계 후속 이벤트에서 처리합니다.

대부분의 스크립트는 이 순서를 고려할 필요가 없지만, 실행 순서에 따라 동작이 달라진다면 이 절과 [Unity 실행 순서 문서](https://docs.unity3d.com/Manual/ExecutionOrder.html)를 함께 참고합니다.

## UnityEvent UI 바인딩으로 호출하는 스크립트 이벤트 [#script-defined-events-reachable-from-unityevent-ui-bindings]

`WasmBehaviour`의 공개 메서드라면 모두 Unity의 `UnityEvent`에 영구 호출 대상으로 지정할 수 있습니다. 예를 들어 `Button.onClick`이나 `Slider.onValueChanged`에 연결할 수 있습니다. 빌드 시 영구 호출은 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` 호출로 바뀌며, 이 메서드가 다시 `scripting_call_trigger_script_event*` 익스포트를 호출합니다. 전체 과정은 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있으며, 인수로 전달할 수 있는 타입은 아래 표와 같습니다.

| 타입 | 설정자 | 트리거 |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

인수를 전달하지 않는 영구 호출은 `TriggerScriptEvent("Method")`로 바뀝니다.

## 소스 [#source]

| 소스 | 정의와 역할 |
| --- | --- |
| `UnityEvents` | 플래그 47개를 정의하는 `[Flags]` long 열거형으로, Unity 이벤트 하나에 비트 하나가 대응합니다. |
| `GameEvents` | 플래그 22개를 정의하는 `[Flags]` long 열거형으로, CVR 게임 이벤트 하나에 비트 하나가 대응합니다. |
| `ScriptEvent` | 플래그가 없는 `int` 열거형으로, 각 값은 `scripting_call_event`에 전달할 이벤트 ID입니다. Unity 이벤트에는 0~49, 게임 이벤트에는 200~221을 사용합니다. |
| `WasmRuntimeBehaviour` | 이벤트를 VM에 전달하는 Unity `MonoBehaviour` 콜백 |
| `WasmVM` | `InitializeEvents`, 이벤트별 `Call*` 메서드, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged` |

`*Forwarder` 클래스는 `WasmScripting.Proxies`에 있으며, 엔진 쪽에서 Unity 이벤트 9개(`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`)를 전달합니다. `WasmRuntimeBehaviour`는 필요할 때만 해당 이벤트의 전달 컴포넌트를 추가합니다.

## 관련 문서 [#related]

VM이 각 이벤트 익스포트를 찾는 위치는 [런타임 생명 주기](runtime-lifecycle.md)에 나와 있으며, 이벤트 본문에서 바인딩을 호출할 때 `WasmAccessDeniedException`이 발생할 수 있는 이유는 [권한과 접근 제어](permissions.md)에서 설명합니다. UI 위젯을 스크립트 메서드에 연결하는 방법은 [Unity 이벤트 재연결](unity-events-rewiring.md)에, 이벤트 본문에서 호출할 때 드는 비용은 [성능](performance.md)에 정리되어 있습니다.
