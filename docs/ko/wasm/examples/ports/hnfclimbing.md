---
title: HnFClimbing 포팅
description: HeroesNFools의 HnFClimbing(VRChat Udon)을 CVR WASM으로 포팅한 예제입니다. CVRInput의 그립 축과 머리 시점을 이용해 손으로 벽을 붙잡고 오르는 동작을 구현합니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing은 VR 컨트롤러의 그립 입력을 감지하고 벽을 처음 잡은 손을 기준으로 플레이어를 이동시켜 벽을 오를 수 있게 합니다. CVR WASM에서는 그립 축(`CVRInput.GripLeft`, `CVRInput.GripRight`)을 읽을 수 있지만 손 트랜스폼은 제공하지 않습니다. 따라서 포팅 예제는 손 대신 머리 시점(`Player.GetViewPoint()`)을 사용하고 `LocalPlayer.CharacterController`로 플레이어를 이동시킵니다. 다른 플레이어를 붙잡는 기능은 원격 플레이어의 본에 접근해야 하므로 제외했습니다.

## 기능별 포팅 결과 [#what-ports-and-what-doesnt]

| 기능 | 포팅 결과 |
| --- | --- |
| 그립 입력 감지 | 지원: `CVRInput.GripLeft` / `GripRight` |
| 벽의 트리거 감지 | 지원: `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| 벽을 붙잡은 상태에서의 플레이어 이동 | 일부 지원. 손 대신 머리 시점을 사용하고 `LocalPlayer.CharacterController.SetPosition`으로 이동합니다. |
| 스태미나 바와 회복 | 지원. 수치 계산만으로 구현합니다. |
| 손에 부착한 HUD | 일부 지원. 손 트랜스폼을 읽을 수 없어 머리에 부착합니다. |
| 플레이어 스케일 동기화 | 일부 지원. CVR에는 아바타 스케일 변경 이벤트가 없습니다. |
| 본을 기준으로 다른 플레이어 붙잡기 | 미지원. 원격 플레이어의 본에 접근할 수 없습니다. |
| 점프 높이 조절 | `LocalPlayer.CharacterController.SetJumpImpulse`로 구현할 수 있으나 포팅 예제에는 포함하지 않았습니다. |

## 포팅 방식 [#port-strategy]

플레이어가 벽의 트리거 영역에 들어오면 벽의 비헤이비어에서 `OnPlayerTriggerEnter(Player player)`가 호출됩니다. 스크립트는 로컬 플레이어(`LocalPlayer.PlayerObject`)의 이벤트만 처리해 트리거 영역에 있는지 `insideTrigger`에 기록합니다. `Update`에서는 `insideTrigger`가 설정되어 있고 그립 축 값이 임계값을 넘는 동안 `LocalPlayer.CharacterController.GetPosition()`으로 얻은 플레이어 위치에 대한 머리 시점의 상대 위치를 측정합니다. 이어서 상대 위치가 바뀐 만큼 플레이어를 반대 방향으로 이동시킵니다. 플레이어를 기준으로 측정하므로 스크립트 자체가 적용한 이동은 변화량에 포함되지 않습니다.

벽을 잡고 있는 매 프레임에서 중력으로 플레이어가 떨어지지 않도록 속도를 0으로 설정한 다음 `LocalPlayer.CharacterController.SetPosition(..., false)`와 `SignalDiscontinuity()`를 호출합니다. 스태미나는 벽을 붙잡고 있으면 줄어들고 그 외에는 회복됩니다.

HUD(`HnFStaminaBar`)는 `LateUpdate`마다 `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`으로 계산한 위치에서 머리를 따라갑니다. 부착할 손 트랜스폼이 제공되지 않으므로 원본의 `renderOnLeftHand` 옵션은 제외했습니다.

## 연결 [#wiring]

1. 오를 수 있는 벽에 `IsTrigger = true`인 콜라이더를 배치하고 `HnFClimbing`을 추가합니다.
2. 별도의 HUD 루트를 만들고 `HnFStaminaBar`를 추가합니다. `currentStaminaOutput`과 `maxStaminaOutput`(월드 좌표계의 `Text` 컴포넌트)을 지정하고, 스태미나 표시용 Animator가 있으면 `staminaGraphicAnimator`에도 지정합니다. 스태미나 바를 `HnFClimbing.staminaBar`에 끌어다 놓습니다.
3. `GripThreshold`(권장 기본값 0.75), `MaxStamina`(한 번에 붙잡고 있을 수 있는 시간, 초 단위), `StaminaRecoveryRate`를 조절합니다.

## 동작 테스트 [#test-it]

등반 스크립트는 월드용입니다. CCK 빌더에서 Build & Test를 사용해 VR로 테스트합니다. 벽의 트리거 영역에 들어가 임계값 이상으로 그립을 누른 상태에서 머리를 아래로 움직이면 벽을 타고 올라갑니다. 벽을 붙잡고 있으면 스태미나 바가 줄어들고 놓으면 다시 차오릅니다. 스태미나가 다 떨어지면 벽에서 떨어집니다.

## 소스 [#source]

포팅 예제의 소스는 [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs)와 [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs)입니다.
