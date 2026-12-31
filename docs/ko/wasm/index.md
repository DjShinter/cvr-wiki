---
title: WASM 스크립팅
description: ChilloutVR의 WASM 스크립팅과 월드, 프롭, 아바타 스크립트에서 할 수 있는 작업을 소개합니다. 자주 혼동하는 사항을 설명하고 가이드, API 레퍼런스, 예제를 안내합니다.
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbde854219f1"
---

WASM 스크립팅을 사용하면 월드, 프롭, 아바타에 C# 스크립트를 추가할 수 있습니다. Unity의 `MonoBehaviour`와 비슷한 방식으로 `WasmBehaviour`를 작성하면 CCK는 빌드할 때 해당 콘텐츠의 모든 스크립트를 WebAssembly 모듈 하나로 컴파일하고, 게임은 콘텐츠를 로드하는 모든 클라이언트의 샌드박스에서 이 모듈을 실행합니다.

이 섹션의 문서는 모두 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 2026-12-31자 public-scripting 게임 빌드(27800895)를 기준으로 작성했습니다.

> 현재 WASM 콘텐츠는 안정 릴리스를 따라가는 public-scripting 브랜치와 public-nightly에서 이미 실행할 수 있습니다. WASM 콘텐츠를 빌드하는 WASM CCK는 아직 비공개 테스트 중입니다. 향후 CVR의 Lua 스크립팅을 대체할 예정이며, API와 빌드 도구 모음은 지금도 CCK 릴리스마다 달라집니다.

## 월드, 프롭, 아바타 스크립트 [#world-prop-and-avatar-scripts]

| | 월드 | 프롭 | 아바타 |
| --- | --- | --- | --- |
| 단일 호출의 최대 실행 시간 | 200 ms | 50 ms | 50 ms |
| 스크립트가 속한 콘텐츠 안의 오브젝트 변경 | 가능 | 가능 | 불가(현재 게임 빌드에서는 예외 발생) |
| 다른 오브젝트, 플레이어, 프롭의 데이터 읽기 | 가능 | 가능 | 접근 검사가 없는 CVR 읽기 접근자를 통해서만 가능 |
| 오브젝트 생성(`Instantiate`, `new GameObject`, `new Material`, Unity의 `AddComponent`) | 가능 | 불가 | 불가 |
| `AddComponent<T>()`로 직접 작성한 스크립트 클래스 추가 | 불가(현재 게임 빌드에서는 예외 발생) | 불가(예외 발생) | 불가 |
| 전역 설정(렌더링, 물리, 시간, 품질), `Input`, 컴퓨트 셰이더 | 가능 | 불가 | 불가 |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | 가능 | 불가 | 불가 |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | 가능 | 가능 | 대부분의 읽기 접근자와 `Networking`만 가능 |
| `WasmUtils.GetOwnerContext()` | 모든 클라이언트에서 `Any` | 프롭을 소환한 플레이어의 클라이언트에서 `Self`, 그 외에는 `Other` | `None` |

프롭이나 아바타에서 월드 전용 API를 호출하는 코드도 컴파일되고 로드되지만, 실제 호출 시 아무 동작도 하지 않고 기본값을 반환합니다. 아바타 스크립트에는 더 엄격한 제약이 적용됩니다. 현재 게임 빌드에서는 접근 검사가 있는 모든 멤버에서 예외가 발생하며, 거의 모든 Unity 멤버가 이에 해당합니다. `transform.position`과 `Time.deltaTime`도 예외가 발생합니다. 자세한 규칙은 [WASM 스크립트 실행 방식](architecture.md)과 [스크립트의 접근 범위](permissions.md)에서 설명합니다.

프롭 스크립트를 작성할 때는 [프롭 스크립팅 가이드](/wasm/prop-scripting/)부터 읽습니다. 프롭에서 호출할 수 있는 API, 플레이어의 시점에서 조준하고 레이캐스트하는 방법, 클릭 입력을 읽는 방법, 아무 동작도 하지 않고 로그에도 남지 않는 호출을 다룹니다.

## 코드 작성 전 확인 사항 [#before-you-write-code]

Unity의 모든 멤버를 사용할 수 있는 것은 아니며 사용할 수 없는 멤버는 두 가지 방식으로 실패합니다. CCK 모듈에 없는 멤버를 호출하면 빌드에 실패하며, 주로 `CS1061`, `CS0117`, `CS0103` 또는 `CS0246` 오류가 발생합니다. 프롭에서 월드 전용 API를 호출하는 경우처럼 컴파일은 되지만 해당 콘텐츠 유형에서 실행할 수 없는 멤버는 실패해도 오류가 드러나지 않습니다. `0`, `false`, 영벡터, `null` 또는 `null`이 아니지만 처음 사용할 때 실패하는 오브젝트 참조를 반환하며, 어느 경우에도 오류가 로그에 남지 않습니다. 멤버를 사용하기 전에 [타입 레퍼런스](/wasm/api/types/)나 [바인딩 목록](/wasm/api/bindings-surface/)에서 해당 멤버의 페이지를 확인합니다. 다음 표는 제작자와 AI 도구가 자주 혼동하는 사항을 정리한 것입니다.

| 질문 | 현재 게임 빌드에서의 동작 |
| --- | --- |
| 프롭에서 마우스나 키보드 입력을 읽을 수 있습니까? | `UnityEngine.Input`은 월드 전용이므로 프롭에서는 `CVR.CVRInput`으로 입력을 읽습니다. 데스크톱의 왼쪽 마우스 버튼은 `InteractRight`, 오른쪽 마우스 버튼은 `GripRight`에 해당합니다. [CVR 입력](/wasm/api/cvr-input/)에서 자세히 설명합니다. |
| `OnMouseDown`과 다른 `OnMouse*` 이벤트가 발생합니까? | 어떤 콘텐츠 유형에서도 발생하지 않습니다. 자세한 내용은 [이벤트](/wasm/events/#mouse-events)에 나와 있습니다. |
| 프롭에서 레이캐스트를 할 수 있습니까? | 가능합니다. `Ray` 오버로드와 `QueryTriggerInteraction`을 비롯한 모든 `Physics` 쿼리가 프롭에 바인딩되어 있습니다. `Physics.gravity`의 설정만 월드 전용입니다. |
| 프롭에서는 어느 위치를 기준으로 조준합니까? | 읽기 전용인 `Camera.main`을 사용하고, 사용할 수 없으면 `LocalPlayer.PlayerObject.GetViewPoint()`를 대신 사용합니다. |
| 어느 클라이언트에서 입력 코드를 실행합니까? | 스크립트를 실행하는 모든 클라이언트에서 동작합니다. 월드에서는 모든 클라이언트가 실행하며 프롭에서는 콘텐츠 필터의 Scripts 항목에서 허용한 클라이언트가 실행합니다. 프롭에서는 소환한 플레이어에게만 참인 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 조건으로 입력 처리 범위를 제한합니다. 월드에서는 모든 클라이언트에서 `GetOwnerContext()`가 `Any`이므로 각 클라이언트가 로컬 플레이어의 입력을 읽고 다른 클라이언트에 필요한 정보를 전송하도록 구성합니다. |
| 프롭에서 오브젝트를 생성하거나 컴포넌트를 추가할 수 있습니까? | Unity 오브젝트는 생성할 수 없습니다. 프롭에서 `Instantiate`, Unity 컴포넌트를 추가하는 `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` 및 텍스처 생성자는 아무 동작도 하지 않습니다. 필요한 요소는 빌드할 때 프롭에 모두 포함하고 활성화하거나 비활성화합니다. `new MaterialPropertyBlock()`과 `new Keyframe(...)`처럼 작은 값을 담는 오브젝트는 생성할 수 있으며 `new PhysicMaterial()`과 인수 8개를 받는 `new Texture2D(...)`도 동작합니다. 현재 게임 빌드에서는 `AddComponent<T>()`로 직접 작성한 스크립트 클래스를 추가해도 예외가 발생합니다(에디터의 CCK 테스트 모드에서만 동작합니다). Unity에서 미리 오브젝트에 스크립트를 붙이고 필요하면 비활성화해 둔 뒤 `enabled`로 활성화합니다. |
| 아바타 스크립트에서는 어떤 멤버를 호출할 수 있습니까? | 접근 검사가 없는 멤버, 즉 CVR의 읽기 접근자(`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `CharacterController`의 읽기 접근자), `Networking`, `WasmUtils.GetOwnerContext`, `Debug.Log*`만 호출할 수 있습니다. `transform.position`, `SetActive`, `Time.deltaTime`, `Player.GetUsername()`을 포함한 나머지 멤버에서는 모두 예외가 발생합니다. 화면에 나타나는 동작이나 네트워크 통신이 필요한 로직은 아바타에 부착한 프롭에 넣습니다. [아바타 스크립트](/wasm/permissions/#avatar-scripts)와 [액세서리 토글](/wasm/examples/avatar/accessory-toggle/)을 참고합니다. |
| `WasmAccessDeniedException`을 잡을 수 있습니까? | 해당 타입으로는 잡을 수 없습니다. 게임에서 발생한 모든 오류는 게임의 오류 메시지를 담은 `WasmScripting.WasmRemoteException`으로 스크립트에 전달됩니다. `Exception`으로 예외를 잡고 메시지를 확인합니다. 자세한 내용은 [스크립트에서 예외가 발생하는 경우](/wasm/architecture/#when-your-script-throws)에 나와 있습니다. |
| `[WasmSerialized]`를 사용하면 세션이 끝나도 값이 유지됩니까? | 에디터의 값을 빌드에 전달하는 기능만 제공합니다. 스크립트가 런타임에 변경한 값은 저장되지 않습니다. 월드에서는 `FileStorage`로 데이터를 저장할 수 있습니다. [직렬화](/wasm/serialization/)를 참고합니다. |
| `Rigidbody.velocity`를 사용할 수 있습니까? | 월드와 프롭에서 Unity 2022의 이름으로 사용할 수 있습니다. `velocity`, `drag`, `angularDrag`를 사용합니다. CCK 모듈에는 Unity 6의 이름인 `linearVelocity`, `linearDamping`, `angularDamping`이 없으므로 이 이름을 사용하면 `CS1061` 오류가 발생합니다. 게임은 기존 이름을 Unity 6 멤버에 연결하며 `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` 외에도 약 60개 멤버가 같은 방식으로 동작합니다. 다른 설정자와 마찬가지로 값을 변경하려면 대상이 스크립트가 속한 콘텐츠 안에 있어야 합니다. 자세한 내용은 [노출되지 않은 API](/wasm/api/not-exposed/#unity-2022-names)에 나와 있습니다. |
| 스크립트에서 CVR Wheel Hub Controller를 제어할 수 있습니까? | CCK 차량 컴포넌트에는 WASM 바인딩이 없으므로 직접 제어할 수 없습니다. Animator로 입력을 전달하거나 CVR Parameter Stream으로 속력을 읽거나 `WheelCollider`를 직접 제어합니다. 자세한 방법은 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)에서 다룹니다. |
| 프롭에서 `AudioSource`의 `priority` 또는 `spatialize`를 설정할 수 있습니까? | 두 설정자 모두 월드 전용이라 프롭에서는 아무 동작도 하지 않지만 값을 읽을 수는 있습니다. `SetSpatializerFloat`는 모든 콘텐츠 유형에서 아무 동작도 하지 않고 `false`를 반환합니다. 프롭의 사운드는 `spatialBlend`, `spread`, `minDistance`, `maxDistance`로 조절합니다. 자세한 내용은 [노출되지 않은 API](/wasm/api/not-exposed/#in-the-module-but-not-callable)에 나와 있습니다. |
| 월드에서 파일을 저장할 수 있습니까? | 플레이어가 `FileStorageApiAllowed`를 승인하면 `FileStorage`로 파일을 저장할 수 있습니다. 현재 게임 빌드에서는 새 파일을 만들려면 `FileStorageReadRawFiles`도 필요하며, 에디터 테스트 모드는 더 최신 저장소 코드를 실행하므로 이 문제가 드러나지 않습니다. 자세한 내용은 [파일 저장소](/wasm/file-storage/#differences-in-the-current-game-build)에 나와 있습니다. |
| 나중에 들어온 플레이어도 이전 네트워크 메시지를 받습니까? | 이전 메시지는 전달되지 않으므로 `Start`에서 처리 권한을 가진 클라이언트에 현재 상태를 요청합니다. [네트워킹](/wasm/networking/)에서 자세히 설명합니다. |

## 일반 텍스트로 제공되는 문서 [#reading-these-pages-as-plain-text]

모든 페이지에는 주소 끝에 `.md`를 붙여 열 수 있는 Markdown 사본이 있습니다. 예를 들어 https://cvr.wiki/wasm/events.md 또는 https://cvr.wiki/wasm/prop-scripting.md 에서 열 수 있습니다. 일반 페이지 주소로 요청할 때 `Accept: text/markdown` 헤더를 보내도 같은 내용을 받습니다. https://cvr.wiki/llms.txt 에는 모든 페이지의 목록이 있고, https://cvr.wiki/wasm/llms-full.txt 와 https://cvr.wiki/wasm/api/llms-full.txt 에는 각 섹션의 전체 내용이 파일 하나씩에 담겨 있습니다. 도구가 렌더링된 페이지의 요약만 반환하거나 코드 블록을 누락하는 경우에 활용할 수 있습니다.

## 문서 구성 [#how-this-section-is-organized]

### 빠른 시작 [#start-here]

[빠른 시작](/wasm/quickstart/)의 절차를 따르면 몇 분 만에 "Hello, world!" 스크립트를 실행할 수 있습니다. AI 도구를 활용하려면 [AI를 활용한 WASM 스크립트 작성](/wasm/ai-assisted-authoring/)을 읽고 [프롬프트 빌더](/wasm/prompt-builder/)를 사용합니다.

### 개념 [#concepts]

| 문서 | 다루는 내용 |
| --- | --- |
| [API 규칙](/wasm/api-conventions/) | Get 및 Set 메서드, 임포트할 네임스페이스, 사본으로 반환되는 목록, 이름이 바뀐 멤버 |
| [WASM 스크립트 실행 방식](/wasm/architecture/) | 콘텐츠당 모듈 하나, 오브젝트 참조, 실행 시간 제한, 예외 |
| [스크립트 생명 주기](/wasm/runtime-lifecycle/) | 로드 순서, 프레임 이벤트, 코드를 실행하는 클라이언트, 제거 및 다시 로드 |
| [WASM 스크립트 작성](/wasm/authoring/) | 스크립트 클래스 작성 규칙, 스크립트 간 연동, 전처리기 기호 |
| [이벤트](/wasm/events/) | 모든 이벤트의 시그니처, 발생 시점, 이벤트가 발생하는 클라이언트 |
| [스크립트의 접근 범위](/wasm/permissions/) | 스크립트가 속한 콘텐츠, 소유자 전용 호출, 거부되는 호출, 아바타의 제한 |
| [월드 권한](/wasm/world-permissions/) | 사용자 ID, 파일 저장소, 웹 요청을 플레이어가 허용하는 권한 요청 화면 |
| [직렬화](/wasm/serialization/) | 필드에 전달되는 Inspector 값, 지원 타입, UnityEvent 필드 |
| [제한](/wasm/limits/) | 실행 시간 제한, 가드, 할당량 |
| [Unity 이벤트에서 스크립트 호출](/wasm/unity-events-rewiring/) | 버튼, 토글, 슬라이더, CVR Interactable에서 스크립트의 메서드를 호출하는 방법 |

문제가 생기면 [문제 해결](/wasm/troubleshooting/), [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/) 문서와 [검증기](/wasm/validator/)에서 원인을 확인할 수 있습니다. VRChat에서 옮겨 작업하는 경우에는 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)를 참고합니다.

### 빌드 [#build]

[빌드](/wasm/build-pipeline/)에서는 Build & Test 또는 Build & Upload를 눌렀을 때의 동작, 첫 빌드에서 설치되는 항목, 빌드 오류를 읽는 방법, 프로젝트 디스크립터 설정을 설명합니다.

### 입출력 [#io]

[네트워킹](/wasm/networking/)에서는 `SendType`, 일괄 처리, 전송 한도와 동작 확인 방법을 다룹니다. [파일 저장소](/wasm/file-storage/)에서는 월드별 파일 저장과 할당량을 설명합니다.

### 성능 [#performance]

[성능](/wasm/performance/)에서는 게임의 API를 호출할 때의 비용, 캐싱, 일괄 처리, 메모리 할당을 줄이는 방법을 다룹니다.

### API 레퍼런스 [#api-reference]

API 레퍼런스는 [API 개요](/wasm/api/)부터 읽습니다.

| 문서 | 다루는 내용 |
| --- | --- |
| [바인딩 목록](/wasm/api/bindings-surface/) | 바인딩된 모든 Unity 타입 목록(월드 전용 타입 별도 표시) |
| [CVR API](/wasm/api/cvr-bindings/) | 모든 CVR API 호출과 사용 가능한 콘텐츠 유형, 접근 규칙 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | 로컬 플레이어의 이동과 물리 동작 |
| [UnityEngine 바인딩 목록](/wasm/api/unity-surface/) | 바인딩된 Unity 멤버와 월드 전용 멤버 |
| [노출되지 않은 API](/wasm/api/not-exposed/) | 샌드박스에서 사용할 수 없는 기능과 대체 방법 |

### 예제 [#examples]

[예제 목록](/wasm/examples/)에는 [아바타](/wasm/examples/avatar/), [프롭](/wasm/examples/prop/), [월드](/wasm/examples/world/)의 컨텍스트별 예제와 [UdonSharp 포팅 예제](/wasm/examples/ports/)가 있습니다. 다른 제작자가 작성한 스크립트는 [커뮤니티 예제](/wasm/community-examples/)에 모아 두었습니다.
