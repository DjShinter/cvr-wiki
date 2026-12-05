---
title: HnFClimbing 포팅
description: HeroesNFools의 HnFClimbing(VRChat Udon)을 CVR WASM으로 옮긴 예제입니다. CVRInput의 그립 축과 머리 시점을 사용해 벽을 붙잡고 오르는 동작을 구현합니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing은 VR 플레이어가 벽을 붙잡고 오를 수 있게 합니다. 컨트롤러의 그립 입력을 감지하고, 처음 벽을 잡은 손을 기준으로 플레이어를 움직입니다. CVR WASM은 그립 축(`CVRInput.GripLeft`, `CVRInput.GripRight`)을 노출하지만 손 트랜스폼은 제공하지 않습니다. 이 예제에서는 손 위치를 대신할 머리 시점(`Player.GetViewPoint()`)을 읽고 `LocalPlayer.CharacterController`로 플레이어를 이동시킵니다. 다른 플레이어를 붙잡는 기능은 원격 플레이어의 본에 접근해야 하므로 제외했습니다.

## 기능별 포팅 결과

| 기능 | 포팅 결과 |
| --- | --- |
| 그립 감지 | 지원합니다. `CVRInput.GripLeft` / `GripRight`를 사용합니다. |
| 벽 트리거 감지 | 지원합니다. `OnPlayerTriggerEnter` / `OnPlayerTriggerExit`를 사용합니다. |
| 벽을 잡은 상태에서 이동 | 일부 지원합니다. 손 위치를 머리 시점으로 대신하고 `LocalPlayer.CharacterController.SetPosition`으로 이동합니다. |
| 스태미나 바와 회복 | 지원합니다. 수치 계산만으로 구현합니다. |
| 손에 부착하는 HUD | 일부 지원합니다. 손 트랜스폼을 읽을 수 없어 머리에 부착합니다. |
| 플레이어 스케일 동기화 | 일부 지원합니다. CVR에는 아바타 스케일 변경 이벤트가 없습니다. |
| 다른 플레이어의 본 붙잡기 | 원격 플레이어의 본에 접근할 수 없어 지원하지 않습니다. |
| 점프 높이 조절 | `LocalPlayer.CharacterController.SetJumpImpulse`로 구현할 수 있지만 이 예제에는 포함하지 않았습니다. |

## 포팅 방식

플레이어가 벽의 트리거에 들어가면 벽의 비헤이비어에서 `OnPlayerTriggerEnter(Player player)`가 발생합니다. 스크립트는 로컬 플레이어(`LocalPlayer.PlayerObject`)만 골라 `insideTrigger`로 진입 여부를 기록합니다. `Update`에서 `insideTrigger`가 설정되어 있고 그립 축 값이 임계값을 넘으면 `LocalPlayer.CharacterController.GetPosition()`을 기준으로 머리 시점의 상대 위치를 구합니다. 그런 다음 이 오프셋이 달라진 만큼 플레이어를 반대 방향으로 움직입니다. 플레이어를 기준으로 재면 스크립트가 적용한 이동 자체는 변화량에 포함되지 않습니다.

벽을 붙잡고 있는 동안에는 매 프레임 속도를 0으로 만들어 중력 때문에 떨어지지 않게 한 뒤 `LocalPlayer.CharacterController.SetPosition(..., false)`와 `SignalDiscontinuity()`를 호출합니다. 스태미나는 벽을 잡고 있는 동안 줄고, 놓으면 회복됩니다.

HUD(`HnFStaminaBar`)는 매 `LateUpdate`에서 `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`을 사용해 머리를 따라갑니다. 부착할 손 트랜스폼이 없으므로 원본의 `renderOnLeftHand` 옵션은 제외했습니다.

## 연결하기

1. 오를 수 있는 벽에 `IsTrigger = true`인 콜라이더와 `HnFClimbing`을 추가하세요.
2. HUD용 루트를 따로 만들고 `HnFStaminaBar`를 추가하세요. `currentStaminaOutput`과 `maxStaminaOutput`에 월드 좌표계의 `Text` 컴포넌트를 지정하세요. 스태미나 표시용 Animator가 있으면 `staminaGraphicAnimator`에도 지정한 뒤, 이 컴포넌트를 `HnFClimbing.staminaBar`에 끌어다 놓으세요.
3. `GripThreshold`(기본값으로 0.75 권장), `MaxStamina`(연속으로 매달릴 수 있는 시간, 초 단위), `StaminaRecoveryRate`를 조절하세요.

## 소스

포팅한 스크립트는 [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs)와 [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs)입니다.
