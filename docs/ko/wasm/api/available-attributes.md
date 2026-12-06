---
title: WASM 스크립트용 C# 특성
description: CVR WASM 스크립트에서 직렬화와 UnityEvent 호출을 제어하는 C# 특성과 WASM 런타임이 무시하는 Unity 특성을 설명합니다.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR이 `WasmScripting` 네임스페이스에 추가한 특성은 `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]`, 자리표시자인 `[WasmRuntimeInitializeOnLoadMethod]`까지 네 가지입니다. 앞의 세 특성으로 모듈에 직렬화할 값과 호스트가 이름으로 호출할 메서드를 지정합니다. Unity의 Inspector용 특성은 에디터에서 그대로 동작하지만 CVR 런타임은 읽지 않으며, 이 동작은 CCK 4.0.3-Preview.2-WASM에서도 동일합니다.

## CVR 특성 [#cvr-attributes]

CCK는 Assembly-CSharp.dll의 `WasmScripting` 네임스페이스에 이 특성들을 정의합니다. 게임에서도 같은 이름의 `WasmScripting` 네임스페이스에 대응하는 타입을 정의합니다(`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| 특성 | 적용 대상 | 용도 |
| --- | --- | --- |
| `[WasmSerialized]` | 필드, 클래스 | 비공개 필드에 붙이면 그 필드를 직렬화합니다. 클래스에 붙이면 해당 클래스를 타입으로 쓰는 필드를 직렬화할 수 있습니다. |
| `[NonWasmSerialized]` | 필드 | 특성을 붙인 공개 필드를 직렬화 대상에서 제외합니다. |
| `[ExternallyVisible]` | 메서드 | UnityEvent나 스크립트 이벤트에서 호스트가 메서드 이름으로 호출할 수 있도록 합니다. |
| `[WasmRuntimeInitializeOnLoadMethod]` | 제한 없음 | 소스에 TODO가 남아 있는 자리표시자로, 이 특성을 읽는 코드는 없습니다. |

### `[WasmSerialized]` [#wasmserialized]

`WasmScripting.allow`에 있는 이 특성의 문서 주석에 따르면 C# 기본 타입(`int`, `bool`, `string` 등), Unity 오브젝트, 배열, `IList`, `IDictionary`는 기본적으로 직렬화됩니다. 필드 타입으로 쓰인 커스텀 클래스에 `[WasmSerialized]`가 없으면 직렬화기가 해당 필드를 통째로 건너뛰므로, Inspector에서 설정한 값도 모듈에 전달되지 않습니다.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

빌드 시 직렬화기인 `WasmScripting.Serialization.WasmSerializer`가 각 비헤이비어의 값을 대응하는 `WasmRuntimeBehaviour`에 기록합니다. 값이 기록되는 과정은 [직렬화](../serialization.md)에서 설명합니다.

### `[NonWasmSerialized]` [#nonwasmserialized]

이 특성도 `WasmScripting.allow`에 정의되어 있으며, 디버그 상태나 에디터 전용 상태처럼 모듈에서 제외할 공개 필드에 붙입니다.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

`WasmScripting.ExternallyVisibleAttribute`는 `[AttributeUsage(AttributeTargets.Method)]`를 지정해 적용 대상을 메서드로 제한합니다.

호스트가 이름으로 호출하는 메서드에는 모두 이 특성이 필요합니다. UnityEvent에 등록한 영구 리스너(`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, 애니메이션 이벤트)나 호스트가 메서드 이름을 지정해 발생시키는 스크립트 이벤트가 여기에 해당합니다. 빌드 프로세서는 특성이 없어도 리스너를 재연결하지만, 게스트 디스패처에 메서드 이름이 등록되지 않으므로 호출해도 아무 동작도 하지 않습니다. 이 경우 Inspector에서는 버튼이 연결된 것처럼 보여도 실제로 누르면 반응이 없습니다.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unity의 생명 주기 및 물리 메서드(`Start`, `Update`, `OnTriggerEnter` 등)나 CVR 게임 이벤트(`OnPlayerJoined`, `OnPlayerLeft` 등)에는 이 특성이 필요하지 않습니다. `Networking.OnReceiveMessage` 같은 델리게이트를 구독하거나 직접 작성한 비헤이비어끼리 메서드를 직접 호출할 때도 마찬가지입니다. 리스너를 재연결하는 과정은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에서 설명합니다.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod`에는 클래스 선언과 구현이 필요하다는 TODO만 남아 있습니다. CCK 빌드 과정에서도 게임에서도 이 특성을 읽지 않으므로, 특성을 붙여도 메서드가 호출되지 않습니다.

## Unity 특성 [#unity-attributes]

| 특성 | WASM 스크립트에서의 동작 |
| --- | --- |
| `[SerializeField]` | 비공개 필드를 Inspector에 표시합니다. 기본 직렬화 대상은 공개 필드뿐이므로 비공개 필드의 값까지 모듈에 넣으려면 `[WasmSerialized]`도 붙여야 합니다. |
| `[Serializable]` | Inspector에서 커스텀 클래스를 편집할 수 있게 하며, 편집한 값까지 직렬화하려면 `[WasmSerialized]`를 함께 사용합니다. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | `WasmBehaviour`를 작성할 때 Inspector에 표시되는 방식을 바꾸는 에디터 전용 특성입니다. |
| `[ContextMenu]` | 메뉴에서 실행하는 동작은 에디터에서만 호출되며 CVR에서는 실행되지 않습니다. |
| `[DefaultExecutionOrder]` | Unity나 CVR 시스템에 대한 VM의 상대적인 실행 순서는 바뀌지 않습니다. 호스트는 `Update`, `LateUpdate`, `FixedUpdate` 이벤트를 보낼 때마다 VM당 한 번만 호출하며, 그 호출에 활성 비헤이비어의 핸들을 모두 담아 전달합니다. 비헤이비어 간 실행 순서는 참조 소스에 포함되지 않은 게스트 런타임 내부에서 정해지므로, 이 특성으로 순서를 제어할 수 있다고 가정하지 않습니다. |
| `[RuntimeInitializeOnLoadMethod]` | Unity의 이 특성을 붙여도 WASM 런타임은 해당 메서드를 호출하지 않습니다. |
| `[DllImport]` | 모듈은 CVR 링커가 정의한 항목만 임포트할 수 있으므로 이 특성은 동작하지 않습니다. |
| `[Preserve]` | 이 특성을 붙여도 NativeAOT의 트리밍 동작은 달라지지 않습니다. |

## 관련 문서 [#related]

[WASM 스크립트 작성](../authoring.md)에서는 작업 흐름에서 각 특성을 언제 쓰는지, [직렬화](../serialization.md)에서는 어떤 값이 어떻게 모듈에 들어가는지 설명합니다. `[ExternallyVisible]`이 필요한 이유는 [Unity 이벤트 재연결](../unity-events-rewiring.md)에서 다룹니다.
