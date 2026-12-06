---
title: "이벤트"
description: "Unity MonoBehaviour 이벤트와 ChilloutVR 게임 이벤트를 Lua에서 처리하는 콜백을 정리한 문서입니다."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

이벤트와 같은 이름의 전역 함수를 정의하면 해당 이벤트가 발생할 때 게임이 그 함수를 호출합니다. 이벤트는 크게 두 종류로 나뉩니다. 게임 이벤트는 플레이어, 아바타, 인스턴스 연결, 프롭, VR 모드 전환을 다루며, Unity 이벤트는 게임 오브젝트와 `CVRLuaClientBehaviour` 컴포넌트가 모두 활성화된 동안에만 해당 컴포넌트를 통해 전달됩니다.

이벤트 함수는 반드시 전역으로 정의하며, 다른 스크립트는 `CallGlobalFunction`으로 이 함수를 호출할 수 없습니다.

## 게임 이벤트 [#game]

### 플레이어 이벤트 [#player-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>([Player](player-api#player) 인수) | 원격 플레이어가 인스턴스에 입장하면 호출됩니다. |
| `OnPlayerLeft(remotePlayer)`  <br>([Player](player-api#player) 인수) | 원격 플레이어가 인스턴스에서 나가면 호출됩니다. |

### 아바타 이벤트 [#avatar-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>([Avatar](avatar-api#avatar), [Player](player-api#player) 인수) | 로컬 플레이어의 아바타가 로드되면 호출됩니다. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>([Avatar](avatar-api#avatar), [Player](player-api#player) 인수) | 로컬 플레이어가 사용하던 아바타가 해제되면 호출됩니다. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>([Avatar](avatar-api#avatar), [Player](player-api#player) 인수) | 원격 플레이어의 아바타가 로드되면 호출됩니다. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>([Avatar](avatar-api#avatar), [Player](player-api#player) 인수) | 원격 플레이어가 사용하던 아바타가 해제되면 호출됩니다. |

:::note[public-nightly 반영 예정]
빌드 27128313(2026-12-03)부터는 게임이 착용자의 첫 자세와 아바타 설정을 기다리는 동안 원격 아바타가 비활성 상태로 유지되며, 대기가 끝난 뒤에야 `OnRemotePlayerAvatarLoaded`가 호출됩니다. 대기 중에 동기화 파라미터 한 세트가 모두 들어오면 게임은 이벤트를 호출하기 전에 파라미터가 아바타의 레이아웃과 일치하는지 확인해, 일치하는 경우에만 적용합니다. 따라서 이벤트가 호출됐더라도 파라미터 동기화 여부는 알 수 없습니다.
:::

### 인스턴스 이벤트 [#instances-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnInstanceConnected()` | 온라인 인스턴스와 연결이 성립하면 호출됩니다. |
| `OnInstanceDisconnected()` | 온라인 인스턴스와의 연결을 종료할 때 호출됩니다. |
| `OnInstanceConnectionLost()` | 온라인 인스턴스와의 연결이 끊어지면 호출됩니다. |
| `OnInstanceConnectionRecovered()` | 끊겼던 인스턴스 연결이 복구되면 호출됩니다. |

### 프롭 이벤트 [#spawnable-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>([Spawnable](spawnable-api#spawnable), [Player](player-api#player) 인수) | 프롭을 소환하면 호출됩니다. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>([Spawnable](spawnable-api#spawnable), [Player](player-api#player) 인수) | 프롭을 삭제하면 호출됩니다. |

### VR 모드 전환 이벤트 [#vr-mode-switch-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | XR 로더를 초기화하기 직전 프레임에 호출되며, 이후 전환에 실패할 수도 있습니다. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | XR 로더를 초기화한 다음 프레임에 호출되며, 이 이벤트는 전환 성공을 뜻합니다. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | 전환 실패 직후의 프레임에 호출됩니다. |

## Unity 이벤트 [#unity]

Unity의 MonoBehaviour 이벤트는 대부분 Lua 스크립트에 전달되므로, 아래 표에 나오는 이름으로 함수를 정의해 처리할 수 있습니다.

### 일반 이벤트 [#general-events]

| 이벤트 | 설명 |
| --- | --- |
| `Awake()` | 활성화된 스크립트 인스턴스를 로드할 때 호출됩니다. |
| `Start()` | 스크립트가 활성화되는 프레임에서 `Update`가 처음 호출되기 전에 실행됩니다. |
| `Update()` | 스크립트가 활성 상태인 동안 매 프레임 호출됩니다. |
| `FixedUpdate()` | 물리 계산 시점에 호출됩니다. |
| `LateUpdate()` | 스크립트가 활성 상태인 동안 매 프레임 호출됩니다. |
| `OnEnable()` | 오브젝트가 활성 상태이면서 사용 설정도 켜진 상태가 되면 호출됩니다. |
| `OnDisable()` | 스크립트가 비활성 상태로 바뀔 때 호출됩니다. |
| `OnDestroy()` | 스크립트를 제거할 때 호출됩니다. |

:::note
ChilloutVR은 OpenXR에서는 헤드셋 주사율을, 그 외에는 목표 프레임 속도를 기준으로 삼고, 이 값을 30 Hz에서 144 Hz 사이로 제한해 `UnityEngine.Time.fixedDeltaTime`을 설정합니다. 따라서 물리 계산 빈도는 플레이어의 환경에 따라 달라집니다.
:::

### 실행 순서가 정해진 후속 이벤트 [#special-execution-order-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPostFixedUpdate()` | `FixedUpdate()`와 같은 방식으로 동작하되, Unity 실행 순서에서 나머지 `FixedUpdate()` 이벤트를 모두 처리한 뒤에 실행됩니다. |
| `OnPostUpdate()` | `Update()`와 같은 방식으로 동작하되, Unity 실행 순서에서 나머지 `Update()` 이벤트를 모두 처리한 뒤에 실행됩니다. |
| `OnPostLateUpdate()` | `LateUpdate()`와 같은 방식으로 동작하되, Unity 실행 순서에서 나머지 `LateUpdate()` 이벤트를 모두 처리한 뒤에 실행됩니다. |

### 충돌 이벤트 [#collision-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnCollisionEnter(collision)` | 이 오브젝트의 콜라이더나 리지드바디가 상대 오브젝트의 콜라이더나 리지드바디에 처음 닿는 순간에 호출됩니다. |
| `OnCollisionStay(collision)` | 다른 콜라이더나 리지드바디와 접촉 중인 각 콜라이더 또는 리지드바디에 대해 프레임마다 한 번씩 호출됩니다. |
| `OnCollisionExit(collision)` | 이 오브젝트의 콜라이더나 리지드바디가 상대 오브젝트의 콜라이더나 리지드바디에서 떨어지면 호출됩니다. |
| `OnCollisionEnter2D(collision)` | 2D 물리에서 다른 콜라이더가 이 오브젝트의 콜라이더에 닿기 시작하면 호출됩니다. |
| `OnCollisionStay2D(collision)` | 2D 물리에서 다른 오브젝트의 콜라이더가 이 오브젝트의 콜라이더에 닿아 있는 동안 프레임마다 호출됩니다. |
| `OnCollisionExit2D(collision)` | 2D 물리에서 다른 오브젝트의 콜라이더가 이 오브젝트의 콜라이더에서 떨어지면 호출됩니다. |
| `OnControllerColliderHit(hit)` | 이 오브젝트의 `CharacterController`가 이동하다가 콜라이더와 충돌하면 호출됩니다. |

### 트리거 이벤트 [#trigger-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnTriggerEnter(other)` | 두 게임 오브젝트가 서로 충돌할 때 호출됩니다. |
| `OnTriggerStay(other)` | 물리 업데이트마다 트리거에 닿아 있는 상대 콜라이더별로 한 번씩 호출됩니다. |
| `OnTriggerExit(other)` | 상대 콜라이더가 트리거와 더 이상 접촉하지 않으면 호출됩니다. |
| `OnTriggerEnter2D(collision)` | 2D 물리에서 다른 오브젝트가 이 오브젝트에 연결된 트리거 콜라이더 안으로 들어오면 호출됩니다. |
| `OnTriggerStay2D(collision)` | 2D 물리에서 다른 오브젝트가 이 오브젝트에 연결된 트리거 콜라이더 안에 있는 동안 프레임마다 호출됩니다. |
| `OnTriggerExit2D(collision)` | 2D 물리에서 다른 오브젝트가 이 오브젝트에 연결된 트리거 콜라이더 밖으로 나가면 호출됩니다. |

### 마우스 이벤트 [#mouse-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnMouseDown()` | Collider 위에 마우스 포인터가 있을 때 버튼을 누르면 호출됩니다. |
| `OnMouseDrag()` | Collider 위에서 누른 마우스 버튼을 계속 누르고 있는 동안 호출됩니다. |
| `OnMouseEnter()` | 마우스 포인터가 Collider 영역에 진입하면 호출됩니다. |
| `OnMouseExit()` | 마우스 포인터가 Collider 영역을 벗어날 때 호출됩니다. |
| `OnMouseOver()` | 마우스 포인터가 Collider 위에 머무는 동안 프레임마다 호출됩니다. |
| `OnMouseUp()` | 누르고 있던 마우스 버튼을 놓는 순간에 호출됩니다. |
| `OnMouseUpAsButton()` | 마우스 버튼을 누른 곳과 같은 Collider 위에서 버튼을 놓아야 호출됩니다. |

### 애플리케이션 이벤트 [#application-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnApplicationQuit()` | 애플리케이션 종료 직전에 호출됩니다. |
| `OnApplicationPause(pause)` | 애플리케이션이 포커스를 잃어 일시 정지하거나 포커스를 되찾아 실행을 재개하면 호출됩니다. |
| `OnApplicationFocus(focus)` | 게임 창에 포커스가 들어오거나 다른 곳으로 옮겨갈 때 호출됩니다. |

### Animator 이벤트 [#animator-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnAnimatorMove()` | `Animator`에서 이동을 처리할 때 호출됩니다. |
| `OnAnimatorIK(layerIndex)` | 애니메이션의 역운동학(IK)을 설정할 때 호출됩니다. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Animator 상태에 연결된 CCK의 `StateMachineCallbackSender`가 이 스크립트를 대상으로 지정한 경우, 해당 상태에 진입하면 호출됩니다. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | 위 Animator 상태에서 나올 때 호출됩니다. |

`StateMachineCallbackSender`는 Animator 기준의 상대 경로로 콜백을 받을 스크립트를 찾으며, 원격 아바타나 다른 플레이어가 소환한 프롭에서는 `localOnly` 옵션이 꺼져 있을 때만 콜백을 전달합니다.

### 파티클 이벤트 [#particle-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnParticleCollision(other)` | 파티클이 Collider와 충돌하면 호출됩니다. |
| `OnParticleSystemStopped()` | 파티클이 모두 사라지고 새로 생성될 파티클도 없으면 호출됩니다. |
| `OnParticleTrigger()` | Particle System의 파티클이 하나라도 Triggers 모듈의 조건을 만족하면 호출됩니다. |
| `OnParticleUpdateJobScheduled()` | Particle System의 내장 업데이트 작업을 예약하면 호출됩니다. |

### Transform 이벤트 [#transform-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnTransformParentChanged()` | Transform의 직접 부모나 그 위의 부모가 바뀌면 호출됩니다. |
| `OnTransformChildrenChanged()` | Transform 아래의 자식 목록에 변경이 생기면 호출됩니다. |
| `OnBeforeTransformParentChanged()` | Transform의 부모가 변경되기 직전에 호출됩니다. |

### 렌더링 이벤트 [#rendering-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnBecameVisible()` | 하나 이상의 카메라에서 렌더러가 보이기 시작하면 호출됩니다. |
| `OnBecameInvisible()` | 렌더러가 어느 카메라에서도 보이지 않게 되면 호출됩니다. |
| `OnWillRenderObject()` | UI 요소가 아닌 오브젝트를 볼 수 있는 카메라별로 호출됩니다. |
| `OnRenderObject()` | 카메라가 씬 렌더링을 마친 뒤 호출됩니다. |
| `OnPreCull()` | 카메라가 씬 컬링을 시작하기 전에 호출됩니다. |
| `OnPreRender()` | 카메라가 씬 렌더링을 시작하기 전에 호출됩니다. |
| `OnPostRender()` | 카메라가 씬 렌더링을 끝낸 뒤 호출됩니다. |
| `OnRenderImage(source, destination)` | 카메라가 렌더링을 마친 뒤 호출되므로 Camera의 최종 이미지를 수정할 수 있습니다. |
| `OnDrawRuntimeGizmos()` | 게임이 런타임 기즈모를 그릴 때 호출되며, [DebugAPI](./debug-api)의 그리기 메서드는 이 이벤트에서만 동작합니다. |

### Canvas 이벤트 [#canvas-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnCanvasGroupChanged()` | CanvasGroup에 변경이 생기면 호출됩니다. |
| `OnRectTransformRemoved()` | RectTransform을 제거할 때 호출됩니다. |
| `OnRectTransformDimensionsChange()` | RectTransform의 치수가 달라지면 호출됩니다. |

### 관절 이벤트 [#joint-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnJointBreak(breakForce)` | 같은 게임 오브젝트에 연결된 관절이 끊어지면 호출됩니다. |
| `OnJointBreak2D(joint)` | 같은 게임 오브젝트에 연결된 `Joint2D`가 끊어지면 호출됩니다. |