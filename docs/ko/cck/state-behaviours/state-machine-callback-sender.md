---
title: "StateMachineCallbackSender"
description: "Animator를 기준으로 한 상대 경로에서 CVR Interactable이나 Lua 스크립트를 찾아 상태 진입 및 이탈 이벤트를 전달하는 상태 비헤이비어입니다."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender는 Animator 상태에서 Animator 바깥의 로직을 실행할 수 있게 합니다. 상태에 진입하거나 이탈하면 Animator 하위의 수신 오브젝트에서 `OnStateMachineEnter` 또는 `OnStateMachineExit`를 호출합니다. 문이 완전히 열리거나 타이머 상태가 끝날 때처럼 애니메이션의 특정 시점에 상호작용 액션이나 Lua 코드를 실행하는 데 사용합니다.

## 필드 [#fields]

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | 원격 아바타 복사본과 로컬 플레이어가 소환하지 않은 프롭에서는 콜백을 건너뜁니다. 자세한 내용은 [동기화 규칙](#sync-rules)에 나와 있습니다. |
| `receiverPath` | `string` | 비어 있음 | Animator의 GameObject에서 수신기까지의 경로로, `Transform.Find`로 찾습니다. |

Inspector의 경로 옆에는 오브젝트 필드가 있습니다. 수신 오브젝트를 이 필드에 끌어 놓으면 CCK가 상대 경로를 채웁니다. 상대 경로이므로 오브젝트 간에 컨트롤러를 공유해도 계속 동작합니다.

## 수신기 [#receivers]

`ABI.CCK.Components.IStateMachineCallbackReceiver`를 구현하는 컴포넌트는 모두 수신기가 될 수 있습니다.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

이 인터페이스를 구현하는 컴포넌트는 두 가지입니다.

| 수신기 | 동작 |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | On State Machine Enter 또는 On State Machine Exit 트리거가 지정된 액션을 실행합니다. 액션의 State Tag로 상태 태그를 필터링하며, 모든 상태에 반응하려면 비워 둡니다. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | 스크립트의 이벤트 함수인 `OnStateMachineEnter(animator, stateInfo, layerIndex)` 또는 `OnStateMachineExit(...)`를 호출합니다. 자세한 내용은 [Lua 이벤트](/lua/api/events)에 나와 있습니다. |

송신기는 대상 오브젝트에서 가장 먼저 찾은 수신기 컴포넌트를 사용합니다.

## 상태 진입과 이탈 [#enter-and-exit]

송신기는 상태에 처음 진입하거나 이탈할 때 수신기를 한 번만 찾습니다. 이때 `receiverPath`에 인터페이스를 구현한 컴포넌트가 없으면 해당 Animator에서 이후에도 검색하거나 호출하지 않습니다. 따라서 상태가 처음 실행되기 전에 수신기가 있어야 하며 비활성 상태여도 됩니다. 수신기를 찾은 뒤에는 같은 수신기에서 상태에 진입할 때마다 `OnStateMachineEnter`를, 이탈할 때마다 `OnStateMachineExit`를 호출합니다.

## 동기화 규칙 [#sync-rules]

송신기는 각 클라이언트에서 별도로 호출을 전달하며 자체적으로 네트워크에 아무것도 전송하지 않습니다. 콜백을 전달하는지는 Animator 유형과 Local Only 설정에 따라 달라집니다. Animator 유형은 [상태 비헤이비어](/cck/state-behaviours/)에 나와 있습니다.

| Animator | Local Only 켜짐(기본값) | Local Only 꺼짐 |
| --- | --- | --- |
| 로컬 아바타의 메인 Animator | 전달 | 전달 |
| 다른 플레이어 아바타의 메인 Animator | 건너뜀 | 전달 |
| 프롭 Animator, 소환자의 클라이언트 | 전달 | 전달 |
| 프롭 Animator, 다른 플레이어의 클라이언트 | 건너뜀 | 전달 |
| 월드 Animator와 아바타의 하위 Animator | 전달 | 전달 |

다른 플레이어에게도 전달할 내용은 수신기가 네트워크로 보내야 합니다. 프롭의 Interactable 액션은 항상 로컬에서만 실행되므로 모두에게 결과가 보여야 하는 경우에는 동기화 값을 제어합니다. 월드의 CVR Interactable은 해당 문서에 나와 있는 네트워크 실행 유형을 사용할 수 있습니다.

## 아바타, 프롭, 월드에서의 동작 [#avatars-props-and-worlds]

| 콘텐츠 | 지원 여부 |
| --- | --- |
| 아바타 | Lua 스크립트를 수신기로 쓰면 동작합니다. CVR Interactable은 아바타에서 허용되지 않으므로 게임이 제거합니다. |
| 프롭 | 두 수신기 모두 지원합니다. Interactable 액션은 로컬에서 실행됩니다. |
| 월드 | 두 수신기 모두 지원합니다. Local Only는 월드 Animator에 영향을 주지 않습니다. |
