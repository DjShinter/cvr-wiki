---
title: "상태 비헤이비어"
description: "Animator 상태에 사용할 수 있는 CCK의 StateMachineBehaviour인 Animator Driver, BodyControl, StateMachineCallbackSender와 공통 동작 규칙을 설명합니다."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

상태 비헤이비어는 GameObject 대신 Animator Controller의 상태나 하위 상태 머신에 붙이는 스크립트입니다. Animator가 상태에 진입하거나 이탈할 때 동작하므로 프레임마다 처리할 필요 없이 전환당 한 번만 실행할 로직에 사용합니다.

상태 비헤이비어를 추가하려면 Unity의 Animator 창에서 컨트롤러를 열고 상태를 선택한 뒤 Inspector에서 Add Behaviour를 누릅니다. 하위 상태 머신에 추가하면 그 안의 모든 상태에 적용됩니다.

## CCK에서 제공하는 상태 비헤이비어 [#behaviours-in-the-cck]

CCK는 상태 비헤이비어 세 가지를 제공합니다. 모두 `ABI.CCK.Components` 네임스페이스에 있으며 `Assembly-CSharp.dll`로 컴파일됩니다.

| 비헤이비어 | 동작 | 아바타 | 프롭 | 월드 |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | 상태 진입과 이탈 시 Animator 파라미터를 설정, 복사, 무작위 선택 또는 계산합니다. | 지원 | 지원 | 지원 |
| [BodyControl](/cck/state-behaviours/body-control) | 로컬 플레이어의 머리, 골반, 팔, 다리, 이동 동작에 적용되는 IK를 켜거나 끕니다. | 착용자만 | 미지원 | 미지원 |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | 진입 및 이탈 이벤트를 CVR Interactable이나 Lua 스크립트에 전달합니다. | Lua 수신기 | 지원 | 지원 |

Animator Driver 상태 비헤이비어는 Animator 상태에 붙으며 진입할 때와 이탈할 때 파라미터 작업 목록을 한 번씩 실행합니다. 별개인 [CVR Animator Driver](/cck/components/cvr-animator-driver) 컴포넌트는 GameObject에 붙으며 애니메이션으로 제어되는 부동 소수점 슬롯 16개를 매 프레임 다른 Animator에 복사합니다.

## 상태 진입과 이탈 [#enter-and-exit]

게임은 Unity의 일반 콜백인 `OnStateEnter`와 `OnStateExit`를 사용합니다. Unity는 상태로 들어가는 전환이 시작될 때 진입 콜백을, 상태에서 나가는 전환이 끝날 때 이탈 콜백을 호출합니다. 따라서 전환 중에는 새 상태의 진입 콜백이 먼저 호출되고 이전 상태의 이탈 콜백은 아직 호출되지 않습니다. 두 상태가 같은 파라미터에 값을 쓸 때는 이 순서를 고려합니다.

## Animator 유형 판별 [#which-animator-is-running]

Animator Driver와 StateMachineCallbackSender는 처음 실행될 때 각각 자신이 붙은 Animator의 유형을 확인합니다. 두 비헤이비어의 확인 순서는 같습니다.

| 유형 | 판별 기준 |
| --- | --- |
| 로컬 아바타 | 로컬 플레이어의 메인 아바타 Animator입니다. |
| 원격 아바타 | 로컬 클라이언트에 로드된 다른 플레이어 아바타의 메인 Animator입니다. |
| 프롭 | `CVRSpawnable` 계층 아래에 있는 Animator입니다. |
| 기타 | 월드의 Animator나 아바타의 하위 Animator를 비롯한 나머지 Animator입니다. |

Local Only는 원격 아바타와 프롭에만 적용됩니다. 원격 아바타에서는 착용자의 클라이언트에서만 비헤이비어가 실행되며, 프롭에서는 소환한 플레이어의 클라이언트에서만 실행됩니다. 월드와 아바타의 하위 Animator를 포함한 그 외의 Animator는 Local Only 설정과 관계없이 해당 Animator가 있는 모든 클라이언트에서 비헤이비어를 실행합니다.

BodyControl은 Animator가 로컬 플레이어 아래에 있을 때만 동작합니다.

## 관련 문서 [#related]

아바타 파라미터에 값을 쓰는 다른 경로는 [파라미터 설정 경로](/avatars/parameter-setters)에, 게임에서 읽기 전용으로 관리하는 핵심 파라미터는 [Animator 파라미터](/avatars/animator-parameters)에 나와 있습니다.
