---
title: WASM CCK 변경 기록
description: 배포된 패키지와 대조한 CVR WASM CCK 전체 변경 기록으로, 첫 테스트 프리뷰부터 4.0.3-Preview.2-WASM까지 다룹니다.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

비공개 테스트 브랜치에서 배포한 CVR WASM CCK 빌드를 빠짐없이 정리했습니다. `Preview.N-WASM.M`과 `Release-WASM.M`부터 `4.0.2 Preview.N`과 `4.0.3`까지 다루며, 최신 빌드는 `4.0.3-Preview.2-WASM`입니다. 4.0.2 Preview.3에서 바인더를 다시 구현해 이전에 빌드한 콘텐츠는 호환되지 않으므로, CCK를 업데이트하기 전에 해당 버전의 변경 사항을 확인합니다.

빌드별로 개발자가 게시한 변경 기록을 싣고, Steam 빌드 ID가 있으면 함께 표시합니다. Steam 브랜치 키는 가렸으며 브랜치 이름과 빌드 ID는 원래 표기를 따릅니다. **[확인됨]** 또는 **[공지에 없음]** 표시는 패키지 내용과 개발자 채팅 공지를 대조해 확인한 사항에 붙입니다.

## 버전별 변경 기록 [#versions]

| 문서 | 빌드 범위 |
| --- | --- |
| [4.0.3 빌드](./4-0-3.md) | 4.0.3-Preview.2-WASM (최신) |
| [4.0.2 빌드](./4-0-2.md) | Preview.1부터 Preview.3-Wasm.44까지 |
| [4.0.1 빌드](./4-0-1.md) | Release-WASM.35부터 Release-WASM.38까지 |
| [4.0.0 릴리스 빌드](./4-0-0-release.md) | Release-WASM.28부터 Release-WASM.34까지 |
| [4.0.0 프리뷰 빌드](./4-0-0-preview.md) | Preview.11.WASM.1부터 Preview.27-WASM.27까지 |

## 빌드별 주요 변경 사항 [#at-a-glance]

| 버전 | 빌드 ID | 주요 변경 사항 |
| --- | --- | --- |
| Preview.11.WASM.1 | 없음 | 첫 테스트 배포에서 WASM 모듈을 자동으로 다운로드하고 `[ExternallyVisible]`을 통해 WASM 메서드를 호출할 수 있게 됐습니다. |
| Preview.11-WASM.2 | 없음 | 로컬 테스트와 Play Mode 테스트 문제를 수정하고 WasmBehaviour 생성 메뉴를 추가했습니다. |
| Preview.11-WASM.3 | 없음 | Interactable과 WASM이 서로의 메서드를 호출할 수 있게 됐습니다. |
| Preview.11-WASM.4 | 20022802 | develop의 변경 사항을 가져오고 `WasmScriptingBridge` 초기화 문제를 바로잡았습니다. |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` 이벤트를 연결하고 LocalPlayer에 `GetPosition/GetRotation`을 제공하기 시작했습니다. |
| Preview.11-WASM.6 | 없음 | 월드를 빌드할 때 라이트맵 데이터가 손상되던 문제를 바로잡고 프로젝트 디스크립터를 추가했습니다. Linux에서도 동작할 가능성이 있습니다. |
| Preview.12-WASM.8 | 없음 | `CCKWasmProjectDescriptor` 컴포넌트가 패키지에 포함됐으며, WASM 빌드 로그를 자세히 표시할지 선택할 수 있습니다. |
| Preview.12-WASM.9 | 없음 | 바인더에서 사용하는 연결 코드를 다시 생성했습니다. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer에 `Get/Set` 속성을 추가했으며 소스 생성기의 문제를 바로잡았습니다. |
| Preview.12-WASM.12 | 없음 | 포털 이벤트를 추가하고 `CustomRenderTexture`, `Texture2DArray`, `Texture3D`를 바인딩했으며, WasmBehaviour는 리플렉션 없이 초기화하도록 바꿨습니다. |
| Preview.12-WASM.13 | 20599241 | `List<Object>`와 `List<WasmBehaviour>`가 올바르게 직렬화되도록 수정했습니다. |
| Preview.12-WASM.14 | 20599241 | **권한 시스템 도입** 바인딩에서 발생한 예외를 VM으로 전달하며, 구조체 직렬화도 지원합니다. |
| Preview.12-WASM.15 | 없음 | 에디터 특성은 `UNITY_EDITOR_ATTRIBUTES` 전처리기 기호를 정의했을 때만 WASM 모듈에 들어갑니다. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour`에 `Instantiate`, `AddComponent`, `GetComponent` 지원을 추가했으며, CVR 입력 API와 FileStorage 폴더 생성 기능도 도입했습니다. |
| Preview.13-WASM.17 | 20940079 | VR 입력과 FileStorage의 파일 처리 중 발생하는 nullptr 문제를 해결했습니다. |
| Preview.13-WASM.18 | 21097861 | `GraphicsBuffer`, `GeometryUtility`, `CVRCamera`를 바인딩하고 콘텐츠 컨텍스트에 따라 적용되는 스크립팅 전처리기 기호를 추가했습니다. |
| Preview.13-WASM.18.1 | 없음 | Newtonsoft.Json 어셈블리 간 충돌을 해결했습니다. |
| Preview.16-WASM.18.1 | 없음 | Unity 2022 계열에서 업로드가 제대로 되지 않던 문제를 해결했습니다. |
| Preview.16-WASM.19 | 없음 | `Unity.Mathematics`를 추가하고 여러 partial 선언에 걸친 타입을 직렬화할 수 있도록 했으며, 비헤이비어에서 리플렉션 의존성을 없앴습니다. |
| Preview.16-WASM.20 | 없음 | WasmBehaviour로 이어지는 상속 계층의 처리와 리플렉션을 쓰지 않는 `Object.Instantiate` 호출을 바로잡았습니다. |
| Preview.16-WASM.20.1 | 없음 | 게임 이벤트 처리 문제를 해결했습니다. |
| Preview.16-WASM.20.2 | 없음 | WasmBehaviour의 모든 이벤트에 수정 사항을 적용했습니다. |
| Preview.16-WASM.21 | 없음 | 직렬화 방식을 개편하면서 테스트 프레임워크를 추가했으며, WasmBehaviour에 있는 UnityEvent도 직렬화할 수 있게 됐습니다. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API 도입** Username과 UserId에 접근할 때 User-Identity 권한을 확인하도록 했습니다. 핸들 관리 방식을 개편하고 스크립트 실행 중단 기준을 연료에서 에포크로 바꿨습니다. |
| Preview.27-WASM.23 | 22724834 | 프롭에서 충돌 제외 레이어를 다룰 수 있는 API를 추가했습니다. |
| Preview.27-WASM.24 | 22727107 | 컨텍스트 조회용 `WasmUtils` API를 도입했으며, 바인딩 예외는 Unity 쪽 로그에도 기록합니다. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer에 `IgnoreCollision`, `SetHeadHiddenCamera`, `Respawn`을 추가했습니다. WorldSettings API를 도입하면서 사용하지 않는 FileStorage 권한 스텁도 제거했습니다. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer에 `SetPositionAndRotation`과 `SignalDiscontinuity`를, Networking에는 서버 시간을 다루는 메서드를 추가했습니다. |
| Preview.27-WASM.27 | 22810120 | **기존 소스 수정 필요** CVR API에서 속성으로 읽던 값을 `Get*()` 메서드로 가져오도록 바뀌었습니다. `CVR.Avatar` 바인딩을 사용할 수 있게 됐으며 Username은 User-Identity 권한 없이 읽을 수 있습니다. |
| Release-WASM.28 | 없음 | **Release 표기를 사용한 첫 WASM CCK** 모든 예외를 `ScriptException`으로 감싸 소스 파일과 줄 번호, 문제가 된 줄의 미리 보기, 프레임별 호출 스택을 함께 제공합니다. 런타임 모듈 버전은 0.0.65에서 0.0.66으로 올렸습니다. |
| Release-WASM.29 | 없음 | 코드가 많은 프로젝트에서도 예외 처리가 동작하도록 수정했으며, 런타임 모듈 버전은 0.0.66에서 0.0.67로 올렸습니다. |
| Release-WASM.30 | 없음 | Unity 수학 타입의 동작을 바로잡으면서 런타임 모듈 버전을 0.0.67에서 0.0.68로 올렸습니다. |
| Release-WASM.31 | 23402374 | **.28 이후 첫 바인딩 목록 변경** `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`와 `RequireComponent` 특성을 바인딩했습니다. 대상 Behaviour의 속성에 연결된 Unity 이벤트를 다시 연결하는 방식을 개편했으며, 런타임 모듈 버전은 0.0.68에서 0.0.71로 올렸습니다. |
| Release-WASM.32 | 없음 | **CCK 기본 버전 4.0.0에서 4.0.1로 변경** 직렬화기를 개편해 Unity의 가짜 null을 올바르게 처리하고 참조에 `.Value` 래퍼를 붙입니다. 새 프리뷰 파일명 생성 기능에 `PreviewNumber`를 사용하며, `CVRLineRendererHelper`의 `[AddComponentMenu]` 레이블도 바로잡았습니다. 런타임 모듈 버전은 0.0.71에서 0.0.72로 올렸습니다. |
| Release-WASM.33 | 없음 | **긴급 수정** 직렬화 중 null 요소를 만나면 `return`으로 종료하지 않고 `continue`로 다음 요소를 처리합니다. 이전에는 목록이 null 요소에서 잘려 별도 알림 없이 저장 데이터가 손상됐습니다. 빌드 프로세서는 대상별로 직렬화하던 방식에서 각 `WasmBehaviour`를 한 번씩 미리 직렬화해 딕셔너리에 저장하는 방식으로 바뀌었습니다. 변경 범위는 CCK 에디터에 한정되며 런타임 모듈 버전은 0.0.72를 유지합니다. |
| Release-WASM.34 | 없음 | `WasmBehaviour`를 직렬화한 뒤에도 `AnimationCurve`와 `Gradient` 참조가 유지됩니다. 런타임 모듈 버전은 0.0.72에서 0.0.73으로 올렸습니다. |
| Release-WASM.35 | 없음 | 파일명에 `4.0.1`을 넣기 시작했습니다. 빌드 프로세서는 참조 재지정이 끝날 때까지 원본 컴포넌트를 유지합니다. UnityEvent의 필드 인덱스 처리도 바로잡았습니다. |
| Release-WASM.36 | 없음 | **기존 소스 수정 필요** `LocalPlayer`에서 이동 관련 멤버 약 140개가 새 `LocalPlayer.CharacterController` API로 옮겨졌으며, 런타임 모듈 버전은 0.0.75입니다. |
| Release-WASM.38 | 없음 | **기존 소스 수정 필요** `BufferReaderWriter`가 `BufferReader`와 `BufferWriter`로 나뉘면서 네트워크 전송 형식도 바뀌었습니다. 네트워크 한도는 네 배로 늘었고, 카메라 렌더링 콜백을 추가했으며 `GetComponent(string)`은 제거했습니다. 런타임 모듈 버전은 0.0.81입니다. |
| 4.0.2 Preview.1 | 24425111 | CCK가 4.0.2로 올라가면서 파일명에 `CCK_WASM_`을 붙였습니다. TMP 드롭다운과 입력 필드, UGUI의 `Selectable`, `Slider`, `Toggle`을 바인딩했으며, 기존 `LocalPlayer` 호스트 함수를 제거했습니다. `CVRContentPlacard`를 추가하고 FileStorage의 파일 접근 및 조회를 개선했습니다. |
| 4.0.2 Preview.2 | 25082814 | CCK에만 적용된 변경입니다. 바이너리 씬의 조명 데이터도 복제할 수 있어 이제 Force Text로 직렬화하지 않은 씬도 월드 빌드에 사용할 수 있습니다. |
| 4.0.2 Preview.3 | 25084587 | **바인더 재구현으로 기존 빌드와 호환되지 않음** 월드 링커와 프롭 링커를 나누고 모든 호스트 함수의 이름을 바꿨습니다. UTF-8 문자열, 버전 정보가 포함된 핸들, 실행 시간에 따른 연산 예산, 가드와 CVR에서 빌드한 Wasmtime 바인딩을 도입했습니다. 이전에 업로드한 콘텐츠는 다시 빌드해야 합니다. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **프롭과의 호환성 변경** `GameObject.AddComponent`는 이제 월드에서만 사용할 수 있으며, 다시 바인딩한 `RenderParams`도 월드 전용입니다. 오브젝트 인수가 있는 `TriggerScriptEvent` 호출을 수정했으며, 런타임 모듈 버전은 0.0.86입니다. |
| 4.0.3-Preview.2-WASM | 기록 없음 | CCK는 4.0.3으로 올라갔지만 바인딩은 그대로입니다. 얼굴 추적에 표정 항목과 유효성 검사를 도입하고 Animator의 Update Mode 검사와 Parameter Stream 타입을 추가했습니다. WASM 빌드 오류 감지를 강화했으며 FileStorage는 CCK에 포함된 코드만 다시 구현했습니다. 런타임 모듈 버전은 0.0.86을 유지합니다. |

`Preview.27-WASM.2x` 계열은 모두 Steam의 `feature_wasm` 브랜치에서 배포했으며, 그 전 빌드는 이 브랜치로 통합하기 전에 나왔습니다. API 설계는 여전히 진행 중이었지만 `Release-WASM.28`부터는 패키지 파일명에서 프리뷰를 뜻하는 `Preview.N` 접두사를 뺐습니다(`CCK_4.0.0_Release-WASM.28.unitypackage`). Release-WASM.35부터 파일명에 `4.0.1`을 넣었고, 4.0.2 계열에서는 다시 프리뷰로 표기해 먼저 `CCK_WASM_4.0.2_Preview.N.unitypackage`, 이후 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` 형식을 사용했습니다. Release-WASM.34부터는 개발자 변경 기록이 게시되지 않아 패키지 내용만으로 정리했으며, 보관 기록에 `Release-WASM.37` 패키지는 없습니다.

## 새 CCK 패키지가 없는 클라이언트 빌드 [#client-builds-without-a-cck]

아래 `feature_wasm` 클라이언트 빌드는 새 CCK 패키지 없이 발표됐으며, CCK 열에는 각 빌드와 함께 쓰도록 안내한 패키지를 적었습니다.

| 공지 날짜 | 빌드 ID | CCK | 변경 사항 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM 설정 로그를 정리하고 Wine과 Proton에서 캐시의 모듈을 불러오는 실험 기능을 추가했습니다. WasmBehaviour 인스턴스를 만들지 못해도 VM 전체를 끄지 않고 해당 비헤이비어만 비활성화합니다. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | 배열, 리스트, 열거형, WasmBehaviour를 Unity와 같은 수준으로 직렬화할 수 있습니다. 이제 WasmBehaviour는 `partial`로 선언한 뒤 다시 컴파일해야 합니다. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers`가 목록 끝에 로컬 플레이어를 잘못 덧붙이던 동작을 바로잡았습니다. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | `Object.Instantiate`를 호출할 때마다 컴포넌트와 UnityEvent 필터를 적용합니다. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | 스크립트 컨텍스트 시스템에서 컴포넌트 수천 개를 래퍼로 감쌀 때 발생하던 심각한 성능 저하를 해결했습니다. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | 메서드에 인수로 넘긴 오브젝트가 필요한 범위에 속하는지 확인합니다. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 생성자나 `Object.Instantiate`를 통해 런타임에 생성된 Unity 오브젝트를 콘텐츠와 함께 제거합니다. 같은 날 배포된 두 번째 빌드에서는 이 처리에 `.materials`와 `.mesh`를 포함했습니다. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | 멤버 단위로 바인딩 권한을 재정의할 수 있게 됐습니다. 소유자 컨텍스트가 Any인 경우의 `GetComponent` 바인딩을 바로잡고, 읽기 전용 `Transform`과 `Camera` 바인딩을 Any 범위에서도 사용할 수 있도록 했습니다. |
| 2026-05-15 | 23246067 | Release-WASM.30 | 최신 나이틀리 빌드의 변경 사항을 반영했습니다. |
| 2026-05-25 | 23391138 | Release-WASM.30 | 최신 나이틀리 빌드와 동기화하고 VM에서 오브젝트를 인덱스에 매핑하는 속도를 높였습니다. |
| 2026-06-19 | 23814647 | Release-WASM.34 | 최신 안정 빌드의 변경 사항을 반영했습니다. |
| 2026-06-30 | 23975742 | Release-WASM.34 | 최신 안정 빌드의 변경 사항을 반영했습니다. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 공개 스크립팅 브랜치의 변경 사항을 반영했습니다. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | GS2로 빌드한 버전이므로 다른 브랜치의 플레이어와 같은 인스턴스에 입장할 수 없습니다. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | develop의 최신 변경 사항(GS2)을 적용해 다시 빌드한 버전으로, Unity 시작 화면이 표시됩니다. |
| 2026-11-24 | 공지에 없음 | 4.0.2 Preview.3-Wasm.44 | GS2를 위해 `public-scripting`과 동기화했습니다. 4.0.2에서 바인더가 바뀌기 전에 빌드한 콘텐츠는 다시 빌드해야 합니다. |
| 2026-11-27 | 공지에 없음 | 4.0.2 Preview.3-Wasm.44 | 최신 나이틀리 빌드와 동기화했으며, 클라이언트를 Unity 6으로 업그레이드하면서 빠진 항목은 임시 Unity 2022 WASM 바인딩으로 제공합니다. |

## 변경 기록의 출처 [#notes]

**개발자 공지** 부분은 빌드 배포 당시 CVR 비공개 테스트 채널에 올라온 공지를 인용합니다. WASM CCK 자체에는 공식 변경 기록 파일이 없으므로, 배포 순서대로 변경 사항을 확인할 수 있는 원본 기록은 이 공지뿐입니다.

**[확인됨]**, **[공지에 없음]**, **[정정]**은 개발자 공지에서 인용한 내용이 아니라 배포된 빌드와 현재 게임 빌드를 살펴 확인한 내용에 붙이는 표시입니다. 공지와 빌드가 서로 다르면 실제 빌드를 기준으로 기록하고 차이도 명시합니다. Steam 브랜치 키는 의도적으로 생략했으며, 브랜치 이름(`WASM`, `NAK`, `feature_wasm`)과 빌드 ID는 원래 표기대로 실었습니다.

## 관련 문서 [#related]

여러 차례 개편을 거쳐 정리된 현재 API의 사용 규칙은 [API 규칙](../api-conventions.md)에, 현재 런타임의 구성은 [아키텍처](../architecture.md)에 나와 있습니다. [검증기](../validator.mdx)에 스크립트를 넣으면 현재 바인딩 목록을 기준으로 바로 확인할 수 있습니다.
