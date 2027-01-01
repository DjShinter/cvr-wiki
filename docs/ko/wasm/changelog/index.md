---
title: WASM CCK 변경 기록
description: 첫 테스트 프리뷰부터 4.0.3-Preview.2-WASM까지 배포된 패키지와 대조해 정리한 CVR WASM CCK의 전체 변경 기록입니다.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

비공개 테스트 브랜치에서 출시한 CVR WASM CCK의 모든 빌드를 정리했습니다. `Preview.N-WASM.M`과 `Release-WASM.M` 계열부터 `4.0.2 Preview.N` 및 `4.0.3` 계열까지 다루며, 최신 빌드는 `4.0.3-Preview.2-WASM`입니다. 4.0.2 Preview.3에서 바인더를 재구현하면서 이전에 빌드한 콘텐츠와의 호환성이 깨졌으므로 업그레이드 전에 해당 버전의 변경 내용을 확인해야 합니다.

각 항목에는 개발자가 발표한 변경 사항과 Steam 빌드 ID(있는 경우)를 기록했습니다. Steam 브랜치 키를 가리고 브랜치 이름과 빌드 ID를 유지했습니다. **[확인됨]** 또는 **[공지에 없음]**으로 표시한 내용은 패키지의 실제 구성과 개발자 채팅 공지를 비교해 확인한 사항입니다.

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
| Preview.11.WASM.1 | 없음 | 최초 배포입니다. WASM 모듈을 자동으로 다운로드하며 `[ExternallyVisible]`로 WASM 메서드를 호출할 수 있습니다. |
| Preview.11-WASM.2 | 없음 | 로컬 테스트와 Play Mode 테스트를 수정하고 WasmBehaviour를 만드는 메뉴 항목을 추가했습니다. |
| Preview.11-WASM.3 | 없음 | Interactable과 WASM 사이의 양방향 메서드 호출이 정상적으로 동작합니다. |
| Preview.11-WASM.4 | 20022802 | develop의 변경 사항을 반영하고 `WasmScriptingBridge`의 초기화를 수정했습니다. |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` 이벤트가 전달되며 LocalPlayer에 `GetPosition/GetRotation`을 추가했습니다. |
| Preview.11-WASM.6 | 없음 | 월드 빌드 과정에서 라이트맵 데이터가 손상되는 문제를 해결했습니다. 프로젝트 디스크립터를 추가했으며 Linux를 지원할 가능성이 생겼습니다. |
| Preview.12-WASM.8 | 없음 | `CCKWasmProjectDescriptor` 컴포넌트가 배포 패키지에 들어갔습니다. WASM 빌드의 상세 로그를 켜고 끌 수 있습니다. |
| Preview.12-WASM.9 | 없음 | 바인더 연결 코드를 새로 생성했습니다. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer의 `Get/Set` 속성을 추가하고 소스 생성기를 수정했습니다. |
| Preview.12-WASM.12 | 없음 | 포털 이벤트와 `CustomRenderTexture`, `Texture2DArray`, `Texture3D` 바인딩을 추가했습니다. WasmBehaviour 초기화에 리플렉션이 필요 없어졌습니다. |
| Preview.12-WASM.13 | 20599241 | `List<Object>`와 `List<WasmBehaviour>`의 직렬화 오류를 수정했습니다. |
| Preview.12-WASM.14 | 20599241 | **권한 시스템 도입**. 바인딩 예외를 VM으로 전달하고 구조체를 직렬화할 수 있게 됐습니다. |
| Preview.12-WASM.15 | 없음 | `UNITY_EDITOR_ATTRIBUTES` 전처리기 기호를 정의한 경우에만 에디터 특성이 WASM 모듈에 포함됩니다. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour`에서 `Instantiate`, `AddComponent`, `GetComponent`를 지원합니다. CVR 입력 API와 FileStorage의 폴더 생성 기능을 추가했습니다. |
| Preview.13-WASM.17 | 20940079 | VR 입력 오류와 FileStorage의 파일 처리 중 nullptr 문제가 발생하던 부분을 수정했습니다. |
| Preview.13-WASM.18 | 21097861 | `GraphicsBuffer`, `GeometryUtility`, `CVRCamera` 바인딩을 추가했습니다. 콘텐츠 컨텍스트별 스크립팅 전처리기 기호를 도입했습니다. |
| Preview.13-WASM.18.1 | 없음 | Newtonsoft.Json 어셈블리 충돌을 해결했습니다. |
| Preview.16-WASM.18.1 | 없음 | Unity 2022 계열 버전에서 발생하는 업로드 오류를 수정했습니다. |
| Preview.16-WASM.19 | 없음 | `Unity.Mathematics`를 추가했습니다. 여러 partial 선언으로 구성된 타입을 직렬화할 수 있으며 비헤이비어에 리플렉션이 필요 없습니다. |
| Preview.16-WASM.20 | 없음 | WasmBehaviour까지 이어지는 상속 계층과 리플렉션 없이 동작하는 `Object.Instantiate`를 수정했습니다. |
| Preview.16-WASM.20.1 | 없음 | 게임 이벤트 오류를 수정했습니다. |
| Preview.16-WASM.20.2 | 없음 | WasmBehaviour 이벤트 전체를 수정했습니다. |
| Preview.16-WASM.21 | 없음 | 직렬화를 개편하고 테스트 프레임워크를 추가했습니다. WasmBehaviour의 UnityEvent도 직렬화할 수 있습니다. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API 도입**. Username과 UserId에 User-Identity 권한이 필요해졌습니다. 핸들 관리 방식을 개편하고 연료 기반 실행 중단을 에포크 기반으로 바꿨습니다. |
| Preview.27-WASM.23 | 22724834 | 프롭의 충돌 제외 레이어 설정 API를 추가했습니다. |
| Preview.27-WASM.24 | 22727107 | 컨텍스트를 조회하는 `WasmUtils` API를 추가했습니다. Unity 측에서 바인딩 예외를 로그에 기록합니다. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer의 `IgnoreCollision`, `SetHeadHiddenCamera`, `Respawn`을 추가했습니다. WorldSettings API를 도입하고 쓰이지 않던 FileStorage 권한 스텁을 제거했습니다. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer의 `SetPositionAndRotation`, `SignalDiscontinuity`를 추가했습니다. Networking에 서버 시간 관련 메서드를 추가했습니다. |
| Preview.27-WASM.27 | 22810120 | **기존 소스 수정 필요**. CVR API의 속성이 `Get*()` 메서드로 변경됐습니다. `CVR.Avatar` 바인딩이 활성화됐으며 Username을 User-Identity 권한 없이 가져올 수 있습니다. |
| Release-WASM.28 | 없음 | **Release로 표기한 최초의 WASM CCK**. 모든 예외를 `ScriptException`으로 감싸고 소스 파일과 줄 번호, 오류가 발생한 줄의 미리 보기, 프레임별 호출 스택을 제공합니다. 런타임 모듈을 0.0.65에서 0.0.66으로 업데이트했습니다. |
| Release-WASM.29 | 없음 | 코드 분량이 많은 프로젝트에서 예외 처리가 동작하지 않는 문제를 수정했습니다. 런타임 모듈은 0.0.66에서 0.0.67로 변경됐습니다. |
| Release-WASM.30 | 없음 | Unity 수학 타입이 제대로 동작하지 않는 문제를 수정했습니다. 런타임 모듈은 0.0.67에서 0.0.68로 변경됐습니다. |
| Release-WASM.31 | 23402374 | **.28 이후 최초의 바인딩 목록 변경**. `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` 및 `RequireComponent` 특성의 바인딩을 추가했습니다. 대상 Behaviour의 속성에 대한 Unity 이벤트 재연결 방식을 개편했습니다. 런타임 모듈은 0.0.68에서 0.0.71로 변경됐습니다. |
| Release-WASM.32 | 없음 | **CCK 기본 버전이 4.0.0에서 4.0.1로 변경**. 직렬화기를 전면 개편해 Unity의 가짜 null을 올바르게 처리하며 참조에는 `.Value` 래퍼가 붙습니다. 프리뷰 파일명 생성 기능(`PreviewNumber`)을 새로 추가하고 `CVRLineRendererHelper`의 `[AddComponentMenu]` 레이블을 수정했습니다. 런타임 모듈은 0.0.71에서 0.0.72로 변경됐습니다. |
| Release-WASM.33 | 없음 | **긴급 수정**. 직렬화기에서 null을 만났을 때 `return`하던 부분을 `continue`로 바꿨습니다. 이전에는 null 요소 이후의 리스트 내용이 잘려 아무런 알림 없이 저장 데이터가 손상됐습니다. 빌드 프로세서에서 대상마다 직렬화하는 대신 각 `WasmBehaviour`를 한 번씩 미리 직렬화해 딕셔너리에 저장합니다. CCK 에디터에만 해당하는 수정이며 런타임 모듈은 0.0.72 그대로입니다. |
| Release-WASM.34 | 없음 | `AnimationCurve`와 `Gradient` 참조가 `WasmBehaviour`를 직렬화한 뒤에도 보존됩니다. 런타임 모듈은 0.0.72에서 0.0.73으로 변경됐습니다. |
| Release-WASM.35 | 없음 | 파일명의 버전 표기가 `4.0.1`로 바뀌었습니다. 빌드 프로세서가 참조 재지정을 마칠 때까지 원래 컴포넌트를 유지합니다. UnityEvent의 필드 인덱스 오류를 수정했습니다. |
| Release-WASM.36 | 없음 | **기존 소스 수정 필요**. `LocalPlayer`의 이동 관련 멤버 약 140개가 새로운 `LocalPlayer.CharacterController` API로 이동했습니다. 런타임 모듈은 0.0.75입니다. |
| Release-WASM.38 | 없음 | **기존 소스 수정 필요**. `BufferReaderWriter`를 `BufferReader`와 `BufferWriter`로 분리하고 네트워크 전송 형식을 변경했습니다. 네트워크 한도가 4배로 늘었으며 카메라 렌더링 콜백을 추가하고 `GetComponent(string)`을 제거했습니다. 런타임 모듈은 0.0.81입니다. |
| 4.0.2 Preview.1 | 24425111 | CCK 버전은 4.0.2이며 파일명에 `CCK_WASM_`이 들어갑니다. TMP의 드롭다운과 입력 필드, UGUI의 `Selectable`, `Slider`, `Toggle` 바인딩을 추가했습니다. 이전 `LocalPlayer` 호스트 함수를 제거했습니다. `CVRContentPlacard`를 추가하고 FileStorage의 보호 기능을 강화했습니다. |
| 4.0.2 Preview.2 | 25082814 | CCK만 변경됐습니다. 바이너리 씬의 조명 데이터를 복제할 수 있어 월드 빌드에 Force Text 직렬화 방식이 필요 없습니다. |
| 4.0.2 Preview.3 | 25084587 | **바인더 재구현으로 호환성 변경**. 월드와 프롭에서 쓰는 바인딩을 분리하고 모든 호스트 함수의 이름을 변경했습니다. UTF-8 문자열, 버전이 지정된 핸들, 연산 시간 한도, 가드 및 CVR에서 빌드한 Wasmtime 바인딩을 도입했습니다. 기존에 업로드한 콘텐츠는 다시 빌드해야 합니다. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **프롭의 호환성 변경**. `GameObject.AddComponent`가 월드 전용으로 바뀌었습니다. `RenderParams`를 다시 제공하며 월드에서만 사용할 수 있습니다. 오브젝트를 인수로 넘기는 `TriggerScriptEvent` 호출을 수정했습니다. 런타임 모듈은 0.0.86입니다. |
| 4.0.3-Preview.2-WASM | 기록 없음 | CCK 버전은 4.0.3이며 바인딩 변경 사항은 없습니다. 얼굴 추적의 표정 항목과 유효성 검사, Animator의 Update Mode 검사, 새로운 Parameter Stream 타입을 추가했습니다. WASM 빌드 오류 처리를 강화하고 CCK에 포함된 FileStorage 코드만 재구현했습니다. 런타임 모듈은 0.0.86 그대로입니다. |

`Preview.27-WASM.2x` 계열 빌드는 모두 Steam의 `feature_wasm` 브랜치에서 출시됐습니다. 그 이전 빌드는 이 브랜치로 통합되기 전에 출시됐습니다. `Release-WASM.28`부터 파일명에서 `Preview.N` 접두사를 제거했습니다(`CCK_4.0.0_Release-WASM.28.unitypackage`). API는 아직 설계 중이었지만 이름에서 프리뷰 표기를 뺀 최초의 빌드입니다. Release-WASM.35부터 파일명에 `4.0.1`이 들어갑니다. 4.0.2 계열에서는 프리뷰 표기를 되살려 `CCK_WASM_4.0.2_Preview.N.unitypackage`, 이후에는 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` 형식을 사용했습니다. Release-WASM.34 이후에는 개발자 변경 기록이 발표되지 않았으므로 각 항목은 전적으로 패키지의 내용을 토대로 작성했습니다. 보관된 패키지 중에 `Release-WASM.37`은 없습니다.

## 새 CCK 패키지 없이 배포된 클라이언트 빌드 [#client-builds-without-a-cck]

다음 `feature_wasm` 클라이언트 빌드는 새 CCK 패키지 없이 공지됐습니다. CCK 열에는 해당 클라이언트와 함께 쓰도록 마련된 패키지를 표시합니다.

| 공지 날짜 | 빌드 ID | CCK | 변경 사항 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM 초기 설정 로그를 정돈했습니다. Wine과 Proton에서 캐시로부터 모듈을 로드하는 실험 기능을 추가했습니다. WasmBehaviour의 인스턴스 생성에 실패하면 VM 전체 대신 해당 비헤이비어만 비활성화됩니다. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Unity와 같은 수준으로 배열, 리스트, 열거형, WasmBehaviour를 직렬화할 수 있습니다. 이제 WasmBehaviour를 `partial`로 선언하고 다시 컴파일해야 합니다. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers`가 로컬 플레이어를 목록 끝에 잘못 추가하던 문제를 수정했습니다. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | `Object.Instantiate`를 호출할 때마다 컴포넌트와 UnityEvent를 필터링합니다. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | 스크립트 컨텍스트 시스템에서 컴포넌트 수천 개를 래퍼로 감쌀 때 속도가 크게 떨어지던 문제를 수정했습니다. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | 메서드 인수로 전달한 오브젝트가 올바른 범위에 속하는지 검사합니다. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 런타임에 생성한 Unity 오브젝트(생성자 또는 `Object.Instantiate` 사용)가 콘텐츠와 함께 제거됩니다. 같은 날 두 번째로 나온 빌드에서는 `.materials`와 `.mesh`에서 생성되는 오브젝트에도 이를 적용했습니다. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | 멤버별로 바인딩 권한을 재정의할 수 있습니다. 소유자 컨텍스트가 Any일 때의 `GetComponent` 바인딩을 수정했습니다. 읽기 전용 `Transform`과 `Camera` 바인딩을 Any 범위에 허용했습니다. |
| 2026-05-15 | 23246067 | Release-WASM.30 | 최신 나이틀리 빌드를 반영했습니다. |
| 2026-05-25 | 23391138 | Release-WASM.30 | 최신 나이틀리 빌드를 반영하고 VM의 오브젝트와 인덱스 간 매핑 속도를 높였습니다. |
| 2026-06-19 | 23814647 | Release-WASM.34 | 최신 안정 빌드를 반영했습니다. |
| 2026-06-30 | 23975742 | Release-WASM.34 | 최신 안정 빌드를 반영했습니다. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 공개 스크립팅 브랜치와 동기화했습니다. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | GS2로 빌드했으므로 다른 어떤 브랜치의 플레이어와도 같은 인스턴스에 입장할 수 없습니다. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | develop의 최신 변경 사항(GS2)을 반영해 재빌드했습니다. Unity 시작 화면이 표시됩니다. |
| 2026-11-24 | 공지에 없음 | 4.0.2 Preview.3-Wasm.44 | GS2에 맞춰 `public-scripting`과 동기화했습니다. 4.0.2의 바인더 변경 전에 빌드한 콘텐츠는 다시 빌드해야 합니다. |
| 2026-11-27 | 공지에 없음 | 4.0.2 Preview.3-Wasm.44 | 최신 나이틀리 빌드와 동기화했습니다. 클라이언트를 Unity 6으로 업그레이드하면서 제거된 항목은 모두 임시 Unity 2022 WASM 바인딩으로 제공합니다. |

## Public-scripting 클라이언트 빌드 [#public-scripting-client-builds]

다음 `public-scripting` 클라이언트 빌드는 새 CCK 패키지나 개발자 공지 없이 출시됐습니다. 따라서 각 항목에는 게임 빌드 자체의 동작이 어떻게 달라졌는지 기록했습니다.

### 2027-01-01 [#2027-01-01]

빌드 27823568에서도 WASM API는 그대로이며 CCK 4.0.3-Preview.2-WASM을 사용합니다. [2026.6.1 오디오 수정 사항](/releases/2026-6-0#hotfix-202661)을 참고하세요.

### 2026-12-31 [#2026-12-31]

빌드 27800895, CCK 4.0.3-Preview.2-WASM과 함께 사용합니다. 바인딩 변경 사항은 없습니다. 이제 아바타와 프롭의 스크립트를 필터링하도록 설정한 클라이언트에서는 Scripts 콘텐츠 필터가 WASM 스크립트도 제거합니다. 아바타 지점의 값을 가져오는 메서드는 원격 플레이어의 Lookalike를 기준으로 값을 반환합니다. [4.0.3 빌드](./4-0-3.md#game-build-27800895)에서 자세히 설명합니다.

### 2026-12-20 [#2026-12-20]

빌드 27542724, CCK 4.0.3-Preview.2-WASM과 함께 사용합니다. `AudioSource.SetSpatializerFloat`의 바인딩이 제거됐으며 `priority`와 `spatialize`의 설정자는 월드 전용으로 바뀌었습니다. [4.0.3 빌드](./4-0-3.md#game-build-27542724)에서 자세히 설명합니다.

## 변경 기록의 출처 [#notes]

**개발자 공지** 부분에서는 각 빌드가 출시될 당시의 CVR 비공개 테스트 채널 공지를 그대로 인용합니다. WASM CCK의 공식 변경 기록 파일은 따로 제공되지 않으므로 이 공지가 유일한 시간순 기록입니다.

**[확인됨]**, **[공지에 없음]**, **[정정]** 표시는 개발자 공지가 아닌 배포 빌드와 현재 게임 빌드를 조사해 알아낸 사항을 뜻합니다. 공지 내용과 실제 빌드가 일치하지 않으면 빌드를 기준으로 기록하고 차이가 있음을 명시했습니다. Steam 브랜치 키는 의도적으로 제외했습니다. 브랜치 이름(`WASM`, `NAK`, `feature_wasm`)과 빌드 ID는 유지했습니다.

## 관련 문서 [#related]

여러 차례의 개편을 거친 현재 API는 [API 규칙](../api-conventions.md)에, 현재 런타임의 구성은 [WASM 스크립트 실행 방식](../architecture.md)에 설명돼 있습니다. [검증기](../validator.mdx)에서는 현재 바인딩 목록을 기준으로 직접 스크립트를 검사할 수 있습니다.
