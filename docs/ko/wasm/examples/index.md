---
title: 예제
description: 로그 출력부터 네트워크 상태 공유까지 단계별로 익히는 WASM 예제 여섯 개와 아바타, 프롭, 월드용 예제 및 UdonSharp 포팅 예제 모음입니다.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

간단한 로그 출력부터 네트워크 상태 공유까지, CVR WASM 스크립트에서 자주 쓰는 구현 방식을 예제 여섯 개로 살펴봅니다. 각 스크립트는 독립적으로 사용할 수 있으며, 아바타, 프롭, 월드용 예제와 VRChat 프로젝트를 옮기는 제작자를 위한 [UdonSharp 포팅 예제](/wasm/examples/ports/)도 함께 제공합니다. 모든 예제의 대상 버전은 CCK 4.0.3-Preview.2-WASM입니다.

## 사용 방법 [#how-to-use]

1. `CVR.CCK.Wasm` 패키지가 설치된 Unity 프로젝트에서 콘텐츠 루트(월드 또는 프롭 루트)에 `CCKWasmProjectDescriptor`를 추가합니다.
2. 예제의 `.cs` 파일을 프로젝트의 `Assets/` 폴더로 복사합니다.
3. 콘텐츠에 속한 게임 오브젝트에 컴포넌트를 추가하거나, 디스크립터의 `includedScripts` 목록에 스크립트를 넣습니다.
4. Inspector에서 TMP 텍스트, 버튼, 트랜스폼, 체크포인트 배열 등 직렬화할 참조를 연결합니다.
5. CCK에서 빌드합니다. CCK는 포함된 스크립트를 모두 해당 콘텐츠용 모듈 하나로 컴파일하고, 모듈은 런타임에 바인딩됩니다.

## 단계별 예제 [#the-examples]

각 예제는 앞에서 다룬 기능을 조금씩 확장하므로 WASM 스크립팅을 처음 익힐 때는 순서대로 진행하는 편이 좋습니다.

| 번호 | 예제 | 컨텍스트 | 다루는 내용 |
| --- | --- | --- | --- |
| 01 | [헬로 월드](/wasm/examples/01-hello-world/) | 월드, 프롭 | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [클릭 카운터](/wasm/examples/02-click-counter/) | 월드 | `Button.onClick` 재연결, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [시간 기반 애니메이션](/wasm/examples/03-timed-animator/) | 월드, 프롭 | `Update`를 이용한 트랜스폼 애니메이션, 런타임 제어 메서드, `Self` 범위 내 쓰기 |
| 04 | [랩과 기록을 관리하는 레이스 시스템](/wasm/examples/04-racing-system/) | 월드 | 여러 스크립트로 구성한 시스템, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, 랩 유효성 검사, HUD |
| 05 | [파일 저장소 메모장](/wasm/examples/05-file-storage-notepad/) | 월드 | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, 권한 없이도 기본 기능 유지 |
| 06 | [네트워크 카운터](/wasm/examples/06-networked-counter/) | 월드 | `Networking.SendMessage`와 `OnReceiveMessage`, `BufferWriter`와 `BufferReader`, 네트워크 ID가 가장 작은 플레이어에게 처리 권한 부여, `OnPlayerJoined`와 `OnPlayerLeft`를 이용한 동기화와 처리 권한 인계 |

## 컨텍스트별 예제 [#context-packs]

짧은 스크립트는 실행되는 콘텐츠 유형에 따라 [아바타](/wasm/examples/avatar/), [프롭](/wasm/examples/prop/), [월드](/wasm/examples/world/) 예제로 나뉩니다.

## UdonSharp 포팅 예제 [#udonsharp-ports]

VRChat 프로젝트를 CVR WASM으로 옮길 때는 [포팅 예제 목록](/wasm/examples/ports/)을 참고합니다. 커뮤니티 패키지 다섯 개(AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat)와 [VRChat 문서의 짧은 코드 예제 여섯 개](/wasm/examples/ports/snippets/)를 옮긴 사례를 통해 그대로 쓸 수 있는 기능과 수정이 필요한 기능을 설명합니다.

## 빌드 전 확인 사항 [#before-you-build]

빌드에 앞서 `CVR.CCK.Wasm` 패키지를 임포트했는지 확인합니다. 첫 빌드 때 다운로드한 빌드 도구는 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`에 캐시되므로 이후 빌드는 빠르게 진행됩니다.

아바타와 프롭은 프롭용 바인딩 목록을 함께 씁니다. 월드용 목록에는 여기에 `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`와 월드 전용 Unity 타입(`Graphics`, `ComputeShader`, `Input` 등)이 추가됩니다. 프롭이나 아바타 모듈에서 월드 전용 API를 호출하면 아무 작업도 하지 않고 기본값만 반환하는 스텁으로 대체됩니다. 또 현재 게임 빌드에서는 아바타에서 접근 검사를 거치는 멤버를 호출하기만 해도 예외가 발생해 대부분의 Unity 호출이 실패합니다. 아바타에서 사용할 수 있는 API는 [아바타 컨텍스트 예제](/wasm/examples/avatar/)에 나와 있습니다.

모든 예제는 [권한과 접근 제어](/wasm/permissions/)에 설명된 모델을 따릅니다. 쓰기 대상은 스크립트가 속한 콘텐츠 안에 있어야 하며, 일부 호출에는 특정 소유자 컨텍스트도 필요합니다.

## 관련 문서 [#related]

[WASM 스크립트 작성](/wasm/authoring/)에는 기본 작업 흐름이, [이벤트](/wasm/events/)에는 빌드 과정에서 검색하는 메서드 이름이 나와 있습니다. 각 예제에 쓰이는 타입을 찾는 방법은 [API 개요](/wasm/api/)에서 다룹니다.
