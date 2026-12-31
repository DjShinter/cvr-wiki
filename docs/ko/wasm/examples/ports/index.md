---
title: UdonSharp 포팅 예제
description: VRChat 커뮤니티의 UdonSharp 패키지 다섯 개를 CVR WASM 스크립팅으로 포팅한 예제로, 각 패키지에서 유지한 기능과 변경이 필요했던 부분을 설명합니다.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

VRChat 커뮤니티의 UdonSharp 패키지 다섯 개를 CVR WASM으로 옮긴 예제입니다. 각 패키지의 소스와 포팅 과정에서 유지한 기능, 바꿔야 했던 기능을 설명합니다. UdonSharp를 사용하다가 CVR WASM으로 옮겨 오는 경우 먼저 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)에서 API별 대응 관계를 확인하고, 각 페이지에서 실제 구현 사례를 살펴봅니다.

## 짧은 코드 예제 [#snippets]

패키지 전체가 아닌 특정 구현 방식의 변환 사례를 찾는다면 [UdonSharp 코드 포팅 예제](/wasm/examples/ports/snippets/)를 참고합니다. 큐브 회전, 텔레포트, 플레이어 목록 조회, 비헤이비어 간 통신 등 VRChat 문서의 짧은 코드 예제 여섯 개와 대응하는 CVR WASM 코드를 나란히 보여 줍니다.

## 패키지 목록 [#the-packages]

| 패키지 | 핵심 기능 | 포팅 결과 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | 아바타에 맞춰 자동으로 조절되는 의자 | 일부 포팅. Station을 제거하고 본 위치 계산을 아바타 키로 대체합니다. |
| [OpenFlight](/wasm/examples/ports/openflight/) | 날갯짓을 감지하는 날개 비행 | 핵심 기능만 포팅. 날갯짓 비행에는 손 추적이 필요합니다. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 벽을 붙잡고 오르기 | 일부 포팅. 손 트랜스폼 대신 시점을 사용합니다. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | 다른 플레이어를 집어서 옮기기 | 통신 방식 변경. CVR에서는 직접 메시지를 보내 처리합니다. |
| [UdonChat](/wasm/examples/ports/udonchat/) | 키보드를 사용하는 월드 내 채팅 | 컨트롤러만 포팅. 키보드 UI는 직접 구현하는 실습으로 남겨 두었습니다. |

## 패키지 공통 변경 사항 [#what-doesnt-translate-regardless-of-package]

일부 Udon 개념에는 CVR WASM에 직접 대응하는 기능이 없습니다. 이런 기능에 의존하는 패키지를 옮기려면 이름을 찾아 바꾸는 작업만으로는 부족하며 실제 구현 방식도 수정해야 합니다.

| Udon 개념 | CVR WASM에서의 구현 방법 |
| --- | --- |
| VRChat Station | WASM에는 Station API가 없습니다. CVR Interactable에 Sit At Position 액션을 추가하고 On Enter Seat 및 On Exit Seat 이벤트를 스크립트의 `[ExternallyVisible]` 메서드에 연결합니다. |
| 손 트랜스폼과 추적 데이터 | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`에 대응하는 API가 없습니다. `Player.GetViewPoint()`로 얻는 머리 시점을 대신 사용하거나 `CVRInput`의 축 값으로 움직임을 제어합니다. |
| 본 위치 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`에 대응하는 API가 없습니다. 스칼라 값을 반환하는 `Player.GetCurrentHeight()`를 사용하거나 해당 기능을 제외합니다. |
| `UdonSynced` 필드 | WASM에서 동기화는 모두 직접 구현합니다. `Networking.SendMessage`와 `Networking.OnReceiveMessage`로 대체하고 `BufferWriter` / `BufferReader`로 데이터를 작성하고 읽습니다. |
| `OnDeserialization` / `RequestSerialization` | 대응하는 API가 없습니다. 상태 변경 시 다시 브로드캐스트합니다. |
| VRChat 다운로드 헬퍼 | 문자열이나 이미지를 다운로드하는 기능이 없습니다. 월드 권한에는 HTTPS Requests 권한(`HttpApiAllowed`와 함께 사용하는 `HttpAllowedDomains`)이 있지만 현재 CCK 모듈에서는 스크립트로 요청을 보낼 수 있는 API를 제공하지 않습니다. |

전체 API 대응 관계는 대응표 페이지에 나와 있습니다.

## 포팅 예제 실행 [#running-the-ports]

포팅 예제의 모든 소스는 `/assets/examples/ports/<package>/`에서 제공됩니다. Unity 프로젝트의 `Assets/` 폴더에 패키지 스크립트를 넣고 각 패키지 페이지에 설명된 필드를 연결합니다. 다섯 예제 모두 월드용입니다.

CCK 빌더의 Build & Test는 로컬 클라이언트에 월드를 로드하며, OpenFlight와 HnFClimbing은 이것으로 테스트할 수 있습니다. AAChair, PlayerPicker, UdonChat은 플레이어 간에 메시지를 보내므로 월드를 업로드한 뒤 같은 인스턴스에서 두 번째 클라이언트(다른 플레이어 또는 두 번째 계정)와 함께 테스트합니다. 각 페이지에 확인할 항목이 나와 있습니다.
