---
title: 사용할 수 있는 특성
description: CVR WASM 스크립트의 직렬화와 UnityEvent 호출에 쓰이는 C# 특성, 그리고 WASM 런타임에서 무시하는 Unity 특성을 설명합니다.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR은 `WasmScripting` 네임스페이스에 `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]`과 자리표시자인 `[WasmRuntimeInitializeOnLoadMethod]`를 추가합니다. 앞의 세 특성으로 모듈에 직렬화할 값과 호스트가 이름으로 호출할 수 있는 메서드를 지정합니다. Unity의 Inspector용 특성은 에디터에서 계속 동작하며 CVR 런타임에서는 무시됩니다. 이 동작은 CCK 4.0.3-Preview.2-WASM에서도 같습니다.

## CVR 특성

CCK 쪽 정의는 Assembly-CSharp.dll의 `WasmScripting` 네임스페이스에 있습니다. 게임 쪽의 `WasmScripting` 네임스페이스에도 대응하는 타입이 있습니다 (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| 특성 | 적용 대상 | 용도 |
| --- | --- | --- |
| `[WasmSerialized]` | 필드, 클래스 | 비공개 필드를 직렬화합니다. 클래스에 붙이면 그 클래스 타입의 필드를 직렬화할 수 있습니다. |
| `[NonWasmSerialized]` | 필드 | 공개 필드를 직렬화 대상에서 제외합니다. |
| `[ExternallyVisible]` | 메서드 | 호스트가 메서드 이름으로 호출할 수 있게 합니다 (UnityEvent, 스크립트 이벤트). |
| `[WasmRuntimeInitializeOnLoadMethod]` | 제한 없음 | 자리표시자입니다. 소스에 TODO만 남아 있으며 이 특성을 읽는 코드는 없습니다. |

### `[WasmSerialized]`

`WasmScripting.allow`에 정의되어 있습니다. 문서 주석에 따르면 C# 기본 타입 (`int`, `bool`, `string` 등), Unity 오브젝트, 배열, `IList`, `IDictionary`는 기본적으로 직렬화됩니다. 필드 타입이 `[WasmSerialized]`가 붙지 않은 커스텀 클래스이면 그 필드 전체를 건너뛰므로 Inspector에서 설정한 값이 모듈에 전달되지 않습니다.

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

직렬화기 (`WasmScripting.Serialization.WasmSerializer`)는 빌드할 때 각 동작 스크립트의 값을 해당 `WasmRuntimeBehaviour`에 기록합니다. 자세한 내용은 [직렬화](../serialization.md)를 참고하세요.

### `[NonWasmSerialized]`

이 특성도 `WasmScripting.allow`에 있습니다. 디버그용이나 에디터 전용 상태처럼 모듈에 포함할 필요가 없는 공개 필드에 붙이세요.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

`WasmScripting.ExternallyVisibleAttribute`에 `[AttributeUsage(AttributeTargets.Method)]`로 정의되어 있습니다.

호스트가 이름으로 호출하는 메서드에는 모두 이 특성이 필요합니다. UnityEvent의 영구 리스너 (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, 애니메이션 이벤트)와 호스트가 메서드 이름으로 발생시키는 스크립트 이벤트가 여기에 해당합니다. 빌드 프로세서는 특성이 없어도 리스너의 연결을 바꿉니다. 이때 게스트 디스패처에 해당 이름이 등록되지 않아 호출이 아무 동작도 하지 않습니다. Inspector에서는 버튼이 연결된 것처럼 보이지만 눌러도 반응이 없습니다.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unity 생명 주기 및 물리 메서드 (`Start`, `Update`, `OnTriggerEnter` 등), CVR 게임 이벤트 (`OnPlayerJoined`, `OnPlayerLeft` 등), `Networking.OnReceiveMessage` 같은 델리게이트 구독에는 이 특성이 필요 없습니다. 직접 작성한 동작 스크립트끼리 메서드를 호출할 때도 마찬가지입니다. 자세한 내용은 [Unity 이벤트 재연결](../unity-events-rewiring.md)을 참고하세요.

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod`에는 클래스 선언과 구현을 미뤄 둔 TODO만 있습니다. CCK 빌드와 게임 어디에서도 이 특성을 읽지 않으므로 호출은 일어나지 않습니다.

## Unity 특성

| 특성 | WASM 스크립트에서의 동작 |
| --- | --- |
| `[SerializeField]` | 비공개 필드를 Inspector에 표시합니다. 기본적으로 공개 필드만 직렬화되므로 비공개 필드의 값을 모듈에 넣으려면 `[WasmSerialized]`도 붙여야 합니다. |
| `[Serializable]` | 커스텀 클래스를 Inspector에서 편집할 수 있게 합니다. 값을 직렬화하려면 `[WasmSerialized]`를 함께 사용하세요. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | 에디터 전용입니다. `WasmBehaviour`를 작성할 때 Inspector에서 보이는 방식을 바꿉니다. |
| `[ContextMenu]` | 에디터에서만 실행됩니다. |
| `[DefaultExecutionOrder]` | Unity나 CVR의 시스템과 비교해 VM이 실행되는 시점에는 영향을 주지 않습니다. 호스트는 `Update`, `LateUpdate`, `FixedUpdate`마다 VM을 한 번 호출하며 활성 상태인 모든 동작 스크립트의 핸들을 전달합니다. 스크립트 간 실행 순서는 게스트 런타임에서 정해지는데, 해당 런타임은 참조 소스에 포함되어 있지 않습니다. 이 특성으로 실행 순서를 제어하지 마세요. |
| `[RuntimeInitializeOnLoadMethod]` | WASM 런타임은 Unity의 이 특성이 붙은 메서드를 호출하지 않습니다. |
| `[DllImport]` | 동작하지 않습니다. 모듈은 CVR 링커에 정의된 항목만 가져올 수 있습니다. |
| `[Preserve]` | NativeAOT 트리밍에 영향을 주지 않습니다. |

## 관련 문서

[스크립트 작성](../authoring.md)에서는 작업 흐름의 어느 단계에서 각 특성을 쓰는지, [직렬화](../serialization.md)에서는 어떤 값이 어떻게 직렬화되는지 설명합니다. [Unity 이벤트 재연결](../unity-events-rewiring.md)에서 `[ExternallyVisible]`이 필요한 이유를 확인하세요.
