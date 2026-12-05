---
title: AAChair 포팅
description: Kamishiro의 AAChair(VRChat Udon)를 CVR WASM으로 옮긴 예제입니다. Station과 본을 이용한 좌석 보정을 CCK 좌석과 아바타 키에 따른 보정으로 바꿨습니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair는 아바타 다리의 발, 종아리, 허벅지 본 위치를 읽어 좌석 높이를 자동으로 맞추는 VRChat 의자입니다. CVR WASM에는 Station API가 없고 원격 플레이어의 본에 접근할 수 없으므로 이 예제에서는 Station을 UnityEvent를 연결한 CCK의 `CVRSeat`로 바꿉니다. 본 위치를 계산하는 대신 로컬 플레이어의 `Player.GetCurrentHeight()`를 기준으로 높이에 비례하는 오프셋을 구합니다.

## 원본의 동작

1. 플레이어가 의자를 클릭하면 `Interact()`가 `UseAttachedStation()`을 호출합니다.
2. `OnStationEntered`가 소유권을 가져오고 콜라이더를 끄라는 메시지를 브로드캐스트한 뒤 `Animator`의 불리언 파라미터를 켭니다.
3. 앉아 있는 동안 매 `LateUpdate`에서 종아리 본 네 개의 `y` 최솟값과 발 본 네 개의 `z` 최솟값을 구합니다. 이 값으로 좌석 위치 오프셋을 계산해 Station의 착석 지점을 설정합니다.
4. `[UdonSynced]`로 오프셋을 다른 클라이언트에 보내 모두 같은 좌석 위치를 보게 합니다.

## 포팅 방식

| 원본 | 포팅 |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK의 `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`(스칼라 값만 반환) |
| 본 위치별 보정 | 선형 보정 `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined`에서 다시 동기화 | WASM에서도 같은 이름의 이벤트를 일반 메서드로 처리 |

## 연결하기

1. 의자 루트에 `AutoAdjustSeat`를 추가하세요.
2. 같은 GameObject에 CCK의 `CVRSeat`를 추가하세요. **On Enter Seat** UnityEvent를 `AutoAdjustSeat.OnSitClicked`에, **On Exit Seat**를 `OnStandClicked`에 연결하세요. `CVRSeat`는 앉거나 일어나는 플레이어의 클라이언트에서만 이 이벤트를 호출합니다. 그 클라이언트가 오프셋을 계산하고 브로드캐스트합니다.
3. `Animator`와 `enterPoint` 트랜스폼을 지정하세요. 이 트랜스폼은 좌석이 앵커로 사용하는 자식 오브젝트입니다.
4. `referenceHeight`를 좌석의 기준으로 삼을 아바타 키로 설정하세요. `verticalGain`으로 키가 작은 아바타에 맞춰 좌석을 얼마나 낮출지 조절할 수 있습니다.

## 소스

스크립트는 [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs)입니다. 처리 권한을 가진 플레이어는 `OnPlayerJoined`에서 현재 좌석 상태를 다시 브로드캐스트해 나중에 들어온 플레이어에게도 같은 상태가 보이게 합니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로 각 클라이언트가 처리 권한을 가진 플레이어를 직접 고릅니다. 모두 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 고르므로 결과는 같습니다.
