---
title: UdonSharp 포팅 예제
description: VRChat 커뮤니티의 UdonSharp 패키지 다섯 개를 CVR WASM으로 옮겼습니다. 각 패키지에서 유지한 기능과 바꿔야 했던 부분을 설명합니다.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

VRChat 커뮤니티의 UdonSharp 패키지 다섯 개를 CVR WASM으로 옮긴 예제입니다. 각 페이지에서 소스와 함께 원본에서 유지한 기능과 바꿔야 했던 부분을 확인할 수 있습니다. UdonSharp에 익숙하다면 먼저 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)에서 API별 대응 관계를 살펴보고, 이 예제에서 실제로 어떻게 적용하는지 확인하세요.

## 짧은 코드 예제

패키지 전체를 옮기기 전에 자주 쓰는 패턴부터 확인하려면 [UdonSharp 코드 포팅 예제](/wasm/examples/ports/snippets/)를 보세요. 큐브 회전, 텔레포트, 플레이어 목록 가져오기, 비헤이비어 간 통신 등 VRChat 문서의 짧은 예제 여섯 개를 CVR WASM 버전과 나란히 볼 수 있습니다.

## 패키지 목록

| 패키지 | 핵심 기능 | 포팅 결과 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | 아바타에 맞춰 높이를 자동으로 조절하는 의자 | 일부 포팅했습니다. Station을 빼고 본 위치 대신 아바타 키를 사용합니다. |
| [OpenFlight](/wasm/examples/ports/openflight/) | 날갯짓을 감지하는 날개 비행 | 핵심 기능만 포팅했습니다. 날갯짓으로 날려면 손 추적이 필요합니다. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 벽을 잡고 오르기 | 일부 포팅했습니다. 손 트랜스폼을 머리 시점으로 대신합니다. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | 다른 플레이어를 집어 옮기기 | 메시지를 직접 보내도록 통신 방식을 바꿨습니다. |
| [UdonChat](/wasm/examples/ports/udonchat/) | 키보드를 사용하는 월드 내 채팅 | 컨트롤러만 포팅했습니다. 키보드 UI는 직접 구현해 보세요. |

## 패키지에 관계없이 바꿔야 하는 기능

Udon의 일부 개념에는 CVR WASM에서 바로 대응하는 기능이 없습니다. 이런 기능에 의존하는 패키지는 코드에서 이름만 바꿔서는 옮길 수 없으므로 구현 방식을 바꿔야 합니다.

| Udon 기능 | CVR WASM에서의 구현 방법 |
| --- | --- |
| VRChat Station | WASM에는 Station API가 없습니다. CCK의 `CVRSeat` 컴포넌트와 `onEnterSeat` / `onExitSeat` UnityEvent를 사용하세요. |
| 손 트랜스폼과 추적 데이터 | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`에 대응하는 API가 없습니다. `Player.GetViewPoint()`에서 머리 시점을 가져오거나 `CVRInput` 축으로 움직임을 제어하세요. |
| 본 위치 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`에 대응하는 API가 없습니다. 스칼라 값을 돌려주는 `Player.GetCurrentHeight()`를 사용하거나 해당 기능을 제외하세요. |
| `UdonSynced` 필드 | WASM에서는 동기화할 때 메시지를 직접 주고받아야 합니다. `Networking.SendMessage`와 `Networking.OnReceiveMessage`를 쓰고, `BufferWriter` / `BufferReader`로 데이터를 쓰고 읽으세요. |
| `OnDeserialization` / `RequestSerialization` | 대응하는 API가 없습니다. 상태가 바뀔 때 다시 브로드캐스트하세요. |
| VRChat 다운로드 헬퍼 | CVR 월드 권한에는 사용자 승인이 필요한 HTTP 플래그(`HttpApiAllowed`와 `HttpAllowedDomains`)가 있습니다. 문자열이나 이미지를 다운로드하는 전용 컴포넌트는 없습니다. |

전체 항목은 대응표 페이지에서 확인할 수 있습니다.

## 포팅 예제 실행하기

각 포팅 예제의 소스는 `/assets/examples/ports/<package>/`에 있습니다. 필요한 `.cs` 파일을 CVR WASM Unity 프로젝트의 `Assets/` 폴더에 넣고, 패키지 페이지의 안내에 따라 GameObject 필드를 연결하세요.
