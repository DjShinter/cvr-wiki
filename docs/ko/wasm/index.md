---
title: WASM 스크립팅
description: ChilloutVR에서 C# 스크립트를 Wasmtime 샌드박스의 WebAssembly 모듈로 실행하는 방식을 설명하고, 런타임 구조, 스크립트 작성, 권한, API 레퍼런스, 예제 문서를 안내합니다.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR은 내장 Wasmtime 런타임에서 C# 스크립트를 WebAssembly 모듈로 실행합니다. CCK는 .NET 10 프리뷰의 NativeAOT 빌드 도구 모음과 WASI SDK 25로 스크립트를 컴파일합니다. 클라이언트는 콘텐츠 루트마다 모듈 하나를 불러오므로 월드, 프롭, 아바타 하나당 모듈 하나가 로드됩니다. 월드에서는 전체 API를 사용할 수 있습니다. 프롭과 아바타에서 제공되는 API에는 오브젝트 생성, 전역 설정, 월드 서비스가 빠져 있습니다.

이 섹션의 모든 문서는 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 2026-11-28자 public-scripting 게임 빌드(빌드 27001621)를 기준으로 합니다.

> WASM 콘텐츠는 이미 안정 버전을 따라가는 public-scripting 브랜치와 public-nightly 브랜치에서 실행할 수 있습니다. 이 콘텐츠를 빌드하는 WASM CCK는 아직 비공개 테스트 중입니다. WASM은 CVR의 Lua 스크립팅을 대체할 예정이며, 제공되는 API와 빌드 도구 모음은 CCK 릴리스마다 계속 바뀌고 있습니다.

## 월드, 프롭, 아바타 스크립트

| | 월드 | 프롭 | 아바타 |
| --- | --- | --- | --- |
| 호스트 링커 | 월드 링커 | 프롭 링커 | 프롭 링커 |
| 호출당 연산 한도 | 10~200 ms | 2~50 ms | 2~50 ms |
| 오브젝트 생성(`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | 가능 | 불가 | 불가 |
| 전역 렌더링, 물리, 시간 및 품질 설정 | 가능 | 불가 | 불가 |
| `Input`, 컴퓨트 셰이더, `Graphics` | 가능 | 불가 | 불가 |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | 가능 | 불가 | 불가 |
| Player, Prop, Portal, Networking, LocalPlayer API | 가능 | 가능 | 접근 검사가 없는 멤버만 가능(접근자와 `Networking`) |
| 접근 검사가 있는 Unity 멤버(`transform.position`을 비롯한 거의 모든 멤버) | 가능 | 검사에서 허용하는 대상에만 가능 | 호출 시 예외 발생 |
| 소유자 컨텍스트 | `Any` | 소환한 플레이어는 `Self`, 그 외에는 `Other` | 이 빌드에서는 `None` |

프롭이나 아바타에서 월드 전용 API를 호출하는 코드는 컴파일되고 로드되지만, 실제 호출은 아무 동작도 하지 않습니다. 아바타에는 제약이 더 많습니다. 현재 게임 빌드에서 아바타 스크립트는 접근 검사를 거치는 멤버를 호출할 때마다 예외를 발생시킵니다. Unity 멤버 중에서는 `Debug.Log*`, `Object.ToString`, `Object.GetHashCode`를 제외한 모든 멤버가 여기에 해당합니다. 바인딩된 멤버 중 아바타에서 동작하는 것은 약 137개이며, 대부분 CVR 접근자입니다. 자세한 내용은 [WASM 런타임 구조](architecture.md)와 [권한](permissions.md)을 참고하세요.

프롭 스크립트를 작성한다면 [프롭 스크립팅 가이드](/wasm/prop-scripting/)부터 읽어 보세요. 프롭에서 호출할 수 있는 API, 플레이어 시점에서 조준하고 레이캐스트하는 법, 클릭을 읽는 법, 오류 없이 아무 동작도 하지 않는 호출을 설명합니다.

## 코드를 작성하기 전에

Unity 멤버 중에는 바인딩되지 않은 것도 있습니다. 바인딩이 없거나 월드 전용인 멤버를 호출해도 빌드는 성공합니다. 호출 결과로 `0`, `false`, 영벡터 또는 `null`이 아니지만 처음 사용하면 실패하는 핸들을 반환할 수 있으며, 어느 경우에도 오류가 로그에 남지 않습니다. 멤버를 사용하기 전에 [타입 레퍼런스](/wasm/api/types/)나 [바인딩 목록](/wasm/api/bindings-surface/)에서 해당 멤버를 확인하세요. Unity에서 평소와 같이 동작한다고 가정하기 전에 작업 중인 콘텐츠 유형의 문서도 읽어 보세요. 아래 표에는 사람과 AI 도구가 자주 틀리는 내용을 모았습니다.

| 질문 | 현재 게임 빌드에서의 동작 |
| --- | --- |
| 프롭에서 마우스나 키보드 입력을 읽을 수 있나요? | `UnityEngine.Input`은 월드 전용입니다. 대신 `CVR.CVRInput`을 읽으세요. 데스크톱에서는 왼쪽 마우스 버튼이 `InteractRight`, 오른쪽 마우스 버튼이 `GripRight`입니다. [CVR 입력](/wasm/api/cvr-input/)을 참고하세요. |
| `OnMouseDown`과 그 밖의 `OnMouse*` 이벤트가 발생하나요? | 어느 콘텐츠 유형에서도 발생하지 않습니다. [이벤트](/wasm/events/)를 참고하세요. |
| 프롭에서 레이캐스트를 할 수 있나요? | 가능합니다. `Physics` 쿼리는 `Ray` 오버로드와 `QueryTriggerInteraction`을 포함해 모두 프롭에 바인딩되어 있습니다. `Physics.gravity`를 설정하는 작업만 월드 전용입니다. |
| 프롭의 조준 기준은 무엇인가요? | `Camera.main`을 사용하세요(읽기만 가능). 이를 사용할 수 없으면 `LocalPlayer.PlayerObject.GetViewPoint()`를 대신 사용하세요. |
| 입력 코드는 어느 클라이언트에서 실행되나요? | 모든 클라이언트에서 스크립트를 실행합니다. 소환한 플레이어에게만 참인 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 조건으로 입력 처리를 제한하세요. |
| 프롭에서 오브젝트를 만들거나 컴포넌트를 추가할 수 있나요? | 프롭에서는 `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()`, 모든 텍스처 생성자가 스텁입니다. 필요한 것은 모두 프롭에 미리 넣어 두고 켜고 끄세요. `new MaterialPropertyBlock()`이나 `new Keyframe(...)`처럼 작은 값을 담는 오브젝트는 생성할 수 있습니다. |
| 아바타 스크립트에서는 무엇을 호출할 수 있나요? | 접근 검사가 없는 멤버만 호출할 수 있습니다. CVR 접근자(`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `CharacterController`의 접근자), `Networking`, `WasmUtils.GetOwnerContext`, `Debug.Log*`가 이에 해당합니다. 현재 게임 빌드에서 `transform.position`과 `SetActive`를 포함한 나머지 멤버를 호출하면 `WasmAccessDeniedException`이 발생합니다. `GetOwnerContext()`는 `None`을 반환하며 착용자 쪽에서 실행되는 스크립트가 보낸 메시지는 다른 클라이언트에 도달하지 않습니다. 다른 플레이어에게도 보여야 하거나 네트워크 통신이 필요한 로직은 아바타에 부착한 프롭에 넣으세요. [액세서리 토글](/wasm/examples/avatar/accessory-toggle/)을 참고하세요. |
| `Rigidbody.velocity`가 동작하나요? | 현재 게임 빌드에서는 동작하지 않습니다. CCK 모듈이 여전히 제공하는 Unity 2022 이름(`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` 외 약 110개)은 게임에서 빠졌고, `linearVelocity` 같은 Unity 6 이름도 바인딩되어 있지 않습니다. 월드에서도 호출 코드는 컴파일되지만 아무 동작 없이 기본값을 반환합니다. 속도를 읽으려면 `rb.GetPointVelocity(rb.worldCenterOfMass)`를 호출하고, 바꾸려면 `AddForce(..., ForceMode.VelocityChange)`를 사용하세요. [노출되지 않은 API](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds)를 참고하세요. |
| 스크립트에서 CVR Wheel Hub Controller를 제어할 수 있나요? | CCK 차량 컴포넌트에는 WASM 바인딩이 없어 직접 제어할 수 없습니다. Animator를 통해 컴포넌트에 입력을 전달하거나, CVR Parameter Stream으로 속력을 읽거나, `WheelCollider`를 직접 제어하세요. [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)를 참고하세요. |
| 월드에서 파일을 저장할 수 있나요? | 사용자가 `FileStorageApiAllowed`를 승인하면 `FileStorage`를 사용할 수 있습니다. 현재 게임 빌드에서는 파일을 만들 때 `FileStorageReadRawFiles`도 필요합니다. 에디터의 테스트 모드는 더 최신 저장소 코드를 실행하므로 이 문제가 드러나지 않습니다. [파일 저장소](/wasm/file-storage/#differences-in-the-current-game-build)를 참고하세요. |
| 나중에 들어온 플레이어도 이전 네트워크 메시지를 받나요? | 받지 않습니다. `Start`에서 소유자에게 현재 상태를 요청하세요. [네트워킹](/wasm/networking/)을 참고하세요. |

## 문서를 일반 텍스트로 읽기

문서 주소 끝에 `.md`를 붙이면 Markdown으로 읽을 수 있습니다. 예를 들어 https://cvr.wiki/wasm/events.md 또는 https://cvr.wiki/wasm/prop-scripting.md 를 열면 됩니다. 평소 주소에 `Accept: text/markdown` 헤더로 요청해도 같은 내용을 받을 수 있습니다. https://cvr.wiki/llms.txt 에서는 모든 페이지의 목록을 볼 수 있고, https://cvr.wiki/wasm/llms-full.txt 와 https://cvr.wiki/wasm/api/llms-full.txt 에서는 각 섹션 전체를 파일 하나로 읽을 수 있습니다. 사용 중인 도구가 렌더링된 문서의 요약만 반환하거나 코드 블록을 빠뜨릴 때 이 주소를 사용하세요.

## 문서 구성

### 시작하기

[빠른 시작](/wasm/quickstart/)을 따라 하면 5분 만에 "Hello, world!" 스크립트를 실행할 수 있습니다. AI 도구의 도움을 받으려면 [AI로 WASM 스크립트 작성하기](/wasm/ai-assisted-authoring/)를 읽고 [프롬프트 빌더](/wasm/prompt-builder/)를 사용하세요.

### 개념

| 문서 | 다루는 내용 |
| --- | --- |
| [API 규칙](/wasm/api-conventions/) | 메서드 방식의 API, 네임스페이스, 명명 규칙. |
| [WASM 런타임 구조](/wasm/architecture/) | Wasmtime 연결 방식, 월드 링커와 프롭 링커, 콘텐츠 루트당 Store 하나. |
| [런타임 생명 주기](/wasm/runtime-lifecycle/) | 로드, 인스턴스 생성, 이벤트 전달, 정리. |
| [WASM 스크립트 작성하기](/wasm/authoring/) | `WasmBehaviour` 상속, 이벤트 감지, `CCKWasmProjectDescriptor`. |
| [이벤트](/wasm/events/) | Unity, 물리, 게임 이벤트. |
| [권한](/wasm/permissions/) | 링커를 나누는 방식, 소유자 검사와 범위 검사. |
| [월드 권한](/wasm/world-permissions/) | 사용자가 승인하는 기능(사용자 식별 정보, 저장소, HTTP 도메인). |
| [직렬화](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]`, 기본값. |
| [제한](/wasm/limits/) | 연산 한도, 가드, 할당량. |
| [Unity 이벤트 재연결](/wasm/unity-events-rewiring/) | `Button.onClick`이 스크립트에 전달되는 방식. |

문제가 생기면 [문제 해결](/wasm/troubleshooting/), [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/), [검증기](/wasm/validator/)를 참고하세요. VRChat에서 넘어왔다면 [UdonSharp 대응표](/wasm/udonsharp-mapping/)를 읽어 보세요.

### 빌드

[빌드 파이프라인](/wasm/build-pipeline/)에서는 자동으로 생성되는 `WasmModule.csproj`, `dotnet publish` 단계, 필요할 때 빌드 도구를 설치하는 방식을 설명합니다.

### 입출력

[네트워킹](/wasm/networking/)은 `SendType`, 일괄 처리, 전송 한도, 동작을 확인하는 테스트를 설명합니다. [파일 저장소](/wasm/file-storage/)는 월드별 키-값 방식의 파일과 할당량을 설명합니다.

### 성능

[성능](/wasm/performance/)에서는 호스트와 게스트 간 호출 비용, 캐싱, 일괄 처리, 메모리 할당을 줄이는 방법을 다룹니다.

### API 레퍼런스

[API 개요](/wasm/api/)부터 읽어 보세요.

| 문서 | 다루는 내용 |
| --- | --- |
| [바인딩 목록](/wasm/api/bindings-surface/) | 바인딩된 모든 Unity 타입과 월드 전용 타입 표시. |
| [CVR 호스트 함수](/wasm/api/cvr-bindings/) | `CVR` 임포트 모듈(`Player_fn_GetUserId_1` 등). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | 로컬 플레이어의 이동과 물리 동작. |
| [UnityEngine 바인딩 목록](/wasm/api/unity-surface/) | Unity 바인딩을 생성하고, 나누고, 가드로 제한하는 방식. |
| [노출되지 않은 API](/wasm/api/not-exposed/) | 샌드박스에서 쓸 수 없는 기능과 대체 방법. |

### 예제

[예제 목록](/wasm/examples/)에는 [아바타](/wasm/examples/avatar/), [프롭](/wasm/examples/prop/), [월드](/wasm/examples/world/)별 예제 모음과 [UdonSharp 포팅 예제](/wasm/examples/ports/)가 있습니다. 다른 제작자가 작성한 스크립트는 [커뮤니티 예제](/wasm/community-examples/)에서 볼 수 있습니다.

## 참고한 소스

게임의 호스트 런타임은 `Assembly-CSharp.dll`의 `WasmScripting` 네임스페이스(VM, 바인딩, 가드)와 `ABI_RC.Systems.WasmScripting`(콘텐츠 로드 연결부와 권한 페이지)에 있습니다. 생성된 Unity 바인딩은 `WasmScripting.Bindings.*` 아래에 있습니다.

CCK의 에디터 코드와 빌드 코드는 `Assembly-CSharp-Editor.dll`로 컴파일됩니다(`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). 게임 런타임에 대응하는 코드, 특성, 열거형, 스텁과 바인딩은 `Assembly-CSharp.dll`로 컴파일되며, 대부분 `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums`, `CVR` 네임스페이스에 속합니다.

Wasmtime은 CCK의 `Assets/CVR.CCK.Wasm/Wasmtime/`에 포함되어 있습니다. 이 폴더에는 `CVR.Wasmtime.dll`과 `win-x64`, `android-aarch64`용 네이티브 런타임이 들어 있습니다.
