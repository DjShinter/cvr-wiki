---
title: "StateMachineCallbackSender"
description: "Animator 기준의 상대 경로로 CVR Interactable 또는 Lua 스크립트를 찾아 상태 진입과 이탈을 전달하는 상태 비헤이비어입니다."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender를 사용하면 Animator 상태에서 Animator 외부의 로직을 트리거할 수 있습니다. 상태에 진입하거나 이탈할 때 Animator 아래에 있는 수신기인 [CVR Interactable](/cck/components/cvr-interactable) 또는 Lua 스크립트에 알림을 보냅니다. 문이 완전히 열렸을 때나 타이머 상태가 끝났을 때처럼 애니메이션의 특정 시점에 상호작용 액션이나 Lua 코드를 실행하는 데 사용합니다.

## 필드 [#fields]

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | 원격 아바타와 로컬 플레이어가 소환하지 않은 프롭의 콜백을 건너뜁니다. [동기화 규칙](#sync-rules)을 참고합니다. |
| `receiverPath` | `string` | 비어 있음 | Animator의 GameObject에서 수신기까지의 경로입니다. `Transform.Find`로 찾습니다. |

Inspector에는 경로 옆에 오브젝트 필드가 있습니다. 여기에 수신 오브젝트를 끌어다 놓으면 CCK가 상대 경로를 입력합니다. 상대 경로를 사용하므로 여러 오브젝트에서 컨트롤러를 공유하더라도 정상적으로 동작합니다.

## 수신기 [#receivers]

수신기는 다음 두 CCK 컴포넌트 중 하나여야 합니다. 직접 작성한 `MonoBehaviour`는 콘텐츠를 로드할 때 제거되며, 스크립팅 빌드의 WASM 스크립트에는 상태 머신 이벤트가 전달되지 않습니다. 월드나 프롭의 스크립트에서 상태에 반응하려면 `Update`에서 `Animator.GetCurrentAnimatorStateInfo`로 상태를 확인하거나 [Animator Driver](/cck/state-behaviours/animator-driver)로 파라미터를 설정한 뒤 스크립트에서 `GetBool` 또는 `GetFloat`로 값을 읽습니다.

| 수신기 | 동작 |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | On State Machine Enter 또는 On State Machine Exit 트리거가 설정된 액션을 실행합니다. 액션의 State Tag로 상태의 태그를 필터링할 수 있습니다. 모든 상태에 반응하게 하려면 이 필드를 비워 둡니다. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | 스크립트의 이벤트 함수 `OnStateMachineEnter(animator, stateInfo, layerIndex)` 또는 `OnStateMachineExit(...)`를 호출합니다. [Lua 이벤트](/lua/api/events)를 참고합니다. |

송신기는 대상 오브젝트에서 처음으로 발견한 수신기 컴포넌트를 사용합니다.

## 상태 진입과 이탈 [#enter-and-exit]

송신기는 상태에 처음 진입하거나 이탈할 때 한 번만 수신기를 검색합니다. 그 시점에 `receiverPath`에 CVR Interactable이나 CVR Lua Client Behaviour가 없으면 해당 Animator에서는 이후로 수신기를 다시 검색하거나 알림을 보내지 않습니다. 따라서 상태가 처음 실행되기 전에 수신기가 존재해야 합니다. 수신기가 비활성 상태여도 됩니다. 수신기를 찾은 이후에는 모든 진입과 이탈을 동일한 수신기에 전달합니다.

## 동기화 규칙 [#sync-rules]

송신기는 클라이언트별로 호출을 전달하며 자체적으로 네트워크를 통해 전송하는 데이터는 없습니다. 호출 전달 여부는 Animator 유형([상태 비헤이비어](/cck/state-behaviours/) 참고)과 Local Only 설정에 따라 결정됩니다.

| Animator | Local Only 켜짐(기본값) | Local Only 꺼짐 |
| --- | --- | --- |
| 로컬 아바타의 메인 Animator | 전달 | 전달 |
| 다른 플레이어 아바타의 메인 Animator | 건너뜀 | 전달 |
| 프롭의 Animator, 소환한 플레이어의 클라이언트 | 전달 | 전달 |
| 프롭의 Animator, 나머지 플레이어의 클라이언트 | 건너뜀 | 전달 |
| 월드 Animator와 아바타의 하위 Animator | 전달 | 전달 |

다른 플레이어에게도 전달해야 할 정보는 수신기에서 네트워크로 동기화해야 합니다. 프롭의 Interactable 액션은 항상 로컬에서 실행되고 네트워크로 전달되지 않으므로 모든 플레이어에게 결과가 보여야 한다면 동기화되는 값을 변경하도록 구성합니다. 월드의 상호작용 컴포넌트에는 CVR Interactable 문서에 나와 있는 네트워크 실행 유형을 사용할 수 있습니다.

## 아바타, 프롭, 월드에서의 동작 [#avatars-props-and-worlds]

| 콘텐츠 | 지원 여부 |
| --- | --- |
| 아바타 | 수신기로 Lua 스크립트를 사용하면 동작합니다. 아바타에는 CVR Interactable이 허용되지 않아 게임에서 해당 컴포넌트를 제거합니다. |
| 프롭 | 두 종류의 수신기를 모두 지원합니다. Interactable 액션은 로컬에서 실행됩니다. |
| 월드 | 두 종류의 수신기를 모두 지원합니다. 월드의 Animator에는 Local Only 설정이 적용되지 않습니다. |
