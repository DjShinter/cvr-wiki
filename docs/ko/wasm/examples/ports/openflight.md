---
title: OpenFlight 포팅
description: Mattshark89의 OpenFlight(VRChat Udon)를 CVR WASM으로 포팅한 예제입니다. 비행 모드를 결정하는 로직은 유지하고, 손의 속도로 날갯짓에 따른 양력을 계산하는 방식은 제외했습니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight는 손 위치의 변화량을 바탕으로 날갯짓을 감지하고 손의 속력에 비례하는 충격량을 위쪽으로 가해 양력을 만듭니다. CVR WASM 스크립트는 손 트랜스폼을 읽을 수 없어 이 방식을 재현할 수 없습니다. 포팅 예제에서는 누가 언제 비행할 수 있는지 결정하는 로직(`FlightMode` 상태 머신, 아바타 허용 목록 확인, `CanFly` 및 `CannotFly` 훅)을 유지하고, 실제 비행을 대신 처리할 `SimpleHoverFlight`를 추가해 `CVRInput` 축 값으로 제어합니다.

## 기능별 포팅 결과 [#what-ports-and-what-doesnt]

| 기능 | 포팅 결과 | 참고 |
| --- | --- | --- |
| `FlightMode` 열거형 및 상태 머신 | 지원 | 원본과 동일 |
| `AvatarDetection`의 아바타 허용 목록 | 지원 | 아바타 확인에는 VRChat 아바타 ID 대신 `Player.GetWornAvatar().GetContentId()`를 사용합니다. |
| `SwitchFlight(bool)`로 자식 게임 오브젝트의 활성 상태 전환 | 지원 | 원본과 같은 방식으로 `SetActive(bool)`을 호출합니다. |
| `WingFlightPlusGlide`의 날갯짓으로 발생하는 양력 | 미지원 | 날갯짓에 따른 양력을 계산하려면 손의 속도가 필요하지만 스크립트에서 이 값을 읽을 수 없습니다. |
| VR 전용 비행 | 일부 지원 | `IsUserInVR()`에 직접 대응하는 API가 없어 `LocalPlayer.GetPlaySpaceOffset()`으로 VR 사용 여부를 추정합니다. 데스크톱 모드에서는 항상 `Vector3.zero`를 반환하고 VR에서는 0이 아닌 플레이 공간 오프셋을 반환합니다. 다만 VR에서도 사용자가 추적 영역의 정중앙에 있으면 움직이기 전까지 0이 반환됩니다. |
| 런타임의 JSON 아바타 허용 목록 다운로드 | 미지원 | 월드 권한에는 HTTP 플래그(`HttpApiAllowed`)가 있으며, 다운로드 기능은 제작자가 직접 구현합니다. |

## 포팅 방식 [#port-strategy]

원본은 실행에 필요한 스크립트 세 개(`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`)와 UI, 연동, 로그 출력용 헬퍼를 여러 개 함께 제공합니다. 포팅 예제에서도 스크립트 세 개가 동작을 나눠 맡습니다. `OpenFlight`는 원본의 구조를 유지해 상태 머신과 스크립트 간 연결을 담당합니다. `AvatarDetection`은 공개 진입점인 `ReevaluateFlight()`를 유지하며, 허용 목록은 Inspector에서 정적 배열(`string[]`)로 설정합니다. `SimpleHoverFlight`는 `WingFlightPlusGlide`를 대체합니다. `CVRInput.Movement`와 `Jump` 및 `Sprint` 버튼 입력으로 속도 벡터를 계산한 뒤, `LocalPlayer.CharacterController.SetVelocity()`에 넘기기 전에 `LocalPlayer.CharacterController.GetRotation()`으로 얻은 회전을 적용합니다.

나머지 요소(`PoolController`, `PlayerInfoStore`, UI 구성, `CyanPlayerObjectPool` 연동)는 VRChat의 플레이어 풀을 동기화하기 위한 것으로, CVR에 직접 대응하는 기능이 없어 제외했습니다.

## 연결 [#wiring]

1. 빈 루트 오브젝트에 `OpenFlight`를 추가합니다. 루트의 월드 좌표계 기준 스케일은 1이어야 합니다.
2. 자식 게임 오브젝트에 `SimpleHoverFlight`를 추가한 뒤 그 오브젝트를 `OpenFlight.wingedFlight`에 지정합니다.
3. 다른 게임 오브젝트에 `AvatarDetection`을 추가해 `OpenFlight.avatarDetection`에 연결하고, `flightWhitelist`에 허용할 아바타의 콘텐츠 ID를 넣습니다.
4. 플레이어가 아바타를 바꿀 때 `avatarDetection.ReevaluateFlight()`를 호출하도록 설정합니다. 스크립트에는 아바타 변경 이벤트가 전달되지 않으므로 버튼, 타이머 또는 `OnPlayerRespawned`를 통해 호출합니다.

## 소스 [#source]

포팅 예제는 [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs), [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs)로 구성됩니다.
