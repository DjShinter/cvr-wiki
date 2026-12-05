---
title: "이벤트"
description: "Unity MonoBehaviour 이벤트와 ChilloutVR 게임 이벤트가 Lua로 전달될 때 호출되는 콜백을 정리합니다."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

이벤트를 처리하려면 이벤트와 같은 이름으로 전역 함수를 정의하세요. 이벤트가 발생하면 게임이 그 함수를 호출합니다. 게임 이벤트는 플레이어, 아바타, 인스턴스 연결, 프롭, VR 모드 전환에 관한 이벤트입니다. Unity 이벤트는 `CVRLuaClientBehaviour` 컴포넌트가 전달하며, 이 컴포넌트가 활성 상태이고 사용 설정이 켜져 있을 때만 발생합니다.

이벤트 함수는 전역으로 정의해야 합니다. 다른 스크립트에서 `CallGlobalFunction`으로 이벤트 함수를 호출할 수 없습니다.

## 게임

### 플레이어 이벤트 [#player-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>([Player](player-api#player) 인수) | 원격 플레이어가 인스턴스에 들어올 때 호출됩니다. |
| `OnPlayerLeft(remotePlayer)`  <br>([Player](player-api#player) 인수) | 원격 플레이어가 인스턴스를 나갈 때 호출됩니다. |

### 아바타 이벤트 [#avatar-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>([Avatar](avatar-api#avatar) 및 [Player](player-api#player) 인수) | 로컬 플레이어의 아바타를 불러올 때 호출됩니다. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>([Avatar](avatar-api#avatar) 및 [Player](player-api#player) 인수) | 로컬 플레이어의 아바타를 해제할 때 호출됩니다. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>([Avatar](avatar-api#avatar) 및 [Player](player-api#player) 인수) | 원격 플레이어의 아바타를 불러올 때 호출됩니다. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>([Avatar](avatar-api#avatar) 및 [Player](player-api#player) 인수) | 원격 플레이어의 아바타를 해제할 때 호출됩니다. |

:::note[Coming in public-nightly]
빌드 27128313(2026-12-03)부터 원격 아바타가 착용자의 첫 자세와 아바타 설정을 기다리는 경우, 대기가 끝날 때까지 아바타는 비활성 상태로 유지되며 `OnRemotePlayerAvatarLoaded`도 대기가 끝난 뒤에 호출됩니다. 대기 중에 동기화 파라미터 전체를 수신하면 이벤트가 실행되기 전에 아바타의 파라미터 레이아웃과 대조하고, 일치할 때만 적용합니다. 따라서 이 이벤트만으로는 파라미터가 동기화됐는지 알 수 없습니다.
:::

### 인스턴스 이벤트 [#instances-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnInstanceConnected()` | 온라인 인스턴스에 연결되면 호출됩니다. |
| `OnInstanceDisconnected()` | 온라인 인스턴스와의 연결을 종료하면 호출됩니다. |
| `OnInstanceConnectionLost()` | 온라인 인스턴스와의 연결이 끊기면 호출됩니다. |
| `OnInstanceConnectionRecovered()` | 인스턴스와의 연결이 복구되면 호출됩니다. |

### 소환 가능 오브젝트 이벤트 [#spawnable-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>([Spawnable](spawnable-api#spawnable) 및 [Player](player-api#player) 인수) | 소환 가능 오브젝트가 소환되면 호출됩니다. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>([Spawnable](spawnable-api#spawnable) 및 [Player](player-api#player) 인수) | 소환 가능 오브젝트가 삭제되면 호출됩니다. |

### VR 모드 전환 이벤트 [#vr-mode-switch-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | XR 로더를 초기화하기 한 프레임 전에 호출됩니다. 이 시점에는 아직 전환이 실패할 수 있습니다. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | XR 로더를 초기화한 다음 프레임에 호출됩니다. 이 이벤트가 발생하면 전환이 성공한 것입니다. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | 전환에 실패한 다음 프레임에 호출됩니다. |

## Unity

Unity의 MonoBehaviour 이벤트는 대부분 Lua 스크립트로 전달됩니다. 아래 이름으로 함수를 정의하면 해당 이벤트를 처리할 수 있습니다.

### 일반 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `Awake()` | 활성화된 스크립트 인스턴스를 불러올 때 호출됩니다. |
| `Start()` | 스크립트가 활성화된 프레임에서 첫 `Update` 호출 전에 실행됩니다. |
| `Update()` | 스크립트가 활성화되어 있으면 매 프레임 호출됩니다. |
| `FixedUpdate()` | 물리 계산을 할 때 호출됩니다. |
| `LateUpdate()` | 스크립트가 활성화되어 있으면 매 프레임 호출됩니다. |
| `OnEnable()` | 오브젝트가 활성 상태이고 사용 설정이 켜진 상태가 될 때 호출됩니다. |
| `OnDisable()` | 스크립트가 비활성화되면 호출됩니다. |
| `OnDestroy()` | 스크립트가 제거되면 호출됩니다. |

:::note
ChilloutVR은 목표 주사율에 따라 `UnityEngine.Time.fixedDeltaTime`을 설정합니다. OpenXR에서는 헤드셋 주사율을, 그 외에는 목표 프레임 속도를 기준으로 하며, 적용 범위는 30 Hz에서 144 Hz까지입니다. 따라서 물리 계산 빈도는 플레이어의 환경에 따라 달라집니다.
:::

### 실행 순서가 정해진 특수 이벤트 [#special-execution-order-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPostFixedUpdate()` | `FixedUpdate()`와 같은 방식으로 호출되며, 실행 순서상 다른 모든 Unity `FixedUpdate()` 이벤트가 끝난 뒤에 실행됩니다. |
| `OnPostUpdate()` | `Update()`와 같은 방식으로 호출되며, 실행 순서상 다른 모든 Unity `Update()` 이벤트가 끝난 뒤에 실행됩니다. |
| `OnPostLateUpdate()` | `LateUpdate()`와 같은 방식으로 호출되며, 실행 순서상 다른 모든 Unity `LateUpdate()` 이벤트가 끝난 뒤에 실행됩니다. |

### 충돌 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnCollisionEnter(collision)` | 이 오브젝트의 Collider 또는 Rigidbody가 다른 Rigidbody 또는 Collider에 닿기 시작하면 호출됩니다. |
| `OnCollisionStay(collision)` | 다른 Collider 또는 Rigidbody에 닿아 있는 각 Collider 또는 Rigidbody에 대해 프레임마다 한 번 호출됩니다. |
| `OnCollisionExit(collision)` | 이 오브젝트의 Collider 또는 Rigidbody가 다른 Rigidbody 또는 Collider와 접촉을 끝내면 호출됩니다. |
| `OnCollisionEnter2D(collision)` | 다른 콜라이더가 이 오브젝트의 콜라이더에 닿기 시작하면 호출됩니다(2D 물리 전용). |
| `OnCollisionStay2D(collision)` | 다른 오브젝트의 콜라이더가 이 오브젝트의 콜라이더에 닿아 있는 동안 매 프레임 호출됩니다(2D 물리 전용). |
| `OnCollisionExit2D(collision)` | 다른 오브젝트의 콜라이더가 이 오브젝트의 콜라이더와 접촉을 끝내면 호출됩니다(2D 물리 전용). |
| `OnControllerColliderHit(hit)` | 이 오브젝트의 `CharacterController`가 이동 중 콜라이더에 부딪히면 호출됩니다. |

### 트리거 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnTriggerEnter(other)` | GameObject가 다른 GameObject와 충돌하면 호출됩니다. |
| `OnTriggerStay(other)` | 트리거에 닿아 있는 상대 콜라이더마다 물리 갱신 시 한 번 호출됩니다. |
| `OnTriggerExit(other)` | 상대 콜라이더가 트리거에서 벗어나면 호출됩니다. |
| `OnTriggerEnter2D(collision)` | 다른 오브젝트가 이 오브젝트의 트리거 콜라이더에 들어오면 호출됩니다(2D 물리 전용). |
| `OnTriggerStay2D(collision)` | 다른 오브젝트가 이 오브젝트의 트리거 콜라이더 안에 머무는 동안 매 프레임 호출됩니다(2D 물리 전용). |
| `OnTriggerExit2D(collision)` | 다른 오브젝트가 이 오브젝트의 트리거 콜라이더에서 나가면 호출됩니다(2D 물리 전용). |

### 마우스 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnMouseDown()` | 마우스 포인터를 Collider 위에 두고 버튼을 누르면 호출됩니다. |
| `OnMouseDrag()` | Collider 위에서 마우스 버튼을 누른 뒤 계속 누르고 있는 동안 호출됩니다. |
| `OnMouseEnter()` | 마우스 포인터가 Collider 위로 들어오면 호출됩니다. |
| `OnMouseExit()` | 마우스 포인터가 Collider에서 벗어나면 호출됩니다. |
| `OnMouseOver()` | 마우스 포인터가 Collider 위에 있는 동안 매 프레임 호출됩니다. |
| `OnMouseUp()` | 마우스 버튼을 놓으면 호출됩니다. |
| `OnMouseUpAsButton()` | 마우스 버튼을 눌렀던 Collider 위에서 버튼을 놓으면 호출됩니다. |

### 애플리케이션 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnApplicationQuit()` | 애플리케이션이 종료되기 전에 호출됩니다. |
| `OnApplicationPause(pause)` | 애플리케이션이 포커스를 잃어 일시 정지하거나, 포커스를 되찾아 다시 실행되면 호출됩니다. |
| `OnApplicationFocus(focus)` | 플레이어 창이 포커스를 얻거나 잃으면 호출됩니다. |

### Animator 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnAnimatorMove()` | `Animator`가 이동을 처리할 때 호출됩니다. |
| `OnAnimatorIK(layerIndex)` | 애니메이션 IK(역운동학)를 설정할 때 호출됩니다. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | CCK의 `StateMachineCallbackSender`가 붙은 Animator 상태에 진입하고, 해당 동작이 이 스크립트를 대상으로 지정한 경우 호출됩니다. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | 해당 상태에서 벗어나면 호출됩니다. |

`StateMachineCallbackSender`는 Animator를 기준으로 한 상대 경로로 콜백을 받을 스크립트를 찾습니다. 원격 아바타나 다른 플레이어가 소환한 프롭에서는 `localOnly` 옵션이 꺼져 있을 때만 콜백을 전달합니다.

### 파티클 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnParticleCollision(other)` | 파티클이 Collider에 닿으면 호출됩니다. |
| `OnParticleSystemStopped()` | 모든 파티클이 사라졌고 새로 생성될 파티클도 없을 때 호출됩니다. |
| `OnParticleTrigger()` | Particle System의 파티클 중 하나라도 Triggers 모듈의 조건을 충족하면 호출됩니다. |
| `OnParticleUpdateJobScheduled()` | Particle System의 내장 갱신 작업이 예약되면 호출됩니다. |

### Transform 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnTransformParentChanged()` | Transform의 직계 부모나 상위 부모가 바뀌면 호출됩니다. |
| `OnTransformChildrenChanged()` | Transform의 자식 목록이 바뀌면 호출됩니다. |
| `OnBeforeTransformParentChanged()` | Transform의 부모가 바뀌기 전에 호출됩니다. |

### 렌더링 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnBecameVisible()` | 어느 카메라에서든 렌더러가 보이기 시작하면 호출됩니다. |
| `OnBecameInvisible()` | 어떤 카메라에서도 렌더러가 보이지 않게 되면 호출됩니다. |
| `OnWillRenderObject()` | UI 요소가 아닌 오브젝트가 보일 때 카메라별로 호출됩니다. |
| `OnRenderObject()` | 카메라가 씬을 렌더링한 뒤에 호출됩니다. |
| `OnPreCull()` | 카메라가 씬을 컬링하기 전에 호출됩니다. |
| `OnPreRender()` | 카메라가 씬을 렌더링하기 전에 호출됩니다. |
| `OnPostRender()` | 카메라가 씬 렌더링을 마치면 호출됩니다. |
| `OnRenderImage(source, destination)` | 카메라가 렌더링을 마치면 호출됩니다. 이때 Camera의 최종 이미지를 바꿀 수 있습니다. |
| `OnDrawRuntimeGizmos()` | 게임이 런타임 기즈모를 그릴 때 호출됩니다. [DebugAPI](./debug-api)의 그리기 메서드는 이 이벤트에서만 동작합니다. |

### Canvas 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnCanvasGroupChanged()` | CanvasGroup이 바뀌면 호출됩니다. |
| `OnRectTransformRemoved()` | RectTransform이 제거되면 호출됩니다. |
| `OnRectTransformDimensionsChange()` | RectTransform의 크기가 바뀌면 호출됩니다. |

### 관절 이벤트

| 이벤트 | 설명 |
| --- | --- |
| `OnJointBreak(breakForce)` | 같은 GameObject에 붙은 관절이 끊어지면 호출됩니다. |
| `OnJointBreak2D(joint)` | 같은 GameObject에 붙은 `Joint2D`가 끊어지면 호출됩니다. |