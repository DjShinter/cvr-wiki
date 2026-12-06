---
title: AAChair 포팅
description: Kamishiro의 AAChair(VRChat Udon)를 CVR WASM으로 포팅한 예제입니다. Station은 CCK 좌석으로 바꾸고, 좌석 높이는 아바타 키를 기준으로 보정합니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair는 아바타의 발, 종아리, 허벅지 본 위치를 읽어 좌석 높이를 자동으로 맞추는 VRChat 의자입니다. CVR WASM에는 Station API가 없고 원격 플레이어의 본에 접근할 수도 없으므로, 포팅 예제는 Station을 CCK의 `CVRSeat`로 바꾸고 UnityEvent를 연결해 착석 동작을 처리합니다. 좌석 위치는 본 위치를 읽어 계산하는 대신 로컬 플레이어의 아바타 키를 `Player.GetCurrentHeight()`로 읽어 선형 오프셋을 구합니다.

## 원본의 동작 [#what-the-original-does]

1. 의자를 클릭하면 `Interact()`에서 `UseAttachedStation()`을 호출합니다.
2. `OnStationEntered`에서 소유권을 넘겨받아 콜라이더를 비활성화하라는 메시지를 브로드캐스트하고, `Animator`의 불리언 파라미터를 켭니다.
3. 앉아 있는 동안 `LateUpdate`마다 종아리 본 네 개에서 `y`의 최솟값을, 발 본 네 개에서 `z`의 최솟값을 구한 뒤 두 값으로 좌석 위치 오프셋을 계산해 Station의 착석 지점을 설정합니다.
4. `[UdonSynced]`로 위치 오프셋을 다른 클라이언트에 전송해 모두에게 좌석이 같은 위치에 보이도록 합니다.

## 포팅 방식 [#port-strategy]

| 원본 | 포팅 |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK의 `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`로 스칼라 값만 조회 |
| 개별 본 위치를 기준으로 보정 | 아바타 키를 기준으로 선형 보정 `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined`에서 다시 동기화 | WASM에서는 같은 이름의 일반 메서드로 이벤트 처리 |

## 연결 [#wiring]

1. 의자의 루트 오브젝트에 `AutoAdjustSeat`를 추가합니다.
2. 같은 게임 오브젝트에 CCK의 `CVRSeat`를 추가한 뒤, **On Enter Seat** UnityEvent는 `AutoAdjustSeat.OnSitClicked`에, **On Exit Seat**는 `OnStandClicked`에 연결합니다. `CVRSeat`는 플레이어가 앉거나 일어날 때 해당 플레이어의 클라이언트에서만 이벤트를 호출하므로, 오프셋 계산과 브로드캐스트도 그 클라이언트가 맡습니다.
3. `Animator` 컴포넌트와 `enterPoint` 트랜스폼을 지정합니다. 트랜스폼에는 좌석이 앵커로 사용하는 자식 오브젝트를 지정합니다.
4. `referenceHeight`에는 좌석에 앉는 아바타의 기준 키를 설정합니다. `verticalGain`은 키가 작은 아바타에 맞춰 좌석을 얼마나 낮출지 결정합니다.

## 소스 [#source]

포팅에 사용한 스크립트는 [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs)입니다. 처리 권한을 가진 플레이어가 `OnPlayerJoined`에서 현재 좌석 상태를 다시 브로드캐스트하므로 나중에 들어온 플레이어도 같은 상태를 봅니다. 현재 게임 빌드에서는 `Networking.GetInstanceOwner()`가 실제 플레이어를 반환하지 않아 각 클라이언트가 처리 권한을 맡을 플레이어를 직접 정합니다. 모든 클라이언트가 `Player.GetAllPlayers()` 목록에서 네트워크 ID가 가장 작은 플레이어를 고르므로 같은 플레이어가 선택됩니다.
