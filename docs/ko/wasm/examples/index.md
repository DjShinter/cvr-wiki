---
title: 예제
description: 로그 출력부터 네트워크 상태 공유까지 단계별로 익히는 WASM 예제 여섯 개와 아바타, 프롭, 월드용 예제 및 UdonSharp 포팅 예제 모음입니다.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

간단한 로그 출력에서 인스턴스의 모든 플레이어가 공유하는 상태까지, CVR WASM에서 자주 쓰는 구현 방식을 완성된 스크립트 여섯 개로 살펴봅니다. 아바타, 프롭, 월드에 맞춘 예제와 VRChat에서 옮겨 오는 제작자를 위한 [UdonSharp 포팅 예제](/wasm/examples/ports/)도 제공합니다. 모든 예제는 CCK 4.0.3-Preview.2-WASM을 대상으로 하며 게임 빌드 public-scripting 27800895에서 확인했습니다.

## 예제 사용 방법 [#how-to-use-an-example]

1. Unity 프로젝트에 `CVR.CCK.Wasm` 패키지를 포함한 CCK를 임포트합니다.
2. 예제 스크립트를 프로젝트의 `Assets/` 폴더에 복사합니다. 모든 스크립트는 `/assets/examples/`에서도 제공하므로 각 페이지의 링크에서 다운로드할 수 있습니다.
3. 예제 페이지의 씬 설정에 따라 월드, 프롭 또는 아바타 안의 게임 오브젝트에 컴포넌트를 추가합니다.
4. Inspector에서 필드(레이블, 버튼, 트랜스폼, 체크포인트 배열)를 채우고 버튼이 있으면 스크립트의 메서드에 연결합니다.
5. CCK로 빌드하고 각 페이지의 테스트 절차에 따라 게임에서 동작을 확인합니다.

이 예제들을 실행하는 데 `CCK Wasm Project Descriptor`는 필요하지 않습니다. 빌드할 때 CCK가 콘텐츠에서 찾은 모든 `WasmBehaviour`를 하나의 모듈로 컴파일합니다. 추가 스크립트 파일을 컴파일하거나 프로젝트의 전처리기 기호를 설정하거나 Enable Debugging 또는 Enable Reflection을 켤 경우에만 콘텐츠 루트에 디스크립터를 추가합니다.

## 단계별 예제 [#the-examples]

각 예제는 앞 예제의 기능을 조금씩 확장하므로 WASM 스크립팅이 처음이라면 순서대로 진행하는 편이 좋습니다.

| 번호 | 예제 | 콘텐츠 유형 | 다루는 내용 |
| --- | --- | --- | --- |
| 01 | [헬로 월드](/wasm/examples/01-hello-world/) | 월드, 프롭 | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [클릭 카운터](/wasm/examples/02-click-counter/) | 월드 | UI 버튼으로 스크립트 메서드 호출, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [시간 기반 애니메이션](/wasm/examples/03-timed-animator/) | 월드, 프롭 | `Update`로 트랜스폼 애니메이션 구현, 버튼으로 호출할 수 있는 메서드, 스크립트가 속한 콘텐츠 내부의 오브젝트 변경 |
| 04 | [랩과 기록을 관리하는 레이스 시스템](/wasm/examples/04-racing-system/) | 월드 | 스크립트 두 개를 연동하는 방법, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, 랩 유효성 검사, HUD |
| 05 | [파일 저장소 메모장](/wasm/examples/05-file-storage-notepad/) | 월드 | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, 플레이어가 권한을 거부해도 계속 동작하는 방식 |
| 06 | [네트워크 카운터](/wasm/examples/06-networked-counter/) | 월드 | `Networking.SendMessage`와 `OnReceiveMessage`, `BufferWriter`와 `BufferReader`, 네트워크 ID가 가장 작은 플레이어에게 처리 권한 부여, `OnPlayerJoined`와 `OnPlayerLeft`에서 처리 권한 인계 |

## 컨텍스트별 예제 [#context-packs]

짧은 스크립트를 실행할 콘텐츠 유형에 따라 [아바타](/wasm/examples/avatar/), [프롭](/wasm/examples/prop/), [월드](/wasm/examples/world/)로 나누어 제공합니다.

## UdonSharp 포팅 예제 [#udonsharp-ports]

VRChat 프로젝트를 옮기려면 [포팅 예제 목록](/wasm/examples/ports/)을 참고합니다. 커뮤니티 패키지 다섯 개(AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat)와 [VRChat 문서의 짧은 코드 예제 여섯 개](/wasm/examples/ports/snippets/)를 CVR WASM으로 옮긴 사례를 통해 유지할 수 있는 부분과 바꿔야 하는 부분을 설명합니다.

## 빌드 전 확인 사항 [#before-you-build]

컴퓨터에서 첫 빌드를 하면 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`에 빌드 도구를 다운로드하므로 시간이 걸립니다. 이후 빌드에서는 기존 도구를 재사용합니다.

스크립트에서 호출할 수 있는 기능은 실행 위치에 따라 다릅니다. 월드 스크립트에서 사용할 수 있는 기능이 가장 많습니다. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, 오브젝트 생성(`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`)과 `Graphics`, `ComputeShader`, `Input` 같은 월드 전용 Unity 타입은 월드에서만 사용할 수 있습니다. 프롭이나 아바타에서도 이러한 호출은 컴파일되지만 아무 동작도 하지 않고 기본값을 반환하므로 버그를 발견하기 어려울 수 있습니다. 현재 게임 빌드에서는 아바타에 이보다 훨씬 많은 제약이 있습니다. 자세한 내용은 [아바타 컨텍스트 예제](/wasm/examples/avatar/)에 나와 있습니다.

스크립트가 속한 콘텐츠 내부의 오브젝트만 변경할 수 있습니다. 월드 스크립트는 월드 씬의 오브젝트를, 프롭 스크립트는 자신이 속한 프롭 아래의 오브젝트를 변경할 수 있습니다. 다른 오브젝트를 변경하려고 하면 그 이유를 알려 주는 예외가 발생합니다. 자세한 규칙은 [권한과 접근 제어](/wasm/permissions/)에서 설명합니다.

## 테스트 [#testing]

CCK 빌더의 Build & Test는 월드 또는 아바타를 빌드하고 로컬 컴퓨터의 ChilloutVR에서 엽니다. 게임이 실행 중이 아니면 실행합니다. 대부분의 예제를 가장 빠르게 확인할 수 있는 방법입니다. 프롭은 예외입니다. 현재 게임 빌드에서 Build & Test로는 프롭이 소환되지 않으므로(ChilloutVR에 "Loading local test prop"이 표시되지만 아무것도 나타나지 않음) 업로드한 뒤 소환합니다. 네트워크 예제는 같은 인스턴스에 두 번째 클라이언트(다른 플레이어 또는 두 번째 계정)가 필요하므로 업로드한 뒤 두 클라이언트로 같은 인스턴스에 들어갑니다. 프롭의 경우 두 번째 플레이어가 소환한 플레이어의 친구이거나 프롭의 Scripts 필터를 Show로 설정해야 스크립트가 실행됩니다. `Debug.Log` 출력과 스크립트 예외는 게임 로그에 기록되며, 로그 위치는 [게임 로그](/logs/)에 나와 있습니다.

## 관련 문서 [#related]

[WASM 스크립트 작성](/wasm/authoring/)에서는 작업 흐름을 설명하며, [이벤트](/wasm/events/)에는 스크립트에서 정의할 수 있는 메서드 이름이 나와 있습니다. 각 예제에서 사용하는 타입의 문서를 찾는 방법은 [API 개요](/wasm/api/)에서 확인할 수 있습니다.
