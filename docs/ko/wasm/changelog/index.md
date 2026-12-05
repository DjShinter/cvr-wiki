---
title: WASM CCK 변경 기록
description: 첫 테스트 프리뷰부터 4.0.3-Preview.2-WASM까지 CVR WASM CCK의 변경 이력을 배포된 패키지와 대조해 정리했습니다.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

비공개 테스트 브랜치에 공개된 모든 CVR WASM CCK 빌드를 정리했습니다. `Preview.N-WASM.M`과 `Release-WASM.M`부터 `4.0.2 Preview.N`과 `4.0.3`까지 다룹니다. 최신 빌드는 `4.0.3-Preview.2-WASM`입니다. 4.0.2 Preview.3에서 바인더를 다시 구현하면서 이전 버전에서 빌드한 콘텐츠가 제대로 동작하지 않으므로 업데이트하기 전에 해당 항목을 읽어 보세요.

각 항목에는 개발자가 올린 변경 기록과 확인할 수 있는 Steam 빌드 ID를 실었습니다. Steam 브랜치 키는 가리고 브랜치 이름과 빌드 ID는 그대로 실었습니다. **[확인됨]** 또는 **[미공개]** 표시가 붙은 내용은 패키지와 개발자 공지를 대조해 확인한 사항입니다.

## 버전

| 페이지 | 다루는 버전 |
| --- | --- |
| [4.0.3 빌드](./4-0-3.md) | 4.0.3-Preview.2-WASM (최신) |
| [4.0.2 빌드](./4-0-2.md) | Preview.1부터 Preview.3-Wasm.44까지 |
| [4.0.1 빌드](./4-0-1.md) | Release-WASM.35부터 Release-WASM.38까지 |
| [4.0.0 릴리스 빌드](./4-0-0-release.md) | Release-WASM.28부터 Release-WASM.34까지 |
| [4.0.0 프리뷰 빌드](./4-0-0-preview.md) | Preview.11.WASM.1부터 Preview.27-WASM.27까지 |

## 주요 변경 사항

| 버전 | 빌드 ID | 주요 내용 |
| --- | --- | --- |
| Preview.11.WASM.1 | 없음 | 첫 공개 빌드입니다. Wasm 모듈을 자동으로 다운로드하고 `[ExternallyVisible]`을 통해 WASM 메서드를 호출할 수 있습니다. |
| Preview.11-WASM.2 | 없음 | 로컬 테스트와 Play Mode 테스트를 수정했습니다. WasmBehaviour를 만드는 메뉴 항목을 추가했습니다. |
| Preview.11-WASM.3 | 없음 | Interactable과 WASM 사이의 양방향 메서드 호출이 동작합니다. |
| Preview.11-WASM.4 | 20022802 | develop의 변경 사항을 반영하고 `WasmScriptingBridge` 초기화를 수정했습니다. |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` 이벤트를 연결하고 LocalPlayer에 `GetPosition/GetRotation`을 추가했습니다. |
| Preview.11-WASM.6 | 없음 | 월드 빌드가 라이트맵 데이터를 손상시키던 문제를 수정했습니다. 프로젝트 디스크립터를 추가했으며 Linux에서도 동작할 수 있습니다. |
| Preview.12-WASM.8 | 없음 | `CCKWasmProjectDescriptor` 컴포넌트가 포함됐습니다. Wasm 빌드의 상세 로그를 켜고 끌 수 있습니다. |
| Preview.12-WASM.9 | 없음 | 바인더의 바인딩 코드를 다시 생성했습니다. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer에 `Get/Set` 속성을 추가하고 소스 생성기를 수정했습니다. |
| Preview.12-WASM.12 | 없음 | 포털 이벤트를 추가하고 `CustomRenderTexture`, `Texture2DArray`, `Texture3D`를 바인딩했습니다. WasmBehaviour를 리플렉션 없이 초기화합니다. |
| Preview.12-WASM.13 | 20599241 | `List<Object>`와 `List<WasmBehaviour>`의 직렬화를 수정했습니다. |
| Preview.12-WASM.14 | 20599241 | **권한 시스템을 도입했습니다.** 바인딩 예외를 VM으로 전달하며 구조체를 직렬화할 수 있습니다. |
| Preview.12-WASM.15 | 없음 | `UNITY_EDITOR_ATTRIBUTES` 전처리기 기호를 설정한 경우에만 에디터 특성을 WASM 모듈에 포함합니다. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour`에서 `Instantiate`, `AddComponent`, `GetComponent`를 쓸 수 있습니다. CVR 입력 API와 FileStorage 폴더 생성이 추가됐습니다. |
| Preview.13-WASM.17 | 20940079 | VR 입력과 FileStorage의 nullptr 파일 문제를 수정했습니다. |
| Preview.13-WASM.18 | 21097861 | `GraphicsBuffer`, `GeometryUtility`, `CVRCamera`를 바인딩했습니다. 콘텐츠 컨텍스트에 따른 스크립팅 전처리기 기호가 추가됐습니다. |
| Preview.13-WASM.18.1 | 없음 | Newtonsoft.Json 어셈블리 충돌을 수정했습니다. |
| Preview.16-WASM.18.1 | 없음 | Unity 2022에서 업로드할 때 생기던 문제를 수정했습니다. |
| Preview.16-WASM.19 | 없음 | `Unity.Mathematics`를 추가했습니다. 여러 partial 선언으로 나뉜 타입을 직렬화할 수 있으며, 비헤이비어에 리플렉션이 필요 없습니다. |
| Preview.16-WASM.20 | 없음 | WasmBehaviour까지 이어지는 상속 계층의 처리와 리플렉션 없는 `Object.Instantiate` 호출을 수정했습니다. |
| Preview.16-WASM.20.1 | 없음 | 게임 이벤트를 수정했습니다. |
| Preview.16-WASM.20.2 | 없음 | WasmBehaviour 이벤트 전체를 수정했습니다. |
| Preview.16-WASM.21 | 없음 | 직렬화를 개편하고 테스트 프레임워크를 추가했습니다. WasmBehaviour의 UnityEvent를 직렬화할 수 있습니다. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API를 추가했습니다.** Username과 UserId에 User-Identity 권한을 적용하고 핸들 관리 방식을 개편했습니다. 실행 중단 기준을 연료에서 에포크로 바꿨습니다. |
| Preview.27-WASM.23 | 22724834 | 프롭의 충돌 제외 레이어 API를 추가했습니다. |
| Preview.27-WASM.24 | 22727107 | 컨텍스트를 조회하는 `WasmUtils` API를 추가했습니다. Unity 쪽에서도 바인딩 예외를 로그에 남깁니다. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer에 `IgnoreCollision`, `SetHeadHiddenCamera`, `Respawn`을 추가했습니다. WorldSettings API를 추가하고 사용하지 않는 FileStorage 권한 스텁을 제거했습니다. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer에 `SetPositionAndRotation`과 `SignalDiscontinuity`를 추가했습니다. Networking에 서버 시간 메서드를 추가했습니다. |
| Preview.27-WASM.27 | 22810120 | **호환성 변경** CVR API의 속성이 `Get*()` 메서드로 바뀌었습니다. `CVR.Avatar` 바인딩을 사용할 수 있고, Username에 User-Identity 권한이 필요 없어졌습니다. |
| Release-WASM.28 | 없음 | **Release 이름을 붙인 첫 WASM CCK입니다.** 모든 예외를 `ScriptException`으로 감싸고 소스 파일과 줄 번호, 문제가 된 줄의 미리보기, 프레임별 호출 스택을 담습니다. 런타임 모듈은 0.0.65에서 0.0.66으로 올라갔습니다. |
| Release-WASM.29 | 없음 | 코드가 많은 프로젝트에서 예외 처리가 동작하지 않던 문제를 수정했습니다. 런타임 모듈은 0.0.66에서 0.0.67로 올라갔습니다. |
| Release-WASM.30 | 없음 | Unity의 수학 타입이 올바르게 동작하지 않던 문제를 수정했습니다. 런타임 모듈은 0.0.67에서 0.0.68로 올라갔습니다. |
| Release-WASM.31 | 23402374 | **.28 이후 처음으로 바인딩 목록이 바뀌었습니다.** `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`와 `RequireComponent` 특성을 바인딩했습니다. 대상 Behaviour의 속성에 연결된 Unity 이벤트를 재연결하는 방식을 개편했습니다. 런타임 모듈은 0.0.68에서 0.0.71로 올라갔습니다. |
| Release-WASM.32 | 없음 | **CCK 기본 버전이 4.0.0에서 4.0.1로 올라갔습니다.** 직렬화기가 Unity의 가짜 null을 올바르게 처리하며 이제 참조에 `.Value` 래퍼가 붙습니다. 프리뷰 파일명 생성 방식이 새로 추가됐습니다(`PreviewNumber`). `CVRLineRendererHelper`의 `[AddComponentMenu]` 레이블을 수정했습니다. 런타임 모듈은 0.0.71에서 0.0.72로 올라갔습니다. |
| Release-WASM.33 | 없음 | **긴급 수정** 직렬화기가 null을 만나면 `return` 대신 `continue`를 실행합니다. 이전에는 목록이 null 요소에서 잘려 저장 데이터가 오류 메시지 없이 손상됐습니다. 빌드 프로세서는 대상마다 직접 직렬화하는 대신 각 `WasmBehaviour`를 한 번씩 미리 직렬화해 딕셔너리에 저장합니다. CCK 에디터만 바뀌었으며 런타임 모듈은 0.0.72입니다. |
| Release-WASM.34 | 없음 | `WasmBehaviour`를 직렬화해도 `AnimationCurve`와 `Gradient` 참조가 유지됩니다. 런타임 모듈은 0.0.72에서 0.0.73으로 올라갔습니다. |
| Release-WASM.35 | 없음 | 파일명에 `4.0.1`을 사용합니다. 빌드 프로세서가 참조 재연결을 마칠 때까지 원본 컴포넌트를 유지합니다. UnityEvent 필드 인덱스를 수정했습니다. |
| Release-WASM.36 | 없음 | **소스 호환성 변경** `LocalPlayer`의 이동 관련 멤버 약 140개가 새 `LocalPlayer.CharacterController` API로 옮겨졌습니다. 런타임 모듈은 0.0.75입니다. |
| Release-WASM.38 | 없음 | **소스 호환성 변경** `BufferReaderWriter`가 `BufferReader`와 `BufferWriter`로 나뉘고 전송 형식이 바뀌었습니다. 네트워킹 한도가 4배로 늘었습니다. 카메라 렌더링 콜백이 추가되고 `GetComponent(string)`이 제거됐습니다. 런타임 모듈은 0.0.81입니다. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2의 파일명에 `CCK_WASM_`을 사용합니다. TMP의 드롭다운과 입력 필드, UGUI의 `Selectable`, `Slider`, `Toggle`을 바인딩했습니다. 기존 `LocalPlayer` 호스트 함수를 제거하고 `CVRContentPlacard`를 추가했습니다. FileStorage의 안전성을 높였습니다. |
| 4.0.2 Preview.2 | 25082814 | CCK만 바뀌었습니다. 바이너리 씬의 조명 데이터를 복제할 수 있어 월드 빌드에 Force Text 직렬화가 필요 없어졌습니다. |
| 4.0.2 Preview.3 | 25084587 | **호환성에 영향을 주는 바인더 재구현** 월드 링커와 프롭 링커를 분리하고 모든 호스트 함수의 이름을 바꿨습니다. UTF-8 문자열, 버전이 붙은 핸들, 실행 시간에 따른 연산 예산, 가드, CVR에서 빌드한 Wasmtime 바인딩을 도입했습니다. 이전에 업로드한 콘텐츠는 다시 빌드해야 합니다. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **프롭의 호환성 변경** `GameObject.AddComponent`가 월드 전용이 됐습니다. 월드 전용으로 `RenderParams`를 다시 바인딩했습니다. 오브젝트 인수를 받는 `TriggerScriptEvent`를 수정했습니다. 런타임 모듈은 0.0.86입니다. |
| 4.0.3-Preview.2-WASM | 기록 없음 | CCK 4.0.3에서 바인딩은 그대로입니다. 얼굴 추적의 표정 항목과 유효성 검사, Animator Update Mode 검사, 새 Parameter Stream 타입이 추가됐습니다. WASM 빌드 오류를 더 엄격하게 처리하며 CCK에 포함된 FileStorage만 다시 구현했습니다. 런타임 모듈은 0.0.86입니다. |

`Preview.27-WASM.2x`의 모든 빌드는 Steam의 `feature_wasm` 브랜치로 배포됐습니다. 이전 빌드는 이 브랜치로 통합하기 전에 배포됐습니다. `Release-WASM.28`부터 파일명에서 `Preview.N` 접두사를 뺐습니다(`CCK_4.0.0_Release-WASM.28.unitypackage`). API 설계는 계속 진행 중이었지만 패키지 이름에서는 프리뷰 표기가 사라졌습니다. Release-WASM.35부터는 파일명에 `4.0.1`이 들어갑니다. 4.0.2 계열에서는 프리뷰 표기를 다시 사용해 `CCK_WASM_4.0.2_Preview.N.unitypackage`, 이후 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` 형식으로 배포했습니다. Release-WASM.34부터는 개발자가 변경 기록을 게시하지 않아 해당 항목은 패키지 내용만으로 정리했습니다. 보관본에 `Release-WASM.37` 패키지는 없습니다.

## 새 CCK 없이 공개된 클라이언트 빌드

아래 `feature_wasm` 클라이언트 빌드는 새 CCK 패키지 없이 공개됐습니다. CCK 열은 해당 빌드와 함께 사용하도록 안내된 패키지입니다.

| 게시일 | 빌드 ID | CCK | 변경 사항 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM 설정 로그를 정리했습니다. Wine과 Proton에서 캐시로부터 모듈을 불러오는 실험 기능이 추가됐습니다. WasmBehaviour 인스턴스 생성에 실패하면 이제 VM 전체 대신 해당 비헤이비어만 비활성화합니다. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | 배열, 리스트, 열거형, WasmBehaviour를 Unity와 같은 수준으로 직렬화합니다. WasmBehaviour를 `partial`로 선언하고 다시 컴파일해야 합니다. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers`가 로컬 플레이어를 목록 끝에 잘못 추가하던 문제를 수정했습니다. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | 이제 `Object.Instantiate`를 호출할 때마다 컴포넌트와 UnityEvent를 필터링합니다. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | 스크립트 컨텍스트 시스템에서 수천 개의 컴포넌트를 래퍼로 감쌀 때 심하게 느려지던 문제를 수정했습니다. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | 메서드에 인수로 전달한 오브젝트가 올바른 범위에 속하는지 검사합니다. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 생성자나 `Object.Instantiate`로 런타임에 만든 Unity 오브젝트는 콘텐츠가 제거될 때 함께 제거됩니다. 같은 날 나온 두 번째 빌드에서는 `.materials`와 `.mesh`에도 이 처리를 적용했습니다. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | 멤버별로 바인딩 권한을 재정의할 수 있습니다. 소유자 컨텍스트가 Any일 때의 `GetComponent` 바인딩을 수정했습니다. 읽기 전용 `Transform`과 `Camera` 바인딩을 Any 범위에서 쓸 수 있습니다. |
| 2026-05-15 | 23246067 | Release-WASM.30 | 최신 나이틀리와 동기화했습니다. |
| 2026-05-25 | 23391138 | Release-WASM.30 | 최신 나이틀리와 동기화했습니다. VM에서 오브젝트를 인덱스에 매핑하는 속도가 빨라졌습니다. |
| 2026-06-19 | 23814647 | Release-WASM.34 | 최신 안정 빌드와 동기화했습니다. |
| 2026-06-30 | 23975742 | Release-WASM.34 | 최신 안정 빌드와 동기화했습니다. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 공개 스크립팅 브랜치와 동기화했습니다. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | GS2로 빌드했으므로 다른 브랜치의 플레이어와 같은 인스턴스에 들어갈 수 없습니다. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | develop의 최신 변경 사항(GS2)을 반영해 다시 빌드했습니다. Unity 시작 화면을 표시합니다. |
| 2026-11-24 | 공개되지 않음 | 4.0.2 Preview.3-Wasm.44 | GS2에 맞춰 `public-scripting`과 동기화했습니다. 4.0.2의 바인더 변경 전에 빌드한 콘텐츠는 다시 빌드해야 합니다. |
| 2026-11-27 | 공개되지 않음 | 4.0.2 Preview.3-Wasm.44 | 최신 나이틀리와 동기화했습니다. 클라이언트를 Unity 6으로 업그레이드하면서 제거된 항목에는 임시 Unity 2022 WASM 바인딩을 제공합니다. |

## 기록에 사용한 자료

**개발자 공지**는 CVR 비공개 테스트 채널에 빌드 배포 당시 올라온 안내를 인용한 것입니다. WASM CCK에는 공식 변경 기록 파일이 없어 이 공지가 시간순으로 확인할 수 있는 유일한 기록입니다.

**[확인됨]**, **[미공개]**, **[정정]**은 배포된 빌드와 현재 게임 빌드를 살펴 확인한 내용에 붙인 표시입니다. 공지와 실제 빌드의 내용이 다르면 실제 빌드를 기준으로 기록하고 차이를 명시합니다. Steam 브랜치 키는 생략했습니다. 브랜치 이름(`WASM`, `NAK`, `feature_wasm`)과 빌드 ID는 원래 표기를 유지합니다.

## 관련 문서

[API 규칙](../api-conventions.md)에서 개편 이후 API의 사용 규칙을 확인할 수 있습니다. [아키텍처](../architecture.md)는 현재 런타임의 구조를 설명합니다. [검증기](../validator.mdx)에서는 스크립트가 현재 바인딩 목록과 맞는지 확인할 수 있습니다.
