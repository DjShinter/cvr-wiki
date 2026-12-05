---
title: PlayerPicker 포팅
description: Reimajo의 PickingAvatarsUp(VRChat Udon)을 CVR WASM으로 옮긴 예제입니다. 붙잡힌 플레이어는 네트워크 메시지를 받아 자신을 집어 든 플레이어를 따라갑니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

원본은 손과 상대 플레이어의 본 사이 거리를 확인해 상대를 집어 든 뒤, 매 프레임 상대의 원점을 텔레포트합니다. CVR WASM에서는 각 클라이언트가 자기 로컬 플레이어만 움직일 수 있습니다. 이 포팅에서는 상대를 집어 드는 쪽에서 대상이 붙잡혔다는 메시지를 브로드캐스트합니다. 메시지를 받은 대상의 스크립트는 자기 클라이언트에서 로컬 플레이어를 자신을 집어 든 쪽으로 움직입니다. 이렇게 하면 보안 경계를 지키면서도 상대를 집어 드는 것처럼 보입니다.

## 포팅한 기능과 빠진 기능

| 기능 | 포팅 결과 |
| --- | --- |
| 반경 내에서 가장 가까운 플레이어 찾기 | 지원합니다. `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| 붙잡힌 플레이어 이동 | 메시지를 받은 대상이 `LocalPlayer.CharacterController.SetPosition()`으로 자신을 움직입니다. |
| 허용 목록 | 지원합니다. 사용자 ID를 쉼표로 구분해 입력합니다. |
| 손과 본 사이 거리 확인 | 원격 플레이어의 본은 노출되지 않으므로 시점 위치로 근사합니다. |
| 레거시 가상 바닥 지원 | CVR에서는 필요하지 않습니다. |
| 로그 및 이벤트 반복 출력 | 포팅하지 않았습니다. |

## 포팅 방식

네트워크 메시지 두 개를 사용합니다.

| 태그 | 페이로드 | 방향 | 수신 측 동작 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 대상의 네트워크 ID | 집어 든 플레이어 → 대상 | 대상이 `beingHeld = true`로 설정하고 스스로 이동하기 시작합니다. |
| `MSG_RELEASE` | 대상의 네트워크 ID | 집어 든 플레이어 → 대상 | 대상이 `beingHeld = false`로 설정하고 스스로 이동하는 것을 멈춥니다. |

대상 클라이언트의 `LateUpdate`는 매 프레임 로컬 플레이어를 자신을 집어 든 플레이어의 트랜스폼 위치로 옮깁니다. 속도를 0으로 만든 다음 `SetPosition`과 `SignalDiscontinuity`를 호출합니다. 이 작업은 대상 클라이언트에서만 실행되므로 다른 클라이언트의 플레이어를 제어할 권한이 필요 없습니다.

## 이동을 대상이 처리하는 이유

원본에서는 상대를 집어 든 쪽에서 대상을 움직입니다. CVR의 `LocalPlayer.CharacterController`는 호출한 클라이언트의 플레이어만 움직일 수 있습니다. 한 플레이어가 다른 플레이어를 움직이는 기능을 옮길 때는 이 예제처럼 대상이 자신의 이동을 처리하게 하세요. 메시지 동작 방식은 [네트워킹](../../networking.md)에서 자세히 설명합니다.

## 연결하기

1. 상대를 잡는 트리거 영역이나 손에 드는 프롭의 루트에 `PlayerPicker`를 추가하세요.
2. CCK 버튼이나 트리거 영역을 `OnGrabClicked()`와 `OnReleaseClicked()`에 연결하세요.
3. 수신 측에는 따로 설정할 것이 없습니다. 월드 스크립트는 모든 클라이언트에서 실행되므로 대상의 `PlayerPicker`가 메시지를 받고 로컬 플레이어를 움직입니다.
4. 모두에게 허용하려면 `whitelist`를 비워 두세요. 특정 플레이어에게만 허용하려면 사용자 ID를 쉼표로 구분해 입력하세요. 허용 목록에 있는지 확인할 때 호출하는 `GetUserId()`는 사용자가 `AccessUserIdentity` 월드 권한을 허용하지 않으면 모든 자리가 0인 GUID를 반환합니다. 따라서 시작할 때 권한을 한 번 요청하거나([월드 권한](../../world-permissions.md) 참고) 허용 목록을 비워 두세요.

## 소스

전체 스크립트는 [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs)에서 확인할 수 있습니다.
