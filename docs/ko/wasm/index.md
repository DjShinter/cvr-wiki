---
title: WASM 스크립팅
description: ChilloutVR이 C# 스크립트를 Wasmtime 샌드박스에서 WebAssembly 모듈로 실행하는 방식을 소개하고, 런타임 구조, 스크립트 작성, 권한, API 레퍼런스와 예제를 안내합니다.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

ChilloutVR은 내장 Wasmtime 런타임에서 C# 스크립트를 WebAssembly 모듈로 실행합니다. CCK가 .NET 10 프리뷰의 NativeAOT 빌드 도구 모음과 WASI SDK 25로 스크립트를 컴파일하면, 클라이언트는 콘텐츠 루트마다 모듈을 하나씩 불러옵니다. 즉, 월드, 프롭, 아바타 각각에 모듈 하나가 로드됩니다. 월드에서는 모든 API를 사용할 수 있지만, 프롭과 아바타에는 오브젝트 생성, 전역 설정, 월드 서비스 API가 제공되지 않습니다.

이 섹션의 문서는 모두 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 2026-12-08자 public-scripting 게임 빌드(27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)를 기준으로 작성했습니다.

> WASM 콘텐츠는 안정 릴리스를 따라가는 public-scripting 브랜치와 public-nightly에서 이미 실행할 수 있지만, 콘텐츠를 빌드하는 WASM CCK는 아직 비공개 테스트 중입니다. WASM 스크립팅은 CVR의 Lua 스크립팅을 대체할 예정이며, 제공되는 API와 빌드 도구 모음은 지금도 CCK 릴리스마다 달라집니다.

## 월드, 프롭, 아바타 스크립트 [#world-prop-and-avatar-scripts]

| | 월드 | 프롭 | 아바타 |
| --- | --- | --- | --- |
| 호스트 링커 | 월드 링커 | 프롭 링커 | 프롭 링커 |
| 호출당 연산 한도 | 10~200 ms | 2~50 ms | 2~50 ms |
| 오브젝트 생성(`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, 대부분의 `new Texture2D` 오버로드) | 가능 | 불가 | 불가 |
| 렌더링, 물리, 시간, 품질의 전역 설정 | 가능 | 불가 | 불가 |
| `Input`, 컴퓨트 셰이더, `Graphics`(`DrawMeshInstanced` 오버로드 하나 제외) | 가능 | 불가 | 불가 |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | 가능 | 불가 | 불가 |
| Player, Prop, Portal, Networking, LocalPlayer API | 가능 | 가능 | 접근 검사가 없는 멤버만 가능(읽기 접근자와 `Networking`) |
| 접근 검사가 적용되는 Unity 멤버(`transform.position` 등 거의 모든 멤버) | 가능 | 접근 검사에서 허용된 대상에 한해 가능 | 호출 시 예외 발생 |
| 소유자 컨텍스트 | `Any` | 프롭을 소환한 플레이어 쪽은 `Self`, 그 외에는 `Other` | 이 빌드에서는 `None` |

프롭이나 아바타에 월드 전용 API를 호출하는 코드가 있어도 컴파일과 로드는 되지만, 실제로 호출하면 아무 동작도 하지 않습니다. 아바타에서는 제약이 더 엄격합니다. 현재 게임 빌드에서는 접근 검사를 거치는 멤버를 호출할 때마다 예외가 발생하며, Unity 멤버는 `Debug.Log*`, `Object.ToString`, `Object.GetHashCode`를 제외하면 모두 접근 검사를 거칩니다. 바인딩된 멤버 가운데 아바타에서 쓸 수 있는 것은 약 137개로, 대부분 CVR의 읽기 접근자입니다. 콘텐츠 유형별로 어떤 호출이 허용되는지는 [WASM 런타임 구조](architecture.md)와 [권한](permissions.md)에서 다룹니다.

프롭 스크립트를 작성할 때는 [프롭 스크립팅 가이드](/wasm/prop-scripting/)부터 읽습니다. 프롭에서 호출할 수 있는 API를 비롯해 플레이어 시점에서 조준하고 레이캐스트하는 방법, 클릭 입력을 읽는 방법, 아무 동작도 하지 않고 로그에도 남지 않는 호출을 설명합니다.

## 코드 작성 전 확인 사항 [#before-you-write-code]

바인딩되지 않은 Unity 멤버나 월드 전용 멤버를 호출해도 빌드는 성공합니다. 실제로 호출하면 `0`, `false`, 영벡터가 반환되거나, `null`은 아니지만 처음 사용할 때 실패하는 핸들이 반환될 수 있습니다. 어느 경우에도 오류는 로그에 남지 않습니다. 멤버를 사용하기 전에 [타입 레퍼런스](/wasm/api/types/)나 [바인딩 목록](/wasm/api/bindings-surface/)에서 해당 멤버를 확인하고, 일반 Unity 프로젝트와 동작이 같은지는 콘텐츠 유형별 문서에서 확인합니다. 아래 표에는 사람과 AI 도구가 자주 잘못 판단하는 내용을 모았습니다.

| 질문 | 현재 게임 빌드에서의 동작 |
| --- | --- |
| 프롭에서 마우스나 키보드 입력을 읽을 수 있습니까? | `UnityEngine.Input`은 월드 전용이므로 프롭에서는 `CVR.CVRInput`을 사용합니다. 데스크톱의 왼쪽 마우스 버튼은 `InteractRight`에, 오른쪽 마우스 버튼은 `GripRight`에 해당합니다. 자세한 입력 매핑은 [CVR 입력](/wasm/api/cvr-input/)에 나와 있습니다. |
| `OnMouseDown`을 비롯한 `OnMouse*` 이벤트가 발생합니까? | 콘텐츠 유형과 관계없이 이 이벤트는 발생하지 않습니다. 지원되는 이벤트는 [이벤트](/wasm/events/)에서 확인할 수 있습니다. |
| 프롭에서 레이캐스트를 할 수 있습니까? | 프롭에는 `Physics` 쿼리가 모두 바인딩되어 있으며, 여기에는 `Ray` 오버로드와 `QueryTriggerInteraction`도 포함됩니다. 월드로 제한되는 것은 `Physics.gravity` 설정뿐입니다. |
| 프롭에서 어느 위치를 기준으로 조준합니까? | 읽기 전용인 `Camera.main`을 사용하고, 사용할 수 없으면 `LocalPlayer.PlayerObject.GetViewPoint()`를 대신 사용합니다. |
| 입력 코드는 어느 클라이언트에서 실행됩니까? | 스크립트 자체는 모든 클라이언트에서 실행되므로, 프롭을 소환한 플레이어에게만 참인 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 조건을 걸어 그 클라이언트에서만 입력을 처리합니다. |
| 프롭에서 오브젝트를 생성하거나 컴포넌트를 추가할 수 있습니까? | 프롭에서 `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()`와 텍스처 생성자는 실제 동작을 하지 않는 스텁입니다. 필요한 오브젝트와 컴포넌트는 빌드할 때 프롭에 모두 포함하고 런타임에 켜거나 끕니다. 다만 `new MaterialPropertyBlock()`이나 `new Keyframe(...)`처럼 작은 값을 담는 오브젝트는 생성할 수 있습니다. 게임의 Unity 2022 호환 임포트가 프롭에도 바인딩하는 `new PhysicMaterial()`과 인수 8개를 받는 `new Texture2D(...)` 오버로드 역시 사용할 수 있습니다. |
| 아바타 스크립트에서는 어떤 멤버를 호출할 수 있습니까? | 접근 검사가 없는 CVR 읽기 접근자(`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `CharacterController`의 읽기 접근자), `Networking`, `WasmUtils.GetOwnerContext`, `Debug.Log*`만 호출할 수 있습니다. 현재 게임 빌드에서 `transform.position`과 `SetActive`를 비롯한 나머지 멤버를 호출하면 `WasmAccessDeniedException`이 발생합니다. `GetOwnerContext()`는 `None`을 반환하며, 착용자 쪽 스크립트가 보낸 메시지는 다른 클라이언트에 도달하지 않습니다. 따라서 다른 플레이어에게 보여야 하거나 네트워크 통신이 필요한 로직은 아바타에 부착한 프롭에 넣습니다. 구현 예는 [액세서리 토글](/wasm/examples/avatar/accessory-toggle/)에 나와 있습니다. |
| `Rigidbody.velocity`를 사용할 수 있습니까? | 월드와 프롭에서 사용할 수 있습니다. 게임은 두 링커에 Unity 2022 호환 임포트를 등록해 CCK 모듈에서 제공하는 Unity 2022 이름을 해당 Unity 6 멤버에 연결합니다. `velocity`로는 `linearVelocity`를 읽고 쓸 수 있으며, `drag`와 `angularDrag`는 각각 `linearDamping`과 `angularDamping`에 연결됩니다. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` 외 약 60개 멤버도 같은 방식으로 동작합니다. 다른 설정자와 마찬가지로 값을 변경하려면 대상이 스크립트가 속한 콘텐츠 안에 있어야 하며, `GetInstanceID` 호출에도 같은 제약이 적용됩니다. 아바타에서는 접근 검사를 거치는 다른 호출과 마찬가지로 예외가 발생합니다. 자세한 내용은 [노출되지 않은 API](/wasm/api/not-exposed/#unity-2022-names)에 나와 있습니다. |
| 스크립트에서 CVR Wheel Hub Controller를 제어할 수 있습니까? | CCK 차량 컴포넌트는 WASM에 바인딩되어 있지 않으므로 스크립트에서 직접 제어할 수 없습니다. Animator로 입력을 전달하거나, CVR Parameter Stream으로 속력을 읽거나, `WheelCollider`를 직접 제어할 수 있습니다. 자세한 방법은 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)에서 다룹니다. |
| 월드에서 파일을 저장할 수 있습니까? | 사용자가 `FileStorageApiAllowed`를 승인하면 `FileStorage`로 파일을 저장할 수 있습니다. 현재 게임 빌드에서 새 파일을 만들려면 `FileStorageReadRawFiles`도 필요하지만, 에디터 테스트 모드는 더 최신 저장소 코드를 실행하므로 이 문제가 드러나지 않습니다. 빌드별 차이는 [파일 저장소](/wasm/file-storage/#differences-in-the-current-game-build)에 정리되어 있습니다. |
| 나중에 들어온 플레이어도 이전 네트워크 메시지를 받습니까? | 이전 메시지는 전달되지 않으므로 `Start`에서 소유자에게 현재 상태를 요청합니다. 상태를 주고받는 방법은 [네트워킹](/wasm/networking/)에서 다룹니다. |

## 일반 텍스트로 제공되는 문서 [#reading-these-pages-as-plain-text]

모든 페이지에는 주소 끝에 `.md`를 붙여 열 수 있는 Markdown 사본이 있습니다. 예를 들어 https://cvr.wiki/wasm/events.md 또는 https://cvr.wiki/wasm/prop-scripting.md 에서 사본을 열 수 있으며, 일반 페이지 주소로 요청할 때 `Accept: text/markdown` 헤더를 보내도 같은 내용을 받습니다. https://cvr.wiki/llms.txt 에는 모든 페이지의 목록이 있고, https://cvr.wiki/wasm/llms-full.txt 와 https://cvr.wiki/wasm/api/llms-full.txt 에는 각 섹션의 전체 내용이 파일 하나씩에 담겨 있습니다. 도구가 렌더링된 페이지의 요약만 보여 주거나 코드 블록을 누락하는 경우 이 주소를 사용합니다.

## 문서 구성 [#how-this-section-is-organized]

### 빠른 시작 [#start-here]

[빠른 시작](/wasm/quickstart/)의 절차를 따르면 5분 만에 "Hello, world!" 스크립트를 실행할 수 있습니다. AI 도구를 활용한다면 [AI를 활용한 WASM 스크립트 작성](/wasm/ai-assisted-authoring/)에서 사용법을 확인한 뒤 [프롬프트 빌더](/wasm/prompt-builder/)를 사용합니다.

### 개념 [#concepts]

| 문서 | 다루는 내용 |
| --- | --- |
| [API 규칙](/wasm/api-conventions/) | 메서드 중심의 API, 네임스페이스, 명명 규칙 |
| [WASM 런타임 구조](/wasm/architecture/) | Wasmtime 연동, 월드 링커와 프롭 링커, 콘텐츠 루트당 Store 하나를 두는 구조 |
| [런타임 생명 주기](/wasm/runtime-lifecycle/) | 로드, 인스턴스 생성, 이벤트 전달, 종료 처리 |
| [WASM 스크립트 작성](/wasm/authoring/) | `WasmBehaviour` 상속, 이벤트 감지, `CCKWasmProjectDescriptor` |
| [이벤트](/wasm/events/) | Unity 이벤트, 물리 이벤트, 게임 이벤트 |
| [권한](/wasm/permissions/) | 링커 분리, 소유자 및 범위 검사 |
| [월드 권한](/wasm/world-permissions/) | 사용자의 승인이 필요한 기능(사용자 식별 정보, 저장소, HTTP 도메인) |
| [직렬화](/wasm/serialization/) | `[WasmSerialized]`와 `[NonWasmSerialized]` 특성, 기본값 |
| [제한](/wasm/limits/) | 연산 한도, 가드, 할당량 |
| [Unity 이벤트 재연결](/wasm/unity-events-rewiring/) | `Button.onClick`에서 스크립트로 이벤트가 전달되는 과정 |

스크립트에 문제가 생기면 [문제 해결](/wasm/troubleshooting/)과 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 원인을 확인하거나 [검증기](/wasm/validator/)로 코드를 검사할 수 있습니다. VRChat에서 CVR로 옮겨 작업하는 경우에는 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)에서 두 환경의 차이를 확인할 수 있습니다.

### 빌드 [#build]

[빌드 파이프라인](/wasm/build-pipeline/)에서는 자동으로 생성되는 `WasmModule.csproj`, `dotnet publish` 단계, 필요한 시점에 빌드 도구를 설치하는 과정을 설명합니다.

### 입출력 [#io]

[네트워킹](/wasm/networking/)에서는 `SendType`, 메시지 일괄 처리, 전송 한도와 동작 확인 방법을 다룹니다. [파일 저장소](/wasm/file-storage/)에서는 월드마다 파일을 키-값 방식으로 저장하는 방법과 할당량을 설명합니다.

### 성능 [#performance]

[성능](/wasm/performance/)에서는 게스트와 호스트 사이의 호출 비용, 캐싱과 일괄 처리, 메모리 할당을 줄이는 방법을 다룹니다.

### API 레퍼런스 [#api-reference]

API 문서는 [API 개요](/wasm/api/)부터 읽습니다.

| 문서 | 다루는 내용 |
| --- | --- |
| [바인딩 목록](/wasm/api/bindings-surface/) | 바인딩된 모든 Unity 타입 목록(월드 전용 타입 별도 표시) |
| [CVR 호스트 함수](/wasm/api/cvr-bindings/) | `CVR` 임포트 모듈이 제공하는 함수(`Player_fn_GetUserId_1` 등) |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | 로컬 플레이어의 이동과 물리 동작 |
| [UnityEngine 바인딩 목록](/wasm/api/unity-surface/) | Unity 바인딩을 생성해 링커별로 나누고 가드를 적용하는 방식 |
| [노출되지 않은 API](/wasm/api/not-exposed/) | 샌드박스에서 사용할 수 없는 기능과 대체 방법 |

### 예제 [#examples]

[예제 목록](/wasm/examples/)에서는 [아바타](/wasm/examples/avatar/), [프롭](/wasm/examples/prop/), [월드](/wasm/examples/world/)별로 모은 예제와 [UdonSharp 포팅 예제](/wasm/examples/ports/)를 찾아볼 수 있습니다. 다른 제작자가 작성한 스크립트는 [커뮤니티 예제](/wasm/community-examples/)에 모아 두었습니다.

## 참조 소스 [#reference-sources]

게임의 호스트 런타임은 `Assembly-CSharp.dll`의 두 네임스페이스에 나뉘어 있습니다. `WasmScripting`에는 VM, 바인딩, 가드가 있고, `ABI_RC.Systems.WasmScripting`에는 콘텐츠 로드를 연결하는 코드와 권한 페이지가 있습니다. 자동으로 생성된 Unity 바인딩은 `WasmScripting.Bindings.*` 아래에 있습니다.

CCK의 에디터 및 빌드 코드(`Assembly-CSharp-Editor.dll`에 포함되는 `WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor` 등)는 별도 어셈블리로 컴파일됩니다. 게임 런타임에 대응하는 코드와 특성, 열거형, 스텁, 바인딩은 `Assembly-CSharp.dll`로 컴파일되며, 대부분 `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums`, `CVR` 네임스페이스에 속합니다.

CCK는 Wasmtime을 `Assets/CVR.CCK.Wasm/Wasmtime/`에 포함해 배포하며, 이 폴더에 `CVR.Wasmtime.dll`과 `win-x64`, `android-aarch64`용 네이티브 런타임을 함께 넣습니다.
