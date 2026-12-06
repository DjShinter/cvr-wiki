---
title: PlayerPicker 포팅 예제
description: Reimajo의 PickingAvatarsUp(VRChat Udon)을 CVR WASM으로 포팅한 예제입니다. 집어 드는 쪽이 대상을 직접 움직이는 대신, 붙잡힌 플레이어가 네트워크 메시지를 받아 상대를 따라갑니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

원본은 손이 상대 플레이어의 본에 얼마나 가까운지 확인해 상대를 집어 들고, 매 프레임 상대 플레이어의 원점을 텔레포트합니다. CVR WASM에서는 각 클라이언트가 로컬 플레이어만 움직일 수 있으므로 포팅 예제에서는 이동을 처리하는 쪽을 바꿉니다. 상대를 집어 든 플레이어가 붙잡혔다는 메시지를 브로드캐스트하면, 대상의 스크립트가 해당 클라이언트에서 로컬 플레이어를 상대 쪽으로 이동시킵니다. 이 방식은 보안 경계를 지키면서도 상대를 집어 드는 동작을 재현합니다.

## 기능별 포팅 결과 [#what-ports-and-what-doesnt]

| 기능 | 포팅 결과 |
| --- | --- |
| 지정한 반경 안에서 가장 가까운 플레이어 검색 | 지원 (`Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()`) |
| 붙잡힌 플레이어 이동 | 지원합니다. 메시지를 받은 클라이언트가 `LocalPlayer.CharacterController.SetPosition()`으로 로컬 플레이어를 움직입니다. |
| 허용 목록 | 지원 (쉼표로 구분한 사용자 ID 목록) |
| 손과 본 사이 거리 검사 | 원격 플레이어의 본에 접근할 수 없어 시점 위치를 대신 사용합니다. |
| 레거시 가상 바닥 지원 | CVR에서는 필요하지 않아 제외했습니다. |
| 과도한 로그 출력 및 이벤트 발생 | 포팅 대상에서 제외했습니다. |

## 포팅 방식 [#port-strategy]

붙잡기와 놓기에는 각각 별도의 네트워크 메시지를 사용합니다.

| 태그 | 페이로드 | 방향 | 수신 측 동작 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 대상의 네트워크 ID | 집어 든 플레이어 → 대상 | 대상 클라이언트는 `beingHeld = true`로 설정한 뒤 로컬 플레이어를 이동시키기 시작합니다. |
| `MSG_RELEASE` | 대상의 네트워크 ID | 집어 든 플레이어 → 대상 | 대상 클라이언트는 `beingHeld = false`로 설정하고 로컬 플레이어의 이동 처리를 중단합니다. |

대상 클라이언트의 `LateUpdate`는 매 프레임 속도를 0으로 만든 뒤 `SetPosition`과 `SignalDiscontinuity`를 호출해 로컬 플레이어를 상대의 트랜스폼 위치로 옮깁니다. 대상 클라이언트에서만 이 작업을 처리하므로 다른 클라이언트의 플레이어를 제어할 권한이 필요하지 않습니다.

## 대상 클라이언트에서 이동을 처리하는 이유 [#why-the-inversion-matters]

원본은 상대를 집어 든 쪽에서 대상을 움직이지만, CVR에서 `LocalPlayer.CharacterController`가 움직일 수 있는 플레이어는 호출한 클라이언트의 로컬 플레이어뿐입니다. 한 플레이어가 다른 플레이어를 움직이는 기능을 포팅할 때는 모두 이 예제처럼 대상 클라이언트에서 이동을 처리하도록 바꿔야 합니다. 메시지가 전달되는 방식은 [네트워킹](../../networking.md)에서 자세히 설명합니다.

## 연결 [#wiring]

1. 상대를 붙잡는 데 사용할 트리거 영역이나 손에 드는 프롭의 루트에 `PlayerPicker`를 추가합니다.
2. CCK 버튼이나 트리거 영역을 `OnGrabClicked()`와 `OnReleaseClicked()`에 연결합니다.
3. 수신 측에는 별도로 설정할 항목이 없습니다. 월드 스크립트가 모든 클라이언트에서 실행되므로 대상 클라이언트의 `PlayerPicker`가 메시지를 받아 로컬 플레이어를 움직입니다.
4. 모든 플레이어에게 허용하려면 `whitelist`를 비워 두고, 대상을 제한하려면 사용자 ID를 쉼표로 구분해 입력합니다. 허용 목록을 확인할 때 사용하는 `GetUserId()`는 사용자가 `AccessUserIdentity` 월드 권한을 승인하지 않으면 모든 자리가 0인 GUID를 반환하므로, 시작할 때 이 권한을 한 번 요청하거나([월드 권한](../../world-permissions.md) 참고) 허용 목록을 비워 둡니다.

## 소스 [#source]

전체 코드는 [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs)에 있습니다.
