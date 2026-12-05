---
title: OpenFlight 포팅
description: Mattshark89의 OpenFlight(VRChat Udon)를 CVR WASM으로 옮긴 예제입니다. 비행 모드 로직은 유지하고 손의 속도로 날갯짓을 처리하는 방식은 제외했습니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight는 손 위치의 변화량으로 양력을 만듭니다. 스크립트가 날갯짓을 감지하면 손의 속력에 비례해 위쪽으로 충격량을 가합니다. CVR WASM 스크립트에서는 손 트랜스폼을 읽을 수 없어 이 방식으로 날갯짓을 구현할 수 없습니다. 포팅 예제는 누가 언제 날 수 있는지 정하는 로직(`FlightMode` 상태 머신, 아바타 허용 목록 확인, `CanFly` / `CannotFly` 훅)을 유지하고, 비행 동작은 `SimpleHoverFlight`를 추가해 `CVRInput` 축으로 제어합니다.

## 기능별 포팅 결과

| 기능 | 포팅 결과 | 참고 |
| --- | --- | --- |
| `FlightMode` 열거형과 상태 머신 | 지원 | 원본과 같습니다. |
| `AvatarDetection` 허용 목록 | 지원 | VRChat 아바타 ID 대신 `Player.GetWornAvatar().GetContentId()`를 사용합니다. |
| `SwitchFlight(bool)`로 하위 GameObject 전환 | 지원 | 원본과 같이 `SetActive(bool)`을 사용합니다. |
| `WingFlightPlusGlide`의 날갯짓 양력 | 미지원 | 손의 속도가 필요하지만 해당 값은 노출되지 않습니다. |
| VR 전용 비행 | 일부 지원 | `IsUserInVR()`에 바로 대응하는 API는 없지만, 데스크톱에서는 `LocalPlayer.GetPlaySpaceOffset()`이 항상 `Vector3.zero`를 반환합니다. VR에서는 보통 0이 아닌 플레이 공간 오프셋을 반환하므로 이 값으로 VR 여부를 추정하세요. VR 사용자도 추적 영역 정중앙에 있으면 움직이기 전까지 0으로 읽힙니다. |
| 런타임에 JSON 아바타 허용 목록 다운로드 | 미지원 | 월드 권한에는 HTTP 플래그(`HttpApiAllowed`)가 있습니다. 다운로드 기능은 제작자가 직접 구현해야 합니다. |

## 포팅 방식

원본에는 실행에 필요한 스크립트 세 개(`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) 외에도 UI, 연동, 로그 출력용 헬퍼가 여러 개 들어 있습니다. 포팅 예제의 스크립트도 세 개입니다. `OpenFlight`는 원본과 같은 구조로 상태 머신과 스크립트 간 연결을 맡습니다. `AvatarDetection`은 공개 진입점인 `ReevaluateFlight()`를 유지하고 Inspector에서 정적 `string[]`으로 허용 목록을 설정합니다. `SimpleHoverFlight`는 `WingFlightPlusGlide`의 자리를 맡습니다. `CVRInput.Movement`와 `Jump` / `Sprint` 버튼을 읽어 속도를 계산하고, `LocalPlayer.CharacterController.SetVelocity()`에 전달할 속도 벡터를 `LocalPlayer.CharacterController.GetRotation()`으로 얻은 회전에 맞춰 돌립니다.

그 밖의 요소(`PoolController`, `PlayerInfoStore`, UI 구성, `CyanPlayerObjectPool` 연동)는 제외했습니다. 이 스크립트들은 VRChat의 플레이어 풀을 동기화하는 용도이며 CVR에는 바로 대응하는 기능이 없습니다.

## 연결하기

1. 빈 루트 오브젝트에 `OpenFlight`를 추가하세요. 월드 좌표계 기준 스케일은 1이어야 합니다.
2. 자식 GameObject에 `SimpleHoverFlight`를 추가하고 그 자식 오브젝트를 `OpenFlight.wingedFlight`에 지정하세요.
3. 다른 GameObject에 `AvatarDetection`을 추가하고 `OpenFlight.avatarDetection`에 연결한 뒤, `flightWhitelist`에 아바타 콘텐츠 ID를 채우세요.
4. 플레이어가 아바타를 바꾸면 `avatarDetection.ReevaluateFlight()`를 호출하세요. 스크립트에 아바타 변경 이벤트가 전달되지 않으므로 버튼이나 타이머 또는 `OnPlayerRespawned`에서 호출하세요.

## 소스

포팅한 스크립트는 [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs), [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs)입니다.
