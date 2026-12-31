---
title: AAChair 포팅
description: Kamishiro의 AAChair(VRChat Udon)를 CVR WASM으로 포팅한 예제입니다. Station은 CCK 좌석으로 바꾸고 아바타의 키에 맞춰 좌석 높이를 조절합니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair는 아바타의 다리 본(발, 종아리, 허벅지) 위치를 읽어 좌석 높이를 자동으로 맞추는 VRChat 의자입니다. CVR WASM에는 Station API가 없고 원격 플레이어의 본에 접근할 수 없으므로, 포팅 예제에서는 Station을 CVR Interactable의 Sit At Position 액션으로 대체하고 착석 관련 이벤트에서 스크립트를 호출합니다. 본 위치에 따른 계산 대신 로컬 플레이어의 `Player.GetCurrentHeight()`로 읽은 키에 비례해 좌석에 오프셋을 적용합니다.

## 원본의 동작 [#what-the-original-does]

1. 플레이어가 의자를 클릭하면 `Interact()`에서 `UseAttachedStation()`을 호출합니다.
2. `OnStationEntered`에서 소유권을 얻고 콜라이더를 비활성화하라는 메시지를 브로드캐스트한 뒤 `Animator`의 불리언 파라미터를 켭니다.
3. 플레이어가 앉아 있는 동안 `LateUpdate`마다 종아리 본 네 개의 `y` 최솟값과 발 본 네 개의 `z` 최솟값을 구합니다. 두 값으로 좌석 위치 오프셋을 계산해 Station의 착석 지점을 설정합니다.
4. `[UdonSynced]`로 원격 플레이어에게 오프셋을 전송해 모두가 같은 좌석 위치를 보도록 합니다.

## 포팅 방식 [#port-strategy]

| 원본 | 포팅 |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CVR Interactable의 Sit At Position 액션, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (스칼라 값만 반환) |
| 본별 위치 보정 | 선형 보정: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → 다시 동기화 | WASM에서도 같은 이벤트 이름 사용 (일반 메서드) |

## 연결 [#wiring]

1. 의자의 루트에 `AutoAdjustSeat`를 추가합니다.
2. 의자에 콜라이더와 `CVR Interactable`을 추가합니다. On Interact Down 트리거에 Sit At Position 액션을 설정하고, 액션의 Sitting Location에 자식 오브젝트 `enterPoint`를 지정합니다. On Enter Seat 이벤트는 `AutoAdjustSeat.OnSitClicked`에, On Exit Seat는 `OnStandClicked`에 연결합니다. 좌석은 Sitting Location을 따라가므로 스크립트가 `enterPoint`를 옮기면 앉은 플레이어도 함께 이동합니다. 두 이벤트는 앉거나 일어선 플레이어의 클라이언트에서만 실행되므로 해당 클라이언트가 오프셋을 계산하고 브로드캐스트합니다.
3. `Animator`와 `enterPoint` 트랜스폼(Sitting Location으로 지정한 자식 오브젝트)을 연결합니다.
4. `referenceHeight`에 앉았을 때 기준이 될 아바타의 키를 설정합니다. `verticalGain`은 키가 작은 아바타에 맞춰 좌석을 얼마나 낮출지 결정합니다.

## 동작 테스트 [#test-it]

의자는 월드용 스크립트입니다. 좌석 위치가 모든 플레이어에게 전송되므로 월드를 업로드한 뒤 두 클라이언트로 들어갑니다.

1. 첫 번째 클라이언트에서 의자에 앉습니다. 아바타의 키에 따라 좌석이 위아래로 움직이며 두 번째 클라이언트에서도 같은 위치에 보입니다.
2. 의자에서 일어납니다. 두 클라이언트 모두에서 좌석이 원래 위치로 돌아갑니다.
3. 플레이어가 앉아 있는 상태에서 다른 클라이언트로 들어갑니다. 처리 권한을 가진 플레이어에게서 현재 좌석 위치를 받습니다.

## 소스 [#source]

스크립트는 [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs)입니다. 처리 권한을 가진 플레이어가 `OnPlayerJoined`에서 현재 좌석 상태를 다시 브로드캐스트하므로 나중에 들어온 플레이어에게도 같은 상태가 표시됩니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로 각 클라이언트가 처리 권한을 맡을 플레이어를 직접 선택합니다. `Player.GetAllPlayers()`에서 네트워크 ID가 가장 작은 플레이어를 고르면 모든 클라이언트에서 같은 플레이어가 선택됩니다.
