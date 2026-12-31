---
title: PlayerPicker 포팅 예제
description: "Reimajo의 PickingAvatarsUp(VRChat Udon) WASM 포팅: 잡힌 플레이어가 네트워크 메시지로 잡은 상대를 따라갑니다."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

원본은 손과 다른 플레이어의 본 사이 거리를 확인해 상대를 집어 들고, 매 프레임 대상 플레이어의 원점을 텔레포트합니다. CVR WASM에서는 클라이언트마다 로컬 플레이어만 움직일 수 있어 이동을 처리하는 쪽을 바꿨습니다. 상대를 집어 든 플레이어가 붙잡혔다는 메시지를 브로드캐스트하면, 대상의 클라이언트에서 실행되는 스크립트가 로컬 플레이어를 상대 쪽으로 이동시킵니다. 보안 경계를 지키면서도 상대를 집어 드는 동작을 구현할 수 있습니다.

## 기능별 포팅 결과 [#what-ports-and-what-doesnt]

| 기능 | 포팅 가능 여부 |
| --- | --- |
| 반경 내 가장 가까운 플레이어 검색 | 가능, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| 붙잡힌 플레이어 이동 | 가능, 메시지를 받은 대상이 `LocalPlayer.CharacterController.SetPosition()`으로 직접 이동합니다. |
| 허용 목록 | 가능, 쉼표로 구분한 사용자 ID 목록 |
| 손과 본 사이 거리 검사 | 불가능, 원격 플레이어의 본에 접근할 수 없어 시점 위치로 근사합니다. |
| 레거시 가상 바닥 지원 | 불필요, CVR에서는 필요하지 않습니다. |
| 과도한 로그 출력 및 이벤트 발생 | 포팅 대상에서 제외 |

## 포팅 방식 [#port-strategy]

두 종류의 네트워크 메시지를 사용합니다.

| 태그 | 페이로드 | 방향 | 수신 측 동작 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 대상의 네트워크 ID | 집어 든 플레이어 → 대상 | 대상이 `beingHeld = true`로 설정하고 자체 이동을 시작합니다. |
| `MSG_RELEASE` | 대상의 네트워크 ID | 집어 든 플레이어 → 대상 | 대상이 `beingHeld = false`로 설정하고 자체 이동을 중단합니다. |

대상 클라이언트의 `LateUpdate`는 매 프레임 로컬 플레이어를 `PlayerPicker` 오브젝트의 위치로 옮깁니다(속도를 0으로 만든 뒤 `SetPosition`과 `SignalDiscontinuity` 호출). 해당 클라이언트에서만 처리하므로 다른 클라이언트의 플레이어에 대한 제어 권한이 필요하지 않습니다.

## 대상 클라이언트에서 이동을 처리하는 이유 [#why-the-inversion-matters]

원본은 상대를 집어 든 쪽에서 대상을 움직이지만, CVR의 `LocalPlayer.CharacterController`는 호출이 실행되는 클라이언트의 플레이어만 움직입니다. 한 플레이어가 다른 플레이어를 이동시키는 기능은 모두 이와 같은 방식으로 이동을 처리하는 쪽을 바꿔야 합니다. 메시지 전달 방식은 [네트워킹](../../networking.md)에서 자세히 다룹니다.

## 연결 [#wiring]

1. 상대를 집어 드는 플레이어가 들고 다닐 월드 오브젝트에 `PlayerPicker`를 추가합니다. 예를 들어 `CVR Pickup Object`에 `CVR Object Sync`를 추가해 사용합니다. 붙잡힌 플레이어는 매 프레임 자신의 클라이언트에서 이 오브젝트의 위치로 이동하므로 오브젝트가 모든 클라이언트에서 움직여야 합니다. Object Sync는 플레이어가 오브젝트를 들고 있는 동안 이를 동기화합니다.
2. 같은 오브젝트에 `CVR Interactable`을 추가하거나 UI `Button`을 사용합니다. 예를 들어 On Pickup Use Down과 On Pickup Use Up 트리거를 설정하고 한 액션의 Method Call을 `PlayerPicker.OnGrabClicked`에, 다른 액션을 `OnReleaseClicked`에 연결합니다. 상대를 집어 든 플레이어의 클라이언트에서만 실행되도록 Broadcast Type은 Local Not Networked로 둡니다.
3. 수신 측에는 추가 설정이 필요 없습니다. 월드 스크립트는 모든 클라이언트에서 실행되므로 대상 클라이언트의 `PlayerPicker`가 메시지를 받아 로컬 플레이어를 움직입니다.
4. 모두에게 허용하려면 `whitelist`를 비워 두고, 허용할 플레이어를 제한하려면 사용자 ID를 쉼표로 구분해 입력합니다. 허용 목록 검사에 사용하는 `GetUserId()`는 사용자가 `AccessUserIdentity` 월드 권한을 승인하지 않으면 모든 자리가 0인 GUID를 반환합니다. 시작할 때 이 권한을 한 번 요청하거나([월드 권한](../../world-permissions.md) 참고) 허용 목록을 비워 둡니다.

## 동작 테스트 [#test-it]

월드 스크립트이며 플레이어 두 명이 필요하므로 월드를 업로드하고 두 클라이언트에서 입장합니다. `PlayerPicker` 오브젝트를 상대 플레이어의 머리에서 `Grab Radius`(기본값 1 m) 이내로 가까이 가져가 집기 버튼을 누릅니다. 거리는 집는 플레이어가 아니라 오브젝트를 기준으로 측정합니다. 상대 클라이언트에서는 해당 플레이어가 매 프레임 오브젝트의 위치로 이동하므로 들고 움직이면 따라옵니다. 놓기 버튼을 누르면 이동이 멈춥니다. `whitelist`를 채웠다면 목록에 없는 플레이어는 다른 플레이어를 집어 들 수 없는지도 확인합니다.

## 소스 [#source]

전체 스크립트는 [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs)에 있습니다.
