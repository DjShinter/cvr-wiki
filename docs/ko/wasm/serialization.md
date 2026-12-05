---
title: 직렬화
description: "WasmBehaviour의 Inspector 값이 실행 중인 스크립트로 전달되는 필드와, 특성으로 필드를 포함하거나 제외하는 방법을 설명합니다."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Unity Inspector에서 `WasmBehaviour`에 설정한 값은 직렬화를 통해 스크립트에 전달됩니다. 빌드할 때 초기값을 직렬화해 저장하고, 비헤이비어의 인스턴스를 만들 때 WASM 게스트에서 역직렬화합니다. 지원하는 타입의 공개 필드는 기본으로 포함됩니다. 비공개 필드나 커스텀 클래스를 포함하려면 `[WasmSerialized]`를, 공개 필드를 제외하려면 `[NonWasmSerialized]`를 붙이세요.

## 기본 동작

특성을 붙이지 않은 필드는 두 조건을 모두 충족해야 직렬화됩니다. 우선 `WasmBehaviour`의 하위 클래스에 있는 공개 인스턴스 필드이거나, 참조 경로에 있는 클래스가 모두 직렬화 대상인 공개 인스턴스 필드여야 합니다. 그리고 아래 표에 있는 타입 중 하나여야 합니다. 목록은 `WasmSerializedAttribute`의 문서 주석에서 가져왔습니다.

| 분류 | 타입 |
| --- | --- |
| C# 기본 타입 | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity 오브젝트 | `UnityEngine.Object`의 하위 클래스(`GameObject`, `Component`, `ScriptableObject`, 에셋) |
| 컨테이너 | `T[]`, `IList<T>`, `IDictionary<K,V>`. 각 `T`/`K`/`V`도 직렬화할 수 있어야 합니다. |

Unity 구조체(`Vector3`, `Quaternion`, `Color`, `Bounds` 등)는 WASM에 바인딩된 타입이면 Unity 타입 처리 경로를 통해 직렬화할 수 있습니다. 일반적으로 쓰는 Unity 구조체는 이미 바인딩되어 있습니다.

## 직렬화 특성

두 특성은 모두 `WasmScripting` 네임스페이스에 있으며, 전체 이름은 `WasmScripting.WasmSerializedAttribute`와 `WasmScripting.NonWasmSerializedAttribute`입니다.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### 필드에 `[WasmSerialized]` 적용하기

비공개 필드에 이 특성을 붙이면 직렬화 대상에 포함됩니다.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### 클래스에 `[WasmSerialized]` 적용하기

Unity 타입이 아닌 커스텀 클래스의 필드를 직렬화하려면 클래스 자체에 이 특성을 붙이세요. 특성이 없으면 직렬화기가 해당 인스턴스의 참조까지만 확인하고 내부 필드는 건너뜁니다.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### 공개 필드에 `[NonWasmSerialized]` 적용하기

임시 UI 상태나 디버그 상태를 직렬화 대상에서 빼려면 이 특성을 사용하세요.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## 직렬화 시점

1. 빌드할 때 `WasmBuildProcessor.BuildScripts`가 씬에 있는 각 `WasmBehaviour`에 대해 `WasmSerializer.SerializeBehaviour(component, eventContext)`를 호출합니다. 이 호출은 Inspector 상태를 `WasmSerializedObject`(`references[]`와 바이너리 데이터)로 저장합니다. 결과는 교체 후의 컴포넌트에 있는 `WasmRuntimeBehaviour.serializationData`에 들어갑니다.
2. 런타임에 VM을 초기화할 때 `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)`가 각 비헤이비어에 WASM 핸들을 부여합니다. 이어서 `MarshalSerializedObject(vmData)`가 직렬화된 바이너리 데이터를 게스트 메모리에 복사하고 포인터를 반환합니다. `_deserializeInstance(handle, ptr)`는 게스트에 이 데이터로 필드 상태를 복원하도록 요청합니다.

직렬화 데이터에는 Unity 오브젝트 참조 배열인 `references[]`도 들어 있으므로, GameObject와 Component 필드의 참조는 빌드 이후 런타임에도 유효합니다.

## 직렬화 후 유지되지 않는 데이터

| 대상 | 이유 |
| --- | --- |
| 지원 목록에 없는 타입의 필드 중 `[WasmSerialized]`가 없는 필드 | 역직렬화 후에는 항상 null입니다. |
| 메서드의 지역 변수 | 런타임에만 존재합니다. |
| 정적 필드 | 인스턴스별로 저장되지 않습니다. 게스트의 전역 상태이므로 비헤이비어 간에는 유지되지만 VM을 다시 시작하면 초기화됩니다. |
| 델리게이트 / 함수 포인터 / 원시 네이티브 포인터 | 직렬화로 전달되지 않습니다. |

## UnityEvents

Unity Inspector에서 추가한 영구 호출(예를 들어 `Button.onClick`에 등록한 호출)은 빌드할 때 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`를 호출하도록 바뀝니다. 원래의 `m_Arguments`/`m_Mode` 직렬화 상태를 유지하면서 호출 대상만 바꿉니다. 자세한 내용은 [Unity 이벤트 재연결](unity-events-rewiring.md)을 참고하세요.

## 인터페이스

직렬화기는 마커 인터페이스 `IWasmSerialized`(`WasmScripting.IWasmSerialized`와 `IWasmSerialized` 두 형태)를 통해 직렬화 대상을 식별합니다. `WasmBehaviour`는 이 인터페이스를 암시적으로 구현합니다.

## 데이터별 설정 방법

| 데이터 | 설정 방법 |
| --- | --- |
| Inspector에 표시할 값 | 공개 필드로 선언하세요. 값을 유지할 수 있고 Inspector에서 편집하기도 쉽습니다. |
| 플레이 세션이 바뀌어도 유지할 비공개 보조 필드 | `[WasmSerialized]`를 붙이세요. |
| `Start` 또는 `OnEnable`에서 다시 만드는 캐시나 UI 상태 | 공개 필드에는 `[NonWasmSerialized]`를 붙이세요. 비공개 필드라면 `[WasmSerialized]`를 붙이지 않으면 됩니다. |
| 커스텀 데이터 타입 | 클래스에 `[WasmSerialized]`를 붙이세요. 각 필드에는 공개 여부와 특성에 따른 기본 규칙이 적용됩니다. |

## 관련 문서

[WASM 스크립트 작성하기](authoring.md)에서는 작업 흐름에서 이 특성을 어디에 쓰는지 설명하고, [런타임 생명 주기](runtime-lifecycle.md)에서는 `_deserializeInstance`의 호출 경로를 살펴봅니다. 직렬화 전이나 역직렬화 후에 상태를 변환하려면 [이벤트](events.md)의 `OnBeforeSerialize` / `OnAfterDeserialize`를 참고하세요.
