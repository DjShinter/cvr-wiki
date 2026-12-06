---
title: HnFClimbing 포팅
description: HeroesNFools의 HnFClimbing(VRChat Udon)을 CVR WASM으로 포팅한 예제입니다. CVRInput의 그립 축 값과 머리 시점으로 벽을 붙잡고 오르는 동작을 구현합니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing은 VR 컨트롤러의 그립 입력을 감지하면 처음 벽을 잡은 손을 기준으로 플레이어를 움직여 벽을 오를 수 있게 합니다. CVR WASM에서는 그립 축(`CVRInput.GripLeft`, `CVRInput.GripRight`)을 읽을 수 있지만 손 트랜스폼은 제공하지 않으므로, 포팅 예제는 머리 시점(`Player.GetViewPoint()`)으로 손 위치를 대신하고 `LocalPlayer.CharacterController`를 통해 플레이어를 이동시킵니다. 다른 플레이어를 붙잡는 기능은 원격 플레이어의 본에 접근해야 하므로 포팅에서 제외했습니다.

## 기능별 포팅 결과 [#what-ports-and-what-doesnt]

| 기능 | 포팅 결과 |
| --- | --- |
| 그립 입력 감지 | 지원. `CVRInput.GripLeft`와 `GripRight`를 사용합니다. |
| 벽의 트리거 감지 | 지원. `OnPlayerTriggerEnter`와 `OnPlayerTriggerExit`를 사용합니다. |
| 벽을 붙잡은 상태에서의 이동 | 일부 지원. 손 위치 대신 머리 시점을 기준으로 `LocalPlayer.CharacterController.SetPosition`을 호출해 이동합니다. |
| 스태미나 바 및 스태미나 회복 | 지원. 수치 계산만으로 구현합니다. |
| 손에 부착하는 HUD | 일부 지원. 손 트랜스폼을 읽을 수 없어 HUD를 머리에 부착합니다. |
| 플레이어 스케일 동기화 | 일부 지원. CVR에는 아바타 스케일이 바뀔 때 발생하는 이벤트가 없습니다. |
| 본을 기준으로 다른 플레이어 붙잡기 | 미지원. 원격 플레이어의 본에 접근할 수 없습니다. |
| 점프 높이 조절 | `LocalPlayer.CharacterController.SetJumpImpulse`로 구현할 수 있으나 포팅 예제에서는 제외했습니다. |

## 포팅 방식 [#port-strategy]

플레이어가 벽의 트리거 영역에 들어오면 벽의 비헤이비어에서 `OnPlayerTriggerEnter(Player player)`가 발생합니다. 스크립트는 그중 로컬 플레이어(`LocalPlayer.PlayerObject`)의 이벤트만 처리해 트리거 영역 안에 있는지 `insideTrigger`에 기록합니다. `Update`에서는 `insideTrigger`가 참이고 그립 축 값이 임계값을 넘을 때 `LocalPlayer.CharacterController.GetPosition()`에서 얻은 플레이어 위치를 기준으로 머리 시점의 상대 위치를 구한 뒤, 상대 위치가 바뀐 만큼 플레이어를 반대 방향으로 움직입니다. 이렇게 플레이어 위치를 기준으로 측정하면 스크립트가 적용한 이동이 변화량에 섞이지 않습니다.

벽을 붙잡고 있는 동안 스크립트는 플레이어가 중력으로 떨어지지 않도록 매 프레임 속도를 0으로 설정한 뒤 `LocalPlayer.CharacterController.SetPosition(..., false)`와 `SignalDiscontinuity()`를 호출합니다. 벽을 붙잡고 있으면 스태미나가 줄어들고 벽을 놓으면 회복됩니다.

HUD(`HnFStaminaBar`)는 `LateUpdate`마다 `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`으로 위치를 계산해 머리를 따라갑니다. HUD를 부착할 손 트랜스폼에 접근할 수 없어 원본의 `renderOnLeftHand` 옵션은 제외했습니다.

## 연결 [#wiring]

1. 오를 수 있는 벽에 `IsTrigger = true`로 설정한 콜라이더와 `HnFClimbing`을 추가합니다.
2. HUD의 루트 오브젝트를 따로 만들고 `HnFStaminaBar`를 추가합니다. `currentStaminaOutput`과 `maxStaminaOutput`에는 월드 좌표계에 배치한 `Text` 컴포넌트를 각각 지정하고, 스태미나 표시용 Animator가 있으면 `staminaGraphicAnimator`에도 지정합니다. 마지막으로 HUD의 스태미나 바 컴포넌트를 `HnFClimbing.staminaBar`에 끌어다 놓습니다.
3. `GripThreshold`(권장 기본값 0.75), `MaxStamina`(한 번에 매달릴 수 있는 시간, 초 단위), `StaminaRecoveryRate`를 조절합니다.

## 소스 [#source]

포팅 예제는 [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs)와 [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs)로 구성됩니다.
