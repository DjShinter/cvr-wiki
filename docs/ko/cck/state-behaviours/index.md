---
title: "상태 비헤이비어"
description: "CCK에서 Animator 상태에 사용할 수 있는 StateMachineBehaviour인 Animator Driver, BodyControl, StateMachineCallbackSender와 이들의 공통 동작 규칙을 설명합니다."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

상태 비헤이비어는 GameObject 대신 Animator Controller의 개별 상태나 하위 상태 머신에 연결하는 스크립트입니다. 상태에 들어가거나 나갈 때 실행되므로 매 프레임 실행할 필요 없이 전환당 한 번만 처리할 로직에 적합합니다.

Unity의 Animator 창에서 컨트롤러를 연 뒤 상태를 선택하고 Inspector에서 Add Behaviour를 눌러 추가합니다. 하위 상태 머신에 연결한 비헤이비어는 그 안에 있는 모든 상태에 적용됩니다.

## CCK에서 제공하는 상태 비헤이비어 [#behaviours-in-the-cck]

CCK에서는 세 가지 상태 비헤이비어를 제공합니다.

| 비헤이비어 | 동작 | 아바타 | 프롭 | 월드 |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | 상태에 진입하거나 이탈할 때 Animator 파라미터에 값을 지정하거나 복사, 무작위 선택, 계산을 수행합니다. | 지원 | 지원 | 지원 |
| [BodyControl](/cck/state-behaviours/body-control) | 로컬 플레이어의 머리, 골반, 팔, 다리, 이동 동작의 IK를 켜거나 끕니다. | 착용자만 | 미지원 | 미지원 |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | 상태 진입과 이탈을 CVR Interactable 또는 Lua 스크립트에 알립니다. | Lua 수신기 | 지원 | 지원 |

Animator Driver 상태 비헤이비어와 [CVR Animator Driver](/cck/components/cvr-animator-driver) 컴포넌트는 서로 다른 기능입니다. 컴포넌트는 GameObject에 연결하여 애니메이션으로 제어하는 부동 소수점 슬롯 16개의 값을 매 프레임 다른 Animator에 복사합니다. 상태 비헤이비어는 Animator 상태에 연결하여 진입과 이탈 시 각각 파라미터 작업 목록을 한 번 실행합니다.

## 상태 진입과 이탈 [#enter-and-exit]

Unity가 상태에 들어가는 전환을 시작하면 진입 작업이 실행되고, 상태에서 나가는 전환을 마치면 이탈 작업이 실행됩니다. 따라서 전환 도중에는 새 상태의 진입 작업은 이미 실행됐지만 이전 상태의 이탈 작업은 아직 실행되지 않은 상태입니다. 두 상태에서 동일한 파라미터를 변경한다면 이 순서를 고려해야 합니다.

## Animator 유형 판별 [#which-animator-is-running]

Animator Driver와 StateMachineCallbackSender는 처음 실행될 때 연결된 Animator의 유형을 다음 순서대로 판별합니다.

| 유형 | 판별 기준 |
| --- | --- |
| 로컬 아바타 | 로컬 플레이어 아바타의 메인 Animator입니다. |
| 원격 아바타 | 로컬 클라이언트에 있는 다른 플레이어 아바타의 메인 Animator입니다. |
| 프롭 | `CVRSpawnable` 계층 아래에 있는 모든 Animator입니다. |
| 기타 | 나머지 Animator입니다. 월드의 Animator와 모든 아바타의 하위 Animator가 포함됩니다. |

Local Only 설정은 원격 아바타와 프롭 유형에서만 의미가 있습니다. 원격 아바타에서는 착용자 외의 클라이언트에서 비헤이비어 실행을 건너뜁니다. 프롭에서는 소환한 플레이어 외의 클라이언트에서 실행을 건너뜁니다. 월드의 Animator나 아바타의 하위 Animator를 비롯한 나머지 유형은 Local Only 설정에 관계없이 해당 Animator가 있는 모든 클라이언트에서 실행됩니다.

BodyControl은 Animator가 로컬 플레이어 계층 아래에 있을 때만 작동합니다.

## 관련 문서 [#related]

아바타 파라미터를 변경하는 다른 방법은 [파라미터 설정 경로](/avatars/parameter-setters)에, 게임에서 읽기 전용으로 관리하는 핵심 파라미터는 [Animator 파라미터](/avatars/animator-parameters)에 나와 있습니다.
