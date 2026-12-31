---
title: OpenFlight 포팅
description: Mattshark89의 OpenFlight(VRChat Udon)를 CVR WASM으로 포팅한 예제입니다. 비행 모드를 결정하는 로직은 유지하고 손의 속도로 날갯짓을 계산하는 방식은 제외했습니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

OpenFlight는 손 위치의 변화량으로 양력을 만듭니다. 스크립트가 날갯짓을 감지하면 손의 속력에 비례하는 충격량을 위쪽으로 가합니다. CVR WASM은 스크립트에 손 트랜스폼을 제공하지 않으므로 이 날갯짓 방식을 재현할 수 없습니다. 포팅 예제는 누가 언제 비행할 수 있는지 결정하는 부분(`FlightMode` 상태 머신, 아바타 허용 목록 확인, `CanFly` / `CannotFly` 훅)을 유지하고 `CVRInput`의 축 값으로 제어하는 대체 비행 스크립트 `SimpleHoverFlight`를 추가합니다.

## 기능별 포팅 결과 [#what-ports-and-what-doesnt]

| 기능 | 포팅 결과 | 참고 |
| --- | --- | --- |
| `FlightMode` 열거형과 상태 머신 | 지원 | 원본과 동일 |
| `AvatarDetection` 허용 목록 | 지원 | VRChat 아바타 ID 대신 `Player.GetWornAvatar().GetContentId()`를 사용합니다. |
| `SwitchFlight(bool)`로 하위 게임 오브젝트 활성 상태 전환 | 지원 | 원본과 같은 방식으로 `SetActive(bool)`을 호출합니다. |
| `WingFlightPlusGlide`의 날갯짓에 따른 양력 | 미지원 | 손의 속도가 필요하지만 이 값은 제공되지 않습니다. |
| VR 전용 비행 | 일부 지원 | `IsUserInVR()`에 직접 대응하는 API는 없지만 데스크톱에서는 `LocalPlayer.GetPlaySpaceOffset()`이 항상 `Vector3.zero`를 반환하고 VR에서는 0이 아닌 플레이 공간 오프셋을 반환하므로, 이 값으로 VR 사용 여부를 추정합니다. 다만 VR 사용자가 추적 영역의 정중앙에 있으면 움직이기 전까지 0으로 읽힙니다. |
| 런타임에 JSON 아바타 허용 목록 다운로드 | 미지원 | 월드 권한에는 HTTPS Requests 권한이 있지만 현재 CCK 모듈에는 스크립트로 요청을 보낼 API가 없습니다. |

## 포팅 방식 [#port-strategy]

원본에는 런타임에 필요한 스크립트 세 개(`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`)와 여러 UI, 연동, 로그 출력용 헬퍼가 포함되어 있습니다. 포팅 예제도 스크립트 세 개로 구성됩니다. `OpenFlight`는 기존 구조 그대로 상태 머신과 스크립트 간 연결을 담당합니다. `AvatarDetection`에는 공개 진입점인 `ReevaluateFlight()`가 유지되며 Inspector에서 정적 `string[]`으로 허용 목록을 설정합니다. `SimpleHoverFlight`는 `WingFlightPlusGlide`를 대신합니다. `CVRInput.Movement`와 `Jump` / `Sprint` 버튼을 읽어 이동 속도를 구하고 `LocalPlayer.CharacterController.SetVelocity()`로 설정합니다. 이때 `LocalPlayer.CharacterController.GetRotation()`으로 얻은 회전을 속도에 적용합니다.

나머지 요소(`PoolController`, `PlayerInfoStore`, UI 구성, `CyanPlayerObjectPool` 연동)는 제외했습니다. 이 스크립트들은 VRChat에서 플레이어 풀을 동기화하는 용도이며 CVR에는 직접 대응하는 기능이 없습니다.

## 연결 [#wiring]

1. 빈 루트 오브젝트에 `OpenFlight`를 추가합니다(월드 좌표계 기준 스케일은 1이어야 합니다).
2. 자식 게임 오브젝트에 `SimpleHoverFlight`를 추가한 뒤 해당 자식 오브젝트를 `OpenFlight.wingedFlight`에 지정합니다.
3. 다른 게임 오브젝트에 `AvatarDetection`을 추가해 `OpenFlight.avatarDetection`에 연결하고 `flightWhitelist`에 아바타의 콘텐츠 ID를 채웁니다. `AvatarDetection`의 Open Flight 필드가 비어 있으면 `ReevaluateFlight`가 아무 동작도 하지 않으므로 `OpenFlight` 오브젝트를 해당 필드에 끌어다 놓습니다.
4. 플레이어가 아바타를 바꿀 때 `avatarDetection.ReevaluateFlight()`를 호출하도록 설정합니다. 스크립트에는 아바타 변경 이벤트가 전달되지 않으므로 버튼, 타이머 또는 `OnPlayerRespawned`에서 호출합니다.

## 동작 테스트 [#test-it]

OpenFlight는 월드용 스크립트이며 VR에서만 비행을 허용합니다. 시작할 때 플레이 공간 오프셋이 0이면 데스크톱으로 판단해 Off로 전환하며 이후 `ReevaluateFlight`를 호출해도 아무것도 바뀌지 않습니다. 데스크톱에서 Build & Test를 하려면 먼저 `OpenFlight`의 Ignore VR Check를 켭니다. 그다음 콘텐츠 ID가 `flightWhitelist`에 있는 아바타를 착용하고 `ReevaluateFlight`를 호출합니다(예를 들어 버튼에서 호출). 비행이 활성화되면 점프와 달리기 버튼으로 상승 및 하강하고 이동 키로 방향을 조절할 수 있습니다. 허용 목록에 없는 아바타로 바꾼 뒤 `ReevaluateFlight`를 다시 호출하면 비행이 비활성화됩니다.

## 소스 [#source]

포팅 예제의 스크립트는 [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs), [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs)입니다.
