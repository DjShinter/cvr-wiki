---
title: "BodyControl"
description: "Animator 상태에 진입하거나 이탈할 때 로컬 플레이어의 머리, 골반, 팔, 다리, 이동 동작에 적용되는 IK를 켜거나 끄는 상태 비헤이비어입니다."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl은 추적 중인 신체 부위의 제어를 아바타 애니메이션에 넘길 수 있게 합니다. 상태에 진입하거나 이탈할 때 로컬 플레이어의 신체 부위별 IK 가중치를 지정하므로 이모트로 팔을 움직이거나, 착석 자세에서 다리를 고정하거나, 춤 동작 중에 이동 시스템이 발을 내딛지 않도록 할 수 있습니다. 이후 상태나 이탈 작업에서 가중치를 되돌리면 다시 추적 데이터로 해당 부위를 제어합니다.

## 필드 [#fields]

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | 비어 있음 | `OnStateEnter`에서 실행하는 작업입니다. |
| `ExitTasks` | `List<BodyControlTask>` | 비어 있음 | `OnStateExit`에서 실행하는 작업입니다. |

각 목록에 같은 신체 부위는 한 번만 넣을 수 있습니다. 에디터에서는 목록에 없는 부위만 선택할 수 있으며 `OnValidate`는 중복을 제거합니다.

## 작업 필드 [#task-fields]

각 항목의 타입은 `ABI.CCK.Components.BodyControlTask`입니다.

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | 대상 부위로, `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg`, `Locomotion` 중 하나입니다. |
| `targetWeight` | `float`(0부터 1까지) | `1` | 설정할 IK 가중치입니다. Inspector에서 드롭다운의 Enabled를 선택하면 `1`, Disabled를 선택하면 `0`을 씁니다. |
| `transitionDuration` | `float` | `0` | 현재 게임 빌드에서는 사용하지 않습니다. |
| `isBlend` | `bool` | `false` | 에디터에서 숨겨진 블렌드 모드에 예약된 필드입니다. 현재 게임 빌드에서는 `isBlend`가 켜진 작업이 아무 동작도 하지 않습니다. |

## 부위별 제어 범위 [#what-each-part-controls]

가중치는 로컬 플레이어에 저장되며 IK 시스템이 매 프레임 읽습니다. 해당 부위의 추적이 활성 상태이고 가중치가 0보다 클 때만 트래커를 따라갑니다. 가중치가 `0`이면 애니메이션이 해당 부위를 제어합니다.

| 대상 | 가중치가 `0`일 때의 효과 |
| --- | --- |
| `Head` | 머리가 IK로 헤드셋을 따라가지 않습니다. |
| `Pelvis` | 골반이 트래커를 따라가지 않습니다. |
| `LeftArm`, `RightArm` | 팔이 컨트롤러 위치로 뻗지 않습니다. |
| `LeftLeg`, `RightLeg` | 다리가 발 트래커를 따라가지 않습니다. |
| `Locomotion` | 절차적 발걸음 처리가 꺼지므로 발은 애니메이션에서 정한 위치에 유지됩니다. |

## 상태 진입과 이탈 [#enter-and-exit]

상태에 진입하거나 이탈할 때 작업은 목록 순서대로 실행되며 가중치를 즉시 설정합니다. 상태가 끝나도 가중치가 자동으로 초기화되지 않으므로 다른 작업이나 스크립트가 다시 켤 때까지 해당 부위의 IK는 꺼진 상태로 유지됩니다. 아바타 교체 등으로 게임이 기존 아바타를 정리할 때는 모든 가중치를 `1`로 초기화하므로 이전 가중치가 다음 아바타에 남지 않습니다.

Lua 스크립트는 [Player API](/lua/api/player-api)의 `SetBodyControl...Weight` 메서드로 같은 가중치에 값을 쓸 수 있으며 마지막에 쓴 값이 적용됩니다.

## 동기화 규칙 [#sync-rules]

BodyControl은 Animator가 로컬 플레이어 계층 아래에 있는 경우, 즉 착용자의 클라이언트에서 해당 아바타를 실행할 때만 동작합니다. 다른 클라이언트에서는 비헤이비어가 처음 실행될 때 이 조건을 확인한 뒤 아무 동작도 하지 않습니다. 착용자 쪽에서 바뀐 아바타 자세가 전송되므로 다른 플레이어에게도 결과는 보입니다. 비헤이비어 자체는 항상 로컬에서만 동작하므로 Local Only 옵션이 없습니다.

## 아바타, 프롭, 월드에서의 동작 [#avatars-props-and-worlds]

| 콘텐츠 | 지원 여부 |
| --- | --- |
| 아바타 | 착용자의 클라이언트에서 메인 Animator와 아바타의 다른 Animator에 모두 적용됩니다. |
| 프롭 | 프롭의 Animator는 로컬 플레이어 아래에 있지 않으므로 적용되지 않습니다. |
| 월드 | 적용되지 않습니다. 월드에서 가중치를 바꾸려면 Lua [Player API](/lua/api/player-api)를 사용합니다. |
