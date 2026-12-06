---
title: WASM 스크립트 작성
description: "CVR WASM 스크립트를 처음부터 작성하는 과정입니다. C# 파일을 만들어 WasmBehaviour를 상속하고, 이벤트를 연결한 뒤 스크립트를 프로젝트 디스크립터에 등록합니다."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM 스크립트는 `WasmBehaviour`를 상속하는 C# 클래스입니다. CCK Wasm 패키지가 설치된 Unity 프로젝트에서 `Assets > Create > CVR Wasm Behavior (C#)`를 선택해 스크립트를 만들고 아바타, 프롭 또는 월드의 콘텐츠 루트에 `CCKWasmProjectDescriptor`를 추가합니다. 그런 다음 자식 게임 오브젝트 중 하나에 스크립트를 컴포넌트로 추가하거나 디스크립터의 `includedScripts` 목록에 등록합니다. 메서드 이름을 `UnityEvents` 또는 `GameEvents` 열거형의 값과 같게 지정하면 런타임이 해당 메서드를 찾아 자동으로 호출합니다.

## 사전 준비 [#prerequisites]

CVR CCK와 호환되는 Unity 버전에서 프로젝트에 `CVR.CCK.Wasm` 패키지를 임포트합니다. 첫 빌드에서는 파이프라인이 .NET 10 프리뷰 SDK, WASI SDK 25, CCK WASM 모듈 0.0.86을 로컬 애플리케이션 데이터 폴더(Windows에서는 `%LOCALAPPDATA%`) 아래의 `ChilloutVR/CVRBuildTools/`에 다운로드하므로 인터넷에 연결해야 합니다.

## 비헤이비어 생성 [#create-a-behaviour]

Unity에서 Assets > Create > CVR Wasm Behavior (C#)를 선택하면 다음 템플릿으로 C# 파일이 생성됩니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

스크립트 클래스는 `WasmBehaviour`를 직접 상속하거나 중간 클래스를 거쳐 상속해야 합니다. 게임 오브젝트에 인스턴스를 추가할 클래스는 구체 클래스여야 합니다. `WasmBuildProcessor`가 디스크립터 목록에서 추상 타입을 건너뛰기 때문입니다.

`partial` 키워드는 그대로 둡니다. 빌드 파이프라인이 직렬화기에 연결하는 코드를 클래스의 나머지 부분으로 생성하므로 `WasmBehaviour`를 상속한 클래스와 `[WasmSerialized]`를 붙인 커스텀 클래스는 모두 부분 클래스로 선언해야 합니다. `WasmBehaviour`를 상속한 클래스에서 `partial`을 빼도 컴파일은 성공하지만 직렬화는 제대로 되지 않아 누락을 알아차리기 어렵습니다.

파일 범위 네임스페이스를 써도 되고, 파일마다 최상위 타입을 하나씩 선언해도 됩니다. CCK 파이프라인은 수집한 경로에 있는 파일만 컴파일하며 Unity `asmdef`가 묶는 파일 전체를 컴파일하지는 않습니다.

## 이벤트 연결 [#hook-events]

빌드 프로세서는 메서드 이름을 기준으로 이벤트를 찾아 연결합니다. public 또는 private으로 선언한 메서드의 이름을 두 열거형 중 하나에 정의된 값과 같게 지정하면 해당 이벤트가 발생할 때 메서드가 자동으로 호출됩니다.

### 주요 Unity 이벤트 [#unity-events-subset]

다음은 자주 쓰는 Unity 이벤트이며, 전체 목록은 [이벤트](./events.md)에 나와 있습니다.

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

### 게임 이벤트 [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange`는 인스턴스 소유자가 바뀔 때만 발생하고 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로, 두 API 중 어느 쪽으로도 스크립트에서 현재 소유자를 확인할 수 없습니다. 공유 상태를 처리할 권한을 한 플레이어에게 주려면 [네트워킹](networking.md#authority-patterns)에서 설명하는, 네트워크 ID가 가장 낮은 플레이어를 선택하는 방식을 사용합니다.

### 지원되지 않는 Unity 이벤트 [#disallowed-unity-events]

`WasmBehaviour`는 `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)`, `OnApplicationPause(bool)`를 스텁으로 처리하므로 스크립트에서 같은 이름의 메서드를 정의해도 실행되지 않습니다. 스텁은 `WasmScripting.WasmBehaviour`의 `#if !CVR_SCRIPTING_ENVIRONMENT` 블록에 있습니다.

## 상태 직렬화 [#serialize-state]

public 필드는 기본적으로 직렬화되며, `WasmScripting`의 특성을 붙이면 필드마다 직렬화 여부를 지정할 수 있습니다.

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

C# 기본 타입(`int`, `bool`, `string`, `float` 등), `UnityEngine.Object` 참조, 배열, `IList<T>`, `IDictionary<K,V>`는 별도 특성 없이도 직렬화됩니다(소스 `WasmScripting.allow`). 전체 규칙은 [직렬화](serialization.md)에 나와 있습니다.

## 콘텐츠 루트 연결 [#attach-to-a-content-root]

아바타, 프롭, 월드의 루트 게임 오브젝트에는 `CCKWasmProjectDescriptor`가 필요합니다. Inspector에서 `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`를 선택해 추가합니다. `WasmScripting.CCKWasmProjectDescriptor`의 필드는 다음과 같습니다.

| 필드 | 용도 |
| --- | --- |
| `enableDebugging` | `Debug` 구성으로 빌드하면 빌드가 느려지는 대신 디버그 심볼이 포함됩니다. Play Mode에서도 이 설정이 자동으로 전환됩니다. |
| `enableReflection` | 생성하는 csproj에서 `<IlcDisableReflection>true</IlcDisableReflection>` 설정을 빼면 런타임에 리플렉션을 사용할 수 있는 대신 `.wasm` 파일이 훨씬 커집니다. |
| `includedScripts[]` | 콘텐츠 계층에 해당 스크립트를 사용하는 컴포넌트가 없어도 모듈에 포함할 C# 스크립트 목록입니다. 각 항목은 `isActive`와 `MonoScript` 참조로 구성됩니다. |
| `projectDefines[]` | 사용자 지정 전처리기 기호 목록입니다(`isActive`와 `define`). 기호 이름은 유효한 식별자가 되도록 자동으로 정리됩니다. |
| `externalProjectPath` | 별도로 작성한 `.csproj`의 경로입니다. 경로를 지정하면 파이프라인이 csproj 생성을 건너뛰고 해당 프로젝트에 `dotnet publish`를 직접 실행해 결과물을 모듈로 포함합니다. |

빌드 프로세서는 콘텐츠 루트의 계층 구조를 탐색하므로, 일반적으로 루트 아래의 게임 오브젝트에 `WasmBehaviour`를 상속한 스크립트를 컴포넌트로 추가하면 빌드에 포함됩니다. 유틸리티 타입이나 컴포넌트로 추가하지 않고 동적으로 호출하는 콜백을 포함할 때는 해당 `MonoScript`를 `includedScripts`에 등록합니다.

## 컴파일 시 전처리기 기호 [#compile-defines]

생성되는 csproj에는 빌드 대상 콘텐츠 유형에 따라 `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP`, `CVR_SCRIPTING_CONTEXT_WORLD` 가운데 하나만 정의되며, `projectDefines`에 등록한 사용자 지정 기호도 함께 정의됩니다.

CCK 4.0.2 Preview.3부터는 월드 모듈과 프롭 및 아바타 모듈이 각각 월드 링커와 프롭 링커에 연결되므로 콘텐츠 유형을 나타내는 기호의 역할이 이전보다 중요합니다. 프롭 링커는 오브젝트 생성, 전역 렌더링 및 물리 설정, `Input`, GPU 연산, `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`를 제공하지 않습니다. 프롭과 아바타에서 이 기능을 호출하는 코드도 컴파일되지만 런타임에는 아무 동작도 하지 않으므로 월드 전용 코드는 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감쌉니다. 두 링커의 차이는 [권한의 링커 항목](permissions.md#layer-1-the-linker)에 나와 있습니다.

스크립트 실행 환경에서는 `CVR_SCRIPTING_ENVIRONMENT`도 정의하며, `WasmScripting.WasmBehaviour`는 파일 상단에서 이 기호를 사용합니다. 이 기호를 기준으로 Unity 에디터용 도구 코드와 WASM으로 컴파일할 코드를 구분할 수 있습니다. 예를 들어 에디터 전용 타입은 `#if !CVR_SCRIPTING_ENVIRONMENT`로 감쌉니다.

## 스크립트와 Unity 이벤트의 메서드 호출 [#invoke-and-call]

스크립트 내부에서는 일반 C# 메서드를 호출하듯이 작성합니다. Unity의 `UnityEvent` 시스템에서 비헤이비어를 호출하는 경우(예: `Button.onClick`), 빌드 프로세서가 영구 호출을 다시 연결해 `TriggerScriptEvent(...)`를 거치도록 합니다. 변환 과정은 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있습니다.

## 현재 제한 사항 [#current-limitations]

앞서 설명한 대로, 직렬화 코드를 생성하려면 `WasmBehaviour`를 상속한 클래스와 `[WasmSerialized]`를 붙인 커스텀 클래스를 모두 `partial`로 선언해야 합니다.

CCK는 메인 씬 밖의 프리팹에 연결된 스크립트를 WASM 모듈에 포함하지 않으므로, 필요한 게임 오브젝트를 메인 씬에 배치하고 비활성화한 상태로 두었다가 필요할 때 그 오브젝트를 바탕으로 인스턴스를 생성합니다. 씬 밖의 프리팹 계층을 탐색할 때도 프리팹 내부 오브젝트의 범위가 `CVRScriptScopeContext.None`으로 판정되어 모든 접근 검사에서 거부되므로 권한 오류가 발생합니다.

현재 클라이언트에서는 아바타 루트의 소유자 컨텍스트가 `None`으로 판정되므로 아바타 스크립트가 `CheckAccess`를 호출하는 바인딩을 사용하면 예외가 발생합니다. 이 판정이 적용되는 방식은 [권한의 스크립트 컨텍스트 항목](permissions.md#layer-2-the-script-context)에 나와 있습니다.

`ScriptableObject` 필드는 지원되지 않으므로 공유 데이터는 `WasmBehaviour` 컴포넌트의 직렬화되는 필드에 저장합니다.

`[DefaultExecutionOrder]`를 지정해도 Unity나 CVR의 내장 시스템에 대한 스크립트의 상대적인 실행 순서는 바뀌지 않으며, 같은 VM 안의 비헤이비어 사이에도 특정 실행 순서를 전제하지 않습니다. 다른 작업을 모두 마친 뒤 실행해야 하는 코드는 `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`에서 호출합니다. 이벤트별 순서는 [이벤트의 실행 순서](events.md#execution-order)에 나와 있습니다.

`Animator`는 `WasmBehaviour`의 필드를 애니메이션할 수 없으므로, 이 상태를 바꿀 때는 스크립트에서 메서드를 호출합니다.

`StartCoroutine`과 비동기 코드는 모두 단일 WASM 스레드에서 실행되며, 비동기 작업이 끝나기를 기다리는 동안에도 Unity로 제어권을 돌려주지 않습니다. 주기적으로 처리할 작업은 `Update`나 `FixedUpdate`에서 실행합니다.

## 빌드 전 확인 사항 [#before-you-build]

콘텐츠 루트에 `CCKWasmProjectDescriptor`가 있고, 참조하는 모든 `MonoScript` 타입이 `WasmBehaviour`를 상속하며 `partial`로 선언되어 있는지 확인합니다. `Application`, `System.IO`, `System.Net` 등 지원되지 않는 API나, 프롭과 아바타 스크립트에서 월드 전용 API를 쓰는 곳이 없는지도 확인합니다. 해당 목록은 [노출되지 않은 API](api/not-exposed.md)에 나와 있습니다. 위에서 설명한 지원되지 않는 Unity 이벤트에도 의존하지 않아야 합니다.

플레이할 때도 유지해야 하는 상태는 기본 직렬화 규칙에 해당하거나 `[WasmSerialized]`를 붙인 필드에 보관합니다. 런타임에 인스턴스를 생성할 게임 오브젝트는 메인 씬에 미리 배치되어 있어야 하며, 비활성화한 상태로 두어도 됩니다. `WasmBehaviour`에 `ScriptableObject` 필드가 없는지도 확인합니다.

## 소스 [#source]

| 소스 | 내용 |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM 스크립트가 상속하는 `MonoBehaviour` 기반 클래스이며, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized`, `OnConnectedToServer`의 빈 스텁도 정의합니다. |
| `WasmScripting` 네임스페이스(Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes`(`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod` |
| `WasmScripting.CCKWasmProjectDescriptor` | 프로젝트 디스크립터의 필드(`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`) |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | `Assets > Create > CVR Wasm Behavior (C#)` 메뉴로 스크립트를 만들 때 적용하는 템플릿 |

## 관련 문서 [#related]

전체 이벤트 목록과 시그니처는 [이벤트](events.md)에 나와 있습니다. 호출에서 `WasmAccessDeniedException`이 발생하는 이유는 [권한](permissions.md)에서, CCK 빌드 버튼을 누르면 어떤 단계가 진행되는지는 [빌드 파이프라인](build-pipeline.md)에서 설명합니다.
