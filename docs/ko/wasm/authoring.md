---
title: WASM 스크립트 작성하기
description: "C# 파일을 만들고 WasmBehaviour를 상속한 뒤, 이벤트를 연결하고 프로젝트 디스크립터에 등록하는 과정을 설명합니다."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM 스크립트는 `WasmBehaviour`를 상속하는 C# 클래스입니다. CCK Wasm 패키지가 설치된 Unity 프로젝트에서 `Assets > Create > CVR Wasm Behavior (C#)`로 스크립트를 만들고, 아바타나 프롭 또는 월드의 루트에 `CCKWasmProjectDescriptor`를 추가하세요. 그런 다음 원하는 자식 오브젝트에 컴포넌트를 붙이거나 디스크립터의 `includedScripts` 목록에 스크립트를 넣으세요. 메서드 이름이 `UnityEvents` 또는 `GameEvents` 열거형의 값과 같으면 런타임에서 자동으로 찾아 호출합니다.

## 준비 사항

CVR CCK에 맞는 Unity 버전을 사용하고, 프로젝트에 `CVR.CCK.Wasm` 패키지를 가져오세요. 첫 빌드에는 인터넷 연결도 필요합니다. 빌드 파이프라인이 .NET 10 프리뷰 SDK, WASI SDK 25, CCK WASM 모듈 0.0.86을 로컬 애플리케이션 데이터 폴더 (Windows에서는 `%LOCALAPPDATA%`) 아래의 `ChilloutVR/CVRBuildTools/`에 다운로드하기 때문입니다.

## 비헤이비어 만들기

Unity에서 Assets > Create > CVR Wasm Behavior (C#)를 선택하세요. 새 파일은 다음 템플릿으로 시작합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

클래스는 `WasmBehaviour`를 직접 또는 다른 클래스를 거쳐 상속해야 합니다. GameObject에 인스턴스를 붙이려면 추상 클래스로 선언하면 안 됩니다. `WasmBuildProcessor`가 디스크립터 목록의 추상 타입을 건너뛰기 때문입니다.

`partial` 키워드를 유지하세요. `WasmBehaviour`를 상속하는 클래스와 `[WasmSerialized]`를 붙인 커스텀 클래스는 모두 부분 클래스로 선언해야 합니다. 빌드 파이프라인이 직렬화에 필요한 나머지 클래스 코드를 생성하기 때문입니다. `WasmBehaviour`를 상속하는 클래스에서 `partial`을 빼도 컴파일은 되지만 직렬화가 제대로 되지 않아 실수를 놓치기 쉽습니다.

파일 범위 네임스페이스를 사용할 수 있고, 파일 하나에 최상위 타입을 하나만 선언해도 됩니다. CCK 파이프라인은 수집한 경로의 파일만 컴파일하며 Unity `asmdef` 전체를 컴파일하지 않습니다.

## 이벤트 연결하기

빌드 프로세서는 메서드 이름으로 이벤트를 찾습니다. public 또는 private 메서드의 이름을 두 열거형 중 하나의 값과 같게 지정하면 자동으로 호출됩니다.

### 자주 쓰는 Unity 이벤트

전체 목록은 [이벤트](./events.md) 페이지에서 확인하세요.

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### 게임 이벤트

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange`는 소유자가 바뀔 때만 발생합니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로 이 두 API로는 스크립트에서 현재 소유자가 누구인지 확인할 수 없습니다. 한 플레이어에게 공유 상태를 관리할 권한을 주려면 [네트워킹](networking.md#authority-patterns)에 나온 가장 낮은 네트워크 ID를 사용하는 방식을 따르세요.

### 사용할 수 없는 Unity 이벤트

`WasmBehaviour`는 `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)`, `OnApplicationPause(bool)`를 스텁으로 처리합니다. 이 메서드는 직접 정의해도 실행되지 않습니다. 스텁은 `WasmScripting.WasmBehaviour`의 `#if !CVR_SCRIPTING_ENVIRONMENT` 블록에 있습니다.

## 상태 직렬화하기

public 필드는 기본적으로 직렬화됩니다. `WasmScripting`의 특성을 사용하면 필드마다 기본 동작을 바꿀 수 있습니다.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

별도 특성을 붙이지 않아도 C# 기본 타입 (`int`, `bool`, `string`, `float` 등), `UnityEngine.Object` 참조, 배열, `IList<T>`, `IDictionary<K,V>`는 기본적으로 직렬화됩니다 (소스 `WasmScripting.allow`). 전체 규칙은 [직렬화](serialization.md)를 참고하세요.

## 콘텐츠 루트에 연결하기

아바타, 프롭, 월드의 루트 GameObject에는 `CCKWasmProjectDescriptor`가 있어야 합니다. Inspector에서 `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`를 선택해 추가하세요. 아래 표는 `WasmScripting.CCKWasmProjectDescriptor`의 필드를 설명합니다.

| 필드 | 용도 |
| --- | --- |
| `enableDebugging` | `Debug` 구성으로 빌드합니다. 빌드 속도가 느려지고 디버그 심볼이 포함됩니다. Play Mode에서도 자동으로 전환됩니다. |
| `enableReflection` | 생성한 csproj에서 `<IlcDisableReflection>true</IlcDisableReflection>`를 생략합니다. 런타임 리플렉션을 사용할 수 있지만 `.wasm` 크기가 크게 늘어납니다. |
| `includedScripts[]` | 계층에 해당 스크립트를 쓰는 컴포넌트가 없어도 모듈에 컴파일할 C# 스크립트입니다. 각 항목은 `isActive`와 `MonoScript` 참조로 구성됩니다. |
| `projectDefines[]` | 사용자 지정 전처리기 기호입니다 (`isActive`와 `define`). 기호 이름은 유효한 식별자로 자동 변환됩니다. |
| `externalProjectPath` | 직접 작성한 `.csproj`의 경로입니다. 이 필드를 설정하면 파이프라인이 csproj 생성을 건너뛰고 해당 파일에 `dotnet publish`를 직접 실행해 결과물을 모듈로 포함합니다. |

파이프라인이 스크립트를 찾는 방법은 두 가지입니다. 일반적으로는 루트 아래의 GameObject에 `WasmBehaviour`를 상속한 클래스를 컴포넌트로 붙입니다. 빌드 프로세서가 계층을 탐색하면서 스크립트를 찾습니다. 유틸리티 타입이나 컴포넌트로 추가하지 않고 동적으로 호출하는 콜백은 `MonoScript`를 `includedScripts`에 넣으세요.

## 컴파일 시 정의되는 기호

생성한 csproj에는 빌드 대상 콘텐츠 유형에 따라 `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP`, `CVR_SCRIPTING_CONTEXT_WORLD` 중 하나만 정의됩니다. `projectDefines`에 넣은 사용자 지정 기호도 함께 정의됩니다.

이제 콘텐츠 유형을 나타내는 기호의 역할이 더 중요해졌습니다. CCK 4.0.2 Preview.3부터 월드 모듈은 월드 링커에, 프롭과 아바타 모듈은 프롭 링커에 연결됩니다. 프롭 링커에서는 오브젝트 생성, 전역 렌더링 및 물리 설정, `Input`, 컴퓨트 연산, `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`를 제공하지 않습니다. 프롭이나 아바타에서 이런 기능을 호출하는 코드는 컴파일되지만 런타임에는 아무 일도 일어나지 않습니다. 월드 전용 코드는 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감싸세요. 차이는 [권한의 링커 항목](permissions.md#layer-1-the-linker)에서 확인하세요.

스크립트 실행 환경에서는 `CVR_SCRIPTING_ENVIRONMENT`도 정의됩니다 (`WasmScripting.WasmBehaviour`는 파일 상단에서 이 기호를 사용합니다). 이 기호로 Unity 에디터에서 사용하는 도구 코드와 WASM으로 컴파일할 코드를 구분할 수 있습니다. 예를 들어 에디터 전용 타입을 `#if !CVR_SCRIPTING_ENVIRONMENT`로 감싸세요.

## 스크립트와 Unity 이벤트에서 호출하기

스크립트 내부에서는 일반 C# 메서드처럼 호출합니다. Unity의 `UnityEvent` 시스템에서 비헤이비어로 들어오는 호출 (예를 들어 `Button.onClick`)은 빌드 프로세서가 처리합니다. Inspector에 저장된 호출이 `TriggerScriptEvent(...)`를 거치도록 바꿉니다. 자세한 과정은 [Unity 이벤트 재연결](unity-events-rewiring.md)을 참고하세요.

## 현재 제한 사항

직렬화 코드를 생성하려면 `WasmBehaviour`를 상속한 모든 클래스와 `[WasmSerialized]`를 붙인 모든 커스텀 클래스에 `partial`이 필요합니다.

CCK 제한으로 메인 씬 밖의 프리팹에 붙은 스크립트는 WASM 모듈에 포함되지 않습니다. 필요한 오브젝트를 메인 씬에 배치하고 사용할 때까지 비활성화해 두었다가, 그 오브젝트를 바탕으로 인스턴스를 생성하세요. 씬 외부의 프리팹 계층을 탐색해도 권한 오류가 발생합니다. 범위를 판정할 때 프리팹 내부에는 `CVRScriptScopeContext.None`이 지정되며 모든 접근 검사에서 이 범위를 거부합니다.

현재 클라이언트에서 아바타 스크립트는 접근 검사를 통과하지 못합니다. 아바타 루트의 소유자 컨텍스트가 `None`으로 판정되므로, `CheckAccess`를 호출하는 바인딩은 아바타에서 예외를 던집니다. 자세한 내용은 [권한의 스크립트 컨텍스트 항목](permissions.md#layer-2-the-script-context)을 참고하세요.

`ScriptableObject` 필드는 지원하지 않습니다. 공유 데이터는 `WasmBehaviour` 컴포넌트의 직렬화된 필드에 저장하세요.

`[DefaultExecutionOrder]`는 Unity나 CVR의 내장 시스템에 대한 스크립트의 실행 순서에 영향을 주지 않습니다. 같은 VM 안에 있는 비헤이비어의 실행 순서도 가정하지 마세요. 다른 작업이 끝난 뒤 실행해야 할 때는 `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`를 사용하세요 ([이벤트의 실행 순서](events.md#execution-order) 참고).

`Animator`로는 `WasmBehaviour`의 필드를 애니메이션할 수 없으므로 스크립트에서 메서드를 호출해 상태를 제어하세요.

`StartCoroutine`과 비동기 코드는 단일 WASM 스레드에서 실행되며, 대기 사이에 Unity로 제어권을 돌려주지 않습니다. 주기적으로 실행할 작업은 `Update` 또는 `FixedUpdate`에 넣으세요.

## 빌드 전 확인 사항

루트에 `CCKWasmProjectDescriptor`가 있는지, 참조한 모든 `MonoScript` 타입이 `WasmBehaviour`를 상속하고 `partial`로 선언되어 있는지 확인하세요. 스크립트에서 `Application`, `System.IO`, `System.Net`처럼 사용할 수 없는 API를 쓰거나, 프롭이나 아바타에서 월드 전용 API를 사용하지 마세요 ([노출되지 않은 API](api/not-exposed.md) 참고). 앞에서 설명한 지원되지 않는 Unity 이벤트에도 의존하지 마세요.

플레이에 넘겨야 하는 상태는 기본 직렬화 규칙을 따르거나 `[WasmSerialized]`를 붙인 필드에 저장하세요. 런타임에서 인스턴스를 생성할 GameObject는 미리 메인 씬에 배치하세요. 비활성 상태로 두어도 됩니다. `WasmBehaviour`에는 `ScriptableObject` 필드가 없어야 합니다.

## 소스

| 소스 | 내용 |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM 스크립트가 상속하는 `MonoBehaviour` 기반 클래스입니다. `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized`, `OnConnectedToServer`의 빈 스텁도 여기에 있습니다. |
| `WasmScripting` 네임스페이스 (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | 디스크립터 필드 (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | `Assets > Create > CVR Wasm Behavior (C#)`에서 사용하는 템플릿입니다. |

## 관련 문서

[이벤트](events.md)에서 전체 이벤트 목록과 시그니처를 확인할 수 있습니다. 호출에서 `WasmAccessDeniedException`이 발생하는 이유는 [권한](permissions.md)에서, CCK의 빌드 버튼을 눌렀을 때 진행되는 단계는 [빌드 파이프라인](build-pipeline.md)에서 확인하세요.
