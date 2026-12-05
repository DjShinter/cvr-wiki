---
title: 예제
description: 로그 출력부터 네트워크 상태까지 단계별로 익히는 WASM 예제 여섯 개와 아바타, 프롭, 월드별 예제, UdonSharp 포팅 예제를 모았습니다.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

간단한 로그 출력부터 네트워크 상태 공유까지, CVR WASM에서 자주 쓰는 방식을 여섯 개의 독립적인 스크립트로 익힐 수 있습니다. 아바타, 프롭, 월드 컨텍스트별 예제와 VRChat에서 넘어오는 제작자를 위한 [UdonSharp 포팅 예제](/wasm/examples/ports/)도 있습니다. 모든 예제는 CCK 4.0.3-Preview.2-WASM을 대상으로 합니다.

## 사용 방법

1. `CVR.CCK.Wasm` 패키지를 설치한 Unity 프로젝트에서 콘텐츠 루트(월드 또는 프롭 루트)에 `CCKWasmProjectDescriptor`를 추가하세요.
2. 예제의 `.cs` 파일을 프로젝트의 `Assets/` 폴더에 복사하세요.
3. 콘텐츠 안의 GameObject에 컴포넌트를 추가하거나 디스크립터의 `includedScripts` 목록에 스크립트를 추가하세요.
4. Inspector에서 직렬화되는 레퍼런스(TMP 텍스트, 버튼, 트랜스폼, 체크포인트 배열)를 연결하세요.
5. CCK에서 빌드하세요. 빌드에 포함된 모든 스크립트는 콘텐츠용 모듈 하나로 컴파일되며, 런타임에 바인딩됩니다.

## 단계별 예제

앞 예제에서 익힌 내용을 바탕으로 기능을 하나씩 추가합니다. WASM 스크립팅이 처음이라면 순서대로 따라 해 보세요.

| 번호 | 예제 | 컨텍스트 | 다루는 내용 |
| --- | --- | --- | --- |
| 01 | [헬로 월드](/wasm/examples/01-hello-world/) | 월드, 프롭 | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [클릭 카운터](/wasm/examples/02-click-counter/) | 월드 | `Button.onClick` 재연결, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [시간 기반 애니메이션](/wasm/examples/03-timed-animator/) | 월드, 프롭 | `Update`에서 제어하는 트랜스폼 애니메이션, 런타임 제어 메서드, `Self` 범위 쓰기 |
| 04 | [랩 기록을 재는 레이스 시스템](/wasm/examples/04-racing-system/) | 월드 | 여러 스크립트 연결, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, 랩 유효성 검사, HUD |
| 05 | [파일 저장소 메모장](/wasm/examples/05-file-storage-notepad/) | 월드 | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, 권한이 없어도 기본 기능 유지 |
| 06 | [네트워크 카운터](/wasm/examples/06-networked-counter/) | 월드 | `Networking.SendMessage`와 `OnReceiveMessage`, `BufferWriter`와 `BufferReader`, 가장 낮은 네트워크 ID를 기준으로 처리 권한 선택, `OnPlayerJoined`와 `OnPlayerLeft`를 활용한 동기화와 권한 인계 |

## 컨텍스트별 예제

짧은 스크립트를 실행할 콘텐츠 유형에 따라 [아바타](/wasm/examples/avatar/), [프롭](/wasm/examples/prop/), [월드](/wasm/examples/world/)로 나눴습니다.

## UdonSharp 포팅 예제

VRChat에서 프로젝트를 옮기고 있다면 [포팅 예제 목록](/wasm/examples/ports/)을 살펴보세요. 커뮤니티 패키지 다섯 개(AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat)와 [VRChat 문서의 짧은 코드 예제 여섯 개](/wasm/examples/ports/snippets/)를 CVR WASM으로 옮기면서 어떤 기능을 유지했고 어떤 부분을 바꿨는지 설명합니다.

## 빌드 전에 확인할 사항

`CVR.CCK.Wasm` 패키지를 임포트했는지 확인하세요. 첫 빌드에서 빌드 도구를 다운로드해 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`에 캐시하므로 이후 빌드는 빠르게 진행됩니다.

월드와 프롭에 적용되는 바인딩 목록은 서로 다릅니다. 아바타와 프롭은 프롭용 목록을 공유하고, 월드용 목록에는 `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`와 월드 전용 Unity 타입(`Graphics`, `ComputeShader`, `Input` 등)이 추가됩니다. 프롭이나 아바타 모듈이 월드 전용 API를 호출하면 아무 작업도 하지 않고 기본값을 반환하는 빈 스텁으로 대체됩니다. 현재 게임 빌드에서는 아바타에서 접근 검사를 거치는 멤버가 모두 예외를 던지므로 대부분의 Unity 호출도 실패합니다. 자세한 내용은 [아바타 컨텍스트 예제](/wasm/examples/avatar/)에서 확인하세요.

모든 예제는 [권한](/wasm/permissions/) 페이지의 모델을 따릅니다. 값을 쓰려면 대상이 자기 콘텐츠 안에 있어야 하고, 일부 호출에는 특정 소유자 컨텍스트도 필요합니다.

## 관련 문서

[WASM 스크립트 작성하기](/wasm/authoring/)에서는 기본 작업 흐름을, [이벤트](/wasm/events/)에서는 빌드가 찾는 메서드 이름을 설명합니다. 각 예제에서 사용하는 타입은 [API 개요](/wasm/api/)에서 찾을 수 있습니다.
