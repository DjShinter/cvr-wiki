---
title: WASM 스크립트용 C# 특성
description: "ChilloutVR WASM의 C# 특성: 스크립트에 전달되는 필드, 버튼에서 호출 가능한 메서드, 빌드 오류를 일으키는 특성을 설명합니다."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

WASM 스크립트의 특성은 Inspector에서 설정한 필드 값 중 게임에서 스크립트로 전달할 값과 버튼 등의 UnityEvent로 호출할 수 있는 메서드를 결정합니다. CVR은 `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]`을 `WasmScripting` 네임스페이스에 추가합니다. Unity 특성도 여러 가지를 사용할 수 있지만, 흔히 쓰는 특성 중 일부는 빌드 오류를 일으킵니다.

## 스크립트에 전달되는 필드 [#which-fields-reach-your-script]

Inspector에서 설정한 값은 빌드할 때 저장되며, `Awake`가 실행되기 전에 각 필드에 들어갑니다. 저장 대상은 다음과 같습니다.

| 필드 | 저장 여부 |
| --- | --- |
| `public` | 예, 단 `[NonWasmSerialized]` 또는 `[NonSerialized]`가 붙어 있으면 제외 |
| `private` 필드 중 `[WasmSerialized]` 또는 `[SerializeField]`가 붙은 필드 | 예 |
| 그 밖의 `private` 필드 | 아니요, 기본값으로 시작 |

| 필드 타입 | 저장 여부 |
| --- | --- |
| 숫자, `bool`, 열거형 및 `Vector3`, `Color`, `LayerMask` 등의 Unity 구조체 | 예 |
| `string` | 예 |
| Unity 오브젝트 참조(컴포넌트, 게임 오브젝트, 머티리얼, 오디오 클립 및 기타 에셋) | 예 |
| `UnityEvent` | 예 |
| `[WasmSerialized]` 또는 `[Serializable]`가 붙고 `partial`로 선언된 비제네릭 커스텀 클래스 | 예, 단 해당 클래스의 모든 인스턴스 필드가 이 규칙에 따라 저장될 수 있어야 하며, 필드별로 저장합니다. 저장할 수 없는 필드가 하나라도 있으면(예: `[SerializeField]`나 `[WasmSerialized]`가 없는 비공개 필드, `[NonSerialized]`나 `[NonWasmSerialized]`가 붙은 필드, 딕셔너리, 자동 구현 속성) 해당 클래스 타입의 필드를 모두 경고 없이 건너뜁니다. |
| 위 타입의 배열 및 `List<T>` | 예 |
| 딕셔너리, `IList<T>` 등의 인터페이스 타입 필드, 두 특성 모두 없는 클래스 | 아니요 |

`[WasmSerialized]`의 주석에는 `IList`와 `IDictionary`도 기본적으로 저장된다고 나와 있습니다. 현재 CCK에서는 `List<T>` 타입 필드를 저장하지만, `IList<T>` 등의 인터페이스 타입 필드와 모든 딕셔너리는 건너뜁니다. 자세한 내용은 [직렬화](../serialization.md)에 나와 있습니다.

## CVR 특성 [#cvr-attributes]

| 특성 | 적용 대상 | 동작 |
| --- | --- | --- |
| `[WasmSerialized]` | 필드 또는 클래스 | 비공개 필드에 붙이면 값을 저장하고, 클래스에 붙이면 해당 클래스 타입의 필드를 저장할 수 있게 합니다. |
| `[NonWasmSerialized]` | 필드 | 공개 필드를 저장 대상에서 제외합니다. |
| `[ExternallyVisible]` | 메서드 | 버튼의 `onClick` 같은 UnityEvent에서 메서드를 이름으로 호출할 수 있게 합니다. |

### 클래스에 사용하는 `[WasmSerialized]` [#wasmserialized-on-a-class]

필드 타입으로 사용하는 클래스에는 `[WasmSerialized]` 또는 `[Serializable]`가 필요하며, CCK가 클래스 자체에 저장 코드를 추가하므로 `partial`로 선언해야 합니다. `partial`을 빠뜨리면 필드에 값이 들어 있는 경우 CCK가 빌드 중 `InvalidCastException`을 발생시킵니다. Unity는 Inspector에 표시하는 모든 `[Serializable]` 필드에 값을 채웁니다. Inspector에서 값을 편집하려면 `[Serializable]`을 붙입니다. Unity는 `[Serializable]`이 붙은 클래스만 Inspector에 표시합니다.

클래스의 모든 인스턴스 필드는 위 규칙에 따라 저장할 수 있어야 합니다. 비공개 보조 필드, `[NonSerialized]`나 `[NonWasmSerialized]`가 붙은 필드 또는 자동 구현 속성이 하나라도 있으면 Unity가 Inspector에 `[Serializable]` 클래스를 표시하더라도 CCK는 해당 클래스 타입의 필드를 모두 경고 없이 건너뜁니다. 보조 상태는 비헤이비어에 따로 둡니다. 메서드, `static` 필드, `const` 필드는 문제없이 사용할 수 있습니다([직렬화](../serialization.md#your-own-classes-and-structs) 참조).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

UnityEvent에서 호출하는 메서드에는 모두 이 특성이 필요합니다. `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`와 콘텐츠에 있는 다른 UnityEvent의 영구 리스너가 여기에 해당합니다. 빌드할 때 CCK는 특성 유무와 관계없이 리스너를 재연결해 메서드를 이름으로 호출하도록 합니다. 그러나 게임에서는 이 특성이 붙은 메서드만 이름으로 찾을 수 있습니다. 특성이 없으면 Inspector에서 버튼이 연결된 것처럼 보여도 실제로 누르면 오류 없이 아무 동작도 하지 않습니다. 메서드가 받을 수 있는 인수 타입은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에 나와 있습니다.

Unity 메시지(`Start`, `Update`, `OnTriggerEnter` 등), CVR 이벤트(`OnPlayerJoined`, `OnInputReady` 등), `Networking.OnReceiveMessage`처럼 구독하는 델리게이트, 직접 작성한 비헤이비어 간 호출에는 이 특성이 필요하지 않습니다.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

CCK의 Unity용 API에는 이 특성이 자리표시자로 선언되어 있지만 아무 코드도 이를 읽지 않습니다. WASM 빌드용 API에는 특성 자체가 없으므로 사용하면 CS0246 오류로 빌드에 실패합니다.

## Unity 특성 [#unity-attributes]

| 특성 | WASM 스크립트에서의 동작 |
| --- | --- |
| `[SerializeField]` | 비공개 필드를 Inspector에 표시하며, `[WasmSerialized]`와 마찬가지로 값을 저장합니다. |
| `[Serializable]` | 커스텀 클래스를 Inspector에 표시하며 `partial`과 함께 사용하면 값을 저장합니다(위 설명 참조). |
| `[NonSerialized]` | `[NonWasmSerialized]`와 마찬가지로 공개 필드를 저장 대상에서 제외합니다. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | 빌드할 수 있으며 Unity 에디터에서만 의미가 있습니다. `[HideInInspector]`가 붙은 공개 필드도 Unity에 남아 있는 값 그대로 저장됩니다. |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Unity에만 존재하므로 WASM 빌드에 실패합니다. 위 예제와 같이 `#if !CVR_SCRIPTING_ENVIRONMENT` 안에 넣습니다. |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | WASM 빌드에 없어 빌드에 실패하며, 호출하는 코드도 없습니다. |
| `[DefaultExecutionOrder]` | 빌드할 수 있지만 게임에서는 효과가 없습니다. 모든 비헤이비어에 같은 실행 순서가 지정되며 같은 콘텐츠의 비헤이비어끼리는 실행 순서가 정해져 있지 않습니다. |
| `[DllImport]` | 빌드할 수 있지만 게임에서 로드할 네이티브 코드가 없습니다. 메서드를 호출하면 `PlatformNotSupportedException`(`Lazy PInvoke resolution is not supported when targeting WebAssembly.`)이 발생합니다. |

한 비헤이비어가 다른 비헤이비어보다 먼저 실행되어야 한다면 첫 번째 비헤이비어의 `Update`에서 두 번째 비헤이비어의 메서드를 호출해 순서를 제어합니다.

## 관련 문서 [#related]

[직렬화](../serialization.md)에서는 어떤 값이 언제 저장되는지, [Unity 이벤트 재연결](../unity-events-rewiring.md)에서는 `[ExternallyVisible]`이 필요한 이유를 설명합니다. 작업 과정에서 각 특성을 언제 쓰는지는 [WASM 스크립트 작성](../authoring.md)에 나와 있습니다.
