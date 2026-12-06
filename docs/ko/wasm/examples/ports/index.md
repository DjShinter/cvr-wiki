---
title: UdonSharp 포팅 예제
description: VRChat 커뮤니티의 UdonSharp 패키지 다섯 개를 CVR WASM으로 옮긴 예제로, 패키지별로 유지한 기능과 수정이 필요했던 부분을 설명합니다.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

VRChat 커뮤니티에서 만든 UdonSharp 패키지 다섯 개를 CVR WASM으로 포팅한 예제입니다. 패키지별 페이지에는 포팅한 소스와 함께 원본에서 유지한 기능과 수정이 필요했던 부분이 나와 있습니다. UdonSharp에서 옮겨 오는 경우에는 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)에서 API별 대응 관계를 먼저 확인한 뒤 각 포팅 예제에서 실제 적용 방식을 살펴봅니다.

## 짧은 코드 예제 [#snippets]

패키지 전체를 옮기는 사례와 별도로, 자주 쓰는 구현 방식을 간단히 비교할 수 있는 [UdonSharp 코드 포팅 예제](/wasm/examples/ports/snippets/)도 있습니다. 큐브 회전, 텔레포트, 플레이어 목록 조회, 비헤이비어 간 통신 등 VRChat 문서의 짧은 예제 여섯 개와 각각에 대응하는 CVR WASM 코드를 나란히 제시합니다.

## 패키지 목록 [#the-packages]

| 패키지 | 핵심 기능 | 포팅 결과 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | 아바타에 맞춰 좌석 높이를 자동으로 조절하는 의자 | 일부 포팅. Station을 제거하고 아바타 키로 본 위치 계산을 대신합니다. |
| [OpenFlight](/wasm/examples/ports/openflight/) | 날갯짓을 감지해 날개로 비행하는 기능 | 핵심 기능만 포팅. 날갯짓을 이용한 비행에는 손 추적이 필요합니다. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 벽을 붙잡고 오르는 동작 | 일부 포팅. 손 트랜스폼 대신 머리 시점을 사용합니다. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | 다른 플레이어를 집어서 옮기는 기능 | CVR에서는 메시지를 직접 주고받도록 통신 방식을 바꿨습니다. |
| [UdonChat](/wasm/examples/ports/udonchat/) | 키보드를 사용하는 월드 내 채팅 | 컨트롤러만 포팅했으며, 키보드 UI는 직접 구현하는 실습으로 남겨 두었습니다. |

## 패키지 공통 변경 사항 [#what-doesnt-translate-regardless-of-package]

Udon 기능 중에는 CVR WASM에 직접 대응하는 기능이 없는 것도 있습니다. 이런 기능에 의존하는 패키지는 코드에서 이름을 찾아 바꾸는 것만으로 포팅할 수 없어 구현 방식도 수정해야 합니다.

| Udon 기능 | CVR WASM에서의 구현 방법 |
| --- | --- |
| VRChat Station | WASM에는 Station API가 없으므로 CCK의 `CVRSeat` 컴포넌트와 해당 컴포넌트의 `onEnterSeat` 및 `onExitSeat` UnityEvent를 사용합니다. |
| 손 트랜스폼과 추적 데이터 | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`에 대응하는 API가 없으므로 `Player.GetViewPoint()`로 가져온 머리 시점을 사용하거나 `CVRInput` 축 값으로 움직임을 제어합니다. |
| 본 위치 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`에 대응하는 API가 없으므로 스칼라 값을 반환하는 `Player.GetCurrentHeight()`로 대체하거나 해당 기능을 제외합니다. |
| `UdonSynced` 필드 | WASM에서는 동기화를 직접 구현해야 하므로 `Networking.SendMessage`와 `Networking.OnReceiveMessage`로 메시지를 주고받고, 전송 데이터는 `BufferWriter`로 쓰고 `BufferReader`로 읽습니다. |
| `OnDeserialization` / `RequestSerialization` | 대응하는 API가 없으므로 상태가 바뀔 때마다 다시 브로드캐스트합니다. |
| VRChat 다운로드 헬퍼 | CVR 월드 권한에는 `HttpApiAllowed` HTTP 플래그와 함께 쓰는 `HttpAllowedDomains`가 있으며, 사용자 승인이 필요합니다. 문자열이나 이미지를 다운로드하는 전용 컴포넌트는 없습니다. |

API별 대응 관계 전체는 대응표 페이지에 나와 있습니다.

## 포팅 예제 실행 [#running-the-ports]

포팅 예제의 소스는 모두 `/assets/examples/ports/<package>/`에서 제공됩니다. 필요한 `.cs` 파일을 CVR WASM Unity 프로젝트의 `Assets/` 폴더에 넣은 뒤, 패키지 페이지에 나온 GameObject 필드에 해당 오브젝트를 연결합니다.
