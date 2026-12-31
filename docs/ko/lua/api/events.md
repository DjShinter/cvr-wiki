---
title: "이벤트"
description: "ChilloutVR Lua 스크립트에서 게임이 호출하는 Unity 이벤트와 게임 이벤트 함수, 호출 시점, 실행 시간 제한 및 오류 발생 시 동작을 설명합니다."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

이벤트를 처리하려면 이벤트 이름과 같은 이름으로 전역 함수를 정의합니다. 해당 이벤트가 발생하면 게임이 함수를 호출합니다. 이벤트는 두 종류로 나뉩니다. Unity 이벤트는 `Start`, `Update`, 충돌 및 트리거 콜백처럼 `CVR Lua ClientBehaviour` 컴포넌트 자체에서 전달하는 이벤트입니다. 게임 이벤트는 플레이어, 아바타, 프롭, 인스턴스 연결, VR 모드 전환을 다룹니다.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## 이벤트 함수 인식 방식 [#how-the-game-finds-your-functions]

게임은 스크립트 최상위 코드의 실행이 끝난 직후 한 번만 전역 함수를 확인합니다. 이때 존재하는 이벤트 함수만 호출하므로 파일의 최상위 수준에 정의합니다. 최상위 코드의 실행이 끝난 시점에 아직 존재하지 않는 이벤트 함수는 호출되지 않습니다. 예를 들어 `Start` 내부에서 정의한 이벤트 함수가 이에 해당합니다. 이벤트 함수는 반드시 전역 함수여야 하며, `local function Update()`는 호출되지 않습니다.

대부분의 이벤트는 컴포넌트가 활성 상태이고 사용 설정이 켜진 동안에만 실행됩니다. `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, `OnApplicationQuit`은 Unity의 일반적인 실행 규칙을 따릅니다. 처음부터 비활성 상태인 GameObject의 스크립트는 오브젝트가 처음 활성화될 때까지 최상위 코드조차 실행되지 않습니다.

여러 Unity 이벤트는 `OnTriggerEnter`의 `Collider`나 `OnCollisionEnter`의 `Collision`처럼 Unity 오브젝트를 인수로 전달합니다. 함수에서 해당 오브젝트를 받을 수 있도록 스크립트 상단에서 관련 타입이 속한 모듈을 불러옵니다. 일반적으로 `UnityEngine = require("UnityEngine")`을 사용합니다.

게임 이벤트는 컴포넌트의 `Start`가 실행된 시점부터 전달됩니다. 그 시점에 이미 인스턴스에 들어와 있던 플레이어에 대해서는 `OnPlayerJoined`가 호출되지 않으므로 모든 플레이어가 필요하면 `Start`에서 `PlayerAPI.RemotePlayers`를 읽습니다.

다른 스크립트에서 `CallGlobalFunction`으로 이벤트 함수를 호출할 수 없습니다. 호출을 시도하면 오류가 발생해 대상 스크립트가 중단됩니다. 자세한 동작은 [Lua 스크립트 컴포넌트](./lua-behaviour#methods)에 나와 있습니다.

월드나 프롭의 CVR Interactable에서도 스크립트 함수를 호출할 수 있습니다. Lua Function Call 액션을 추가하고, `CVR Lua ClientBehaviour`가 붙은 GameObject를 Lua Behaviour에 드래그한 뒤 Global Function Name에 함수 이름을 입력합니다. 게임은 해당 전역 함수를 인수 없이 호출하며, 이벤트와 동일하게 실행 시간이 1초로 제한됩니다. 스크립트에 정의되지 않은 이름을 지정하면 아무 동작도 하지 않습니다. 정의된 이벤트 함수의 이름을 지정하면 `... is a Game Event function, and can't be manually called!` 오류와 함께 스크립트가 중단됩니다. 액션을 실행할 수 있는 트리거는 [CVR Interactable](/cck/components/cvr-interactable)에 나와 있습니다.

## 시작 시 실행 순서 [#startup-order]

1. 스크립트가 첫 이벤트를 받기 직전(일반적으로 오브젝트가 활성화되어 `Awake`가 호출되기 직전)에 최상위 코드가 실행됩니다. 여기에 `require` 호출, 상수, 함수 정의를 작성합니다.
2. `Awake`, `OnEnable`, `Start` 순서로 실행됩니다.
3. 컴포넌트의 사용 설정이 켜진 동안 `Update`, `LateUpdate`, `FixedUpdate`가 매 프레임 또는 물리 스텝마다 실행되며, 나머지 이벤트는 해당 상황이 발생할 때 전달됩니다.
4. 오브젝트가 비활성화되거나 콘텐츠가 언로드될 때 `OnDisable`과 `OnDestroy`가 실행됩니다.

## 실행 시간 제한 [#time-limits]

| 코드 | 제한 |
| --- | --- |
| 스크립트의 최상위 코드 | 5초 |
| 각 이벤트 호출(예: `Update` 한 번) | 1초 |
| 각 `CallGlobalFunction` 호출 | 1초 |

실행 시간 제한을 넘긴 코드는 `Method <name> took too long to execute.` 오류와 함께 중단되며(최상위 코드의 경우 `RunScript`), 다음 절의 규칙이 적용됩니다. 일반적인 스크립트에는 충분한 시간으로, 무한 루프에 빠지거나 한 프레임에 매우 많은 작업을 처리하는 경우에만 이 제한에 걸립니다. 큰 작업은 여러 프레임에 나누어 처리합니다.

## 오류 발생 시 동작 [#when-something-goes-wrong]

이벤트 내부에서 Lua 오류가 발생하면 스크립트가 완전히 중단됩니다. 허용되지 않은 호출, `nil` 값 호출, `error(...)`, 실패한 `assert`, 실행 시간 초과가 모두 이에 해당합니다. 게임은 `Script Runtime Exception (Deferred): ` 뒤에 오류 메시지와 줄 번호를 기록하고 컴포넌트를 비활성화하며, 이후 해당 스크립트의 함수를 호출하지 않습니다. `pcall`과 `xpcall`을 사용할 수 없어 스크립트에서 오류를 잡을 수 없습니다. 콘텐츠를 다시 로드할 때까지 중단 상태가 유지되므로 프롭을 다시 소환하거나 아바타를 다시 로드하거나 월드에 다시 입장해야 합니다.

최상위 코드에서 오류가 발생하면 `Script Runtime Exception: ...`이 기록되며, 구문 분석이 불가능한 코드에는 `Syntax Error: ...`가 기록됩니다. 구문 오류가 발생하면 스크립트의 코드가 전혀 실행되지 않습니다. 런타임 오류가 발생하면 해당 줄에서 최상위 코드의 실행이 멈춥니다. 그 위에서 정의된 함수는 이벤트로 계속 호출되지만 그 아래의 정의는 존재하지 않습니다.

스크립트가 중단되어도 플레이어에게 메시지가 표시되지는 않습니다. 오류는 `Player.log`에서 `[Lua]`로 시작하는 줄과 게임의 메인 메뉴에 있는 Lua 콘솔에 기록됩니다. 스크립트가 아무 동작도 하지 않는 것 같으면 둘 중 한 곳에서 오류를 확인합니다.

## 게임 이벤트 [#game]

### 플레이어 이벤트 [#player-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (인수: [Player](player-api#player)) | 원격 플레이어가 인스턴스에 입장하면 호출됩니다. |
| `OnPlayerLeft(remotePlayer)` (인수: [Player](player-api#player)) | 원격 플레이어가 인스턴스에서 나가면 호출됩니다. |

### 아바타 이벤트 [#avatar-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (인수: [Avatar](avatar-api#avatar), [Player](player-api#player)) | 로컬 플레이어의 아바타가 로드되면 호출됩니다. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (인수: [Avatar](avatar-api#avatar), [Player](player-api#player)) | 로컬 플레이어의 아바타가 해제되면 호출됩니다. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (인수: [Avatar](avatar-api#avatar), [Player](player-api#player)) | 원격 플레이어의 아바타가 로드되면 호출됩니다. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (인수: [Avatar](avatar-api#avatar), [Player](player-api#player)) | 원격 플레이어의 아바타가 해제되면 호출됩니다. |

이 네 이벤트는 실제 아바타에 대해서만 발생합니다. 로컬 클라이언트에서 아바타를 로드하는 중이거나 아바타가 차단됐거나 로드에 실패했을 때 대신 표시되는 [Lookalike](/avatars/lookalikes) 또는 대체 모델에 대해서는 발생하지 않습니다. 따라서 로컬 클라이언트에서 끝내 로드되지 않은 아바타의 로드 이벤트는 받을 수 없습니다. 2026.6.0 이전에는 차단되거나 로드에 실패한 아바타의 대체 모델에 대해서도 이벤트가 발생했습니다. 거리나 아바타 표시 수 제한으로 숨겨진 원격 아바타는 숨겨진 상태가 60초(기본값) 동안 지속될 때까지 로드된 것으로 간주됩니다. 이후 게임이 아바타를 언로드하면 `OnRemotePlayerAvatarClear`가 호출되고, 다시 표시되어 로드가 끝나면 `OnRemotePlayerAvatarLoaded`가 다시 호출됩니다.

착용자의 첫 자세와 아바타 설정을 기다리는 원격 아바타는 대기가 끝날 때까지 비활성 상태로 유지되며, 그 이후에야 `OnRemotePlayerAvatarLoaded`가 호출됩니다. 대기 중에 동기화 파라미터 한 세트를 모두 받으면 이벤트 호출 전에 아바타의 레이아웃과 대조하여 일치할 때만 적용합니다. 따라서 이벤트 호출만으로는 파라미터의 동기화 여부를 알 수 없습니다.

### 인스턴스 이벤트 [#instances-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnInstanceConnected()` | 온라인 인스턴스에 연결되면 호출됩니다. |
| `OnInstanceDisconnected()` | 온라인 인스턴스와의 연결을 종료하면 호출됩니다. |
| `OnInstanceConnectionLost()` | 온라인 인스턴스와의 연결이 끊어지면 호출됩니다. |
| `OnInstanceConnectionRecovered()` | 인스턴스 연결이 복구되면 호출됩니다. |

### 프롭 이벤트 [#spawnable-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (인수: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | 프롭이 소환되면 호출됩니다. |
| `OnSpawnableDestroyed(spawnable, spawner)` (인수: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | 프롭이 삭제되면 호출됩니다. |

### VR 모드 전환 이벤트 [#vr-mode-switch-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | 데스크톱과 VR 간 모드 전환이 시작되기 직전 프레임에 호출됩니다. 이후 전환에 실패할 수도 있습니다. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | 모드 전환에 성공한 다음 프레임에 호출됩니다. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | 모드 전환에 실패한 다음 프레임에 호출됩니다. |

## Unity 이벤트 [#unity]

다음은 Unity의 `MonoBehaviour` 메시지로, 같은 이름의 스크립트 함수에 전달됩니다.

### 일반 이벤트 [#general-events]

| 이벤트 | 설명 |
| --- | --- |
| `Awake()` | 스크립트 인스턴스가 로드될 때 한 번 호출됩니다. |
| `Start()` | 첫 `Update` 전에 한 번 호출됩니다. |
| `Update()` | 매 프레임 호출됩니다. |
| `FixedUpdate()` | 물리 스텝마다 호출됩니다. |
| `LateUpdate()` | 매 프레임 모든 `Update` 호출이 끝난 뒤에 호출됩니다. |
| `OnEnable()` | 컴포넌트가 활성 상태이고 사용 설정이 켜진 상태가 되면 호출됩니다. |
| `OnDisable()` | 컴포넌트가 비활성화되면 호출됩니다. |
| `OnDestroy()` | 콘텐츠가 언로드되는 등 컴포넌트가 파괴될 때 호출됩니다. |

:::note
ChilloutVR은 VR에서 헤드셋 주사율을, 데스크톱에서 목표 프레임 속도를 기준으로 물리 계산 빈도를 30 Hz에서 144 Hz 사이로 설정하며, 프레임 속도가 떨어지면 이 빈도도 낮춥니다. 따라서 `FixedUpdate`의 실행 빈도는 플레이어마다 다릅니다. 계산 간격을 고정값으로 가정하지 말고 `UnityEngine.Time.fixedDeltaTime`을 곱합니다.
:::

### 별도 실행 순서가 있는 이벤트 [#special-execution-order-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnPostFixedUpdate()` | `FixedUpdate()`와 같지만 해당 프레임의 다른 모든 `FixedUpdate()` 호출이 끝난 뒤 실행됩니다. |
| `OnPostUpdate()` | `Update()`와 같지만 해당 프레임의 다른 모든 `Update()` 호출이 끝난 뒤 실행됩니다. |
| `OnPostLateUpdate()` | `LateUpdate()`와 같지만 해당 프레임의 다른 모든 `LateUpdate()` 호출이 끝난 뒤 실행됩니다. |

### 충돌 이벤트 [#collision-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnCollisionEnter(collision)` | 콜라이더나 리지드바디가 다른 콜라이더나 리지드바디에 닿기 시작하면 호출됩니다. |
| `OnCollisionStay(collision)` | 접촉이 유지되는 동안 물리 스텝마다 호출됩니다. |
| `OnCollisionExit(collision)` | 접촉이 끝나면 호출됩니다. |
| `OnCollisionEnter2D(collision)` | `OnCollisionEnter`의 2D 버전입니다. |
| `OnCollisionStay2D(collision)` | `OnCollisionStay`의 2D 버전입니다. |
| `OnCollisionExit2D(collision)` | `OnCollisionExit`의 2D 버전입니다. |
| `OnControllerColliderHit(hit)` | 현재 게임 빌드에서는 Lua에서 사용할 수 없습니다. 게임이 충돌 정보를 Lua에 전달하지 못하므로 이 함수를 정의하면 오브젝트의 `CharacterController`가 처음 콜라이더와 충돌할 때 스크립트가 중단됩니다. |

### 트리거 이벤트 [#trigger-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnTriggerEnter(other)` | 콜라이더가 트리거 영역에 들어오면 호출됩니다. |
| `OnTriggerStay(other)` | 물리 스텝마다 트리거 영역 안의 각 콜라이더에 대해 호출됩니다. |
| `OnTriggerExit(other)` | 콜라이더가 트리거 영역을 벗어나면 호출됩니다. |
| `OnTriggerEnter2D(collision)` | `OnTriggerEnter`의 2D 버전입니다. |
| `OnTriggerStay2D(collision)` | `OnTriggerStay`의 2D 버전입니다. |
| `OnTriggerExit2D(collision)` | `OnTriggerExit`의 2D 버전입니다. |

### 마우스 이벤트 [#mouse-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnMouseDown()` | 콜라이더 위에서 마우스 버튼을 누르면 호출됩니다. |
| `OnMouseDrag()` | 콜라이더 위에서 마우스 버튼을 누른 뒤 계속 누르고 있으면 호출됩니다. |
| `OnMouseEnter()` | 마우스 포인터가 콜라이더 영역에 들어오면 호출됩니다. |
| `OnMouseExit()` | 마우스 포인터가 콜라이더 영역을 벗어나면 호출됩니다. |
| `OnMouseOver()` | 마우스 포인터가 콜라이더 위에 있는 동안 매 프레임 호출됩니다. |
| `OnMouseUp()` | 마우스 버튼을 놓으면 호출됩니다. |
| `OnMouseUpAsButton()` | 마우스 버튼을 처음 눌렀던 콜라이더 위에서 버튼을 놓으면 호출됩니다. |

### 애플리케이션 이벤트 [#application-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnApplicationQuit()` | 게임이 종료되기 전에 호출됩니다. |
| `OnApplicationPause(pause)` | 게임이 일시 정지되거나 재개되면 호출됩니다. |
| `OnApplicationFocus(focus)` | 게임 창에 포커스가 들어오거나 포커스를 잃으면 호출됩니다. |

### Animator 이벤트 [#animator-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnAnimatorMove()` | `Animator`가 이동을 처리할 때 호출됩니다. |
| `OnAnimatorIK(layerIndex)` | `Animator`가 IK를 설정할 때 호출됩니다. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | 이 스크립트를 대상으로 지정한 CCK의 `StateMachineCallbackSender`가 붙은 Animator 상태에 진입하면 호출됩니다. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | 해당 상태에서 벗어나면 호출됩니다. |

`StateMachineCallbackSender`는 Animator 기준의 상대 경로로 콜백을 받을 스크립트를 찾습니다. 원격 아바타나 다른 플레이어가 소환한 프롭에서는 `localOnly` 옵션이 꺼져 있을 때만 콜백을 전달합니다.

### 파티클 이벤트 [#particle-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnParticleCollision(other)` | 파티클이 콜라이더와 충돌하면 호출됩니다. |
| `OnParticleSystemStopped()` | 시스템의 파티클이 모두 소멸하고 더 이상 새 파티클이 생성되지 않으면 호출됩니다. |
| `OnParticleTrigger()` | 파티클이 Triggers 모듈의 조건을 충족하면 호출됩니다. |
| `OnParticleUpdateJobScheduled()` | Particle System의 업데이트 작업이 예약되면 호출됩니다. |

### Transform 이벤트 [#transform-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnTransformParentChanged()` | Transform의 직접 부모나 그 위의 부모가 바뀌면 호출됩니다. |
| `OnTransformChildrenChanged()` | 자식 목록이 바뀌면 호출됩니다. |
| `OnBeforeTransformParentChanged()` | 부모가 바뀌기 직전에 호출됩니다. |

### 렌더링 이벤트 [#rendering-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnBecameVisible()` | 하나 이상의 카메라에서 렌더러가 보이기 시작하면 호출됩니다. |
| `OnBecameInvisible()` | 어느 카메라에서도 렌더러가 보이지 않게 되면 호출됩니다. |
| `OnWillRenderObject()` | 오브젝트를 렌더링하는 카메라마다 호출됩니다. |
| `OnRenderObject()` | 카메라가 씬을 렌더링한 뒤 호출됩니다. |
| `OnPreCull()` | 카메라가 씬을 컬링하기 전에 호출됩니다. |
| `OnPreRender()` | 카메라가 씬을 렌더링하기 전에 호출됩니다. |
| `OnPostRender()` | 카메라의 렌더링이 끝난 뒤 호출됩니다. |
| `OnRenderImage(source, destination)` | 카메라의 렌더링이 끝난 뒤 소스 및 대상 렌더 텍스처와 함께 호출됩니다. |
| `OnDrawRuntimeGizmos()` | 게임이 런타임 기즈모를 그릴 때 호출됩니다. [DebugAPI](./debug-api)의 그리기 호출은 이 이벤트에서만 동작합니다. |

### Canvas 이벤트 [#canvas-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnCanvasGroupChanged()` | `CanvasGroup`이 바뀌면 호출됩니다. |
| `OnRectTransformRemoved()` | `RectTransform`이 제거되면 호출됩니다. |
| `OnRectTransformDimensionsChange()` | `RectTransform`의 크기가 바뀌면 호출됩니다. |

### 관절 이벤트 [#joint-events]

| 이벤트 | 설명 |
| --- | --- |
| `OnJointBreak(breakForce)` | 같은 GameObject에 있는 관절이 끊어지면 호출됩니다. |
| `OnJointBreak2D(joint)` | 같은 GameObject에 있는 `Joint2D`가 끊어지면 호출됩니다. |
