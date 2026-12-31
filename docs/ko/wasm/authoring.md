---
title: WASM 스크립트 작성
description: "ChilloutVR WASM 스크립트 작성법: 클래스 규칙, 스크립트 간 호출, 런타임 스크립트 추가, 사용할 수 없는 C# 기능."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

WASM 스크립트는 `WasmBehaviour`를 상속하는 C# 클래스로, 월드, 프롭 또는 아바타 내부의 오브젝트에 컴포넌트로 추가합니다. Unity의 `MonoBehaviour`와 비슷하게 작성하지만 샌드박스에서 실행되는 모듈로 컴파일되므로 몇 가지 규칙을 따라야 합니다. 이 규칙과 여러 스크립트를 함께 사용하는 방법을 설명합니다.

## 비헤이비어 생성 [#create-a-behaviour]

Project 창에서 Create > CVR Wasm Behavior (C#)를 선택합니다. Unity는 다음 템플릿으로 `NewWasmBehavior.cs`를 생성하며, 클래스 이름은 파일 이름과 같습니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

콘텐츠 내부의 오브젝트에 스크립트를 컴포넌트로 추가하고 빌드합니다. CCK가 비활성 오브젝트에 있는 스크립트까지 모두 자동으로 찾으므로 별도의 설정은 필요하지 않습니다. CCK Wasm Project Descriptor는 빌드 설정만 담는 선택 사항입니다([빌드](build-pipeline.md#project-descriptor) 참조).

## 스크립트 클래스 규칙 [#rules-for-script-classes]

| 규칙 | 지키지 않으면 발생하는 문제 |
| --- | --- |
| `WasmBehaviour`를 직접 상속하거나 직접 작성한 기본 클래스를 통해 상속합니다. | `MonoBehaviour`를 상속한 클래스는 모듈로 컴파일할 때 `CS7036` 오류가 발생하며 게임에서 실행되지 않습니다. |
| 클래스를 `partial`로 선언합니다. | 빌드 과정에서 클래스의 나머지 부분을 추가할 때 `CS0260` 오류가 발생합니다. |
| 매개변수가 없는 공개 생성자를 두거나 생성자를 생략합니다. | 매개변수가 있는 생성자는 자동 생성된 파일에서 `CS7036` 오류를 일으키며, 매개변수가 없는 `private` 또는 `protected` 생성자는 `WASM0001` 오류를 일으킵니다. 초기화는 `Awake` 또는 `Start`에서 합니다. |
| 파일 하나에 파일 이름과 같은 이름의 스크립트 클래스 하나를 작성합니다. | Unity는 컴포넌트의 클래스 이름과 파일 이름이 일치해야 합니다. 빌드 시 클래스 이름을 기준으로 번호를 매기므로 파일에 스크립트 클래스가 더 있으면 게임에서 잘못된 스크립트를 생성할 수도 있습니다. |
| 네임스페이스가 달라도 각 스크립트 클래스의 이름을 고유하게 지정합니다. | 빌드 시 이름만으로 클래스를 구별하므로 네임스페이스가 달라도 이름이 같으면 빌드에 실패합니다. 생성할 파일의 이름이 고유해야 한다는 `CS8785` 경고에 이어 `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context` 오류가 발생합니다. |
| 공유 기본 클래스의 이벤트 메서드는 `protected`로 선언합니다. | 기본 클래스의 `private` 이벤트 메서드는 빌드 시 `CS0122` 오류를 일으킵니다. |
| 공개 필드를 `readonly`로 선언하지 않습니다. | 빌드 시 `CS0192` 오류가 발생합니다([직렬화](serialization.md#which-fields-are-included) 참조). |

오브젝트에 추가하는 클래스가 추상 클래스가 아니라면 추상 기본 클래스를 사용해도 됩니다. 파일 범위 네임스페이스도 사용할 수 있습니다.

## 스크립트 간 연동 [#how-scripts-work-together]

한 콘텐츠의 모든 스크립트는 같은 모듈에서 실행되므로 Unity 스크립트와 같은 방식으로 연동할 수 있습니다. 다른 스크립트의 타입으로 선언한 필드는 Inspector에 표시되며, 게임에서는 해당 스크립트 오브젝트를 참조합니다. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()`와 여러 컴포넌트를 반환하는 각 메서드로 같은 콘텐츠의 스크립트를 클래스별로 찾을 수 있습니다. 콘텐츠 안의 모든 스크립트가 `static` 필드를 공유합니다. 다른 스크립트의 메서드를 호출하는 데는 일반 C# 호출 외에 추가 비용이 들지 않습니다.

다음 두 스크립트는 월드와 프롭에서 동작합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

`[ExternallyVisible]`을 지정하면 UI 버튼이나 CVR Interactable에서 `Hit`를 호출할 수 있습니다([Unity 이벤트에서 스크립트 호출](unity-events-rewiring.md) 참조). 다른 콘텐츠의 스크립트에는 접근할 수 없습니다. 예를 들어 프롭에서 월드 스크립트를 찾거나 호출할 수 없습니다. 다른 클라이언트에 있는 같은 콘텐츠의 복사본에 데이터를 전달하려면 [네트워킹](networking.md)으로 메시지를 보냅니다.

## 런타임의 스크립트 추가 [#adding-scripts-at-run-time]

직접 작성한 스크립트 클래스를 `AddComponent<T>()`로 추가하는 코드는 컴파일되며 에디터의 CCK 테스트 모드에서도 동작하지만, 현재 게임 빌드에서는 월드와 프롭 스크립트에서 예외가 발생합니다. Unity에서 오브젝트에 스크립트를 미리 추가하고 컴포넌트의 체크박스를 해제한 뒤, 코드로 필드 값을 설정하고 `enabled = true`로 활성화합니다. 이때 `OnEnable`이 실행되고 `Start`는 다음 `Update` 전에 실행됩니다. 다음 두 스크립트는 월드와 프롭에서 동작합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

`Light`와 같은 Unity 컴포넌트는 월드에서만 추가할 수 있습니다([월드 스크립트에서만 호출할 수 있는 기능](architecture.md#what-only-world-scripts-can-call) 참조). 현재 게임 빌드에서는 아바타 스크립트로 어떤 컴포넌트도 추가할 수 없습니다.

## 전처리기 기호 [#compile-defines]

빌드할 때 콘텐츠 유형에 해당하는 기호를 하나만 정의하므로 해당 유형에서 사용하지 않는 코드를 제외할 수 있습니다.

| 기호 | 정의되는 빌드 |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | 월드 |
| `CVR_SCRIPTING_CONTEXT_PROP` | 프롭 |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | 아바타 |
| `CVR_SCRIPTING_ENVIRONMENT` | 모든 WASM 빌드. Unity 자체 컴파일에서는 정의되지 않습니다. |

월드 전용 호출은 `#if CVR_SCRIPTING_CONTEXT_WORLD` 안에 작성합니다. 프롭이나 아바타 빌드에서도 컴파일되지만 아무 동작도 하지 않기 때문입니다. 에디터용 보조 코드나 모듈에 없는 특성 등 Unity에서만 컴파일할 코드에는 `#if !CVR_SCRIPTING_ENVIRONMENT`을 사용합니다. 사용자 정의 기호는 프로젝트 디스크립터의 Project Defines에서 추가합니다.

다음 예제는 월드 또는 프롭용입니다. 현재 게임 빌드의 아바타에서는 `lamp.enabled = true`에서 예외가 발생합니다([아바타 스크립트](permissions.md#avatar-scripts) 참조).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## 사용할 수 없는 기능 [#what-is-not-available]

| 사용할 수 없는 기능 | 대체 방법 |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | 컴파일되지 않습니다. `Update`에서 경과 시간을 계산합니다. |
| 스레드 및 대기하는 `async` 코드 | 모듈에는 스레드가 없으며 대기 중인 메서드의 실행을 재개할 수단도 없습니다([WASM 스크립트 실행 방식](architecture.md#one-thread-one-call-at-a-time) 참조). |
| `System.IO`, `System.Net`, `UnityEngine.Application` 등 샌드박스 외부의 API | [노출되지 않은 API](api/not-exposed.md)에 월드에서 사용할 수 있는 [파일 저장소](file-storage.md) 등의 대체 기능이 정리되어 있습니다. |
| 리플렉션(`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | `switch` 또는 델리게이트를 사용하거나 Enable Reflection을 켭니다([빌드](build-pipeline.md#reflection) 참조). |
| `OnMouseDown`을 비롯한 마우스 이벤트, `OnGUI` | UI 버튼, CVR Interactable 또는 `CVRInput`을 사용합니다([이벤트](events.md#mouse-events) 참조). |
| `Debug.DrawLine`과 `Debug.DrawRay` | 컴파일되지만 아무것도 그리지 않습니다. |
| 직접 만든 ScriptableObject 에셋의 데이터 | 공유 데이터를 스크립트의 필드에 저장합니다. |
| 씬 외부의 프리팹 에셋에 있는 스크립트 | 오브젝트를 씬이나 프롭 안에 배치하고 필요하면 비활성화한 뒤 `Instantiate`로 복제합니다(월드 전용). |
| 스크립트 필드를 애니메이션하는 `Animator` | 코드로 값을 제어하거나 Animator 파라미터를 읽습니다. |

## 빌드 전 확인 사항 [#before-you-build]

오브젝트에 추가한 모든 클래스가 `WasmBehaviour`를 상속하고 `partial`로 선언되었는지, 공유 스크립트의 월드 전용 호출이 `#if CVR_SCRIPTING_CONTEXT_WORLD` 안에 있는지, 버튼에서 호출하는 모든 메서드에 `[ExternallyVisible]`이 지정되었는지 확인합니다. [스크립트 검증기](validator.mdx)에서 Unity 빌드를 시작하기 전에 스크립트가 이 규칙을 지키는지 확인할 수 있습니다.

## 관련 문서 [#related]

[이벤트](events.md)에는 모든 이벤트와 시그니처가 정리되어 있습니다. [직렬화](serialization.md)에서는 게임에 전달되는 필드를, [스크립트의 접근 범위](permissions.md)에서는 호출이 거부될 수 있는 이유를, [빌드](build-pipeline.md)에서는 빌드 시 진행되는 과정을 설명합니다.
